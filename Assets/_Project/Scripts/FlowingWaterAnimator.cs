using UnityEngine;

/// <summary>
/// Drives the _FlowTime property of the flowing water shader so the ripples keep
/// moving both in Play mode and in the Unity Editor scene view.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class FlowingWaterAnimator : MonoBehaviour
{
    [Tooltip("Multiplier for the water animation time.")]
    [SerializeField] private float timeScale = 1f;

    private static readonly int FlowTimeId = Shader.PropertyToID("_FlowTime");
    private MaterialPropertyBlock _mpb;

    private void OnEnable()
    {
        _mpb = new MaterialPropertyBlock();
        Apply();
    }

    private void Update()
    {
        Apply();
    }

    private void Apply()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        float t = Time.time;
#if UNITY_EDITOR
        if (!Application.isPlaying)
            t = (float)UnityEditor.EditorApplication.timeSinceStartup;
#endif
        _mpb.Clear();
        _mpb.SetFloat(FlowTimeId, t * timeScale);
        renderer.SetPropertyBlock(_mpb);
    }
}
