using UnityEngine;

namespace ForestDecor
{
    /// <summary>
    /// Lightweight idle animation for a perched low-poly bird.
    /// Runs only in Play mode; has no effect on the saved editor scene.
    /// </summary>
    public class LowPolyBird : MonoBehaviour
    {
        [Header("Animated parts")]
        public Transform bodyPivot;
        public Transform leftWing;
        public Transform rightWing;
        public Transform headPivot;

        [Header("Idle motion")]
        public float phase = 0f;
        public float bobAmplitude = 0.012f;
        public float bobSpeed = 1.8f;
        public float wingFlutterDegrees = 14f;
        public float wingFlutterSpeed = 2.4f;
        public float headTurnDegrees = 18f;
        public float headTurnSpeed = 0.8f;

        private Vector3 baseBodyPos;
        private Quaternion baseLeftWingRot;
        private Quaternion baseRightWingRot;
        private Quaternion baseHeadRot;
        private bool captured;

        private void Start()
        {
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (captured) return;
            if (bodyPivot != null) baseBodyPos = bodyPivot.localPosition;
            if (leftWing != null) baseLeftWingRot = leftWing.localRotation;
            if (rightWing != null) baseRightWingRot = rightWing.localRotation;
            if (headPivot != null) baseHeadRot = headPivot.localRotation;
            captured = true;
        }

        private void Update()
        {
            CaptureBase();
            float t = Time.time + phase;

            if (bodyPivot != null)
            {
                Vector3 p = baseBodyPos;
                p.y += Mathf.Sin(t * bobSpeed) * bobAmplitude;
                bodyPivot.localPosition = p;
            }

            float wing = Mathf.Sin(t * wingFlutterSpeed) * wingFlutterDegrees;
            if (leftWing != null)
                leftWing.localRotation = baseLeftWingRot * Quaternion.Euler(0f, 0f, wing);
            if (rightWing != null)
                rightWing.localRotation = baseRightWingRot * Quaternion.Euler(0f, 0f, -wing);

            if (headPivot != null)
                headPivot.localRotation = baseHeadRot * Quaternion.Euler(0f, Mathf.Sin(t * headTurnSpeed) * headTurnDegrees, 0f);
        }
    }
}
