using UnityEngine;

/// <summary>
/// 森林治愈交互点（XR / 头显版）：用"相机到点位的水平距离"判断玩家是否靠近。
/// 不需要 Collider、不需要 Rigidbody、不需要 Player Tag。
/// 挂在点位的空物体上，同物体需要 AudioSource（空间音效）。
/// </summary>
public class HealingPoint : MonoBehaviour
{
    /// <summary>疗愈点被触发时广播 pointId（供进度/光效/引导系统监听）。</summary>
    public static event System.Action<string> OnPointTriggered;

    [Header("内容")]
    [Tooltip("唯一 ID，建议 point01 ~ point05，不能重复")]
    public string pointId = "point01";

    [TextArea(2, 4)]
    public string message = "这棵树不着急长高，它只是每年多一圈。";

    [Header("音效")]
    public AudioSource source;
    [Range(0f, 1f)] public float volume = 0.6f;
    [Tooltip("进入疗愈点时的轻柔提示音（可选）")]
    public AudioClip enterChime;
    [Range(0f, 1f)] public float enterChimeVolume = 0.16f;

    [Header("触发")]
    [Tooltip("水平触发半径（米），建议 3.5 ~ 4.5")]
    public float radius = 4f;

    [Tooltip("退出去多久才能再次触发，防止来回刷屏")]
    public float reTriggerCooldown = 6f;

    public bool triggerOnce = false;

    [Header("调试")]
    [Tooltip("勾上后在 Console 打印触发日志，答辩前可以关掉")]
    public bool debugLog = true;

    Transform cam;
    bool wasInside;
    float nextTime;
    bool used;

    void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (Camera.main != null)
        {
            cam = Camera.main.transform;
            if (debugLog) Debug.Log($"[Healing] {name} 绑定相机: {cam.name}，相机位置 {cam.position}", this);
        }
        else
        {
            Debug.LogWarning($"[Healing] {name} 找不到 Camera.main，确认 XR 里的相机 Tag 是 MainCamera", this);
        }
    }

    void Update()
    {
        if (cam == null) return;

        // 只看 XZ 平面距离：头显和点位的高度差不应该影响触发
        Vector3 p = cam.position;
        Vector3 q = transform.position;
        float dx = p.x - q.x;
        float dz = p.z - q.z;
        bool inside = (dx * dx + dz * dz) <= radius * radius;

        if (inside && !wasInside)
        {
            if (debugLog) Debug.Log($"[Healing] 进入 {pointId}，水平距离 {Mathf.Sqrt(dx * dx + dz * dz):F2} 米", this);
            OnEnter();
        }
        else if (!inside && wasInside)
        {
            nextTime = Time.time + reTriggerCooldown;
        }

        wasInside = inside;
    }

    void OnEnter()
    {
        if (triggerOnce && used) return;

        if (Time.time < nextTime)
        {
            if (debugLog) Debug.Log($"[Healing] {pointId} 还在冷却，跳过", this);
            return;
        }

        used = true;

        if (enterChime != null)
            AudioSource.PlayClipAtPoint(enterChime, transform.position, enterChimeVolume * GameAudioManager.SfxScale);

        OnPointTriggered?.Invoke(pointId);

        if (source != null && source.clip != null)
        {
            source.volume = volume * GameAudioManager.AmbientScale;
            source.Play();
        }
        else if (debugLog)
        {
            Debug.Log($"[Healing] {pointId} 没有 AudioClip，只弹文字", this);
        }

        if (HealingTextUI.Instance != null)
            HealingTextUI.Instance.Show(pointId, message);
        else
            Debug.LogWarning($"[Healing] {pointId} 找不到 HealingTextUI.Instance，检查 UI 脚本是否挂在文字面板上", this);

        if (debugLog) Debug.Log($"[Healing] {pointId} 弹出文案: {message}", this);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
