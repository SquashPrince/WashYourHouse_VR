using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 1회용 도구 : 방문 · 가구 문 · 서랍에 GrabMovable 을 붙이고 축 · 한계 · 여는 방향을 맞춘다. 다 쓰면 지운다.
// 가구 문 · 서랍은 양쪽으로 살짝 움직여 보고, 가구 본체에서 멀어지는 쪽을 여는 방향으로 정한다.
// Setup Door Handles : 문을 손잡이 쪽(경첩 반대편 끝)에서만 잡히도록 손잡이 영역 박스(꺼진 콜라이더)를 만들어 연결한다.
// 현관문은 여닫기에서 제외한다
public static class DoorSetup
{
    private const float TEST_ANGLE = 30f;
    private const float TEST_DISTANCE = 0.1f;

    // 현관문 (1층 동쪽 외벽). 이 위치 근처의 방문은 여닫기에서 뺀다
    private static readonly Vector3 ENTRANCE_POSITION = new Vector3(14.26f, 0.12f, 1.33f);
    private const float ENTRANCE_RADIUS = 0.5f;

    // 손잡이 잡기 박스 : 경첩 반대편 끝에서의 폭, 문 두께 바깥 여유, 방문 손잡이 높이 · 높이 범위(m)
    private const string HANDLE_NAME = "GrabHandle";
    private const float HANDLE_DEPTH = 0.15f;
    private const float HANDLE_MARGIN = 0.05f;
    private const float ROOM_DOOR_HANDLE_HEIGHT = 1.0f;
    private const float ROOM_DOOR_HANDLE_SIZE = 0.3f;

    private enum Mode { Rotate, Slide }

    private readonly struct Target
    {
        public readonly string Name;
        public readonly Mode Mode;
        public readonly Vector3 Axis;
        public readonly float Limit;
        // true 면 방향 판정 없이 -Limit ~ Limit (양쪽 모두 방인 방문)
        public readonly bool IsTwoWay;

        public Target(string name, Mode mode, Vector3 axis, float limit, bool isTwoWay = false)
        {
            Name = name;
            Mode = mode;
            Axis = axis;
            Limit = limit;
            IsTwoWay = isTwoWay;
        }
    }

