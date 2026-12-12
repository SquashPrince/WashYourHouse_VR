using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 상자에 가까운 모양의 MeshCollider 를 BoxCollider 로 바꾸는 에디터 도구.
// [검사] 로 후보와 판정 근거를 먼저 보여 주고, [적용] 은 체크한 후보만 바꾼다. Ctrl+Z 로 되돌릴 수 있다.
// 판정 : 꼭짓점 대부분이 상자(bounds)의 면 위에 있거나(판자 · 바닥 · 문), 메쉬 부피가 상자를 거의 채우면(꽉 찬 상자) 박스로 본다
public class ColliderSimplifier : EditorWindow
{
    // 바닥처럼 두께가 0 인 메쉬도 Ray 가 맞도록 주는 최소 두께(m)
    private const float MIN_THICKNESS = 0.01f;

    private readonly List<Candidate> _candidates = new List<Candidate>();

    // 꼭짓점이 상자 면 위에 있다고 보는 거리. 상자의 가장 긴 변 대비 비율
    private float _faceTolerance = 0.02f;
    private float _faceRatioThreshold = 0.9f;
    private float _volumeRatioThreshold = 0.85f;
    private bool _selectionOnly;

    private Vector2 _scroll;

    private class Candidate
    {
        public MeshCollider Collider;
        public float FaceRatio;
        public float VolumeRatio;
        public bool IsChecked = true;
    }

    [MenuItem("Tools/Painter/Collider Simplifier")]
    private static void Open() => GetWindow<ColliderSimplifier>("Collider Simplifier");

    private void OnGUI()
    {
        DrawSettings();
        DrawCandidates();
    }

    private void DrawSettings()
    {
        EditorGUILayout.LabelField("판정 기준", EditorStyles.boldLabel);
        _faceTolerance = EditorGUILayout.Slider("면 허용 거리 (비율)", _faceTolerance, 0.001f, 0.1f);
        _faceRatioThreshold = EditorGUILayout.Slider("면 위 꼭짓점 비율 ≥", _faceRatioThreshold, 0.5f, 1f);
        _volumeRatioThreshold = EditorGUILayout.Slider("부피 비율 ≥", _volumeRatioThreshold, 0.5f, 1f);
        _selectionOnly = EditorGUILayout.Toggle("선택한 오브젝트 하위만", _selectionOnly);

        if(GUILayout.Button("검사")) Scan();
    }

    private void DrawCandidates()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"후보 {_candidates.Count}개", EditorStyles.boldLabel);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (Candidate candidate in _candidates)
        {
            if(candidate.Collider == null) continue;

            EditorGUILayout.BeginHorizontal();
            candidate.IsChecked = EditorGUILayout.Toggle(candidate.IsChecked, GUILayout.Width(16));
            EditorGUILayout.ObjectField(candidate.Collider, typeof(MeshCollider), true);
            EditorGUILayout.LabelField($"면 {candidate.FaceRatio:P0} · 부피 {candidate.VolumeRatio:P0}", GUILayout.Width(140));
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        using (new EditorGUI.DisabledScope(_candidates.Count == 0))
        {
            if(GUILayout.Button("체크한 후보 적용")) Apply();
        }
    }

    private void Scan()
    {
        _candidates.Clear();

        foreach (MeshCollider meshCollider in FindTargets())
        {
            Mesh mesh = meshCollider.sharedMesh;
            if(mesh == null) continue;

            Candidate candidate = Evaluate(meshCollider, mesh);
            if(candidate.FaceRatio < _faceRatioThreshold && candidate.VolumeRatio < _volumeRatioThreshold) continue;

            _candidates.Add(candidate);
        }
    }

    private IEnumerable<MeshCollider> FindTargets()
    {
        if(_selectionOnly)
        {
            foreach (GameObject selected in Selection.gameObjects)
            {
                foreach (MeshCollider meshCollider in selected.GetComponentsInChildren<MeshCollider>(true))
                {
                    yield return meshCollider;
                }
            }

            yield break;
        }

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (MeshCollider meshCollider in root.GetComponentsInChildren<MeshCollider>(true))
            {
                yield return meshCollider;
            }
        }
    }

    private Candidate Evaluate(MeshCollider meshCollider, Mesh mesh)
    {
        Bounds bounds = mesh.bounds;
        Vector3[] vertices = mesh.vertices;

        return new Candidate
        {
            Collider = meshCollider,
            FaceRatio = GetFaceRatio(vertices, bounds),
            VolumeRatio = GetVolumeRatio(mesh, vertices, bounds)
        };
    }

    // 상자의 6개 면 중 하나에 붙어 있는 꼭짓점의 비율
    private float GetFaceRatio(Vector3[] vertices, Bounds bounds)
    {
        if(vertices.Length == 0) return 0f;

        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        float tolerance = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * _faceTolerance;
        int onFace = 0;

        foreach (Vector3 v in vertices)
        {
            bool isOnFace = Mathf.Abs(v.x - min.x) <= tolerance || Mathf.Abs(v.x - max.x) <= tolerance
                         || Mathf.Abs(v.y - min.y) <= tolerance || Mathf.Abs(v.y - max.y) <= tolerance
                         || Mathf.Abs(v.z - min.z) <= tolerance || Mathf.Abs(v.z - max.z) <= tolerance;

            if(isOnFace) onFace++;
        }

        return onFace / (float)vertices.Length;
    }

    // 메쉬 부피 ÷ 상자 부피. 삼각형마다 원점과 이루는 사면체 부피를 더하면 닫힌 메쉬의 부피가 된다
    private float GetVolumeRatio(Mesh mesh, Vector3[] vertices, Bounds bounds)
    {
        Vector3 size = bounds.size;
        float boxVolume = size.x * size.y * size.z;
        if(boxVolume <= Mathf.Epsilon) return 0f;

        float volume = 0f;

        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            int[] triangles = mesh.GetTriangles(sub);

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];

                volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
            }
        }

        return Mathf.Clamp01(Mathf.Abs(volume) / boxVolume);
    }

    private void Apply()
    {
        Undo.SetCurrentGroupName("Simplify Colliders");
        int group = Undo.GetCurrentGroup();
        int count = 0;

        foreach (Candidate candidate in _candidates)
        {
            if(!candidate.IsChecked || candidate.Collider == null) continue;

            Replace(candidate.Collider);
            count++;
        }

        Undo.CollapseUndoOperations(group);
        _candidates.Clear();

        Debug.Log($"[ColliderSimplifier] BoxCollider 로 교체 : {count}개");
    }

    private void Replace(MeshCollider meshCollider)
    {
        GameObject target = meshCollider.gameObject;
        Bounds bounds = meshCollider.sharedMesh.bounds;

        BoxCollider box = Undo.AddComponent<BoxCollider>(target);
        box.center = bounds.center;
        box.size = GetSafeSize(bounds.size, target.transform.lossyScale);
        box.isTrigger = meshCollider.isTrigger;
        box.sharedMaterial = meshCollider.sharedMaterial;
        box.enabled = meshCollider.enabled;

        Undo.DestroyObjectImmediate(meshCollider);
    }

    // 두께가 거의 0 인 축은 월드 기준 최소 두께를 준다 (크기는 로컬 단위이므로 스케일로 나눈다)
    private Vector3 GetSafeSize(Vector3 size, Vector3 lossyScale)
    {
        for (int axis = 0; axis < 3; axis++)
        {
            float scale = Mathf.Max(Mathf.Abs(lossyScale[axis]), Mathf.Epsilon);
            size[axis] = Mathf.Max(size[axis], MIN_THICKNESS / scale);
        }

        return size;
    }
}
