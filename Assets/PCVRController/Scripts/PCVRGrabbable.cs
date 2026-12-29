using UnityEngine;

namespace PCVRController
{
    /// <summary>
    /// 可被电脑端 VR 射线抓取并抛出的物体。
    /// 由 PCVRControllerRig 在鼠标按下时调用 Grab，松开时调用 Release。
    /// 物体需带 Rigidbody 与 Collider；抓取期间关闭重力并跟随手柄，松开时按手柄移动速度抛出。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class PCVRGrabbable : MonoBehaviour
    {
        [Header("抛掷参数")]
        public float throwMultiplier = 1.8f;
        public float maxThrowSpeed = 16f;
        public float followSharpness = 0.55f;
        public float spinOnThrow = 3f;

        [Header("握持位置")]
        public Vector3 holdLocalOffset = new Vector3(0f, -0.02f, 0.22f);

        [Header("音效（可选）")]
        public AudioClip grabClip;
        public AudioClip throwClip;
        public AudioClip impactClip;
        [Range(0f, 1f)] public float soundVolume = 0.25f;
        public float minImpactSpeed = 1.5f;

        private Rigidbody rb;
        private Transform holdAnchor;
        private bool grabbed;
        private Vector3 lastAnchorPos;
        private Vector3 smoothVelocity;
        private float lastImpactTime = -10f;

        public bool IsGrabbed { get { return grabbed; } }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        public void Grab(Transform anchor)
        {
            if (grabbed || anchor == null) return;
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null) return;

            holdAnchor = anchor;
            grabbed = true;
            lastAnchorPos = anchor.position;
            smoothVelocity = Vector3.zero;

            rb.isKinematic = true;
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (grabClip != null)
                AudioSource.PlayClipAtPoint(grabClip, transform.position, soundVolume * 0.6f * GameAudioManager.SfxScale);
        }

        public void Release()
        {
            if (!grabbed) return;
            grabbed = false;

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                Vector3 throwVel = Vector3.ClampMagnitude(smoothVelocity * throwMultiplier, maxThrowSpeed);
                rb.velocity = throwVel;
                rb.angularVelocity = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f)) * spinOnThrow;

                if (throwClip != null && throwVel.magnitude > 1f)
                    AudioSource.PlayClipAtPoint(throwClip, transform.position, soundVolume * 0.8f * GameAudioManager.SfxScale);
            }

            holdAnchor = null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (grabbed || impactClip == null || collision == null) return;
            if (Time.time - lastImpactTime < 0.12f) return;
            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;

            lastImpactTime = Time.time;
            float volume = soundVolume * Mathf.Clamp01(collision.relativeVelocity.magnitude / 8f) * GameAudioManager.SfxScale;
            AudioSource.PlayClipAtPoint(impactClip, transform.position, volume);
        }

        private void FixedUpdate()
        {
            if (!grabbed || holdAnchor == null || rb == null) return;

            float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f);
            Vector3 anchorPos = holdAnchor.position;
            Vector3 frameVel = (anchorPos - lastAnchorPos) / dt;
            smoothVelocity = Vector3.Lerp(smoothVelocity, frameVel, 0.45f);
            lastAnchorPos = anchorPos;

            Vector3 targetPos = holdAnchor.TransformPoint(holdLocalOffset);
            Quaternion targetRot = holdAnchor.rotation;
            rb.MovePosition(Vector3.Lerp(rb.position, targetPos, followSharpness));
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, followSharpness * 0.6f));
        }

        private void OnDisable()
        {
            if (grabbed) Release();
        }
    }
}