    private static readonly Target[] TARGETS =
    {
        new Target("Door_05", Mode.Rotate, Vector3.up, 90f, true),
        new Target("InteractiveFurniture8_05", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture8_06", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture6_02", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture6_03", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture13_02", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture13_03", Mode.Rotate, Vector3.up, 110f),
        new Target("InteractiveFurniture13_04", Mode.Slide, Vector3.forward, 0.4f),
        new Target("InteractiveFurniture13_05", Mode.Slide, Vector3.forward, 0.4f),
        new Target("Oven_02_Door", Mode.Rotate, Vector3.right, 90f),
    };

    [MenuItem("Tools/Interaction/Setup Doors")]
    private static void Setup()
    {
        Undo.SetCurrentGroupName("Setup Doors");
        int group = Undo.GetCurrentGroup();

        List<string> results = new List<string>();
        HashSet<string> foundNames = new HashSet<string>();

        foreach (Transform transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string baseName = Regex(transform.name);

            foreach (Target target in TARGETS)
            {
                if(baseName != target.Name) continue;

                foundNames.Add(target.Name);
                results.Add(SetupTarget(transform, target));
            }
        }

        foreach (Target target in TARGETS)
        {
            if(!foundNames.Contains(target.Name)) results.Add($"못 찾음 : {target.Name}");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[DoorSetup] {results.Count}개\n{string.Join("\n", results)}");
    }

    private static string SetupTarget(Transform part, Target target)
    {
        GameObject go = part.gameObject;

        if(target.IsTwoWay && Vector3.Distance(part.position, ENTRANCE_POSITION) < ENTRANCE_RADIUS)
        {
            if(go.TryGetComponent(out GrabMovable entrance)) Undo.DestroyObjectImmediate(entrance);
            return $"현관문 제외 : {part.name}";
        }

        // Static 으로 묶이면 실행 중에 움직이지 않는다
        Undo.RecordObject(go, "Setup Doors");
        GameObjectUtility.SetStaticEditorFlags(go, 0);

        if(go.GetComponentInChildren<Collider>() == null) return $"콜라이더 없음 (건너뜀) : {part.name}";

        GrabMovable movable = go.GetComponent<GrabMovable>();
        if(movable == null) movable = Undo.AddComponent<GrabMovable>(go);

        float min = 0f;
        float max = target.Limit;
        if(target.IsTwoWay) min = -target.Limit;
        else if(!IsPositiveOpening(part, target)) { min = -target.Limit; max = 0f; }

        SerializedObject serialized = new SerializedObject(movable);
        serialized.FindProperty("_mode").enumValueIndex = (int)target.Mode;
        serialized.FindProperty("_localAxis").vector3Value = target.Axis;
        serialized.FindProperty("_minValue").floatValue = min;
        serialized.FindProperty("_maxValue").floatValue = max;
        serialized.ApplyModifiedProperties();

        return $"{part.name} : {target.Mode} {min} ~ {max}";
    }

    // 측정용 : 가구 문 · 서랍(방문 제외)을 끝까지 열어 안쪽 면도 측정되게 한다. 측정 후 반드시 Close 로 되돌린다.
    // 닫힌 자세는 가구 프리팹 원본(가장 바깥 프리팹 에셋)의 자세를 기준으로 하므로 몇 번을 실행해도 같은 결과가 된다.
    // Close 는 방문도 축 둘레 회전을 가장 가까운 90° 로 맞춰 완전히 닫는다

    [MenuItem("Tools/Interaction/Open Furniture Doors (Bake)")]
    private static void OpenFurniture() => MoveFurniture(true);

    [MenuItem("Tools/Interaction/Close Furniture Doors")]
    private static void CloseFurniture() => MoveFurniture(false);

    private static void MoveFurniture(bool isOpen)
    {
        Undo.SetCurrentGroupName(isOpen ? "Open Furniture" : "Close Furniture");
        int group = Undo.GetCurrentGroup();
        int count = 0;

        foreach (GrabMovable movable in Object.FindObjectsByType<GrabMovable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Target target = FindTarget(movable.name);
            if(target.IsTwoWay)
            {
                if(!isOpen && SnapClosed(movable.transform, target.Axis)) count++;
                continue;
            }

            SerializedObject serialized = new SerializedObject(movable);
            float min = serialized.FindProperty("_minValue").floatValue;
            float max = serialized.FindProperty("_maxValue").floatValue;
            float value = isOpen ? (Mathf.Abs(max) >= Mathf.Abs(min) ? max : min) : 0f;
            Vector3 axis = serialized.FindProperty("_localAxis").vector3Value.normalized;

            Transform part = movable.transform;
            Transform source = GetFurnitureSource(part);
            if(source == null)
            {
                Debug.LogWarning($"[DoorSetup] 원본 프리팹을 찾지 못해 건너뜀 : {part.name}");
                continue;
            }

            Undo.RecordObject(part, "Move Furniture");
            if(target.Mode == Mode.Rotate)
            {
                part.localRotation = source.localRotation * Quaternion.AngleAxis(value, axis);
                part.localPosition = source.localPosition;
            }
            else
            {
                part.localRotation = source.localRotation;
                part.localPosition = source.localPosition + source.localRotation * axis * value;
            }
            count++;
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[DoorSetup] 가구 문 · 서랍 {count}개 {(isOpen ? "열림 (측정 후 Close 실행)" : "닫힘")}");
    }

    // 가구 프리팹 에셋 안에서 이 부분에 해당하는 Transform (중첩된 모델 프리팹이 아니라 가구 프리팹 기준)
    private static Transform GetFurnitureSource(Transform part)
    {
        GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(part.gameObject);
        if(root == null) return null;

        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
        return PrefabUtility.GetCorrespondingObjectFromSourceAtPath(part, path);
    }

    // 축 둘레 회전을 가장 가까운 90° 로 맞춘다. 이미 맞으면 false
    private static bool SnapClosed(Transform part, Vector3 axis)
    {
        Vector3 euler = part.localEulerAngles;
        int index = MainAxis(axis);
        float snapped = Mathf.Round(euler[index] / 90f) * 90f;
        if(Mathf.Approximately(Mathf.DeltaAngle(euler[index], snapped), 0f)) return false;

        Undo.RecordObject(part, "Move Furniture");
        euler[index] = snapped;
        part.localEulerAngles = euler;
        return true;
    }

    [MenuItem("Tools/Interaction/Setup Door Handles")]
    private static void SetupHandles()
    {
        Undo.SetCurrentGroupName("Setup Door Handles");
        int group = Undo.GetCurrentGroup();

        List<string> results = new List<string>();

        foreach (GrabMovable movable in Object.FindObjectsByType<GrabMovable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            MeshFilter filter = movable.GetComponent<MeshFilter>();
            if(filter == null || filter.sharedMesh == null)
            {
                results.Add($"메쉬 없음 (건너뜀) : {movable.name}");
                continue;
            }

            float maxValue = new SerializedObject(movable).FindProperty("_maxValue").floatValue;
            BoxCollider handle = CreateHandle(movable.transform, filter.sharedMesh.bounds, FindTarget(movable.name), maxValue > 0f);

            SerializedObject serialized = new SerializedObject(movable);
            serialized.FindProperty("_grabArea").objectReferenceValue = handle;
            serialized.ApplyModifiedProperties();

            results.Add($"{movable.name} : 중심 {handle.center} 크기 {handle.size}");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[DoorSetup] 손잡이 {results.Count}개\n{string.Join("\n", results)}");
    }

    // 경첩(기준점) 반대편 끝을 덮는 박스. 범위만 쓰므로 콜라이더는 꺼서 물줄기 · 순간이동 · 잡기 레이에 영향이 없다
    private static BoxCollider CreateHandle(Transform part, Bounds mesh, Target target, bool isPositiveOpening)
    {
        Transform existing = part.Find(HANDLE_NAME);
        GameObject handleObject = existing != null ? existing.gameObject : new GameObject(HANDLE_NAME);
        if(existing == null)
        {
            Undo.RegisterCreatedObjectUndo(handleObject, "Setup Door Handles");
            handleObject.transform.SetParent(part, false);
        }
        handleObject.layer = part.gameObject.layer;

        BoxCollider box = handleObject.GetComponent<BoxCollider>();
        if(box == null) box = Undo.AddComponent<BoxCollider>(handleObject);
        Undo.RecordObject(box, "Setup Door Handles");
        box.isTrigger = true;
        box.enabled = false;

        Vector3 center = mesh.center;
        Vector3 size = mesh.size + Vector3.one * HANDLE_MARGIN * 2f;

        if(target.Mode == Mode.Slide)
        {
            // 서랍 : 당겨 나오는 방향 쪽 앞면
            int axis = MainAxis(target.Axis);
            float front = isPositiveOpening ? mesh.max[axis] : mesh.min[axis];
            center[axis] = front;
            size[axis] = HANDLE_DEPTH;
        }
        else
        {
            // 문 : 경첩 축에 수직인 두 축 중, 기준점에서 가장 멀리 뻗은 쪽 끝
            int rotateAxis = MainAxis(target.Axis);
            int widthAxis = FarthestAxis(mesh, rotateAxis);
            float edge = Mathf.Abs(mesh.max[widthAxis]) > Mathf.Abs(mesh.min[widthAxis]) ? mesh.max[widthAxis] : mesh.min[widthAxis];
            center[widthAxis] = edge - Mathf.Sign(edge) * HANDLE_DEPTH * 0.5f;
            size[widthAxis] = HANDLE_DEPTH;

            // 방문은 손잡이 높이만
            if(target.IsTwoWay)
            {
                center[rotateAxis] = ROOM_DOOR_HANDLE_HEIGHT;
                size[rotateAxis] = ROOM_DOOR_HANDLE_SIZE;
            }
        }

        box.center = center;
        box.size = size;
        return box;
    }

    private static int MainAxis(Vector3 axis)
    {
        Vector3 abs = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
        return abs.x >= abs.y && abs.x >= abs.z ? 0 : (abs.y >= abs.z ? 1 : 2);
    }

    private static int FarthestAxis(Bounds mesh, int exceptAxis)
    {
        int best = -1;
        float bestReach = -1f;
        for (int i = 0; i < 3; i++)
        {
            if(i == exceptAxis) continue;

            float reach = Mathf.Max(Mathf.Abs(mesh.min[i]), Mathf.Abs(mesh.max[i]));
            if(reach <= bestReach) continue;

            best = i;
            bestReach = reach;
        }

        return best;
    }

    private static Target FindTarget(string name)
    {
        string baseName = Regex(name);
        foreach (Target target in TARGETS)
        {
            if(target.Name == baseName) return target;
        }

        return TARGETS[0];
    }

    // + 방향으로 움직였을 때 가구 본체 중심에서 더 멀어지면 + 가 여는 방향이다
    private static bool IsPositiveOpening(Transform part, Target target)
    {
        Renderer partRenderer = part.GetComponent<Renderer>();
        Bounds body = GetBodyBounds(part);
        if(partRenderer == null || body.size == Vector3.zero) return true;

        Quaternion rotation = part.localRotation;
        Vector3 position = part.localPosition;

        float plus = MeasureDistance(part, partRenderer, body, target, 1f);
        float minus = MeasureDistance(part, partRenderer, body, target, -1f);

        part.localRotation = rotation;
        part.localPosition = position;

        return plus >= minus;
    }

    private static float MeasureDistance(Transform part, Renderer partRenderer, Bounds body, Target target, float sign)
    {
        Quaternion rotation = part.localRotation;
        Vector3 position = part.localPosition;

        if(target.Mode == Mode.Rotate) part.localRotation = rotation * Quaternion.AngleAxis(TEST_ANGLE * sign, target.Axis);
        else part.localPosition = position + rotation * target.Axis * (TEST_DISTANCE * sign);

        float distance = Vector3.Distance(partRenderer.bounds.center, body.center);

        part.localRotation = rotation;
        part.localPosition = position;
        return distance;
    }

    // 같은 가구(가장 바깥 프리팹)에서 움직이는 부분을 뺀 렌더러들의 범위
    private static Bounds GetBodyBounds(Transform part)
    {
        GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(part.gameObject);
        Transform rootTransform = root != null ? root.transform : part.parent;
        Bounds bounds = new Bounds();
        bool hasBounds = false;

        if(rootTransform == null) return bounds;

        foreach (Renderer renderer in rootTransform.GetComponentsInChildren<Renderer>())
        {
            if(renderer.transform == part || renderer.transform.IsChildOf(part)) continue;
            if(IsTargetName(renderer.name)) continue;

            if(hasBounds) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; hasBounds = true; }
        }

        return bounds;
    }

    private static bool IsTargetName(string name)
    {
        string baseName = Regex(name);
        foreach (Target target in TARGETS)
        {
            if(target.Name == baseName) return true;
        }

        return false;
    }

    // "Door_05 (3)" -> "Door_05"
    private static string Regex(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"\s*\(\d+\)$", string.Empty);
}
