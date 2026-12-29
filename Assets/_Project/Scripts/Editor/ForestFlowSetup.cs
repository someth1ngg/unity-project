using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 一键生成体验流程 UI：黑场、开场引导面板、暂停面板，并挂上 ForestFlow。
/// Menu: Tools > Forest Healing > Setup Flow UI
/// </summary>
public static class ForestFlowSetup
{
    const string FontAssetPath = "Assets/_Project/Fonts/SimHei SDF Atlas.asset";

    [MenuItem("Tools/Forest Healing/Setup Flow UI")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Forest Healing", "Please stop Play mode first.", "OK");
            return;
        }

        GameObject old = GameObject.Find("Flow_Canvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null) Debug.LogWarning("[Flow] 未找到 " + FontAssetPath + "，文字可能显示为空白");

        // ---------- 全屏画布（屏幕空间，完全不随视角移动） ----------
        GameObject canvasGO = new GameObject("Flow_Canvas");
        canvasGO.AddComponent<RectTransform>();
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasGO.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Flow UI");

        // UI 点击/拖拽需要 EventSystem
        GameObject esGO = GameObject.Find("EventSystem");
        if (esGO == null)
        {
            esGO = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
        }
        if (esGO.GetComponent<EventSystem>() == null) esGO.AddComponent<EventSystem>();
        if (esGO.GetComponent<StandaloneInputModule>() == null) esGO.AddComponent<StandaloneInputModule>();

        // ---------- 黑场（全屏） ----------
        GameObject blackGO = MakeImage(canvasGO.transform, "Overlay_Black", new Color(0f, 0f, 0f, 1f));
        Stretch(blackGO.GetComponent<RectTransform>());
        CanvasGroup blackCG = blackGO.AddComponent<CanvasGroup>();
        blackCG.alpha = 1f;
        blackCG.blocksRaycasts = false;

        // ---------- 开场菜单：全屏遮罩 + 居中标题卡片 ----------
        GameObject introGO = MakeImage(canvasGO.transform, "Panel_Intro", new Color32(0x06, 0x0D, 0x09, 185));
        Stretch(introGO.GetComponent<RectTransform>());
        CanvasGroup introCG = introGO.AddComponent<CanvasGroup>();
        introCG.alpha = 0f;

        GameObject introCard = MakeImage(introGO.transform, "Panel_IntroCard", new Color32(0x11, 0x1E, 0x16, 250));
        RectTransform icrt = introCard.GetComponent<RectTransform>();
        icrt.anchorMin = new Vector2(0.5f, 0.5f);
        icrt.anchorMax = new Vector2(0.5f, 0.5f);
        icrt.pivot = new Vector2(0.5f, 0.5f);
        icrt.anchoredPosition = Vector2.zero;
        icrt.sizeDelta = new Vector2(840f, 660f);

        MakeCenteredLabel(introCard.transform, "Title", "林间小憩", 66f,
            new Color32(0xED, 0xF3, 0xEA, 255), font,
            new Vector2(0f, 235f), new Vector2(760f, 100f), TextAlignmentOptions.Center);

        MakeCenteredLabel(introCard.transform, "Subtitle", "轻量化森林治愈漫游", 30f,
            new Color32(0x9F, 0xBF, 0xA6, 255), font,
            new Vector2(0f, 155f), new Vector2(760f, 50f), TextAlignmentOptions.Center);

        TMP_Text body = MakeCenteredLabel(introCard.transform, "Body",
            "移动：W A S D\n转头：鼠标移动（点击画面锁定）\n按 P 打开声音设置菜单\n走近树、溪流、花丛、石堆，会浮出一句短句",
            26f, new Color32(0xDC, 0xE6, 0xDC, 255), font,
            new Vector2(0f, 5f), new Vector2(720f, 220f), TextAlignmentOptions.Center);
        body.lineSpacing = 12f;

        Button buttonStart = MakeButton(introCard.transform, "Button_Start", "开始漫步",
            new Vector2(0f, -165f), new Vector2(280f, 58f), font);

        TMP_Text hint = MakeCenteredLabel(introCard.transform, "Hint", "按 P 开始漫步（也可按 Enter）", 24f,
            new Color32(0xB8, 0xC9, 0xBC, 255), font,
            new Vector2(0f, -245f), new Vector2(760f, 44f), TextAlignmentOptions.Center);

        // ---------- 暂停：全屏遮罩 + 居中设置卡片 ----------
        GameObject pauseGO = MakeImage(canvasGO.transform, "Panel_Pause", new Color32(0x06, 0x0D, 0x09, 185));
        Stretch(pauseGO.GetComponent<RectTransform>());
        CanvasGroup pauseCG = pauseGO.AddComponent<CanvasGroup>();
        pauseCG.alpha = 0f;
        pauseCG.interactable = false;
        pauseCG.blocksRaycasts = false;

        GameObject cardGO = MakeImage(pauseGO.transform, "Panel_Card", new Color32(0x11, 0x1E, 0x16, 250));
        RectTransform cardRT = cardGO.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0.5f, 0.5f);
        cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.pivot = new Vector2(0.5f, 0.5f);
        cardRT.anchoredPosition = Vector2.zero;
        cardRT.sizeDelta = new Vector2(840f, 680f);

