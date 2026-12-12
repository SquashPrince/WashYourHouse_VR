using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 1회용 도구 모음. 다 쓰면 지운다
//  - Fill Display Names : Paintable 의 표시 이름(Display Name)을 "구역 이름 + 종류별 한글 이름"으로 모두 다시 넣는다.
//    구역은 CleanZone 과 같은 기준(렌더러 중심이 구역 박스 안)으로 정하고, 구역 밖이면 종류 이름만 쓴다
//  - Fix Grabbable Colliders : 잡을 수 있는 물건의 MeshCollider 를 Convex 로 바꾼다.
//  - Make Small Props Grabbable : 한 손에 들리는 소품(접시 · 사진 액자 · 컵 · 큐브 · 리모컨 · 커피잔 · 칼 · 숟가락)을 책과 같은 설정으로 잡을 수 있게 한다
//    Rigidbody 가 붙은 물체는 Convex 가 아닌 MeshCollider 를 쓸 수 없어 충돌이 무시되고 바닥을 뚫고 떨어진다
public static class PaintableSceneSetup
{
    // "Book_01 (10)" -> "Book"
    private static readonly Regex NAME_SUFFIX = new Regex(@"(_\d+)?(\s*\(\d+\))?$");

    private static readonly Dictionary<string, string> DISPLAY_NAMES = new Dictionary<string, string>
    {
        { "AirCondition", "에어컨" }, { "Apple", "사과" }, { "Bar", "바 테이블" }, { "BarChair", "바 의자" },
        { "Bath", "욕조" }, { "Bed1", "침대" }, { "Bed2", "침대" }, { "Bed_Table", "협탁" },
        { "Boat", "배 모형" }, { "Book", "책" }, { "Bottle", "병" }, { "Box", "상자" },
        { "Cake", "케이크" }, { "Candle", "양초" }, { "Catpet", "카펫" }, { "ChristmasLollipop", "막대사탕" },
        { "ChristmasTree", "크리스마스 트리" }, { "Clock", "시계" }, { "CoffeeCup", "커피잔" }, { "Cup", "컵" },
        { "Cupcake", "컵케이크" }, { "Curtains", "커튼" }, { "Darts", "다트판" }, { "Donut", "도넛" },
        { "Door", "문" }, { "Egg", "달걀" }, { "Fireplace", "벽난로" }, { "Floor", "바닥" },
        { "Flower", "꽃" }, { "Fork", "포크" }, { "GiftBox", "선물 상자" }, { "GlassToothbrush", "칫솔 컵" },
        { "Hook", "벽걸이 고리" }, { "Kettle", "주전자" }, { "KitchenChair", "식탁 의자" }, { "KitchenCorner", "주방 코너장" },
        { "KitchenDesk", "주방 수납장" }, { "KitchenTable", "식탁" }, { "KitchenTabletop2", "조리대" }, { "Knife", "칼" },
        { "KubikRubik", "큐브" }, { "Lamp", "스탠드" }, { "Library", "책장" }, { "Light", "조명" },
        { "Magnet_for_knifes", "칼 자석걸이" }, { "Microvawe", "전자레인지" }, { "Mirror", "거울" }, { "NoteBook", "노트" },
        { "OfficeChair", "사무용 의자" }, { "OfficeTable", "책상" }, { "Orange", "오렌지" }, { "Oven", "오븐" },
        { "PC", "컴퓨터" }, { "PC_Carpet", "의자 매트" }, { "PC_Keyboard", "키보드" }, { "PC_Mouse", "마우스" },
        { "PC_Screen", "모니터" }, { "PC_Table", "컴퓨터 책상" }, { "Pan", "프라이팬" }, { "Pear", "배" },
        { "PhotoFrame", "사진 액자" }, { "Picture", "그림 액자" }, { "Pillow", "베개" }, { "Pizza", "피자" },
        { "Plate", "접시" }, { "Pot", "냄비" }, { "Pumpkin", "호박" }, { "Radiator", "라디에이터" },
        { "RangeHood", "레인지 후드" }, { "Rangehood", "레인지 후드" }, { "RoomFurniture", "수납장" }, { "RoomTable", "탁자" },
        { "Sandwich", "샌드위치" }, { "Shower", "샤워 부스" }, { "ShowerCarpet", "욕실 매트" }, { "ShowerMirror", "욕실 거울" },
        { "ShowerPart", "샤워기" }, { "ShowerTable", "세면대" }, { "Slippers", "슬리퍼" }, { "SmartHome", "스마트 스피커" },
        { "SoapBottle", "비누통" }, { "Socket", "콘센트" }, { "Sofa", "소파" }, { "Spoon", "숟가락" },
        { "Stairs", "계단" }, { "StairsPart", "계단 난간" }, { "Steak", "스테이크" }, { "SwitchLight", "전등 스위치" },
        { "TV", "TV" }, { "TV_Remote", "리모컨" }, { "TV_Shelf", "TV 선반" }, { "Toaster", "토스터" },
        { "Toilet", "변기" }, { "ToiletPaper", "휴지" }, { "Toothbrush", "칫솔" }, { "Towel", "수건" },
        { "Trash", "휴지통" }, { "Wall", "벽" }, { "WallFloor1", "벽" }, { "WallFloor2", "벽" },
        { "Washer", "세탁기" },
        { "InteractiveFurniture8", "냉장고" }, { "InteractiveFurniture6", "옷장" }, { "InteractiveFurniture13", "서랍장" }, { "Oven_02_Door", "오븐 문" },
    };

