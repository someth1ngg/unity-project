using System.Collections.Generic;
using UnityEngine;

namespace PCVRController
{
    /// <summary>
    /// 在玩家出生点前方的路边生成一组可拿起、可扔出的石头。
    /// 挂由 PC VR Controller Rig 预制体自动携带；优先使用 Pure Poly 原场景的低模石头预制体，
    /// 若预制体缺失则退化为内置几何石头。不修改任何原有场景环境对象。
    /// </summary>
    [DisallowMultipleComponent]
    public class PCVRStoneSpawner : MonoBehaviour
    {
        [Header("路边石头")]
        public GameObject[] stonePrefabs;
        public int pairsAlongRoad = 5;
        public float startDistance = 2.0f;
        public float distanceStep = 1.2f;
        public float roadHalfWidth = 1.5f;
        public float minStoneSize = 0.26f;
        public float maxStoneSize = 0.40f;

        [Header("石头交互音效（可选）")]
        public AudioClip grabClip;
        public AudioClip throwClip;
        public AudioClip impactClip;
        [Range(0f, 1f)] public float soundVolume = 0.25f;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private Material fallbackMaterial;

        private void Start()
        {
            SpawnAlongRoad();
        }

        private void OnDestroy()
        {
            if (fallbackMaterial != null) Destroy(fallbackMaterial);
        }

        private void SpawnAlongRoad()
        {
            Vector3 origin = transform.position;
            Vector3 forward = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.right;

            // 第一步：先探测全部落点，避免射线打到刚生成的石头
            List<Vector3> spots = new List<Vector3>();
            List<float> sizes = new List<float>();
            for (int i = 0; i < pairsAlongRoad; i++)
            {
                float dist = startDistance + i * distanceStep;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 flat = origin
                        + forward * (dist + Random.Range(-0.25f, 0.25f))
                        + right * (side * (roadHalfWidth + Random.Range(-0.2f, 0.45f)));
                    float size = Random.Range(minStoneSize, maxStoneSize);
                    Vector3 probe = new Vector3(flat.x, origin.y + 10f, flat.z);
                    RaycastHit hit;
                    Vector3 pos;
                    if (Physics.Raycast(probe, Vector3.down, out hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                        pos = hit.point + Vector3.up * (size * 0.42f);
                    else
                        pos = origin + Vector3.up * (size * 0.42f);
                    spots.Add(pos);
                    sizes.Add(size);
                }
            }

            // 第二步：实例化石头并挂上可抓取组件
            for (int i = 0; i < spots.Count; i++)
            {
                GameObject prefab = PickPrefab();
                GameObject stone;
                if (prefab != null)
                {
                    stone = Instantiate(prefab, spots[i], Quaternion.Euler(
                        Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f)));
                    NormalizeSize(stone, sizes[i]);
                }
                else
                {
                    stone = CreateFallbackStone(sizes[i]);
                    stone.transform.position = spots[i];
                    stone.transform.rotation = Quaternion.Euler(
                        Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
                }

                stone.name = "VR Grabbable Stone " + (i + 1);
                ConfigurePhysics(stone);
                spawned.Add(stone);
            }

            Debug.Log("[PCVRController] 已在路边生成 " + spawned.Count + " 块可拿起/扔出的石头。");
        }

        private GameObject PickPrefab()
        {
            if (stonePrefabs == null || stonePrefabs.Length == 0) return null;
            List<GameObject> valid = new List<GameObject>();
            for (int i = 0; i < stonePrefabs.Length; i++)
                if (stonePrefabs[i] != null) valid.Add(stonePrefabs[i]);
            if (valid.Count == 0) return null;
            return valid[Random.Range(0, valid.Count)];
        }

        private static void NormalizeSize(GameObject stone, float targetSize)
        {
            Bounds bounds = new Bounds(stone.transform.position, Vector3.zero);
            bool hasBounds = false;
            Renderer[] renderers = stone.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!hasBounds) { bounds = renderers[i].bounds; hasBounds = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            if (!hasBounds) return;
            float maxExtent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (maxExtent <= 0.0001f) return;
            float factor = targetSize / maxExtent;
            stone.transform.localScale *= factor;
        }

        private GameObject CreateFallbackStone(float size)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(size, size * 0.78f, size * 0.9f);
            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f;
            if (fallbackMaterial == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null) fallbackMaterial = new Material(shader);
                if (fallbackMaterial != null && fallbackMaterial.HasProperty("_Color"))
                    fallbackMaterial.color = new Color(0.45f, 0.46f, 0.44f);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && fallbackMaterial != null) r.sharedMaterial = fallbackMaterial;
            return go;
        }

        private void ConfigurePhysics(GameObject stone)
        {
            // 非凸 MeshCollider 不能配合动态 Rigidbody，统一转为凸包
            MeshCollider meshCol = stone.GetComponentInChildren<MeshCollider>();
            if (meshCol != null) meshCol.convex = true;

            Rigidbody rb = stone.GetComponent<Rigidbody>();
            if (rb == null) rb = stone.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.drag = 0.15f;
            rb.angularDrag = 0.4f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            PCVRGrabbable grabbable = stone.GetComponent<PCVRGrabbable>();
            if (grabbable == null) grabbable = stone.AddComponent<PCVRGrabbable>();
            grabbable.grabClip = grabClip;
            grabbable.throwClip = throwClip;
            grabbable.impactClip = impactClip;
            grabbable.soundVolume = soundVolume;
        }
    }
}