        Transform content = cardGO.transform;
        MakeCenteredLabel(content, "PauseTitle", "已暂停 · 声音设置", 46f,
            new Color32(0xED, 0xF3, 0xEA, 255), font,
            new Vector2(0f, 270f), new Vector2(760f, 70f), TextAlignmentOptions.Center);

        Color32 labelColor = new Color32(0xDC, 0xE6, 0xDC, 255);
        Slider sliderMaster = MakeVolumeRow(content, "Master", "总音量", 170f, font, labelColor, out TMP_Text labelMaster);
        Slider sliderMusic = MakeVolumeRow(content, "Music", "主题曲音量", 100f, font, labelColor, out TMP_Text labelMusic);
        Slider sliderAmbient = MakeVolumeRow(content, "Ambient", "环境音", 30f, font, labelColor, out TMP_Text labelAmbient);
        Slider sliderSfx = MakeVolumeRow(content, "Sfx", "交互音效", -40f, font, labelColor, out TMP_Text labelSfx);

        MakeCenteredLabel(content, "TrackTitle", "主题曲切换", 26f,
            new Color32(0x9F, 0xBF, 0xA6, 255), font,
            new Vector2(0f, -95f), new Vector2(760f, 40f), TextAlignmentOptions.Center);

        Button[] trackButtons = new Button[3];
        trackButtons[0] = MakeButton(content, "Track_0", "月明悠悠",
            new Vector2(-250f, -147f), new Vector2(230f, 48f), font);
        trackButtons[1] = MakeButton(content, "Track_1", "暖雪融春",
            new Vector2(0f, -147f), new Vector2(230f, 48f), font);
        trackButtons[2] = MakeButton(content, "Track_2", "岁华流年",
            new Vector2(250f, -147f), new Vector2(230f, 48f), font);

        Button buttonResume = MakeButton(content, "Button_Resume", "继续漫步",
            new Vector2(-125f, -215f), new Vector2(230f, 50f), font);
        Button buttonQuit = MakeButton(content, "Button_Quit", "退出体验",
            new Vector2(125f, -215f), new Vector2(230f, 50f), font);

        MakeCenteredLabel(content, "PauseBody", "按 P 打开 / 关闭菜单，Q 退出（ESC 会停止 Unity 运行）", 22f,
            new Color32(0xB8, 0xC9, 0xBC, 255), font,
            new Vector2(0f, -275f), new Vector2(800f, 40f), TextAlignmentOptions.Center);

        // ---------- 接线 ----------
        ForestFlow flow = canvasGO.AddComponent<ForestFlow>();
        flow.black = blackCG;
        flow.intro = introCG;
        flow.pause = pauseCG;
        flow.hint = hint;
        flow.buttonStart = buttonStart;
        flow.sliderMaster = sliderMaster;
        flow.sliderMusic = sliderMusic;
        flow.sliderAmbient = sliderAmbient;
        flow.sliderSfx = sliderSfx;
        flow.labelMaster = labelMaster;
        flow.labelMusic = labelMusic;
        flow.labelAmbient = labelAmbient;
        flow.labelSfx = labelSfx;
        flow.trackButtons = trackButtons;
        flow.buttonResume = buttonResume;
        flow.buttonQuit = buttonQuit;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;

