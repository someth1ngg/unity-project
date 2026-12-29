using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 治愈短句 UI：淡入 -> 逐字显示 -> 停留 -> 淡出。
/// 场景里只放一个，挂在文字面板（Panel_Bubble）上。
/// </summary>
public class HealingTextUI : MonoBehaviour
{
    public static HealingTextUI Instance { get; private set; }

    [Header("引用（Inspector 里拖）")]
    public CanvasGroup group;   // 面板上的 CanvasGroup
    public TMP_Text label;      // 面板里的文字组件
    public RectTransform panel; // 面板本身的 RectTransform

    [Header("节奏（秒）")]
    public float fadeInTime = 0.35f;
    public float charInterval = 0.04f;
    public float holdTime = 2.5f;
    public float fadeOutTime = 0.9f;
    public float riseDistance = 14f;

    Coroutine routine;
    string currentKey;
    Vector2 basePos;

    void Awake()
    {
        Instance = this;

        if (panel != null) basePos = panel.anchoredPosition;

        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    /// <param name="key">点位唯一 ID，同一点位不会重复刷新</param>
    public void Show(string key, string content)
    {
        if (currentKey == key) return;

        currentKey = key;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Play(key, content));
    }

    void SetText(string value)
    {
        if (label == null) return;
        label.text = value;
        // 逐字显示时强制同步生成字形，避免动态字体补字延迟导致漏字/空白
        label.ForceMeshUpdate(true, true);
    }

    IEnumerator Play(string key, string content)
    {
        SetText("");

        // 1. 淡入（同时轻微上浮）
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeInTime);
            if (group != null) group.alpha = k;
            if (panel != null) panel.anchoredPosition = basePos - Vector2.up * (riseDistance * (1f - k));
            yield return null;
        }
        if (group != null) group.alpha = 1f;
        if (panel != null) panel.anchoredPosition = basePos;

        // 2. 逐字显示
        for (int i = 1; i <= content.Length; i++)
        {
            SetText(content.Substring(0, i));
            yield return new WaitForSeconds(charInterval);
        }

        // 3. 停留
        yield return new WaitForSeconds(holdTime);

        // 4. 淡出
        t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            if (group != null) group.alpha = 1f - Mathf.Clamp01(t / fadeOutTime);
            yield return null;
        }

        if (group != null) group.alpha = 0f;
        SetText("");
        if (currentKey == key) currentKey = null;
        routine = null;
    }
}
