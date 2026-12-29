using UnityEngine;

/// <summary>
/// 扔石头入水时的涟漪反馈：检测到较快的刚体进入水域，生成一圈扩散水纹并播放水声。
/// 由 DemoEnhancementSetup 根据场景中的湖面自动创建。
/// </summary>
public class WaterRippleTrigger : MonoBehaviour
{
    public AudioClip splashClip;
    [Range(0f, 1f)] public float volume = 0.5f;
    [Tooltip("石头落水瞬间的撞击声（可选）")]
    public AudioClip impactClip;
    [Range(0f, 1f)] public float impactVolume = 0.25f;
    public float minImpactSpeed = 1.2f;
    public float rippleDuration = 0.9f;
    public float maxRippleSize = 1.6f;

    void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || rb.velocity.magnitude < minImpactSpeed) return;

        Vector3 pos = other.bounds.center;
        pos.y = transform.position.y + 0.05f;
        SpawnRipple(pos);

        if (impactClip != null)
            AudioSource.PlayClipAtPoint(impactClip, pos, impactVolume * GameAudioManager.SfxScale);

        if (splashClip != null)
        {
            AudioSource.PlayClipAtPoint(splashClip, pos, volume * GameAudioManager.SfxScale);
        }
    }

    void SpawnRipple(Vector3 pos)
    {
        Shader unlit = Shader.Find("Sprites/Default");
        if (unlit == null) unlit = Shader.Find("Unlit/Transparent");
        if (unlit == null) return;

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Water_Ripple";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = Vector3.one * 0.25f;

        Material mat = new Material(unlit);
        mat.SetTexture("_MainTex", HealingPointAura.CreateRingTexture());
        mat.color = new Color(0.75f, 0.95f, 1f, 0.65f);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        RippleAnim anim = go.AddComponent<RippleAnim>();
        anim.duration = rippleDuration;
        anim.maxSize = maxRippleSize;
        anim.mat = mat;
    }

    class RippleAnim : MonoBehaviour
    {
        public float duration = 0.9f;
        public float maxSize = 1.6f;
        public Material mat;
        float age;

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            transform.localScale = Vector3.one * Mathf.Lerp(0.25f, maxSize, t);
            if (mat != null)
            {
                Color c = mat.color;
                c.a = 0.65f * (1f - t);
                mat.color = c;
            }
            if (t >= 1f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
