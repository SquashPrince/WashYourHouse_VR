using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static PaintShaderProperty;

// 1회용 도구 : Paintable 마다 "집 안에서 물이 닿을 수 있는 면의 비율"을 재서 _reachableRatio 에 저장한다.
// 원리 : 오브젝트를 여러 방향에서 격자로 쏴 표면의 점을 찾고, 그 점에서 바깥쪽으로 조금 나간 곳까지
//        양방향으로 막히지 않고 그 끝이 청소 구역(CleanZone) 박스 안이면 닿을 수 있는 점으로 보고 임시 마스크에 칠한다.
//        집 밖 · 바닥 아래처럼 플레이어가 갈 수 없는 쪽의 면과 벽 · 바닥에 묻힌 면은 빠진다.
// 잡을 수 있는 물건은 돌려 가며 닦을 수 있으므로 1 로 둔다.
// MeshCollider 복원(Restore Mesh Colliders)과 구역 배치를 마친 뒤 실행한다. 다 쓰면 지운다
public static class ReachableAreaBaker
{
    private const int MASK_SIZE = 256;
    private const float FULL_PAINT_RADIUS = 1000f;
    private const float BRUSH_HARDNESS = 0.8f;
    private const int DRAWS_PER_BATCH = 512;

    // 격자 간격(m) · 한 방향 최대 격자 수 · 방향 수
    private const float RAY_SPACING = 0.1f;
    private const int MAX_RAYS_PER_SIDE = 48;
    private const int DIRECTION_COUNT = 42;
    // 표면에서 바깥쪽으로 이만큼 비어 있고, 그 끝이 구역 안이어야 닿을 수 있다(m)
    private const float CLEARANCE = 0.3f;
    // 면 정면으로 이만큼 비어 있어야 물이 들어갈 수 있다(m). 벽에 붙은 액자 뒷면 · 벽난로 뒷면 등이 빠진다
    private const float FACE_CLEARANCE = 0.1f;
    private const float SURFACE_OFFSET = 0.01f;
    private const float INSIDE_CHECK_RADIUS = 0.002f;
    private const float INSIDE_RAY_LENGTH = 3f;

    [MenuItem("Tools/Progress/Bake Reachable Area (All)")]
    private static void BakeAll() => Bake(new List<Paintable>(Object.FindObjectsByType<Paintable>(FindObjectsInactive.Include, FindObjectsSortMode.None)));

    [MenuItem("Tools/Progress/Bake Reachable Area (Selected)")]
    private static void BakeSelected()
    {
        List<Paintable> targets = new List<Paintable>();

        foreach (GameObject selected in Selection.gameObjects)
        {
            targets.AddRange(selected.GetComponentsInChildren<Paintable>(true));
        }

        Bake(targets);
    }

