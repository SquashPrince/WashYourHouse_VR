using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 1회용 도구 : 손목 진행도 메뉴 · 구역 항목 · 총 위 패널의 배치와 크기를 GUIPack(Dark) 스타일로 맞춘다.
// 프리팹을 직접 고치므로 실행 전 상태는 되돌릴 수 없다. 다 쓰면 지운다
public static class ProgressUIStyler
{
    private const string ITEM_PATH = "Assets/Prefabs/UI/ScrollHandMenu_Item.prefab";
    private const string MENU_PATH = "Assets/Prefabs/UI/ScrollHandMenu_Progress.prefab";
    private const string GUN_PATH = "Assets/Prefabs/WaterGun/WashGun.prefab";
    // GUIPack Shapes/Semi Rounded
    private const string SEMI_ROUNDED_GUID = "06839a9e285134212915dda98b0834fa";

    // 손목 메뉴 캔버스 크기 (캔버스 배율 0.000625 기준 20 x 25cm)
    private static readonly Vector2 MENU_SIZE = new Vector2(320f, 400f);
    private const float HEADER_HEIGHT = 56f;
    private const float ITEM_HEIGHT = 64f;
    // 총 위 캔버스 크기 (배율 0.001 기준 14 x 6cm)
    private static readonly Vector2 GUN_PANEL_SIZE = new Vector2(140f, 60f);
    private const string GUN_CANVAS_NAME = "ProgressCanvas";

    private static readonly Color PANEL_COLOR = new Color(0.09f, 0.1f, 0.12f, 0.95f);
    private static readonly Color ROW_COLOR = new Color(0.16f, 0.18f, 0.22f, 1f);
    private static readonly Color DIVIDER_COLOR = new Color(1f, 1f, 1f, 0.15f);
    private static readonly Color TRACK_COLOR = new Color(0.239f, 0.302f, 0.396f, 1f);
    private static readonly Color FILL_COLOR = new Color(0f, 0.746f, 0.936f, 1f);
    private static readonly Color TEXT_COLOR = new Color(0.92f, 0.95f, 1f, 1f);

    [MenuItem("Tools/Progress/Style Progress UI")]
    private static void Style()
    {
        if(!EditorUtility.DisplayDialog("Style Progress UI", "손목 메뉴 · 구역 항목 · 총 위 글자 프리팹의 배치와 크기를 바꿉니다. 되돌릴 수 없습니다.", "적용", "취소")) return;

        Sprite semiRounded = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(SEMI_ROUNDED_GUID));

        EditPrefab(ITEM_PATH, root => StyleItem(root, semiRounded));
        EditPrefab(MENU_PATH, root => StyleMenu(root));

