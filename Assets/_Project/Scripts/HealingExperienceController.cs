using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 森林疗愈体验总控：记录已访问的疗愈点、触发光环脉冲、用漂浮光点引导下一个点，
/// 走完五处后弹出收尾文案。由 DemoEnhancementSetup 自动挂到场景根节点。
/// </summary>
public class HealingExperienceController : MonoBehaviour
{
    [Header("引导光点")]
    public Color beaconColor = new Color(1f, 0.9f, 0.55f, 0.95f);
    public float beaconHeight = 2.1f;
    public float beaconSize = 0.22f;

    [Header("收尾文案")]
    [TextArea(2, 4)]
    public string completionMessage = "五处安静都走过了。带着这份平静，慢慢离开吧。";

    [Header("完成音效")]
    public AudioClip completionClip;
    [Range(0f, 1f)] public float completionVolume = 0.22f;

    readonly HashSet<string> visited = new HashSet<string>();
    readonly List<HealingPoint> points = new List<HealingPoint>();
    Transform beacon;
    Material beaconMat;
    bool completed;

    void OnEnable()
    {
        HealingPoint.OnPointTriggered += HandlePointTriggered;
    }

    void OnDisable()
    {
        HealingPoint.OnPointTriggered -= HandlePointTriggered;
    }

    void Start()
    {
        points.AddRange(Object.FindObjectsOfType<HealingPoint>(true));
        points.Sort((a, b) => string.CompareOrdinal(a.pointId, b.pointId));
        BuildBeacon();
        UpdateBeacon();
    }

    void OnDestroy()
    {
        if (beaconMat != null) Destroy(beaconMat);
    }

    void BuildBeacon()
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        beaconMat = new Material(unlit);
        beaconMat.SetColor("_BaseColor", beaconColor);
        beaconMat.SetColor("_Color", beaconColor);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Healing_Guide_Beacon";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * beaconSize;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = beaconMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        beacon = go.transform;
    }

    void HandlePointTriggered(string pointId)
    {
        if (string.IsNullOrEmpty(pointId)) return;

        visited.Add(pointId);

        HealingPoint hp = points.Find(p => p.pointId == pointId);
        if (hp != null)
        {
            HealingPointAura aura = hp.GetComponent<HealingPointAura>();
            if (aura != null) aura.Pulse();
        }

        if (!completed && visited.Count >= Mathf.Max(1, points.Count))
        {
            completed = true;
            if (completionClip != null)
                AudioSource.PlayClipAtPoint(completionClip, transform.position, completionVolume * GameAudioManager.SfxScale);
            if (HealingTextUI.Instance != null)
                HealingTextUI.Instance.Show("complete", completionMessage);
            Debug.Log("[Healing] 五处疗愈点已全部走过，体验完成。");
        }

        UpdateBeacon();
    }

    void UpdateBeacon()
    {
        if (beacon == null) return;
        HealingPoint next = points.Find(p => !visited.Contains(p.pointId));
        if (next == null)
        {
            beacon.gameObject.SetActive(false);
            return;
        }
        beacon.gameObject.SetActive(true);
        beacon.position = next.transform.position + Vector3.up * beaconHeight;
    }

    void Update()
    {
        if (beacon == null || !beacon.gameObject.activeSelf) return;
        float t = Time.time;
        Vector3 p = beacon.position;
        beacon.position = new Vector3(p.x, p.y + Mathf.Sin(t * 2.2f) * 0.004f, p.z);
        float s = beaconSize * (1f + Mathf.Sin(t * 2.5f) * 0.18f);
        beacon.localScale = Vector3.one * s;
    }

    public int VisitedCount { get { return visited.Count; } }
}
