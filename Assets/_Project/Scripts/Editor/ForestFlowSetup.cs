using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 一键生成体验流程 UI：黑场、开场引导面板、暂停面板，并挂上 ForestFlow。
/// Menu: Tools > Forest Healing > Setup Flow UI
/// </summary>
public static class ForestFlowSetup
{
    const string FontAssetPath = "Assets/_Project/Fonts/SimHei SDF.asset";

    [MenuItem("Tools/Forest Healing/Setup Flow UI")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Forest Healing", "Please stop Play mode first.", "OK");
            return;
        }

        Camera cam = FindMainCamera();
        if (cam == null)
        {
            Debug.LogError("[Flow] 找不到 Tag 为 MainCamera 的启用相机");
            return;
        }

        GameObject old = GameObject.Find("Flow_Canvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null) Debug.LogWarning("[Flow] 未找到 " + FontAssetPath + "，文字可能显示为空白");

        // ---------- 画布 ----------
        GameObject canvasGO = new GameObject("Flow_Canvas");
        canvasGO.AddComponent<RectTransform>();
        canvasGO.AddComponent<Canvas>();
        canvasGO.AddComponent<GraphicRaycaster>();
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Flow UI");

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;

        RectTransform crt = canvasGO.GetComponent<RectTransform>();
        crt.SetParent(cam.transform, false);
        crt.localPosition = new Vector3(0f, 0f, 1.2f);
        crt.localRotation = Quaternion.identity;
        crt.localScale = Vector3.one * 0.0012f;
        crt.sizeDelta = new Vector2(1000f, 600f);

        // ---------- 黑场 ----------
        GameObject blackGO = MakeImage(canvasGO.transform, "Overlay_Black", new Color(0f, 0f, 0f, 1f));
        RectTransform brt = blackGO.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        brt.sizeDelta = new Vector2(2800f, 1700f);
        CanvasGroup blackCG = blackGO.AddComponent<CanvasGroup>();
        blackCG.alpha = 1f;
        blackCG.blocksRaycasts = false;

        // ---------- 开场引导 ----------
        GameObject introGO = MakeImage(canvasGO.transform, "Panel_Intro", new Color32(0x0A, 0x14, 0x0F, 220));
        Stretch(introGO.GetComponent<RectTransform>());
        CanvasGroup introCG = introGO.AddComponent<CanvasGroup>();
        introCG.alpha = 0f;

        MakeLabel(introGO.transform, "Title", "林间小憩", 72f, new Color32(0xED, 0xF3, 0xEA, 255), font,
            new Vector2(0f, -80f), new Vector2(900f, 110f), TextAlignmentOptions.Center);

        MakeLabel(introGO.transform, "Subtitle", "轻量化森林治愈漫游", 32f, new Color32(0x9F, 0xBF, 0xA6, 255), font,
            new Vector2(0f, -190f), new Vector2(900f, 50f), TextAlignmentOptions.Center);

        TMP_Text body = MakeLabel(introGO.transform, "Body",
            "移动：W A S D\n转头：按住鼠标右键拖动\n走近树、溪流、花丛、石堆，会浮出一句短句",
            30f, new Color32(0xDC, 0xE6, 0xDC, 255), font,
            new Vector2(0f, -270f), new Vector2(880f, 200f), TextAlignmentOptions.Top);
        body.lineSpacing = 10f;

        TMP_Text hint = MakeLabel(introGO.transform, "Hint", "按 Enter 开始漫步", 30f,
            new Color32(0xE8, 0xEF, 0xE8, 255), font,
            new Vector2(0f, 80f), new Vector2(900f, 60f), TextAlignmentOptions.Center);
        hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 80f);

        // ---------- 暂停 ----------
        GameObject pauseGO = MakeImage(canvasGO.transform, "Panel_Pause", new Color32(0x08, 0x0F, 0x0B, 230));
        RectTransform prt = pauseGO.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f);
        prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(640f, 320f);
        CanvasGroup pauseCG = pauseGO.AddComponent<CanvasGroup>();
        pauseCG.alpha = 0f;

        MakeLabel(pauseGO.transform, "PauseTitle", "已暂停", 56f, new Color32(0xED, 0xF3, 0xEA, 255), font,
            new Vector2(0f, -40f), new Vector2(560f, 90f), TextAlignmentOptions.Center);

        MakeLabel(pauseGO.transform, "PauseBody", "按 ESC 继续漫步　按 Q 退出", 30f,
            new Color32(0xDC, 0xE6, 0xDC, 255), font,
            new Vector2(0f, -150f), new Vector2(560f, 80f), TextAlignmentOptions.Center);

        // ---------- 接线 ----------
        ForestFlow flow = canvasGO.AddComponent<ForestFlow>();
        flow.black = blackCG;
        flow.intro = introCG;
        flow.pause = pauseCG;
        flow.hint = hint;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;

        Debug.Log("[Flow] 流程 UI 已生成：Flow_Canvas（黑场 + 开场引导 + 暂停面板），按 Play 验证。");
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
