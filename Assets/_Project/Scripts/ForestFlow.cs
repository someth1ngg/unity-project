using System.Collections;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 体验流程：黑场淡入 -> 开场引导 -> 按 Enter 开始 -> ESC 暂停 / 继续 / 退出。
/// 挂在 Flow_Canvas 上，由 ForestFlowSetup 自动接线。
/// </summary>
public class ForestFlow : MonoBehaviour
{
    [Header("引用")]
    public CanvasGroup black;
    public CanvasGroup intro;
    public CanvasGroup pause;
    public TMP_Text hint;

    [Header("暂停界面 · 音量设置")]
    public UnityEngine.UI.Slider sliderMaster;
    public UnityEngine.UI.Slider sliderMusic;
    public UnityEngine.UI.Slider sliderAmbient;
    public UnityEngine.UI.Slider sliderSfx;
    public TMP_Text labelMaster;
    public TMP_Text labelMusic;
    public TMP_Text labelAmbient;
    public TMP_Text labelSfx;
    public UnityEngine.UI.Button[] trackButtons;

    [Header("节奏")]
    public float blackFadeIn = 1.2f;
    public float introFadeIn = 0.6f;
    public float panelFade = 0.25f;

    [Header("按键（避开 Unity 编辑器的 ESC 停止播放）")]
    public KeyCode pauseKey = KeyCode.P;

    [Header("开场界面按钮")]
    public UnityEngine.UI.Button buttonStart;

    [Header("暂停界面按钮")]
    public UnityEngine.UI.Button buttonResume;
    public UnityEngine.UI.Button buttonQuit;

    bool started;
    bool paused;
    float hintBaseAlpha = 1f;

    void Start()
    {
        if (hint != null) hintBaseAlpha = hint.alpha;

        SetAlpha(black, 1f);
        SetAlpha(intro, 0f);
        SetAlpha(pause, 0f);
        SetInteractable(intro, true);
        SetInteractable(pause, false);

        SetupAudioControls();

        // 引导阶段冻结场景：Device Simulator 的移动靠 deltaTime，timeScale = 0 时走不动
        Time.timeScale = 0f;

        StartCoroutine(IntroRoutine());
    }

    void SetupAudioControls()
    {
        GameAudioManager audio = GameAudioManager.Instance;
        audio.ApplyVolumes();
        audio.PlayTheme();

        BindSlider(sliderMaster, labelMaster, audio.masterVolume,
            delegate (float v) { GameAudioManager.Instance.SetMasterVolume(v); });
        BindSlider(sliderMusic, labelMusic, audio.musicVolume,
            delegate (float v) { GameAudioManager.Instance.SetMusicVolume(v); });
        BindSlider(sliderAmbient, labelAmbient, audio.ambientVolume,
            delegate (float v) { GameAudioManager.Instance.SetAmbientVolume(v); });
        BindSlider(sliderSfx, labelSfx, audio.sfxVolume,
            delegate (float v) { GameAudioManager.Instance.SetSfxVolume(v); });

        if (buttonStart != null)
            buttonStart.onClick.AddListener(delegate () { if (!started) StartCoroutine(StartWalk()); });
        if (buttonResume != null)
            buttonResume.onClick.AddListener(delegate () { if (paused) TogglePause(); });
        if (buttonQuit != null)
            buttonQuit.onClick.AddListener(delegate () { Quit(); });

        if (trackButtons != null && audio.themeTracks != null && audio.themeTracks.Length > 0)
        {
            for (int i = 0; i < trackButtons.Length; i++)
            {
                UnityEngine.UI.Button btn = trackButtons[i];
                if (btn == null) continue;
                if (i >= audio.themeTracks.Length)
                {
                    btn.gameObject.SetActive(false);
                    continue;
                }
                btn.gameObject.SetActive(true);
                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null && audio.themeTracks[i] != null)
                    label.text = audio.themeTracks[i].name;
                int idx = i;
                btn.onClick.AddListener(delegate () { SelectTrack(idx); });
            }
            RefreshTrackButtons();
        }
    }

    public void SelectTrack(int index)
    {
        GameAudioManager.Instance.SetThemeTrack(index);
        RefreshTrackButtons();
    }

    void RefreshTrackButtons()
    {
        if (trackButtons == null) return;
        int current = GameAudioManager.Instance.CurrentTrackIndex;
        for (int i = 0; i < trackButtons.Length; i++)
        {
            if (trackButtons[i] == null) continue;
            UnityEngine.UI.Image bg = trackButtons[i].GetComponent<UnityEngine.UI.Image>();
            if (bg != null)
                bg.color = i == current ? new Color32(0x4E, 0x8E, 0x63, 255) : new Color32(0x24, 0x35, 0x2A, 255);
        }
    }

    static void BindSlider(UnityEngine.UI.Slider slider, TMP_Text label, float initial,
        UnityEngine.Events.UnityAction<float> onChange)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(initial);
        slider.onValueChanged.AddListener(onChange);
        if (label != null) label.text = FormatPercent(initial);
        slider.onValueChanged.AddListener(delegate (float v)
        {
            if (label != null) label.text = FormatPercent(v);
        });
    }

    static string FormatPercent(float v)
    {
        return Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";
    }

    IEnumerator IntroRoutine()
    {
        yield return Fade(black, 1f, 0f, blackFadeIn);
        yield return Fade(intro, 0f, 1f, introFadeIn);
    }

    void Update()
    {
        if (!started)
        {
            BlinkHint();
            if (ConfirmPressed() || PausePressed()) StartCoroutine(StartWalk());
            return;
        }

        if (PausePressed()) TogglePause();

        if (paused && QuitPressed()) Quit();
    }

    IEnumerator StartWalk()
    {
        started = true;
        SetInteractable(intro, false);
        yield return Fade(intro, 1f, 0f, panelFade);
        Time.timeScale = 1f;
    }

    void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        SetInteractable(pause, paused);
        StartCoroutine(Fade(pause, paused ? 0f : 1f, paused ? 1f : 0f, panelFade));
    }

    static void SetInteractable(CanvasGroup group, bool value)
    {
        if (group == null) return;
        group.interactable = value;
        group.blocksRaycasts = value;
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BlinkHint()
    {
        if (hint == null) return;
        float t = Mathf.PingPong(Time.unscaledTime * 0.8f, 1f);
        hint.alpha = Mathf.Lerp(hintBaseAlpha * 0.35f, hintBaseAlpha, t);
    }

    IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;

        group.alpha = from;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        group.alpha = to;
    }

    static void SetAlpha(CanvasGroup group, float a)
    {
        if (group == null) return;
        group.alpha = a;
    }

    static bool ConfirmPressed()
    {
        bool pressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            pressed = true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            pressed = true;
#endif

        return pressed;
    }

    bool PausePressed()
    {
        bool pressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(pauseKey)) pressed = true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (pauseKey == KeyCode.P && Keyboard.current.pKey.wasPressedThisFrame) pressed = true;
            else if (pauseKey == KeyCode.M && Keyboard.current.mKey.wasPressedThisFrame) pressed = true;
            else if (pauseKey == KeyCode.Tab && Keyboard.current.tabKey.wasPressedThisFrame) pressed = true;
            else if (pauseKey == KeyCode.Escape && Keyboard.current.escapeKey.wasPressedThisFrame) pressed = true;
        }
#endif

        return pressed;
    }

    static bool QuitPressed()
    {
        bool pressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Q)) pressed = true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            pressed = true;
#endif

        return pressed;
    }
}
