using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Restyles the healing bubble: smaller font, upper-center placement,
/// rounded translucent background. Works in both World Space and Overlay mode.
/// Menu: Tools > Forest Healing > Style Healing UI
/// </summary>
public static class HealingUIStyle
{
    [MenuItem("Tools/Forest Healing/Style Healing UI")]
    public static void Apply()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Forest Healing", "Please stop Play mode first.", "OK");
            return;
        }

        GameObject canvasGO = GameObject.Find("Canvas_Healing");
        if (canvasGO == null)
        {
            Debug.LogError("[Healing] Canvas_Healing not found. Run the Setup menu first.");
            return;
        }

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        Transform panelT = canvasGO.transform.Find("Panel_Bubble");
        if (panelT == null)
        {
            Debug.LogError("[Healing] Panel_Bubble not found under Canvas_Healing.");
            return;
        }

        Transform labelT = panelT.Find("Label_Healing");
        if (labelT == null)
        {
            Debug.LogError("[Healing] Label_Healing not found under Panel_Bubble.");
            return;
        }

        RectTransform prt = panelT.GetComponent<RectTransform>();
        Image img = panelT.GetComponent<Image>();
        TMP_Text label = labelT.GetComponent<TMP_Text>();
        RectTransform lrt = labelT.GetComponent<RectTransform>();

        if (prt == null || label == null)
        {
            Debug.LogError("[Healing] Missing RectTransform or TMP_Text component.");
            return;
        }

        Undo.RecordObject(prt, "Style panel");
        Undo.RecordObject(lrt, "Style label rect");
        Undo.RecordObject(label, "Style label");
        if (img != null) Undo.RecordObject(img, "Style panel image");

        bool worldSpace = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

        // ---- panel placement: upper center ----
        prt.anchorMin = new Vector2(0.5f, 1f);
        prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);

        if (worldSpace)
        {
            prt.anchoredPosition = new Vector2(0f, -8f);
            prt.sizeDelta = new Vector2(900f, 120f);
            label.fontSize = 34f;
        }
        else
        {
            prt.anchoredPosition = new Vector2(0f, -90f);
            prt.sizeDelta = new Vector2(1080f, 150f);
            label.fontSize = 36f;
        }

        // ---- label inside the panel ----
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(32f, 18f);
        lrt.offsetMax = new Vector2(-32f, -18f);

        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(0xDC, 0xE6, 0xDC, 255);
        label.lineSpacing = 6f;

        // ---- rounded translucent background ----
        if (img != null)
        {
            Sprite bg = EnsureRoundedSprite();
            if (bg == null) bg = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

            if (bg != null)
            {
                img.sprite = bg;
                img.type = Image.Type.Sliced;
            }
            img.color = new Color32(0x12, 0x24, 0x1A, 140);
            img.raycastTarget = false;
        }

        // ---- overlay needs a scaler, otherwise units are screen pixels ----
        if (!worldSpace)
        {
            if (canvasGO.GetComponent<CanvasScaler>() == null)
            {
                CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(1920f, 1080f);
                cs.matchWidthOrHeight = 0.5f;
            }
            canvasGO.transform.localScale = Vector3.one;
        }

        EditorUtility.SetDirty(canvasGO);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("[Healing] UI styled. RenderMode = " + (canvas != null ? canvas.renderMode.ToString() : "unknown")
                  + ", fontSize = " + label.fontSize
                  + ", panel size = " + prt.sizeDelta);
    }

    [MenuItem("Tools/Forest Healing/Reset Bubble Alpha To 0")]
    public static void ResetAlpha()
    {
        GameObject canvasGO = GameObject.Find("Canvas_Healing");
        if (canvasGO == null) return;

        Transform panelT = canvasGO.transform.Find("Panel_Bubble");
        if (panelT == null) return;

        CanvasGroup cg = panelT.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            Undo.RecordObject(cg, "Reset bubble alpha");
            cg.alpha = 0f;
            EditorUtility.SetDirty(cg);
        }

        TMP_Text label = panelT.Find("Label_Healing") != null
            ? panelT.Find("Label_Healing").GetComponent<TMP_Text>()
            : null;

        if (label != null)
        {
            Undo.RecordObject(label, "Clear label");
            label.text = "";
            EditorUtility.SetDirty(label);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Healing] Bubble alpha reset to 0 and label cleared.");
    }

    static Sprite EnsureRoundedSprite()
    {
        const string folder = "Assets/_Project/UI";
        const string path = folder + "/RoundedPanel.png";

        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/_Project", "UI");

        const int size = 64;
        const int radius = 20;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                float cy = Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                float dx = Mathf.Max(cx, 0f);
                float dy = Mathf.Max(cy, 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float a = Mathf.Clamp01(0.5f - dist);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }

        Sprite result = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Debug.Log("[Healing] Rounded sprite: " + path + " ok=" + (result != null));
        return result;
    }
}