        Debug.Log("[ProgressUIStyler] 손목 메뉴 · 구역 항목 적용 완료");
    }

    [MenuItem("Tools/Progress/Style Gun Progress UI")]
    private static void StyleGun()
    {
        if(!EditorUtility.DisplayDialog("Style Gun Progress UI", "총 위 진행도 UI 를 패널(이름 · % · 막대)로 다시 만듭니다.", "적용", "취소")) return;

        Sprite semiRounded = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(SEMI_ROUNDED_GUID));
        EditPrefab(GUN_PATH, root => StyleGunPanel(root, semiRounded));

        Debug.Log("[ProgressUIStyler] 총 위 패널 적용 완료");
    }

    private static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);

        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 한 줄 : [이름 ........ %] / 아래에 막대
    private static void StyleItem(GameObject root, Sprite semiRounded)
    {
        ZoneProgressItem item = root.GetComponent<ZoneProgressItem>();
        TMP_FontAsset font = root.GetComponentInChildren<TMP_Text>(true)?.font;

        if(root.TryGetComponent(out Toggle toggle)) Object.DestroyImmediate(toggle);

        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        }

        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.sizeDelta = new Vector2(rootRect.sizeDelta.x, ITEM_HEIGHT);

        // 줄 배경은 Ray 를 받아야 그 위에서 끌어 스크롤할 수 있다
        Image background = root.GetComponent<Image>();
        SetImage(background, semiRounded, ROW_COLOR, 2f);
        background.raycastTarget = true;

        TMP_Text nameLabel = CreateText(root.transform, "Name Label", font, 20f, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        SetRect(nameLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -38f), new Vector2(-80f, -8f));

        TMP_Text percentLabel = CreateText(root.transform, "Percent Label", font, 20f, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        SetRect(percentLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -38f), new Vector2(-16f, -8f));

        Image track = CreateImage(root.transform, "Bar", semiRounded, TRACK_COLOR, 5f);
        SetRect(track.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 12f), new Vector2(-16f, 22f));

        Image fill = CreateImage(track.transform, "Fill", semiRounded, FILL_COLOR, 5f);
        SetRect(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;

        SerializedObject serialized = new SerializedObject(item);
        serialized.FindProperty("_nameLabel").objectReferenceValue = nameLabel;
        serialized.FindProperty("_percentLabel").objectReferenceValue = percentLabel;
        serialized.FindProperty("_fill").objectReferenceValue = fill;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 위 : 완료 n / N, 구분선 / 아래 : 스크롤 목록
    private static void StyleMenu(GameObject root)
    {
        ZoneProgressBoard board = root.GetComponentInChildren<ZoneProgressBoard>(true);
        SerializedObject serialized = new SerializedObject(board);
        TMP_Text summary = serialized.FindProperty("_summaryLabel").objectReferenceValue as TMP_Text;
        RectTransform content = serialized.FindProperty("_content").objectReferenceValue as RectTransform;

        Canvas canvas = root.GetComponentInChildren<Canvas>(true);
        ((RectTransform)canvas.transform).sizeDelta = MENU_SIZE;

        RectTransform panel = FindChild(canvas.transform, "Panel");
        SetRect(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panel.GetComponent<Image>().color = PANEL_COLOR;

        SetRect(summary.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -HEADER_HEIGHT), new Vector2(-20f, 0f));
        summary.fontSize = 24f;
        summary.fontStyle = FontStyles.Bold;
        summary.alignment = TextAlignmentOptions.Center;
        summary.color = TEXT_COLOR;

        RectTransform divider = FindChild(panel, "Top");
        SetRect(divider, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -HEADER_HEIGHT - 2f), new Vector2(-20f, -HEADER_HEIGHT));
        divider.GetComponent<Image>().color = DIVIDER_COLOR;

        RectTransform scrollView = (RectTransform)panel.GetComponentInChildren<ScrollRect>(true).transform;
        SetRect(scrollView, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -HEADER_HEIGHT - 10f));

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 12, 4, 4);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
    }

    // 패널 : [이름 ...... %] / 아래에 막대. 캔버스 아래를 비우고 새로 만든다
    private static void StyleGunPanel(GameObject root, Sprite semiRounded)
    {
        GunProgressDisplay display = root.GetComponentInChildren<GunProgressDisplay>(true);
        Canvas canvas = FindGunCanvas(root);
        TMP_FontAsset font = canvas.GetComponentInChildren<TMP_Text>(true)?.font;

        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(canvas.transform.GetChild(i).gameObject);
        }

        ((RectTransform)canvas.transform).sizeDelta = GUN_PANEL_SIZE;

        Image panel = CreateImage(canvas.transform, "Panel", semiRounded, PANEL_COLOR, 2f);
        SetRect(panel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        TMP_Text nameLabel = CreateText(panel.transform, "Name Label", font, 18f, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        SetRect(nameLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -34f), new Vector2(-56f, -6f));

        TMP_Text percentLabel = CreateText(panel.transform, "Percent Label", font, 20f, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        SetRect(percentLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -34f), new Vector2(-10f, -6f));

        Image track = CreateImage(panel.transform, "Bar", semiRounded, TRACK_COLOR, 5f);
        SetRect(track.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 10f), new Vector2(-10f, 20f));

        Image fill = CreateImage(track.transform, "Fill", semiRounded, FILL_COLOR, 5f);
        SetRect(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;

        SerializedObject serialized = new SerializedObject(display);
        serialized.FindProperty("_panel").objectReferenceValue = panel.gameObject;
        serialized.FindProperty("_nameLabel").objectReferenceValue = nameLabel;
        serialized.FindProperty("_percentLabel").objectReferenceValue = percentLabel;
        serialized.FindProperty("_fill").objectReferenceValue = fill;

        // 비어 있으면 총(XRWashGun)이 쓰는 분사 방식을 그대로 연결한다
        SerializedProperty spray = serialized.FindProperty("_waterSpray");
        XRWashGun gun = root.GetComponentInChildren<XRWashGun>(true);
        if(spray.objectReferenceValue == null && gun != null) spray.objectReferenceValue = new SerializedObject(gun).FindProperty("_waterSpray").objectReferenceValue;

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Canvas FindGunCanvas(GameObject root)
    {
        Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);

        foreach (Canvas canvas in canvases)
        {
            if(canvas.name == GUN_CANVAS_NAME) return canvas;
        }

        return canvases[0];
    }

    private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions alignment, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if(font != null) text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = TEXT_COLOR;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;

        return text;
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, float pixelsPerUnit)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Image image = go.AddComponent<Image>();
        SetImage(image, sprite, color, pixelsPerUnit);
        image.raycastTarget = false;

        return image;
    }

    private static void SetImage(Image image, Sprite sprite, Color color, float pixelsPerUnit)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelsPerUnit;
        image.color = color;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static RectTransform FindChild(Transform parent, string name)
    {
        foreach (RectTransform child in parent.GetComponentsInChildren<RectTransform>(true))
        {
            if(child.name == name) return child;
        }

        return null;
    }
}
