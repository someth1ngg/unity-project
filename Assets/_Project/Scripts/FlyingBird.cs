using UnityEngine;

namespace ForestDecor
{
    /// <summary>
    /// Circling flight animation for the low-poly birds above the forest scene.
    /// Flaps both wings while cruising along an elliptical path and banking into turns.
    /// Uses [ExecuteAlways] so the birds fly in both edit mode and play mode.
    /// </summary>
    [ExecuteAlways]
    public class FlyingBird : MonoBehaviour
    {
        [Header("Flight path")]
        public Vector3 orbitCenter = Vector3.zero;
        public float orbitRadius = 18f;
        public float ellipseRatio = 0.85f;
        public float orbitSpeed = 0.14f;
        public float phase = 0f;
        public float altitude = 11f;
        public float bobAmplitude = 0.55f;
        public float bobSpeed = 0.7f;
        public float bankAngle = 16f;

        [Header("Wing flapping")]
        public float flapFrequency = 5.2f;
        public float flapAmplitude = 32f;

        private Transform leftWing;
        private Transform rightWing;

        private void Awake()
        {
            CacheWings();
        }

        private void OnEnable()
        {
            CacheWings();
        }

        private void CacheWings()
        {
            leftWing = transform.Find("Wing_L");
            rightWing = transform.Find("Wing_R");
        }

        public void Update()
        {
            if (leftWing == null || rightWing == null) CacheWings();

            float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            float angle = t * orbitSpeed + phase;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);

            transform.position = new Vector3(
                orbitCenter.x + cosA * orbitRadius,
                altitude + Mathf.Sin(t * bobSpeed + phase * 2.3f) * bobAmplitude,
                orbitCenter.z + sinA * orbitRadius * ellipseRatio
            );

            float dirSign = orbitSpeed >= 0f ? 1f : -1f;
            Vector3 tangent = new Vector3(
                -sinA * orbitRadius,
                0f,
                cosA * orbitRadius * ellipseRatio
            ) * dirSign;

            if (tangent.sqrMagnitude > 0.00001f)
            {
                Quaternion heading = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                transform.rotation = heading * Quaternion.Euler(0f, 0f, -bankAngle * dirSign);
            }

            float flap = Mathf.Sin(t * flapFrequency + phase) * flapAmplitude;
            if (leftWing != null)
                leftWing.localRotation = Quaternion.Euler(0f, Mathf.Abs(flap) * 0.08f, -flap);
            if (rightWing != null)
                rightWing.localRotation = Quaternion.Euler(0f, -Mathf.Abs(flap) * 0.08f, flap);
        }
    }
}
