using UnityEngine;

namespace ForestDecor
{
    /// <summary>
    /// Swimming animation for the koi fish below the water surface.
    /// Drives the vertex-shader body wave via a MaterialPropertyBlock (so each fish
    /// has its own phase without duplicating materials), plus elliptical cruising,
    /// gentle bobbing and tail-fin motion. Uses [ExecuteAlways] so fish swim in
    /// both edit mode and play mode.
    /// </summary>
    [ExecuteAlways]
    public class SwimmingFish : MonoBehaviour
    {
        [Header("Path (local space of the water surface)")]
        public Vector3 orbitCenter = Vector3.zero;
        public float orbitRadius = 1.2f;
        public float ellipseRatio = 0.75f;
        public float orbitSpeed = 0.35f;
        public float phase = 0f;
        public float depthBelowSurface = 0.20f;
        public float bobAmplitude = 0.025f;
        public float bobSpeed = 1.4f;

        [Header("Swim motion")]
        public float tailFrequency = 7.0f;
        public float tailAmplitude = 12f;

        private Transform tail;
        private Renderer[] renderers;
        private MaterialPropertyBlock mpb;

        private void Awake() { Cache(); }
        private void OnEnable() { Cache(); }

        private void Cache()
        {
            tail = transform.Find("Tail");
            renderers = GetComponentsInChildren<Renderer>(true);
            mpb = new MaterialPropertyBlock();
        }

        public void Update()
        {
            if (renderers == null || renderers.Length == 0) Cache();

            float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            float angle = t * orbitSpeed + phase;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);

            float x = orbitCenter.x + cosA * orbitRadius;
            float z = orbitCenter.z + sinA * orbitRadius * ellipseRatio;
            float y = orbitCenter.y - depthBelowSurface +
                      Mathf.Sin(t * bobSpeed + phase * 1.7f) * bobAmplitude;
            transform.localPosition = new Vector3(x, y, z);

            float dirSign = orbitSpeed >= 0f ? 1f : -1f;
            Vector3 tangent = new Vector3(
                -sinA * orbitRadius,
                0f,
                cosA * orbitRadius * ellipseRatio
            ) * dirSign;

            float wag = Mathf.Sin(t * tailFrequency + phase);

            if (tangent.sqrMagnitude > 0.00001f)
            {
                Quaternion heading = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                transform.localRotation = heading * Quaternion.Euler(0f, wag * 3f, 0f);
            }

            if (tail == null) tail = transform.Find("Tail");
            if (tail != null)
                tail.localRotation = Quaternion.Euler(0f, wag * tailAmplitude, 0f);

            if (renderers != null && mpb != null)
            {
                mpb.SetFloat("_SwimTime", t);
                mpb.SetFloat("_SwimPhase", phase);
                mpb.SetFloat("_SwimFreq", tailFrequency);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].SetPropertyBlock(mpb);
                }
            }
        }
    }
}
