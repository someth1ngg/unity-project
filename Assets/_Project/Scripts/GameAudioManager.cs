using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局音频管理：主题曲（BGM）播放与四组音量控制（总音量 / 主题音乐 / 环境音 / 交互音效）。
/// 音量设置保存在 PlayerPrefs，暂停界面通过 Set*Volume / SetThemeTrack 实时调整。
/// 场景中应放置 Game_Audio_Manager 物体；若遗漏则首次访问时自动创建。
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    const string Prefix = "VR2222_Audio_";
    static GameAudioManager instance;

    [Header("主题曲曲目（暂停界面可切换）")]
    public AudioClip[] themeTracks;
    [Tooltip("默认主题曲索引，0 = 月明悠悠")]
    public int defaultTrackIndex = 0;
    [Range(0f, 1f)] public float themeBaseVolume = 0.35f;

    [Header("音量（0 ~ 1）")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Range(0f, 1f)] public float musicVolume = 0.65f;
    [Range(0f, 1f)] public float ambientVolume = 0.8f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    [Header("播放")]
    public bool playOnStart = true;

    AudioSource themeSource;
    int currentTrack;
    readonly Dictionary<AudioSource, float> ambientBase = new Dictionary<AudioSource, float>();
    bool initialized;

    public static GameAudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("Game_Audio_Manager (Auto)");
                instance = go.AddComponent<GameAudioManager>();
            }
            return instance;
        }
    }

    /// <summary>环境音缩放系数，供疗愈点等环境类 AudioSource 使用。</summary>
    public static float AmbientScale { get { return Instance == null ? 1f : instance.ambientVolume; } }

    /// <summary>交互音效缩放系数，供一次性 PlayClipAtPoint 调用使用。</summary>
    public static float SfxScale { get { return Instance == null ? 1f : instance.sfxVolume; } }

    public int CurrentTrackIndex { get { return currentTrack; } }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSettings();
        Init();
    }

    void Start()
    {
        if (playOnStart) PlayTheme();
    }

    void Update()
    {
        // 流式音频初始加载或切换后偶尔会停住，这里保证主题曲持续循环
        if (playOnStart && initialized && themeSource != null && themeSource.clip != null && !themeSource.isPlaying)
            themeSource.Play();
    }

    void Init()
    {
        if (initialized) return;
        initialized = true;

        themeSource = GetComponent<AudioSource>();
        if (themeSource == null) themeSource = gameObject.AddComponent<AudioSource>();
        themeSource.playOnAwake = false;
        themeSource.loop = true;
        themeSource.spatialBlend = 0f;
        themeSource.priority = 0;

        CollectAmbientSources();
        ApplyVolumes(false);
    }

    void CollectAmbientSources()
    {
        ambientBase.Clear();
        GameObject bed = GameObject.Find("**Ambient_Bed**");
        if (bed != null)
        {
            foreach (AudioSource src in bed.GetComponentsInChildren<AudioSource>(true))
                if (!ambientBase.ContainsKey(src)) ambientBase[src] = src.volume;
        }

        // 疗愈点的空间自然音也归入「环境音」分组
        HealingPoint[] points = FindObjectsOfType<HealingPoint>(true);
        foreach (HealingPoint hp in points)
        {
            AudioSource src = hp.source != null ? hp.source : hp.GetComponent<AudioSource>();
            if (src != null && !ambientBase.ContainsKey(src))
                ambientBase[src] = hp.volume;
        }
    }

    public void ApplyVolumes() { ApplyVolumes(true); }

    void ApplyVolumes(bool save)
    {
        if (!initialized) Init();
        AudioListener.volume = Mathf.Clamp01(masterVolume);

        if (themeSource != null && themeTracks != null && currentTrack >= 0 && currentTrack < themeTracks.Length)
        {
            AudioClip clip = themeTracks[currentTrack];
            if (clip != null)
            {
                if (themeSource.clip != clip) themeSource.clip = clip;
                themeSource.volume = themeBaseVolume * Mathf.Clamp01(musicVolume);
            }
        }

        foreach (KeyValuePair<AudioSource, float> kv in ambientBase)
            if (kv.Key != null) kv.Key.volume = kv.Value * Mathf.Clamp01(ambientVolume);

        if (save) SaveSettings();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        AudioListener.volume = masterVolume;
        SaveSettings();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        if (themeSource != null) themeSource.volume = themeBaseVolume * musicVolume;
        SaveSettings();
    }

    public void SetAmbientVolume(float value)
    {
        ambientVolume = Mathf.Clamp01(value);
        foreach (KeyValuePair<AudioSource, float> kv in ambientBase)
            if (kv.Key != null) kv.Key.volume = kv.Value * ambientVolume;
        SaveSettings();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        SaveSettings();
    }

    public void SetThemeTrack(int index)
    {
        if (themeTracks == null || themeTracks.Length == 0) return;
        currentTrack = ((index % themeTracks.Length) + themeTracks.Length) % themeTracks.Length;
        ApplyVolumes(true);
        if (themeSource != null && themeTracks[currentTrack] != null)
        {
            bool wasPlaying = themeSource.isPlaying;
            themeSource.Stop();
            themeSource.time = 0f;
            themeSource.clip = themeTracks[currentTrack];
            if (wasPlaying || playOnStart) themeSource.Play();
        }
    }

    public void PlayTheme()
    {
        if (!initialized) Init();
        if (themeSource == null) return;
        if (themeTracks != null && currentTrack >= 0 && currentTrack < themeTracks.Length &&
            themeTracks[currentTrack] != null && themeSource.clip != themeTracks[currentTrack])
        {
            themeSource.clip = themeTracks[currentTrack];
        }
        if (themeSource.clip == null) return;
        if (!themeSource.isPlaying)
        {
            themeSource.Stop();
            themeSource.time = 0f;
            themeSource.Play();
        }
    }

    void LoadSettings()
    {
        masterVolume = PlayerPrefs.GetFloat(Prefix + "Master", masterVolume);
        musicVolume = PlayerPrefs.GetFloat(Prefix + "Music", musicVolume);
        ambientVolume = PlayerPrefs.GetFloat(Prefix + "Ambient", ambientVolume);
        sfxVolume = PlayerPrefs.GetFloat(Prefix + "Sfx", sfxVolume);
        currentTrack = PlayerPrefs.GetInt(Prefix + "Track", defaultTrackIndex);
    }

    void SaveSettings()
    {
        PlayerPrefs.SetFloat(Prefix + "Master", masterVolume);
        PlayerPrefs.SetFloat(Prefix + "Music", musicVolume);
        PlayerPrefs.SetFloat(Prefix + "Ambient", ambientVolume);
        PlayerPrefs.SetFloat(Prefix + "Sfx", sfxVolume);
        PlayerPrefs.SetInt(Prefix + "Track", currentTrack);
        PlayerPrefs.Save();
    }
}