    private static void Bake(List<Paintable> targets)
    {
        List<Bounds> zones = FindZones();
        if(zones.Count == 0)
        {
            Debug.LogWarning("[ReachableAreaBaker] 씬에 CleanZone 이 없습니다.");
            return;
        }

        // 에디터에서 옮긴 오브젝트 위치를 물리에 반영한다
        Physics.SyncTransforms();

        // 얇은 판 벽 · 벽 속에서 출발한 Ray 도 벽에 막히도록 측정하는 동안만 MeshCollider 뒷면도 맞힌다
        bool hitBackfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;

        RenderTexture mask = CreateMask();
        CommandBuffer cmd = new CommandBuffer { name = "Reachable Area Bake" };
        List<string> lowResults = new List<string>();

        Undo.SetCurrentGroupName("Bake Reachable Area");
        int group = Undo.GetCurrentGroup();

        try
        {
            for (int i = 0; i < targets.Count; i++)
            {
                if(EditorUtility.DisplayCancelableProgressBar("Reachable Area Baker", targets[i].name, i / (float)targets.Count)) break;

                float ratio = BakeTarget(targets[i], zones, mask, cmd);
                if(ratio < 0.3f) lowResults.Add($"{targets[i].name} : {ratio:P0}");
            }
        }
        finally
        {
            Physics.queriesHitBackfaces = hitBackfaces;
            EditorUtility.ClearProgressBar();
            cmd.Release();
            mask.Release();
            Object.DestroyImmediate(mask);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[ReachableAreaBaker] 측정 완료 : {targets.Count}개. 30% 미만 {lowResults.Count}개\n{string.Join("\n", lowResults)}");
    }

    private static float BakeTarget(Paintable target, List<Bounds> zones, RenderTexture mask, CommandBuffer cmd)
    {
        SerializedObject serialized = new SerializedObject(target);

        float ratio = target.GetComponentInParent<XRGrabInteractable>() != null ? 1f : MeasureRatio(target, serialized, zones, mask, cmd);
        if(ratio < 0f) return 1f;

        serialized.FindProperty("_reachableRatio").floatValue = ratio;
        serialized.ApplyModifiedProperties();
        return ratio;
    }

    // 측정할 수 없으면 -1
    private static float MeasureRatio(Paintable target, SerializedObject serialized, List<Bounds> zones, RenderTexture mask, CommandBuffer cmd)
    {
        PaintableSettings settings = serialized.FindProperty("_settings").objectReferenceValue as PaintableSettings;
        Renderer renderer = target.GetComponent<Renderer>();
        MeshFilter filter = target.GetComponent<MeshFilter>();
        Collider[] colliders = target.GetComponentsInChildren<Collider>();

        if(settings == null || renderer == null || filter == null || filter.sharedMesh == null || colliders.Length == 0)
        {
            Debug.LogWarning($"[ReachableAreaBaker] {target.name} : 설정 · 메쉬 · 콜라이더가 없어 건너뜀", target);
            return -1f;
        }

        Material brush = settings.BrushMaterial;
        int subMeshCount = filter.sharedMesh.subMeshCount;

        // 면 전체를 칠했을 때의 값 (UV 가 차지하는 넓이)
        ClearMask(cmd, mask);
        AddFullPaint(cmd, renderer, brush, subMeshCount);
        Graphics.ExecuteCommandBuffer(cmd);
        float fullAverage = ReadAverage(cmd, mask);

        if(fullAverage <= 0f)
        {
            Debug.LogWarning($"[ReachableAreaBaker] {target.name} : UV 를 읽을 수 없어 건너뜀", target);
            return -1f;
        }

        // 닿을 수 있는 점만 칠했을 때의 값
        ClearMask(cmd, mask);
        PaintReachable(renderer, colliders, zones, brush, subMeshCount, mask, cmd);
        float reachAverage = ReadAverage(cmd, mask);

        return Mathf.Clamp(reachAverage / fullAverage, 0.01f, 1f);
    }

    private static void PaintReachable(Renderer renderer, Collider[] colliders, List<Bounds> zones, Material brush, int subMeshCount, RenderTexture mask, CommandBuffer cmd)
    {
        Bounds bounds = renderer.bounds;
        float sphereRadius = bounds.extents.magnitude;
        int raysPerSide = Mathf.Clamp(Mathf.CeilToInt(sphereRadius * 2f / RAY_SPACING), 2, MAX_RAYS_PER_SIDE);
        float cellSize = sphereRadius * 2f / raysPerSide;
        // 이웃 격자 사이에 빈틈이 없도록 칸보다 조금 크게 칠한다
        float brushRadius = cellSize * 0.75f;
        float rayLength = sphereRadius * 2f + 0.1f;
        int draws = 0;

        foreach (Vector3 direction in GetDirections(DIRECTION_COUNT))
        {
            Vector3 axisU = Vector3.Cross(direction, Mathf.Abs(direction.y) < 0.99f ? Vector3.up : Vector3.right).normalized;
            Vector3 axisV = Vector3.Cross(direction, axisU);
            Vector3 planeCenter = bounds.center + direction * (sphereRadius + 0.05f);

            for (int x = 0; x < raysPerSide; x++)
            {
                for (int y = 0; y < raysPerSide; y++)
                {
                    Vector3 origin = planeCenter + axisU * ((x + 0.5f) * cellSize - sphereRadius) + axisV * ((y + 0.5f) * cellSize - sphereRadius);
                    Ray ray = new Ray(origin, -direction);

                    // 다른 물체에 가려도 이 오브젝트의 표면 점을 찾는다. 가려짐은 아래에서 따로 본다
                    if(!RaycastSelf(colliders, ray, rayLength, out RaycastHit hit)) continue;
                    if(!IsReachable(hit, direction, zones)) continue;

                    AddStamp(cmd, renderer, brush, subMeshCount, hit.point, hit.normal, brushRadius);
                    draws += subMeshCount;

                    if(draws < DRAWS_PER_BATCH) continue;

                    Graphics.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                    cmd.SetRenderTarget(mask);
                    draws = 0;
                }
            }
        }

        Graphics.ExecuteCommandBuffer(cmd);
    }

    // 표면에서 쏜 쪽(바깥)으로 CLEARANCE 만큼 비어 있고, 그 끝이 어느 구역 안이면 닿을 수 있다.
    //  - 밖을 향한 외벽 · 바닥 아랫면 : 끝이 집 밖이라 빠진다
    //  - 벽 · 바닥에 묻힌 면 : 시작점이나 끝점이 두꺼운 벽 메쉬 속이면 빠진다 (구역 박스가 벽 두께에 걸쳐 있어도).
    //    벽 속에서 출발한 Ray 는 벽을 못 맞히므로, 방 쪽(끝)에서 표면 쪽으로 거꾸로도 쏴서 벽의 겉면에 막히는지 본다
    //  - 벽 · 바닥에 붙은 면 : 쏜 방향이 비스듬하면 좁은 틈을 따라 빠져나가 닿는 것으로 잘못 셀 수 있어,
    //    면 정면 방향(법선)으로도 FACE_CLEARANCE 만큼 비어 있는지 따로 본다
    private static bool IsReachable(RaycastHit hit, Vector3 direction, List<Bounds> zones)
    {
        Vector3 start = hit.point + hit.normal * SURFACE_OFFSET;
        Vector3 end = start + direction * CLEARANCE;

        if(IsInsideSolid(start, hit.normal) || IsInsideSolid(end, direction)) return false;
        if(IsBlocked(start, start + hit.normal * FACE_CLEARANCE)) return false;
        if(IsBlocked(start, end)) return false;

        foreach (Bounds zone in zones)
        {
            if(zone.Contains(end)) return true;
        }

        return false;
    }

    // 점이 벽 · 바닥 같은 두꺼운 메쉬 속에 있는지 본다.
    // 속에서는 어느 면도 지나지 않아 Linecast 로는 막힘을 알 수 없으므로, 한 방향으로 뒷면 포함 / 앞면만 두 번 쏜다.
    // 뒷면 포함으로 맞은 면이 앞면만으로 맞은 면보다 가까우면, 처음 만난 면이 뒷면 = 그 메쉬 속에서 빠져나가는 중이다
    private static bool IsInsideSolid(Vector3 point, Vector3 direction)
    {
        bool hitBackfaces = Physics.queriesHitBackfaces;

        Physics.queriesHitBackfaces = true;
        bool hasAnyHit = Physics.Raycast(point, direction, out RaycastHit anyHit, INSIDE_RAY_LENGTH, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        Physics.queriesHitBackfaces = false;
        bool hasFrontHit = Physics.Raycast(point, direction, out RaycastHit frontHit, INSIDE_RAY_LENGTH, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        Physics.queriesHitBackfaces = hitBackfaces;

        if(!hasAnyHit) return false;

        return !hasFrontHit || anyHit.distance < frontHit.distance - INSIDE_CHECK_RADIUS;
    }

    // 박스 · Convex 콜라이더 속에서 출발한 Ray 는 뒷면 설정과 관계없이 그 콜라이더를 못 맞히므로 속에 있는지도 본다
    private static bool IsBlocked(Vector3 from, Vector3 to)
    {
        return Physics.CheckSphere(from, INSIDE_CHECK_RADIUS, Physics.AllLayers, QueryTriggerInteraction.Ignore)
            || Physics.Linecast(from, to, Physics.AllLayers, QueryTriggerInteraction.Ignore)
            || Physics.Linecast(to, from, Physics.AllLayers, QueryTriggerInteraction.Ignore);
    }

    private static bool RaycastSelf(Collider[] colliders, Ray ray, float length, out RaycastHit closest)
    {
        closest = default;
        bool hasHit = false;

        foreach (Collider collider in colliders)
        {
            if(collider.isTrigger || !collider.Raycast(ray, out RaycastHit hit, length)) continue;
            if(hasHit && hit.distance >= closest.distance) continue;

            closest = hit;
            hasHit = true;
        }

        return hasHit;
    }

    private static void AddStamp(CommandBuffer cmd, Renderer renderer, Material brush, int subMeshCount, Vector3 point, Vector3 normal, float radius)
    {
        cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(point.x, point.y, point.z, radius));
        cmd.SetGlobalVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 1f));
        cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(0f, 0f, 0f, 1f));
        cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(BRUSH_HARDNESS, 1f, 0f, 0f));
        cmd.SetGlobalColor(BRUSH_COLOR_ID, Color.white);

        for (int sub = 0; sub < subMeshCount; sub++)
        {
            cmd.DrawRenderer(renderer, brush, sub, 0);
        }
    }

    // 반경을 아주 크게 하고 면 방향 검사를 끄면(normal.w = 0) UV 전체가 칠해진다 (Paintable 의 초기 칠하기와 같은 방식)
    private static void AddFullPaint(CommandBuffer cmd, Renderer renderer, Material brush, int subMeshCount)
    {
        cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(0f, 0f, 0f, FULL_PAINT_RADIUS));
        cmd.SetGlobalVector(BRUSH_NORMAL_ID, Vector4.zero);
        cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(0f, 0f, 0f, 1f));
        cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(0.99f, 1f, 0f, 0f));
        cmd.SetGlobalColor(BRUSH_COLOR_ID, Color.white);

        for (int sub = 0; sub < subMeshCount; sub++)
        {
            cmd.DrawRenderer(renderer, brush, sub, 0);
        }
    }

    // 지운 뒤 칠할 대상을 마스크로 맞춰 둔다
    private static void ClearMask(CommandBuffer cmd, RenderTexture mask)
    {
        cmd.Clear();
        cmd.SetRenderTarget(mask);
        cmd.ClearRenderTarget(false, true, Color.black);
    }

    // 축소본(Mip)의 마지막 1x1 단계 = 마스크 전체의 평균
    private static float ReadAverage(CommandBuffer cmd, RenderTexture mask)
    {
        cmd.Clear();
        cmd.GenerateMips(mask);
        Graphics.ExecuteCommandBuffer(cmd);

        AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(mask, mask.mipmapCount - 1, TextureFormat.RFloat);
        request.WaitForCompletion();

        return request.hasError ? 0f : request.GetData<float>()[0];
    }

    // 구 둘레에 고르게 퍼진 방향 (피보나치 구)
    private static IEnumerable<Vector3> GetDirections(int count)
    {
        float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));

        for (int i = 0; i < count; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / count;
            float ring = Mathf.Sqrt(1f - y * y);
            float angle = goldenAngle * i;

            yield return new Vector3(Mathf.Cos(angle) * ring, y, Mathf.Sin(angle) * ring);
        }
    }

    private static List<Bounds> FindZones()
    {
        List<Bounds> zones = new List<Bounds>();

        foreach (CleanZone zone in Object.FindObjectsByType<CleanZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            zones.Add(zone.GetComponent<BoxCollider>().bounds);
        }

        return zones;
    }

    private static RenderTexture CreateMask()
    {
        RenderTexture mask = new RenderTexture(MASK_SIZE, MASK_SIZE, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear)
        {
            useMipMap = true,
            autoGenerateMips = false
        };
        mask.Create();

        return mask;
    }
}
