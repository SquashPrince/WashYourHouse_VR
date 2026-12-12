using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 방 9개의 청소 구역(CleanZone)을 씬에 한 번에 만드는 1회용 에디터 메뉴.
// 값은 바닥 타일 · 벽 · 문 위치로 계산한 방 경계다. 만든 뒤 세부 위치 · 크기는 직접 조정한다.
// 씬에 ZoneProgressBoard 가 있으면 만든 구역을 표시 순서대로 Zones 에 연결한다. Ctrl+Z 로 한 번에 되돌릴 수 있다
public static class CleanZoneSetup
{
    private const string ROOT_NAME = "CleanZones";

    private static readonly ZoneData[] ZONES =
    {
        new ZoneData("1층 욕실", new Vector3(5.46f, 1.15f, -2.90f), new Vector3(2.6f, 2.5f, 5.1f)),
        new ZoneData("1층 거실", new Vector3(10.56f, 1.15f, -2.90f), new Vector3(7.6f, 2.5f, 5.1f)),
        new ZoneData("1층 현관·계단", new Vector3(9.26f, 1.15f, 0.90f), new Vector3(10.2f, 2.5f, 2.5f)),
        new ZoneData("1층 주방", new Vector3(9.26f, 1.15f, 4.70f), new Vector3(10.2f, 2.5f, 5.1f)),
        new ZoneData("2층 침실1", new Vector3(7.34f, 3.65f, -2.90f), new Vector3(6.35f, 2.5f, 5.1f)),
        new ZoneData("2층 욕실", new Vector3(12.44f, 3.65f, -2.90f), new Vector3(3.85f, 2.5f, 5.1f)),
        new ZoneData("2층 복도", new Vector3(9.26f, 3.65f, 0.90f), new Vector3(10.2f, 2.5f, 2.5f)),
        new ZoneData("2층 서재", new Vector3(6.71f, 3.65f, 4.70f), new Vector3(5.1f, 2.5f, 5.1f)),
        new ZoneData("2층 침실2", new Vector3(11.81f, 3.65f, 4.70f), new Vector3(5.1f, 2.5f, 5.1f)),
    };

    [MenuItem("Tools/Progress/Create Clean Zones")]
    private static void Create()
    {
        bool isConfirmed = EditorUtility.DisplayDialog("Create Clean Zones", $"청소 구역 {ZONES.Length}개를 '{ROOT_NAME}' 아래에 만듭니다.", "생성", "취소");
        if(!isConfirmed) return;

        Undo.SetCurrentGroupName("Create Clean Zones");
        int group = Undo.GetCurrentGroup();

        GameObject root = new GameObject(ROOT_NAME);
        Undo.RegisterCreatedObjectUndo(root, "Create Clean Zones");

        CleanZone[] zones = new CleanZone[ZONES.Length];
        for(int i = 0; i < ZONES.Length; i++)
        {
            zones[i] = CreateZone(ZONES[i], root.transform);
        }

        LinkToBoard(zones);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // 2층 천장(지붕 Floor_07)은 중심이 2층 구역보다 높아 어느 구역에도 속하지 않으므로 천장만 덮는 얇은 구역을 따로 둔다
    private static readonly ZoneData CEILING_ZONE = new ZoneData("2층 천장", new Vector3(9.26f, 5.0f, 0.90f), new Vector3(10.2f, 0.3f, 12.7f));

    [MenuItem("Tools/Progress/Add Ceiling Zone")]
    private static void AddCeilingZone()
    {
        Undo.SetCurrentGroupName("Add Ceiling Zone");
        int group = Undo.GetCurrentGroup();

        GameObject root = GameObject.Find(ROOT_NAME);
        CleanZone zone = CreateZone(CEILING_ZONE, root != null ? root.transform : null);
        AppendToBoard(zone);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private static void AppendToBoard(CleanZone zone)
    {
        ZoneProgressBoard board = Object.FindFirstObjectByType<ZoneProgressBoard>(FindObjectsInactive.Include);
        if(board == null)
        {
            Debug.LogWarning("[CleanZoneSetup] 씬에 ZoneProgressBoard 가 없어 Zones 연결을 건너뜁니다.");
            return;
        }

        SerializedObject serializedBoard = new SerializedObject(board);
        SerializedProperty zoneList = serializedBoard.FindProperty("_zones");
        zoneList.arraySize++;
        zoneList.GetArrayElementAtIndex(zoneList.arraySize - 1).objectReferenceValue = zone;
        serializedBoard.ApplyModifiedProperties();
    }

    private static CleanZone CreateZone(ZoneData data, Transform parent)
    {
        GameObject zoneObject = new GameObject($"CleanZone_{data.Name}");
        Undo.RegisterCreatedObjectUndo(zoneObject, "Create Clean Zone");
        zoneObject.transform.SetParent(parent, false);
        zoneObject.transform.position = data.Center;
        // 물줄기 · 텔레포트 레이가 구역 박스에 막히지 않도록 한다
        zoneObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        // CleanZone 이 RequireComponent 로 BoxCollider 를 함께 붙인다
        CleanZone zone = zoneObject.AddComponent<CleanZone>();
        BoxCollider area = zoneObject.GetComponent<BoxCollider>();
        area.isTrigger = true;
        area.size = data.Size;

        SerializedObject serializedZone = new SerializedObject(zone);
        serializedZone.FindProperty("_zoneName").stringValue = data.Name;
        serializedZone.ApplyModifiedPropertiesWithoutUndo();

        return zone;
    }

    private static void LinkToBoard(CleanZone[] zones)
    {
        ZoneProgressBoard board = Object.FindFirstObjectByType<ZoneProgressBoard>(FindObjectsInactive.Include);
        if(board == null)
        {
            Debug.LogWarning("[CleanZoneSetup] 씬에 ZoneProgressBoard 가 없어 Zones 연결을 건너뜁니다. 손목 메뉴를 씬에 넣은 뒤 직접 연결하세요.");
            return;
        }

        SerializedObject serializedBoard = new SerializedObject(board);
        SerializedProperty zoneList = serializedBoard.FindProperty("_zones");
        zoneList.arraySize = zones.Length;
        for(int i = 0; i < zones.Length; i++)
        {
            zoneList.GetArrayElementAtIndex(i).objectReferenceValue = zones[i];
        }
        serializedBoard.ApplyModifiedProperties();
    }

    private readonly struct ZoneData
    {
        public readonly string Name;
        public readonly Vector3 Center;
        public readonly Vector3 Size;

        public ZoneData(string name, Vector3 center, Vector3 size)
        {
            Name = name;
            Center = center;
            Size = size;
        }
    }
}
