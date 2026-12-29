using UnityEngine;
using PCVRController;

/// <summary>
/// 可拾取花朵：复用 PCVRGrabbable 的抓取机制，第一次拿起时播放轻柔音效并弹出短句。
/// </summary>
public class FlowerPickup : MonoBehaviour
{
    [Header("反馈")]
    public AudioClip chime;
    [Range(0f, 1f)] public float volume = 0.45f;
    [TextArea(1, 2)]
    public string message = "把这朵花轻轻收进记忆里。";

    PCVRGrabbable grabbable;
    AudioSource audioSource;
    bool picked;

    void Awake()
    {
        grabbable = GetComponent<PCVRGrabbable>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.6f;
        audioSource.volume = volume;
        audioSource.clip = chime;
    }

    void Update()
    {
        if (audioSource != null)
            audioSource.volume = volume * GameAudioManager.SfxScale;

        if (picked || grabbable == null || !grabbable.IsGrabbed) return;
        picked = true;

        if (audioSource != null && audioSource.clip != null)
            audioSource.Play();

        if (HealingTextUI.Instance != null)
            HealingTextUI.Instance.Show("flower", message);
    }
}
