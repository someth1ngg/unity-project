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

    [Header("节奏")]
    public float blackFadeIn = 1.2f;
    public float introFadeIn = 0.6f;
    public float panelFade = 0.25f;

    bool started;
    bool paused;
    float hintBaseAlpha = 1f;

    void Start()
    {
        if (hint != null) hintBaseAlpha = hint.alpha;

        SetAlpha(black, 1f);
        SetAlpha(intro, 0f);
        SetAlpha(pause, 0f);

        // 引导阶段冻结场景：Device Simulator 的移动靠 deltaTime，timeScale = 0 时走不动
        Time.timeScale = 0f;

        StartCoroutine(IntroRoutine());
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
            if (ConfirmPressed()) StartCoroutine(StartWalk());
            return;
        }

        if (EscapePressed()) TogglePause();

        if (paused && QuitPressed()) Quit();
    }

    IEnumerator StartWalk()
    {
        started = true;
        yield return Fade(intro, 1f, 0f, panelFade);
        Time.timeScale = 1f;
    }

    void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        StartCoroutine(Fade(pause, paused ? 0f : 1f, paused ? 1f : 0f, panelFade));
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
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0))
            pressed = true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            pressed = true;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            pressed = true;
#endif

        return pressed;
    }

    static bool EscapePressed()
    {
        bool pressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) pressed = true;
#endif

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            pressed = true;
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
