using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click builder for the Forest Healing interaction system.
/// Menu: Tools > Forest Healing > Setup Healing Interaction System
/// Creates: World Space canvas attached to the XR camera, bubble panel,
/// TMP label with a dynamic Chinese font asset, and 5 HealingPoint objects.
/// </summary>
public static class ForestHealingSetup
{
    const string FontPath      = "Assets/_Project/Fonts/simhei.ttf";
    const string FontAssetPath = "Assets/_Project/Fonts/SimHei SDF.asset";
    const string TextsPath     = "Assets/_Project/Fonts/healing_texts.txt";

    static readonly string[] PointIds = { "point01", "point02", "point03", "point04", "point05" };
    static readonly float[] Dist      = { 6f, 12f, 18f, 24f, 30f };
    static readonly float[] Side      = { 2.5f, -2.5f, 2.5f, -2.5f, 0f };

    [MenuItem("Tools/Forest Healing/Setup Healing Interaction System")]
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
            Debug.LogError("[Healing] No enabled camera tagged 'MainCamera' found. Check the XR Main Camera tag.");
            return;
        }

        DestroyIfExists("Canvas_Healing");
        DestroyIfExists("HealingPoints");

        bool tmpOk;
        try { tmpOk = TMP_Settings.instance != null; }
        catch { tmpOk = false; }

        if (!tmpOk)
        {
            Debug.LogWarning("[Healing] TMP Essential Resources are missing. " +
                             "Run Window > TextMeshPro > Import TMP Essential Resources, then run this menu again.");
        }

        // ---------------- Canvas ----------------
        GameObject canvasGO = new GameObject("Canvas_Healing");
        canvasGO.AddComponent<RectTransform>();
        canvasGO.AddComponent<Canvas>();
        canvasGO.AddComponent<GraphicRaycaster>();
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Healing UI");

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;

        RectTransform crt = canvasGO.GetComponent<RectTransform>();
        crt.SetParent(cam.transform, false);
        crt.localPosition = new Vector3(0f, -0.28f, 1.2f);
        crt.localRotation = Quaternion.identity;
        crt.localScale = Vector3.one * 0.0012f;
        crt.sizeDelta = new Vector2(900f, 220f);

        // ---------------- Panel ----------------
        GameObject panel = new GameObject("Panel_Bubble");
        panel.AddComponent<RectTransform>();
        panel.AddComponent<CanvasGroup>();
        panel.AddComponent<Image>();
        panel.transform.SetParent(canvasGO.transform, false);

        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        prt.localScale = Vector3.one;

        Image img = panel.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 110f / 255f);
        img.raycastTarget = false;

        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        // ---------------- Label ----------------
        GameObject labelGO = new GameObject("Label_Healing");
        labelGO.AddComponent<RectTransform>();
        labelGO.AddComponent<CanvasRenderer>();
        TextMeshProUGUI label = labelGO.AddComponent<TextMeshProUGUI>();
        labelGO.transform.SetParent(panel.transform, false);

        RectTransform lrt = labelGO.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(40f, 20f);
        lrt.offsetMax = new Vector2(-40f, -20f);
        lrt.localScale = Vector3.one;

        label.fontSize = 56f;
        label.color = new Color32(0xE8, 0xEF, 0xE8, 255);
        label.alignment = TextAlignmentOptions.Center;
        label.overflowMode = TextOverflowModes.Overflow;
        label.text = "";

        TMP_FontAsset fa = EnsureFontAsset();
        if (fa != null) label.font = fa;

        HealingTextUI ui = panel.AddComponent<HealingTextUI>();
        ui.group = cg;
        ui.label = label;
        ui.panel = prt;

        // ---------------- Points ----------------
        string[] messages = LoadMessages();

        GameObject root = new GameObject("HealingPoints");
        Undo.RegisterCreatedObjectUndo(root, "Create Healing Points");

        Vector3 headPos = cam.transform.position;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

        for (int i = 0; i < PointIds.Length; i++)
        {
            Vector3 pos = headPos + fwd * Dist[i] + right * Side[i];
            float y = SampleGroundY(pos, headPos.y - 0.4f);
            pos.y = y;

            GameObject go = new GameObject("Point_" + (i + 1).ToString("00"));
            go.transform.SetParent(root.transform, true);
            go.transform.position = pos;

            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 1f;
            src.dopplerLevel = 0f;
            src.minDistance = 3f;
            src.maxDistance = 25f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.volume = 0.6f;

            HealingPoint hp = go.AddComponent<HealingPoint>();
            hp.pointId = PointIds[i];
            hp.message = (i < messages.Length) ? messages[i] : "";
            hp.source = src;
            hp.volume = 0.6f;
            hp.radius = 4f;
            hp.reTriggerCooldown = 6f;
            hp.triggerOnce = false;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("[Healing] Setup finished.");
        sb.AppendLine("Canvas_Healing created as a child of camera: " + cam.name);
        sb.AppendLine("HealingPoints created with 5 points, spread 6-30m in front of the camera.");
        sb.AppendLine("Next steps:");
        sb.AppendLine("  1) Drag each Point_0x onto its landmark (tree / stream / flowers / stones / deep woods).");
        sb.AppendLine("  2) Assign an AudioClip to each point's AudioSource.");
        sb.AppendLine("  3) Press Play and walk to a point.");
        Debug.Log(sb.ToString());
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

    static void DestroyIfExists(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) Undo.DestroyObjectImmediate(go);
    }

    static TMP_FontAsset EnsureFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null) return existing;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null)
        {
            Debug.LogWarning("[Healing] Font asset not found at " + FontPath + ". Text will fall back to the default TMP font (no CJK glyphs).");
            return null;
        }

        TMP_FontAsset fa = null;
        try
        {
            fa = TMP_FontAsset.CreateFontAsset(font);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Healing] CreateFontAsset failed: " + e.Message);
            return null;
        }

        if (fa == null) return null;

        fa.name = "SimHei SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);

        if (fa.material != null) AssetDatabase.AddObjectToAsset(fa.material, fa);
        if (fa.atlasTexture != null) AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(FontAssetPath);

        return fa;
    }

    static string[] LoadMessages()
    {
        TextAsset txt = AssetDatabase.LoadAssetAtPath<TextAsset>(TextsPath);
        if (txt == null)
        {
            Debug.LogWarning("[Healing] Text file not found at " + TextsPath);
            return new string[0];
        }

        string[] raw = txt.text.Replace("\r\n", "\n").Split('\n');
        System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();

        foreach (string line in raw)
        {
            string s = line.Trim();
            if (s.Length > 0) list.Add(s);
        }

        return list.ToArray();
    }

    static float SampleGroundY(Vector3 pos, float fallback)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            float h = terrain.SampleHeight(new Vector3(pos.x, 0f, pos.z)) + terrain.transform.position.y;
            return h + 1.2f;
        }

        Vector3 origin = new Vector3(pos.x, pos.y + 80f, pos.z);
        RaycastHit hit;
        if (Physics.Raycast(origin, Vector3.down, out hit, 300f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y + 1.2f;

        return fallback;
    }
}
