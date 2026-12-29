using UnityEngine;

namespace ForestDecor
{
    /// <summary>
    /// Shows an extra floating warning when the player approaches a map-boundary sign.
    /// </summary>
    public class BoundaryWarningSign : MonoBehaviour
    {
        [Tooltip("Optional prompt object shown when the player is close to this sign.")]
        public GameObject proximityPrompt;

        [Tooltip("Distance at which the proximity prompt becomes visible.")]
        public float triggerRadius = 3.2f;

        private void Update()
        {
            if (proximityPrompt == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            bool near = Vector3.Distance(cam.transform.position, transform.position) <= triggerRadius;
            if (proximityPrompt.activeSelf != near)
                proximityPrompt.SetActive(near);
        }
    }
}