    [MenuItem("Tools/Progress/Fill Display Names")]
    private static void FillDisplayNames()
    {
        Undo.SetCurrentGroupName("Fill Display Names");
        int group = Undo.GetCurrentGroup();

        int filledCount = 0;
        HashSet<string> unknownNames = new HashSet<string>();
        CleanZone[] zones = Object.FindObjectsByType<CleanZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Paintable paintable in Object.FindObjectsByType<Paintable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject serialized = new SerializedObject(paintable);
            SerializedProperty displayName = serialized.FindProperty("_displayName");

            string baseName = NAME_SUFFIX.Replace(paintable.name, string.Empty);
            if(!DISPLAY_NAMES.TryGetValue(baseName, out string koreanName))
            {
                unknownNames.Add(baseName);
                continue;
            }

            string zoneName = FindZoneName(paintable, zones);
            displayName.stringValue = string.IsNullOrEmpty(zoneName) ? koreanName : $"{zoneName} {koreanName}";
            serialized.ApplyModifiedProperties();
            filledCount++;
        }

        FinishEdit(group);
        Debug.Log($"[PaintableSceneSetup] 표시 이름 {filledCount}개 입력. 표에 없는 종류 {unknownNames.Count}개 : {string.Join(", ", unknownNames)}");
    }

    private static string FindZoneName(Paintable paintable, CleanZone[] zones)
    {
        if(!paintable.TryGetComponent(out Renderer renderer)) return null;

        foreach (CleanZone zone in zones)
        {
            if(zone.GetComponent<BoxCollider>().bounds.Contains(renderer.bounds.center)) return zone.ZoneName;
        }

        return null;
    }

    private const string GRAB_TEMPLATE_NAME = "Book";
    private static readonly HashSet<string> GRAB_TARGET_NAMES = new HashSet<string> { "Plate", "PhotoFrame", "Cup", "KubikRubik", "TV_Remote", "CoffeeCup", "Knife", "Spoon" };

    [MenuItem("Tools/Progress/Make Small Props Grabbable")]
    private static void MakeSmallPropsGrabbable()
    {
        XRGrabInteractable template = FindGrabTemplate();
        if(template == null)
        {
            Debug.LogWarning("[PaintableSceneSetup] 설정을 따라 할 잡을 수 있는 책이 씬에 없습니다.");
            return;
        }

        Undo.SetCurrentGroupName("Make Small Props Grabbable");
        int group = Undo.GetCurrentGroup();

        int addedCount = 0;

        foreach (Paintable paintable in Object.FindObjectsByType<Paintable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject target = paintable.gameObject;
            if(!GRAB_TARGET_NAMES.Contains(NAME_SUFFIX.Replace(target.name, string.Empty))) continue;
            if(target.GetComponent<XRGrabInteractable>() != null) continue;

            MakeGrabbable(target, template);
            addedCount++;
        }

        FinishEdit(group);
        Debug.Log($"[PaintableSceneSetup] 소품 {addedCount}개를 잡을 수 있게 변경. Fix Grabbable Colliders 를 이어서 실행하세요.");
    }

    // 책의 Rigidbody · 잡기 설정을 그대로 복사하되, 책 자신의 콜라이더 · 잡는 위치 참조는 비운다 (자기 것을 쓰게)
    private static void MakeGrabbable(GameObject target, XRGrabInteractable template)
    {
        Undo.RecordObject(target, "Make Grabbable");
        target.layer = template.gameObject.layer;

        Rigidbody body = target.GetComponent<Rigidbody>();
        if(body == null) body = Undo.AddComponent<Rigidbody>(target);
        if(template.TryGetComponent(out Rigidbody templateBody)) EditorUtility.CopySerialized(templateBody, body);

        XRGrabInteractable grab = Undo.AddComponent<XRGrabInteractable>(target);
        EditorUtility.CopySerialized(template, grab);

        SerializedObject serialized = new SerializedObject(grab);
        serialized.FindProperty("m_Colliders").ClearArray();
        serialized.FindProperty("m_AttachTransform").objectReferenceValue = null;
        serialized.FindProperty("m_SecondaryAttachTransform").objectReferenceValue = null;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static XRGrabInteractable FindGrabTemplate()
    {
        foreach (XRGrabInteractable grab in Object.FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if(NAME_SUFFIX.Replace(grab.name, string.Empty) == GRAB_TEMPLATE_NAME) return grab;
        }

        return null;
    }

    // 음식이 메쉬에 함께 들어 있는 접시 모델 (빈 접시는 Plate_01 · Plate_02)
    private static readonly HashSet<string> FOOD_PLATE_MODELS = new HashSet<string> { "Plate_03", "Plate_04", "Plate_05", "Plate_06", "Plate_07" };
    // "Plate_05 (1)" -> "Plate_05"
    private static readonly Regex INSTANCE_SUFFIX = new Regex(@"\s*\(\d+\)$");

    // 잡을 수 있게 하면 Convex 로 감싸야 해서 음식 모양이 뭉개진다.
    // 음식이 담긴 접시는 잡기를 빼고 원래 모양(오목한 MeshCollider)으로 되돌린다. 빈 접시는 잡을 수 있게 둔다.
    // 예전에 박스로 바꿔 둔 접시는 프리팹의 MeshCollider 를 복원하고 박스를 지운다
    [MenuItem("Tools/Progress/Fix Plate Colliders")]
    private static void FixPlateColliders()
    {
        Undo.SetCurrentGroupName("Fix Plate Colliders");
        int group = Undo.GetCurrentGroup();

        List<string> fixedNames = new List<string>();
        List<Object> fixedPlates = new List<Object>();

        foreach (Paintable paintable in Object.FindObjectsByType<Paintable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if(!FOOD_PLATE_MODELS.Contains(INSTANCE_SUFFIX.Replace(paintable.name, string.Empty))) continue;

            GameObject plate = paintable.gameObject;
            if(plate.TryGetComponent(out XRGrabInteractable grab)) Undo.DestroyObjectImmediate(grab);
            if(plate.TryGetComponent(out Rigidbody body)) Undo.DestroyObjectImmediate(body);

            RestorePrefabMeshCollider(plate);

            foreach (MeshCollider meshCollider in plate.GetComponents<MeshCollider>())
            {
                Undo.RecordObject(meshCollider, "Fix Plate Colliders");
                meshCollider.convex = false;
            }

            fixedNames.Add(plate.name);
            fixedPlates.Add(plate);
        }

        // 고정 물체가 되어 청소 가능 영역을 다시 재야 하므로 선택해 둔다
        Selection.objects = fixedPlates.ToArray();

        FinishEdit(group);
        Debug.Log($"[PaintableSceneSetup] 음식이 담긴 접시 {fixedNames.Count}개를 고정 물체로 변경 : {string.Join(", ", fixedNames)}");
    }

    // 씬에서 지운 프리팹의 MeshCollider 를 되돌리고, 대신 붙였던 BoxCollider 를 지운다
    private static void RestorePrefabMeshCollider(GameObject target)
    {
        GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(target);
        if(root == null) return;

        foreach (RemovedComponent removed in PrefabUtility.GetRemovedComponents(root))
        {
            if(removed.assetComponent is MeshCollider && removed.containingInstanceGameObject == target) removed.Revert(InteractionMode.UserAction);
        }

        foreach (AddedComponent added in PrefabUtility.GetAddedComponents(root))
        {
            if(added.instanceComponent is BoxCollider box && box.gameObject == target) added.Revert(InteractionMode.UserAction);
        }
    }

    // Paintable 을 빠뜨린 물체에 기존 Paintable 과 같은 설정으로 붙인다 (자식 렌더러 포함).
    // 문 여닫기 작업(#13)의 가구 : 냉장고 · 옷장 · 서랍장 · 오븐 (본체 · 문 · 서랍)
    private static readonly HashSet<string> MISSING_PAINTABLE_ROOTS = new HashSet<string> { "InteractiveFurniture_09", "InteractiveFurniture_06", "InteractiveFurniture_13", "Oven_02" };

    [MenuItem("Tools/Progress/Add Missing Paintables")]
    private static void AddMissingPaintables()
    {
        Paintable template = Object.FindFirstObjectByType<Paintable>(FindObjectsInactive.Include);
        SerializedObject templateSerialized = new SerializedObject(template);

        Undo.SetCurrentGroupName("Add Missing Paintables");
        int group = Undo.GetCurrentGroup();

        List<Paintable> added = new List<Paintable>();

        foreach (Transform root in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // NAME_SUFFIX 는 "_09" 같은 번호까지 지우므로 쓰지 않고, 이름 그대로(복제 번호 " (1)" 만 제외) 비교한다
            if(!MISSING_PAINTABLE_ROOTS.Contains(Regex.Replace(root.name, @"\s*\(\d+\)$", string.Empty))) continue;

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.GetComponent<Paintable>() != null || renderer.GetComponent<MeshFilter>() == null) continue;

                Paintable paintable = Undo.AddComponent<Paintable>(renderer.gameObject);
                SerializedObject serialized = new SerializedObject(paintable);
                serialized.FindProperty("_settings").objectReferenceValue = templateSerialized.FindProperty("_settings").objectReferenceValue;
                serialized.FindProperty("_cleanPercent").floatValue = templateSerialized.FindProperty("_cleanPercent").floatValue;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                added.Add(paintable);
            }
        }

        Selection.objects = added.ConvertAll(paintable => (Object)paintable.gameObject).ToArray();
        FinishEdit(group);
        Debug.Log($"[PaintableSceneSetup] Paintable {added.Count}개 추가 (선택됨). Bake Reachable Area (Selected) · Fill Display Names 를 이어서 실행하세요.");
    }

    [MenuItem("Tools/Progress/Fix Grabbable Colliders")]
    private static void FixGrabbableColliders()
    {
        Undo.SetCurrentGroupName("Fix Grabbable Colliders");
        int group = Undo.GetCurrentGroup();

        int fixedCount = 0;

        foreach (XRGrabInteractable grab in Object.FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (MeshCollider meshCollider in grab.GetComponentsInChildren<MeshCollider>(true))
            {
                if(meshCollider.convex) continue;

                Undo.RecordObject(meshCollider, "Fix Grabbable Colliders");
                meshCollider.convex = true;
                fixedCount++;
            }
        }

        FinishEdit(group);
        Debug.Log($"[PaintableSceneSetup] 잡을 수 있는 물건의 MeshCollider {fixedCount}개를 Convex 로 변경");
    }

    private static void FinishEdit(int group)
    {
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