        Debug.Log("[Flow] 流程 UI 已生成：Flow_Canvas（黑场 + 开场引导 + 暂停面板），按 Play 验证。");
    }

    static TMP_Text MakeCenteredLabel(Transform parent, string name, string text, float size, Color color,
        TMP_FontAsset font, Vector2 pos, Vector2 rectSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.AddComponent<RectTransform>();
        go.AddComponent<CanvasRenderer>();
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = rectSize;
        rt.localScale = Vector3.one;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        if (font != null) tmp.font = font;
        return tmp;
    }

    static Slider MakeVolumeRow(Transform parent, string id, string title, float y, TMP_FontAsset font, Color32 color,
        out TMP_Text percentLabel)
    {
        MakeCenteredLabel(parent, "Label_" + id, title, 26f, color, font,
            new Vector2(-275f, y), new Vector2(160f, 42f), TextAlignmentOptions.Left);
        Slider slider = MakeSlider(parent, "Slider_" + id, new Vector2(10f, y), new Vector2(330f, 30f));
        percentLabel = MakeCenteredLabel(parent, "Value_" + id, "100%", 24f, color, font,
            new Vector2(240f, y), new Vector2(90f, 42f), TextAlignmentOptions.Right);
        return slider;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        RectTransform rt = go.AddComponent<RectTransform>();
        go.transform.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;

        Slider slider = go.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        GameObject bg = new GameObject("Background");
        RectTransform brt = bg.AddComponent<RectTransform>();
        bg.transform.SetParent(go.transform, false);
        Stretch(brt);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color32(0x1C, 0x2B, 0x22, 255);

        GameObject fillArea = new GameObject("Fill Area");
        RectTransform far = fillArea.AddComponent<RectTransform>();
        fillArea.transform.SetParent(go.transform, false);
        far.anchorMin = new Vector2(0f, 0f);
        far.anchorMax = new Vector2(1f, 1f);
        far.offsetMin = new Vector2(6f, 4f);
        far.offsetMax = new Vector2(-6f, -4f);

        GameObject fill = new GameObject("Fill");
        RectTransform frt = fill.AddComponent<RectTransform>();
        fill.transform.SetParent(fillArea.transform, false);
        Stretch(frt);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color32(0x4E, 0x8E, 0x63, 255);

        GameObject handleArea = new GameObject("Handle Slide Area");
        RectTransform har = handleArea.AddComponent<RectTransform>();
        handleArea.transform.SetParent(go.transform, false);
        har.anchorMin = new Vector2(0f, 0f);
        har.anchorMax = new Vector2(1f, 1f);
        har.offsetMin = new Vector2(12f, 0f);
        har.offsetMax = new Vector2(-12f, 0f);

        GameObject handle = new GameObject("Handle");
        RectTransform hrt = handle.AddComponent<RectTransform>();
        handle.transform.SetParent(handleArea.transform, false);
        hrt.anchorMin = new Vector2(0.5f, 0.5f);
        hrt.anchorMax = new Vector2(0.5f, 0.5f);
        hrt.pivot = new Vector2(0.5f, 0.5f);
        hrt.sizeDelta = new Vector2(22f, 34f);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = new Color32(0xE8, 0xEF, 0xE8, 255);

        slider.targetGraphic = handleImg;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hrt;
        return slider;
    }

    static Button MakeButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name);
        RectTransform rt = go.AddComponent<RectTransform>();
        go.transform.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;

        Image img = go.AddComponent<Image>();
        img.color = new Color32(0x24, 0x35, 0x2A, 255);
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        MakeCenteredLabel(go.transform, "Text", text, 24f, new Color32(0xED, 0xF3, 0xEA, 255), font,
            Vector2.zero, size - new Vector2(10f, 4f), TextAlignmentOptions.Center);
        return btn;
    }

    static GameObject MakeImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.AddComponent<RectTransform>();
        go.AddComponent<CanvasRenderer>();
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.localScale = Vector3.one;
        return go;
    }

    static TMP_Text MakeLabel(Transform parent, string name, string text, float size, Color color,
        TMP_FontAsset font, Vector2 pos, Vector2 rectSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.AddComponent<RectTransform>();
        go.AddComponent<CanvasRenderer>();
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = rectSize;
        rt.localScale = Vector3.one;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.overflowMode = TextOverflowModes.Overflow;
        if (font != null) tmp.font = font;

        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    static Camera FindMainCamera()
    {
        Camera[] cams = Object.FindObjectsOfType<Camera>();
        foreach (Camera c in cams)
            if (c.isActiveAndEnabled && c.CompareTag("MainCamera")) return c;
        foreach (Camera c in cams)
            if (c.isActiveAndEnabled && c.name.Contains("Main Camera")) return c;
        return null;
    }
}
