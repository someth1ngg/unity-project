using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 疗愈点的柔和光环与漂浮萤火/花瓣粒子。
/// 由 DemoEnhancementSetup 挂到 Point_0x 上；全部视觉在运行时程序化生成，不依赖外部贴图。
/// </summary>
public class HealingPointAura : MonoBehaviour
{
    [Header("光环")]
    public float ringRadius = 1.25f;
    public Color ringColor = new Color(0.72f, 1f, 0.78f, 0.55f);

    [Header("萤火")]
    public int fireflyCount = 8;
    public float fireflyRadius = 0.9f;
    public float fireflyHeight = 0.85f;
    public Color fireflyColor = new Color(1f, 0.96f, 0.68f, 0.95f);

    [Header("动效")]
    public float pulseSpeed = 1.6f;
    public float pulseStrength = 0.12f;

    Transform ring;
    Material ringMat;
    readonly Transform[] fireflies = new Transform[16];
    Material fireflyMat;
    float pulseTimer;
    bool initialized;

    void Start()
    {
        BuildVisuals();
    }

    void OnDestroy()
    {
        if (ringMat != null) Destroy(ringMat);
        if (fireflyMat != null) Destroy(fireflyMat);
    }

    void BuildVisuals()
    {
        if (initialized) return;
        initialized = true;

        // 使用自带透明混合的 Sprites/Default，避免 URP Unlit 未开启 _SURFACE_TYPE_TRANSPARENT 时变成实心方片
        Shader unlit = Shader.Find("Sprites/Default");
        if (unlit == null) unlit = Shader.Find("Unlit/Transparent");
        if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");

        Texture2D tex = CreateRingTexture();

        ringMat = new Material(unlit);
        ringMat.SetTexture("_MainTex", tex);
        ringMat.SetTexture("_BaseMap", tex);
        ringMat.color = ringColor;
        ringMat.SetColor("_BaseColor", ringColor);
        ringMat.SetColor("_TintColor", ringColor);
        ringMat.renderQueue = (int)RenderQueue.Transparent;

        GameObject ringGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ringGO.name = "Aura_Ring";
        Destroy(ringGO.GetComponent<Collider>());
        ringGO.transform.SetParent(transform, false);
        ringGO.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        ringGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ringGO.transform.localScale = Vector3.one * (ringRadius * 2f);
        MeshRenderer ringRenderer = ringGO.GetComponent<MeshRenderer>();
        ringRenderer.sharedMaterial = ringMat;
        ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;
        ring = ringGO.transform;

        fireflyMat = new Material(unlit);
        fireflyMat.color = fireflyColor;
        fireflyMat.SetColor("_BaseColor", fireflyColor);
        fireflyMat.SetColor("_TintColor", fireflyColor);

        int count = Mathf.Clamp(fireflyCount, 0, fireflies.Length);
        for (int i = 0; i < count; i++)
        {
            GameObject ff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ff.name = "Aura_Firefly_" + (i + 1).ToString("00");
            Destroy(ff.GetComponent<Collider>());
            ff.transform.SetParent(transform, false);
            float s = Random.Range(0.035f, 0.065f);
            ff.transform.localScale = Vector3.one * s;
            MeshRenderer mr = ff.GetComponent<MeshRenderer>();
            mr.sharedMaterial = fireflyMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            fireflies[i] = ff.transform;
        }
    }

    /// <summary>程序化生成柔和圆环贴图（中心透明，仅保留柔边光环）。</summary>
    public static Texture2D CreateRingTexture()
    {
        Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 63.5f) / 63.5f;
                float dy = (y - 63.5f) / 63.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.62f) / 0.10f, 2f));
                float glow = Mathf.Exp(-Mathf.Pow(d / 0.52f, 2f)) * 0.15f;
                float alpha = Mathf.Clamp01(ring + glow) * (d < 0.98f ? 1f : 0f);
                pixels[y * 128 + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>玩家触发该疗愈点时调用，光环短暂增强。</summary>
    public void Pulse()
    {
        pulseTimer = 1.2f;
    }

    void Update()
    {
        if (!initialized) return;

        float t = Time.time;
        pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
        float boost = pulseTimer > 0f ? Mathf.Sin(pulseTimer / 1.2f * Mathf.PI) * 0.35f : 0f;

        if (ring != null)
        {
            float s = ringRadius * 2f * (1f + Mathf.Sin(t * pulseSpeed) * pulseStrength + boost);
            ring.localScale = Vector3.one * s;
            ring.localRotation = Quaternion.Euler(90f, t * 12f, 0f);
        }

        int count = Mathf.Clamp(fireflyCount, 0, fireflies.Length);
        for (int i = 0; i < count; i++)
        {
            Transform ff = fireflies[i];
            if (ff == null) continue;
            float angle = t * (0.35f + i * 0.04f) + i * (Mathf.PI * 2f / Mathf.Max(1, count));
            float r = fireflyRadius * (0.7f + 0.3f * Mathf.Sin(t * 0.7f + i));
            ff.localPosition = new Vector3(
                Mathf.Cos(angle) * r,
                fireflyHeight + Mathf.Sin(t * 1.4f + i * 1.7f) * 0.28f + boost * 0.6f,
                Mathf.Sin(angle) * r);
        }
    }
}
