using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;

// ProBuilder 도형을 조합해 청소총 본체 · 파츠 · 허리 보관대 프리팹과 파츠 데이터를 만드는 에디터 메뉴.
// 이미 있는 프리팹 · 데이터 · 머티리얼은 건너뛴다 (씬에서 추가한 설정과 직접 조정한 값을 지키기 위해).
// 다시 만들려면 해당 파일을 지우고 메뉴를 실행한다.
// 단위는 m. 모든 모델은 +Z 가 앞(물이 나가는 방향), +Y 가 위다.
public static class WaterGunModelBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/WaterGun";
    private const string DATA_FOLDER = "Assets/Data/WaterGun";
    private const string MATERIAL_FOLDER = "Assets/Materials/WaterGun";
    private const string LIT_SHADER = "Universal Render Pipeline/Lit";
    private const int ROUND_DIVISIONS = 16;
    private const int MIST_HOLE_COUNT = 8;
    private const int HOLSTER_SLOT_COUNT = 5;
    private const float SOCKET_RADIUS = 0.04f;

    // Y 축으로 만들어지는 원기둥 · 원뿔을 앞(+Z) 방향으로 눕힌다
    private static readonly Vector3 ALONG_Z = new Vector3(90f, 0f, 0f);
    // Y 축 원기둥을 좌우(X) 방향으로 눕힌다
    private static readonly Vector3 ALONG_X = new Vector3(0f, 0f, 90f);
    // 손잡이 위쪽이 앞으로 기울어진 각도 (아래쪽이 손목 쪽으로 빠진다)
    private static readonly Vector3 GRIP_TILT = new Vector3(18f, 0f, 0f);
    // 꺾인 노즐이 오른쪽(+X)으로 꺾이는 각도
    private static readonly Vector3 ANGLED_YAW = new Vector3(0f, 45f, 0f);

    private static Material _bodyMaterial;
    private static Material _gripMaterial;
    private static Material _metalMaterial;
    private static Material _accentMaterial;
    private static Material _whiteMaterial;
    private static Material _redMaterial;
    private static Material _glassMaterial;
    private static Material _liquidMaterial;

    [MenuItem("Tools/Water Gun/Build Models")]
    private static void Build()
    {
        CreateFolders();
        CreateMaterials();

        BuildTriggerGun();
        BuildLance(CreateModifier("Lance", 1.4f, 1f, 1f, 1f));
        BuildFocusNozzle(CreateModifier("NozzleFocus", 1.1f, 0.35f, 1.5f, 1f));
        BuildFanNozzle(CreateModifier("NozzleFan", 0.9f, 1.2f, 0.8f, 3f));
        BuildWideNozzle(CreateModifier("NozzleWide", 1f, 1.6f, 1f, 1f));
        BuildAngledNozzle(CreateModifier("NozzleAngled", 1f, 1.1f, 1.1f, 1f));
        BuildMistNozzle(CreateModifier("NozzleMist", 0.6f, 2f, 0.5f, 1f));
        BuildSoapTank(CreateModifier("Tank", 1f, 1f, 1.3f, 1f));
        BuildPressurePump(CreateModifier("Pump", 1.2f, 1f, 1.2f, 1f));
        BuildHolsterBelt();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[WaterGunModelBuilder] 생성 완료 : {PREFAB_FOLDER}, {DATA_FOLDER}");
    }

    // ---------- 본체 ----------

    // 고압세척기 건 : 가늘고 긴 몸통 + 뒤쪽의 기울어진 손잡이 + 긴 레버 방아쇠 + 손잡이 아래 호스 연결부
    private static void BuildTriggerGun()
    {
        if(!TryBegin("WashGun_Trigger", out Transform root)) return;

        AddPiece(root, "Body", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.036f, 0.045f, 0.24f)), new Vector3(0f, 0.07f, 0.05f), Vector3.zero, _bodyMaterial);
        AddPiece(root, "RearCap", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.022f, 0.02f, 0), new Vector3(0f, 0.07f, -0.075f), ALONG_Z, _gripMaterial);
        AddPiece(root, "Grip", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.034f, 0.12f, 0.042f)), new Vector3(0f, -0.005f, -0.045f), GRIP_TILT, _gripMaterial);
        AddPiece(root, "TriggerLever", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.026f, 0.09f, 0.012f)), new Vector3(0f, 0.005f, 0f), GRIP_TILT, _accentMaterial);
        AddPiece(root, "SafetyLock", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.012f, 0.012f, 0.02f)), new Vector3(0f, 0.04f, -0.005f), Vector3.zero, _redMaterial);
        AddPiece(root, "HoseInlet", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.011f, 0.035f, 0), new Vector3(0f, -0.075f, -0.07f), GRIP_TILT, _metalMaterial);
        AddPiece(root, "FrontCoupler", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.015f, 0.03f, 0), new Vector3(0f, 0.07f, 0.185f), ALONG_Z, _metalMaterial);
        AddPiece(root, "CouplerRing", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.019f, 0.008f, 0), new Vector3(0f, 0.07f, 0.175f), ALONG_Z, _accentMaterial);
        AddPiece(root, "DisplayMount", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.03f, 0.008f, 0.05f)), new Vector3(0f, 0.096f, 0.05f), Vector3.zero, _gripMaterial);

        // 잡는 위치 · 물 나가는 위치 · 파츠 소켓 자리 (기존 총과 같은 이름)
        AddPoint(root, "Attach_Grip", new Vector3(0f, -0.005f, -0.045f), GRIP_TILT);
        AddPoint(root, "Muzzle", new Vector3(0f, 0.07f, 0.2f), Vector3.zero);
        AddPoint(root, "Socket_Front", new Vector3(0f, 0.07f, 0.2f), Vector3.zero);
        AddPoint(root, "Socket_Under", new Vector3(0f, 0.0475f, 0.1f), Vector3.zero);
        AddPoint(root, "Socket_Rear", new Vector3(0f, 0.07f, -0.085f), Vector3.zero);
        AddPoint(root, "Display_Top", new Vector3(0f, 0.1f, 0.05f), Vector3.zero);

        SavePrefab(root);
    }

    // ---------- 파츠 (각 파츠의 원점 = 소켓에 맞물리는 자리, Pivot = 손으로 잡는 자리) ----------

    private static void BuildLance(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_Lance", out Transform root)) return;

        AddPiece(root, "Collar", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.022f, 0.04f, 0), new Vector3(0f, 0f, 0.02f), ALONG_Z, _accentMaterial);
        AddPiece(root, "Pipe", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.011f, 0.42f, 0), new Vector3(0f, 0f, 0.25f), ALONG_Z, _metalMaterial);
        AddPiece(root, "TipRing", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.016f, 0.02f, 0), new Vector3(0f, 0f, 0.46f), ALONG_Z, _accentMaterial);

        Transform tip = AddPoint(root, "Tip", new Vector3(0f, 0f, 0.47f), Vector3.zero);
        AddPoint(root, "Socket_Nozzle", new Vector3(0f, 0f, 0.47f), Vector3.zero);

        AddPart(root, WashPartType.Lance, modifier, tip, new Vector3(0f, 0f, 0.15f));
        SavePrefab(root);
    }

    private static void BuildFocusNozzle(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_NozzleFocus", out Transform root)) return;

        AddNozzleNeck(root);
        AddPiece(root, "Cone", ShapeGenerator.GenerateCone(PivotLocation.Center, 0.016f, 0.05f, ROUND_DIVISIONS), new Vector3(0f, 0f, 0.045f), ALONG_Z, _metalMaterial);

        Transform tip = AddPoint(root, "Tip", new Vector3(0f, 0f, 0.072f), Vector3.zero);

        AddPart(root, WashPartType.Nozzle, modifier, tip, new Vector3(0f, 0f, 0.03f));
        SavePrefab(root);
    }

    private static void BuildFanNozzle(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_NozzleFan", out Transform root)) return;

        AddNozzleNeck(root);
        // 좌우로 넓고 위아래로 얇은 부채꼴 입구
        AddPiece(root, "Fan", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.075f, 0.012f, 0.04f)), new Vector3(0f, 0f, 0.04f), Vector3.zero, _metalMaterial);

        Transform tip = AddPoint(root, "Tip", new Vector3(0f, 0f, 0.062f), Vector3.zero);

        AddPart(root, WashPartType.Nozzle, modifier, tip, new Vector3(0f, 0f, 0.03f));
        SavePrefab(root);
    }

    // 원형으로 넓게 닦는 노즐 : 넓은 원판 입구
    private static void BuildWideNozzle(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_NozzleWide", out Transform root)) return;

        AddNozzleNeck(root);
        AddPiece(root, "Flare", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.024f, 0.02f, 0), new Vector3(0f, 0f, 0.03f), ALONG_Z, _metalMaterial);
        AddPiece(root, "Mouth", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.036f, 0.012f, 0), new Vector3(0f, 0f, 0.046f), ALONG_Z, _accentMaterial);

        Transform tip = AddPoint(root, "Tip", new Vector3(0f, 0f, 0.053f), Vector3.zero);

        AddPart(root, WashPartType.Nozzle, modifier, tip, new Vector3(0f, 0f, 0.03f));
        SavePrefab(root);
    }

    // 오른쪽으로 45° 꺾여 분사하는 노즐. 물 나가는 끝(Tip)도 같은 각도로 돌아가 있어 포물선이 꺾여 나간다
    private static void BuildAngledNozzle(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_NozzleAngled", out Transform root)) return;

        const float PIPE_LENGTH = 0.05f;
        Vector3 elbow = new Vector3(0f, 0f, 0.03f);
        Vector3 bend = Quaternion.Euler(ANGLED_YAW) * Vector3.forward;

        AddNozzleNeck(root);
        AddPiece(root, "Elbow", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.026f, 0.026f, 0.026f)), elbow, Vector3.zero, _accentMaterial);
        AddPiece(root, "BentPipe", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.01f, PIPE_LENGTH, 0), elbow + bend * (PIPE_LENGTH * 0.5f), ALONG_Z + ANGLED_YAW, _metalMaterial);

        Transform tip = AddPoint(root, "Tip", elbow + bend * (PIPE_LENGTH + 0.005f), ANGLED_YAW);

        AddPart(root, WashPartType.Nozzle, modifier, tip, new Vector3(0f, 0f, 0.02f));
        SavePrefab(root);
    }

    // 샤워기 머리 모양의 미스트 노즐 : 넓은 원판 앞면에 작은 구멍 링
    private static void BuildMistNozzle(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_NozzleMist", out Transform root)) return;

        const float HEAD_Z = 0.03f;
        const float HOLE_RING_RADIUS = 0.02f;

        AddNozzleNeck(root);
        AddPiece(root, "Head", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.034f, 0.014f, 0), new Vector3(0f, 0f, HEAD_Z), ALONG_Z, _whiteMaterial);

        for (int i = 0; i < MIST_HOLE_COUNT; i++)
        {
            float angle = i * Mathf.PI * 2f / MIST_HOLE_COUNT;
            Vector3 position = new Vector3(Mathf.Cos(angle) * HOLE_RING_RADIUS, Mathf.Sin(angle) * HOLE_RING_RADIUS, HEAD_Z + 0.0075f);

            AddPiece(root, $"Hole_{i}", ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 0.003f, 0.002f, 0), position, ALONG_Z, _gripMaterial, false);
        }

        Transform tip = AddPoint(root, "Tip", new Vector3(0f, 0f, HEAD_Z + 0.01f), Vector3.zero);

        AddPart(root, WashPartType.Nozzle, modifier, tip, new Vector3(0f, 0f, 0.015f));
        SavePrefab(root);
    }

    // 세제 탱크 : 반투명 통 안에 색 있는 액체가 보인다. 원점 = 총 아래 소켓에 맞물리는 윗면
    private static void BuildSoapTank(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_SoapTank", out Transform root)) return;

        AddPiece(root, "Mount", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.02f, 0.015f, 0.04f)), new Vector3(0f, -0.0075f, 0f), Vector3.zero, _gripMaterial);
        AddPiece(root, "Bottle", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.035f, 0.13f, 0), new Vector3(0f, -0.05f, 0f), ALONG_Z, _glassMaterial);
        // 액체는 통보다 조금 작고 아래로 치우쳐 반쯤 찬 것처럼 보이게 한다
        AddPiece(root, "Liquid", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.029f, 0.12f, 0), new Vector3(0f, -0.054f, 0f), ALONG_Z, _liquidMaterial, false);
        AddPiece(root, "LabelBand", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.0365f, 0.03f, 0), new Vector3(0f, -0.05f, -0.03f), ALONG_Z, _whiteMaterial, false);
        AddPiece(root, "Cap", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.016f, 0.02f, 0), new Vector3(0f, -0.05f, 0.075f), ALONG_Z, _accentMaterial);

        AddPart(root, WashPartType.Tank, modifier, null, new Vector3(0f, -0.05f, 0f));
        SavePrefab(root);
    }

    // 가압 펌프 : 원통 몸체 위 T자 펌프 손잡이 + 옆면의 바늘 압력계. 원점 = 총 뒤 소켓에 맞물리는 앞면
    private static void BuildPressurePump(SprayModifier modifier)
    {
        if(!TryBegin("WashPart_PressurePump", out Transform root)) return;

        const float BODY_Z = -0.04f;

        AddPiece(root, "Connector", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.01f, 0.02f, 0), new Vector3(0f, 0f, -0.01f), ALONG_Z, _metalMaterial);
        AddPiece(root, "Cylinder", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.03f, 0.1f, 0), new Vector3(0f, 0f, BODY_Z), Vector3.zero, _bodyMaterial);
        AddPiece(root, "PlungerRod", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.006f, 0.04f, 0), new Vector3(0f, 0.07f, BODY_Z), Vector3.zero, _metalMaterial);
        AddPiece(root, "PumpHandle", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.07f, 0.014f, 0.014f)), new Vector3(0f, 0.093f, BODY_Z), Vector3.zero, _gripMaterial);
        AddPiece(root, "GaugeFace", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.02f, 0.008f, 0), new Vector3(0.034f, 0.015f, BODY_Z), ALONG_X, _whiteMaterial);
        AddPiece(root, "GaugeNeedle", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.002f, 0.016f, 0.003f)), new Vector3(0.0385f, 0.019f, BODY_Z + 0.003f), new Vector3(-40f, 0f, 0f), _redMaterial, false);

        AddPart(root, WashPartType.Pump, modifier, null, new Vector3(0f, 0f, BODY_Z));
        SavePrefab(root);
    }

    // ---------- 허리 보관대 ----------

    // 보관대만 덮어써서 다시 만든다 (모양을 바꿨을 때). 같은 파일에 저장하므로 씬에 놓인 보관대 연결은 유지된다
    [MenuItem("Tools/Water Gun/Rebuild Holster Belt")]
    private static void RebuildHolsterBelt()
    {
        CreateFolders();
        CreateMaterials();

        BuildHolsterBelt(true);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // 몸 앞쪽을 감싸는 휘어진 띠 + 노즐을 꽂는 주머니 칸. 띠의 가운데가 정면(+Z)에 온다.
    // 원점 = 몸 중심(허리 높이). 각도는 정면(+Z)에서 왼쪽(-X)으로 잰다 : 0° = 정면, + = 왼쪽, - = 오른쪽
    // 칸마다 노즐만 받는 소켓이 붙어 있고, 분사 기능과 연결하지 않아 보관만 한다
    private static void BuildHolsterBelt(bool overwrite = false)
    {
        if(!TryBegin("WashHolster_Belt", out Transform root, overwrite)) return;

        const float BELT_RADIUS = 0.2f;
        const float STRAP_START_ANGLE = -60f;
        const float STRAP_END_ANGLE = 60f;
        const int STRAP_SEGMENTS = 10;
        const float SLOT_START_ANGLE = -45f;
        const float SLOT_END_ANGLE = 45f;
        const float POUCH_RADIUS = 0.024f;
        const float POUCH_HEIGHT = 0.06f;

        // 띠는 짧은 판을 원호를 따라 이어 붙여 휘어 보이게 한다. 이음매가 벌어지지 않게 조금 길게 만든다
        float segmentAngle = (STRAP_END_ANGLE - STRAP_START_ANGLE) / STRAP_SEGMENTS;
        float segmentWidth = 2f * BELT_RADIUS * Mathf.Tan(segmentAngle * 0.5f * Mathf.Deg2Rad) * 1.05f;

        for (int i = 0; i < STRAP_SEGMENTS; i++)
        {
            float angle = STRAP_START_ANGLE + segmentAngle * (i + 0.5f);

            AddPiece(root, $"Strap_{i + 1}", ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(segmentWidth, 0.045f, 0.012f)), ArcPosition(angle, BELT_RADIUS, 0f), ArcEuler(angle), _gripMaterial, false);
        }

        float pouchRadius = BELT_RADIUS + 0.006f + POUCH_RADIUS;

        for (int i = 0; i < HOLSTER_SLOT_COUNT; i++)
        {
            float angle = Mathf.Lerp(SLOT_START_ANGLE, SLOT_END_ANGLE, i / (float)(HOLSTER_SLOT_COUNT - 1));

            AddPiece(root, $"Pouch_{i + 1}", ShapeGenerator.GeneratePipe(PivotLocation.Center, POUCH_RADIUS, POUCH_HEIGHT, 0.004f, ROUND_DIVISIONS, 1), ArcPosition(angle, pouchRadius, -0.01f), ArcEuler(angle), _accentMaterial, false);

            // 노즐의 앞(+Z)이 아래를 향하도록 세워 주머니에 꽂는다
            Transform slot = AddPoint(root, $"Slot_{i + 1}", ArcPosition(angle, pouchRadius, -0.01f + POUCH_HEIGHT * 0.5f), new Vector3(90f, -angle, 0f));
            AddHolsterSocket(slot);
        }

        root.gameObject.AddComponent<WaistHolster>();
        SavePrefab(root);
    }

    // 몸 중심에서 angle 방향(정면 → 왼쪽)으로 radius 만큼 떨어진 위치
    private static Vector3 ArcPosition(float angle, float radius, float height)
    {
        float rad = angle * Mathf.Deg2Rad;
        return new Vector3(-Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
    }

    // 원호 위의 조각이 바깥(몸 반대쪽)을 바라보도록 돌린다
    private static Vector3 ArcEuler(float angle) => new Vector3(0f, -angle, 0f);

    // ---------- 공통 ----------

    // 이미 있으면 false 를 돌려 만들기를 건너뛴다. overwrite 면 있어도 다시 만든다
    private static bool TryBegin(string prefabName, out Transform root, bool overwrite = false)
    {
        root = null;
        if(!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName)) != null) return false;

        root = new GameObject(prefabName).transform;
        return true;
    }

    private static void AddNozzleNeck(Transform root)
    {
        AddPiece(root, "Neck", ShapeGenerator.GenerateCylinder(PivotLocation.Center, ROUND_DIVISIONS, 0.018f, 0.02f, 0), new Vector3(0f, 0f, 0.01f), ALONG_Z, _accentMaterial);
    }

    // 생성된 ProBuilder 도형을 이름 · 위치 · 회전 · 재질을 정해 부모 아래에 둔다. 안쪽 장식은 충돌체를 붙이지 않는다
    private static void AddPiece(Transform parent, string pieceName, ProBuilderMesh mesh, Vector3 position, Vector3 euler, Material material, bool hasCollider = true)
    {
        Transform piece = mesh.transform;
        piece.name = pieceName;
        piece.SetParent(parent, false);
        piece.localPosition = position;
        piece.localEulerAngles = euler;

        mesh.GetComponent<MeshRenderer>().sharedMaterial = material;

        if(hasCollider) mesh.gameObject.AddComponent<BoxCollider>();
    }

    private static Transform AddPoint(Transform parent, string pointName, Vector3 position, Vector3 euler)
    {
        Transform point = new GameObject(pointName).transform;
        point.SetParent(parent, false);
        point.localPosition = position;
        point.localEulerAngles = euler;

        return point;
    }

    // 파츠 정보(종류 · 데이터 · 물 나가는 끝)와 잡기(손잡이 = Pivot)를 채운다. 랜스 끝 소켓 연결은 직접 한다
    private static void AddPart(Transform root, WashPartType type, SprayModifier modifier, Transform tip, Vector3 pivotPosition)
    {
        WashPart part = root.gameObject.AddComponent<WashPart>();
        SerializedObject serialized = new SerializedObject(part);

        serialized.FindProperty("_type").enumValueIndex = (int)type;
        serialized.FindProperty("_modifier").objectReferenceValue = modifier;
        serialized.FindProperty("_tip").objectReferenceValue = tip;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Transform pivot = AddPoint(root, "Pivot", pivotPosition, Vector3.zero);
        WashPartGrabInteractable grab = root.gameObject.AddComponent<WashPartGrabInteractable>();
        grab.attachTransform = pivot;
    }

    private static void AddHolsterSocket(Transform slot)
    {
        SphereCollider trigger = slot.gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = SOCKET_RADIUS;

        WashPartSocket socket = slot.gameObject.AddComponent<WashPartSocket>();
        SerializedObject serialized = new SerializedObject(socket);
        SerializedProperty acceptTypes = serialized.FindProperty("_acceptTypes");

        acceptTypes.arraySize = 1;
        acceptTypes.GetArrayElementAtIndex(0).enumValueIndex = (int)WashPartType.Nozzle;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 이미 있는 데이터는 덮어쓰지 않는다 (직접 조정한 값을 지키기 위해)
    private static SprayModifier CreateModifier(string modifierName, float speed, float radius, float strength, float aspect)
    {
        string path = $"{DATA_FOLDER}/SprayModifier_{modifierName}.asset";
        SprayModifier modifier = AssetDatabase.LoadAssetAtPath<SprayModifier>(path);
        if(modifier != null) return modifier;

        modifier = ScriptableObject.CreateInstance<SprayModifier>();
        AssetDatabase.CreateAsset(modifier, path);

        SerializedObject serialized = new SerializedObject(modifier);
        serialized.FindProperty("_speed").floatValue = speed;
        serialized.FindProperty("_radius").floatValue = radius;
        serialized.FindProperty("_strength").floatValue = strength;
        serialized.FindProperty("_aspect").floatValue = aspect;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return modifier;
    }

    private static string PrefabPath(string prefabName) => $"{PREFAB_FOLDER}/{prefabName}.prefab";

    private static void SavePrefab(Transform root)
    {
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath(root.name));
        Object.DestroyImmediate(root.gameObject);
    }

    private static void CreateMaterials()
    {
        _bodyMaterial = LoadOrCreateMaterial("WaterGun_Body", new Color(1f, 0.78f, 0.15f));
        _gripMaterial = LoadOrCreateMaterial("WaterGun_Grip", new Color(0.18f, 0.18f, 0.2f));
        _metalMaterial = LoadOrCreateMaterial("WaterGun_Metal", new Color(0.7f, 0.72f, 0.75f));
        _accentMaterial = LoadOrCreateMaterial("WaterGun_Accent", new Color(0.15f, 0.5f, 0.95f));
        _whiteMaterial = LoadOrCreateMaterial("WaterGun_White", new Color(0.95f, 0.95f, 0.95f));
        _redMaterial = LoadOrCreateMaterial("WaterGun_Red", new Color(0.9f, 0.15f, 0.12f));
        _glassMaterial = LoadOrCreateMaterial("WaterGun_Glass", new Color(0.85f, 0.95f, 1f, 0.3f), true);
        _liquidMaterial = LoadOrCreateMaterial("WaterGun_Liquid", new Color(0.3f, 0.9f, 0.55f));
    }

    private static Material LoadOrCreateMaterial(string materialName, Color color, bool isTransparent = false)
    {
        string path = $"{MATERIAL_FOLDER}/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material != null) return material;

        material = new Material(Shader.Find(LIT_SHADER));
        material.SetColor("_BaseColor", color);

        if(isTransparent) SetTransparent(material);

        AssetDatabase.CreateAsset(material, path);

        return material;
    }

    // URP Lit 을 반투명(Surface Type = Transparent, Blend = Alpha)으로 바꾼다. Inspector 에서 바꾸는 것과 같은 설정
    private static void SetTransparent(Material material)
    {
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    private static void CreateFolders()
    {
        Directory.CreateDirectory(PREFAB_FOLDER);
        Directory.CreateDirectory(DATA_FOLDER);
        Directory.CreateDirectory(MATERIAL_FOLDER);
        AssetDatabase.Refresh();
    }
}
