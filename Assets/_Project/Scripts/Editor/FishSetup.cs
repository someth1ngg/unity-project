using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestDecor.Editor
{
    /// <summary>
    /// Populates both lakes in Demo_01 with realistic koi/carp fish that swim safely
    /// below the flowing water surface. Fish meshes are smooth-shaded with scale
    /// texture, back-to-belly colour gradient, fins and detailed eyes; body undulation
    /// is driven by the RealisticFish shader via SwimmingFish.
    /// Candidate swim positions are validated against the water mesh silhouette and
    /// scene colliders (rocks, shoreline) so fish never leave the water or clip stone.
    /// Menu: Tools -> Forest Decor -> Add Swimming Fish
    /// </summary>
    [InitializeOnLoad]
    public static class FishSetup
    {
        private const string PrefsKey = "ForestDecor.SwimmingFish.Demo01.v5";
        private const string TargetScene = "Demo_01";
        private const string RootName = "SwimmingFish_Generated";
        private const string FloorObjectName = "WaterSinkFloor";
        private const int FishPerLake = 6;

        private const float SampleStep = 0.30f;
        private const float MinEdgeClearance = 0.75f;
        private const float BodyCheckRadius = 0.60f;
        private const float PathCheckRadius = 0.48f;

        private const string MeshDir = "Assets/_Project/Meshes/Fish";
        private const string MatDir = "Assets/_Project/Materials/Fish";
        private const string TexDir = "Assets/_Project/Textures";

        private static readonly Color[] BackColors = new Color[]
        {
            new Color(0.96f, 0.30f, 0.10f), // orange koi
            new Color(0.98f, 0.62f, 0.12f), // golden koi
            new Color(0.92f, 0.16f, 0.12f), // red kohaku
            new Color(0.40f, 0.50f, 0.55f), // silver carp
            new Color(0.78f, 0.38f, 0.15f), // amber
            new Color(0.22f, 0.24f, 0.28f)  // dark sumi
        };
        private static readonly Color[] BellyColors = new Color[]
        {
            new Color(0.99f, 0.94f, 0.86f),
            new Color(1.00f, 0.92f, 0.66f),
            new Color(0.99f, 0.97f, 0.95f),
            new Color(0.90f, 0.93f, 0.94f),
            new Color(0.97f, 0.87f, 0.68f),
            new Color(0.92f, 0.72f, 0.32f)
        };

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "fish_setup_result.txt");

        private struct Tri2D { public Vector2 A, B, C; }
        private struct Edge2D { public Vector2 A, B; }
        private struct SafeSpot { public Vector3 Pos; public float Clearance; }

        private sealed class WaterShape
        {
            public List<Tri2D> Triangles = new List<Tri2D>();
            public List<Edge2D> Boundary = new List<Edge2D>();
            public Bounds Bounds;
        }

        static FishSetup()
        {
            EditorApplication.delayCall -= AutoApplyOnce;
            EditorApplication.delayCall += AutoApplyOnce;
        }

        private static void AutoApplyOnce()
        {
            if (EditorApplication.isPlaying || EditorPrefs.GetBool(PrefsKey, false)) return;
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene) return;

            EditorPrefs.SetBool(PrefsKey, true);
            try { Build(scene); }
            catch (Exception e)
            {
                WriteLog("ERROR: " + e);
                Debug.LogError("[SwimmingFish] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Add Swimming Fish")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[SwimmingFish] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[SwimmingFish] " + e); }
        }

        [MenuItem("Tools/Forest Decor/Remove Swimming Fish")]
        public static void MenuRemove()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            foreach (Transform root in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (root.name == RootName) UnityEngine.Object.DestroyImmediate(root.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SwimmingFish] Removed all generated fish.");
        }

        private static void Build(Scene scene)
        {
            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);
            EnsureFolder(TexDir);

            // Always rebuild the body mesh so winding/geometry fixes take effect.
            AssetDatabase.DeleteAsset(MeshDir + "/FishBody.asset");
            Texture2D scaleTex = EnsureScaleTexture(TexDir + "/FishScales.png");
            Mesh bodyMesh = EnsureMesh(MeshDir + "/FishBody.asset", CreateBodyMesh);
            Mesh finsMesh = EnsureMesh(MeshDir + "/FishFins.asset", CreateFinsMesh);
            Mesh tailMesh = EnsureMesh(MeshDir + "/FishTail.asset", CreateTailMesh);
            Mesh eyeMesh = EnsureMesh(MeshDir + "/FishEye.asset", CreateEyeMesh);

            Material[] bodyMats = new Material[BackColors.Length];
            Material[] finsMats = new Material[BackColors.Length];
            for (int i = 0; i < BackColors.Length; i++)
            {
                bodyMats[i] = EnsureFishMaterial(MatDir + "/FishBodyMat_" + i + ".asset",
                    BackColors[i], BellyColors[i], scaleTex, 0.42f, 0.085f);
                finsMats[i] = EnsureFishMaterial(MatDir + "/FishFinMat_" + i + ".asset",
                    Color.Lerp(BackColors[i], BellyColors[i], 0.45f),
                    Color.Lerp(BackColors[i], BellyColors[i], 0.75f),
                    scaleTex, 0.20f, 0.11f);
            }
            Material eyeRingMat = EnsureSimpleMaterial(MatDir + "/FishEyeRingMat.asset", new Color(0.88f, 0.72f, 0.28f));
            Material eyePupilMat = EnsureSimpleMaterial(MatDir + "/FishEyePupilMat.asset", new Color(0.04f, 0.04f, 0.05f));
            Material eyeGlintMat = EnsureSimpleMaterial(MatDir + "/FishEyeGlintMat.asset", new Color(1f, 1f, 1f));

            Physics.SyncTransforms();
            Collider[] hits = new Collider[32];

            List<string> lakes = new List<string>();
            int totalFish = 0;

            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                string n = r.gameObject.name;
                string matName = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                bool isWater = n.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               matName == "FlowingWater" || matName == "PP_Water";
                if (!isWater) continue;

                GameObject waterGo = r.gameObject;
                MeshFilter mf = waterGo.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Transform oldRoot = waterGo.transform.Find(RootName);
                if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

                GameObject root = new GameObject(RootName);
                root.transform.SetParent(waterGo.transform, false);
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;

                WaterShape shape = BuildWaterShape(mf.sharedMesh);
                List<SafeSpot> spots = CollectSafeSpots(waterGo, shape, hits);

                int seed = 20261228 + lakes.Count * 137;
                System.Random rng = new System.Random(seed);
                Shuffle(spots, rng);

                List<Vector3> chosen = new List<Vector3>();
                int placed = 0;

                foreach (SafeSpot spot in spots)
                {
                    if (placed >= FishPerLake) break;

                    bool tooClose = false;
                    foreach (Vector3 prev in chosen)
                    {
                        if (Vector2.Distance(new Vector2(prev.x, prev.z),
                            new Vector2(spot.Pos.x, spot.Pos.z)) < 1.55f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    float depth = 0.10f + (float)rng.NextDouble() * 0.14f;
                    float orbitRadius = FindSafeOrbitRadius(waterGo, shape, spot, depth, hits);
                    if (orbitRadius < 0.16f) continue;

                    float size = 0.68f + (float)rng.NextDouble() * 0.20f;
                    float ratio = 0.68f + (float)rng.NextDouble() * 0.26f;
                    float speed = (0.20f + (float)rng.NextDouble() * 0.22f) * (placed % 2 == 0 ? 1f : -1f);
                    float phase = (Mathf.PI * 2f * placed) / FishPerLake + (float)rng.NextDouble() * 0.45f;

                    GameObject fish = CreateFish(root.transform, "Fish_" + (placed + 1).ToString("00"),
                        bodyMesh, finsMesh, tailMesh, eyeMesh,
                        bodyMats[placed % bodyMats.Length], finsMats[placed % finsMats.Length],
                        eyeRingMat, eyePupilMat, eyeGlintMat, size);

                    SwimmingFish swim = fish.GetComponent<SwimmingFish>();
                    swim.orbitCenter = new Vector3(spot.Pos.x, 0f, spot.Pos.z);
                    swim.orbitRadius = orbitRadius;
                    swim.ellipseRatio = ratio;
                    swim.orbitSpeed = speed;
                    swim.phase = phase;
                    swim.depthBelowSurface = depth;
                    swim.bobAmplitude = 0.012f + (float)rng.NextDouble() * 0.015f;
                    swim.bobSpeed = 1.0f + (float)rng.NextDouble() * 0.8f;
                    swim.tailFrequency = 6.0f + (float)rng.NextDouble() * 3.0f;
                    swim.tailAmplitude = 8f + (float)rng.NextDouble() * 6f;
                    swim.Update();

                    chosen.Add(spot.Pos);
                    placed++;
                    totalFish++;
                }

                EditorUtility.SetDirty(waterGo);
                lakes.Add(n + " (safe=" + spots.Count + ", fish=" + placed + ")");
            }

            if (lakes.Count == 0)
            {
                WriteLog("ERROR: No water surfaces found in " + scene.name);
                Debug.LogError("[SwimmingFish] No water surfaces found.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Lakes: " + lakes.Count + " -> " + string.Join("; ", lakes) + "\n" +
                            "Fish placed: " + totalFish + "\n" +
                            "Style: realistic koi/carp, smooth body + scale texture + fins + eyes + shader body wave\n" +
                            "Safety: inside water mesh, >= " + MinEdgeClearance.ToString("F2") +
                            "m from shore, no rock/collider overlap, full orbit validated\n" +
                            "Depth below surface: 0.10 - 0.24 m\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[SwimmingFish] " + report);
        }

        // ---------------- Water silhouette & safety ----------------

        private static WaterShape BuildWaterShape(Mesh mesh)
        {
            WaterShape shape = new WaterShape();
            Vector3[] verts = mesh.vertices;
            int[] tris = mesh.triangles;
            shape.Bounds = mesh.bounds;

            Dictionary<string, int> edgeCounts = new Dictionary<string, int>();
            Dictionary<string, Edge2D> edgeLookup = new Dictionary<string, Edge2D>();

            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                Vector2 a = new Vector2(verts[tris[i]].x, verts[tris[i]].z);
                Vector2 b = new Vector2(verts[tris[i + 1]].x, verts[tris[i + 1]].z);
                Vector2 c = new Vector2(verts[tris[i + 2]].x, verts[tris[i + 2]].z);
                if (Mathf.Abs(Cross(b - a, c - a)) < 0.00001f) continue;
                shape.Triangles.Add(new Tri2D { A = a, B = b, C = c });

                RegisterEdge(edgeCounts, edgeLookup, a, b);
                RegisterEdge(edgeCounts, edgeLookup, b, c);
                RegisterEdge(edgeCounts, edgeLookup, c, a);
            }

            foreach (KeyValuePair<string, int> kv in edgeCounts)
            {
                if (kv.Value == 1) shape.Boundary.Add(edgeLookup[kv.Key]);
            }
            return shape;
        }

        private static void RegisterEdge(Dictionary<string, int> counts,
            Dictionary<string, Edge2D> lookup, Vector2 a, Vector2 b)
        {
            string ka = Quant(a), kb = Quant(b);
            string key = string.CompareOrdinal(ka, kb) <= 0 ? ka + "|" + kb : kb + "|" + ka;
            if (counts.ContainsKey(key)) counts[key]++;
            else { counts[key] = 1; lookup[key] = new Edge2D { A = a, B = b }; }
        }

        private static string Quant(Vector2 p)
        {
            return Mathf.RoundToInt(p.x * 100f) + "_" + Mathf.RoundToInt(p.y * 100f);
        }

        private static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

        private static bool IsInsideWater(WaterShape shape, Vector2 p)
        {
            foreach (Tri2D t in shape.Triangles)
            {
                float d1 = Cross(t.B - t.A, p - t.A);
                float d2 = Cross(t.C - t.B, p - t.B);
                float d3 = Cross(t.A - t.C, p - t.C);
                bool hasNeg = d1 < -0.0001f || d2 < -0.0001f || d3 < -0.0001f;
                bool hasPos = d1 > 0.0001f || d2 > 0.0001f || d3 > 0.0001f;
                if (!hasNeg || !hasPos) return true;
            }
            return false;
        }

        private static float DistanceToEdge(WaterShape shape, Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Edge2D e in shape.Boundary)
            {
                Vector2 ab = e.B - e.A;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.000001f ? Mathf.Clamp01(Vector2.Dot(p - e.A, ab) / lenSq) : 0f;
                float d = (p - (e.A + ab * t)).magnitude;
                if (d < best) best = d;
            }
            return best;
        }

        private static bool IsClearOfObstacles(GameObject waterGo, Vector3 localPos,
            float radius, Collider[] buffer)
        {
            Vector3 world = waterGo.transform.TransformPoint(localPos);
            int count = Physics.OverlapSphereNonAlloc(world, radius, buffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null) continue;
                string cn = c.gameObject.name;
                if (cn == FloorObjectName) continue;
                if (cn.IndexOf(RootName, StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (c.transform == waterGo.transform || c.transform.IsChildOf(waterGo.transform)) continue;
                return false;
            }
            return true;
        }

        private static List<SafeSpot> CollectSafeSpots(GameObject waterGo,
            WaterShape shape, Collider[] buffer)
        {
            List<SafeSpot> spots = new List<SafeSpot>();
            Bounds b = shape.Bounds;
            for (float x = b.min.x + SampleStep * 0.5f; x <= b.max.x; x += SampleStep)
            {
                for (float z = b.min.z + SampleStep * 0.5f; z <= b.max.z; z += SampleStep)
                {
                    Vector2 p = new Vector2(x, z);
                    if (!IsInsideWater(shape, p)) continue;
                    float clearance = DistanceToEdge(shape, p);
                    if (clearance < MinEdgeClearance) continue;

                    Vector3 local = new Vector3(x, -0.17f, z);
                    if (!IsClearOfObstacles(waterGo, local, BodyCheckRadius, buffer)) continue;
                    spots.Add(new SafeSpot { Pos = local, Clearance = clearance });
                }
            }
            return spots;
        }

        private static float FindSafeOrbitRadius(GameObject waterGo, WaterShape shape,
            SafeSpot spot, float depth, Collider[] buffer)
        {
            float maxR = Mathf.Min(0.85f, spot.Clearance - 0.55f);
            for (float r = maxR; r >= 0.16f; r *= 0.7f)
            {
                bool ok = true;
                for (int k = 0; k < 16; k++)
                {
                    float a = (Mathf.PI * 2f * k) / 16f;
                    Vector2 p = new Vector2(spot.Pos.x + Mathf.Cos(a) * r, spot.Pos.z + Mathf.Sin(a) * r);
                    if (!IsInsideWater(shape, p) || DistanceToEdge(shape, p) < 0.55f)
                    {
                        ok = false;
                        break;
                    }
                    Vector3 local = new Vector3(p.x, -depth, p.y);
                    if (!IsClearOfObstacles(waterGo, local, PathCheckRadius, buffer))
                    {
                        ok = false;
                        break;
                    }
                }
                if (ok) return r;
            }
            return 0f;
        }

        private static void Shuffle(List<SafeSpot> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                SafeSpot tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        // ---------------- Fish hierarchy ----------------

        private static GameObject CreateFish(Transform parent, string name,
            Mesh bodyMesh, Mesh finsMesh, Mesh tailMesh, Mesh eyeMesh,
            Material bodyMat, Material finMat,
            Material eyeRingMat, Material eyePupilMat, Material eyeGlintMat, float size)
        {
            GameObject fish = new GameObject(name);
            fish.transform.SetParent(parent, false);
            fish.transform.localScale = Vector3.one * size;

            AddPart(fish.transform, "Body", bodyMesh, bodyMat, Vector3.zero);
            AddPart(fish.transform, "Fins", finsMesh, finMat, Vector3.zero);

            GameObject tail = new GameObject("Tail");
            tail.transform.SetParent(fish.transform, false);
            tail.transform.localPosition = new Vector3(0f, 0f, -0.47f);
            AddPart(tail.transform, "TailFin", tailMesh, finMat, Vector3.zero);

            AddEye(fish.transform, "Eye_L", new Vector3(-0.095f, 0.048f, 0.36f), eyeMesh, eyeRingMat, eyePupilMat, eyeGlintMat, -1f);
            AddEye(fish.transform, "Eye_R", new Vector3(0.095f, 0.048f, 0.36f), eyeMesh, eyeRingMat, eyePupilMat, eyeGlintMat, 1f);

            fish.AddComponent<SwimmingFish>();
            return fish;
        }

        private static void AddEye(Transform parent, string name, Vector3 localPos, Mesh eyeMesh,
            Material ringMat, Material pupilMat, Material glintMat, float side)
        {
            GameObject eye = new GameObject(name);
            eye.transform.SetParent(parent, false);
            eye.transform.localPosition = localPos;
            AddPart(eye.transform, "Iris", eyeMesh, ringMat, Vector3.zero).transform.localScale = Vector3.one * 0.036f;
            AddPart(eye.transform, "Pupil", eyeMesh, pupilMat, new Vector3(side * 0.014f, 0f, 0.008f))
                .transform.localScale = Vector3.one * 0.024f;
            AddPart(eye.transform, "Glint", eyeMesh, glintMat, new Vector3(side * 0.025f, 0.009f, 0.017f))
                .transform.localScale = Vector3.one * 0.008f;
        }

        private static GameObject AddPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        // ---------------- Assets ----------------

        private static Texture2D EnsureScaleTexture(string path)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;

            const int size = 256;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float row = y / 16f;
                float offset = (Mathf.FloorToInt(row) % 2 == 0) ? 0f : 8f;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + offset) / 16f;
                    float v = y / 14f;
                    float fx = u - Mathf.Floor(u) - 0.5f;
                    float fy = v - Mathf.Floor(v) - 0.5f;
                    float d = Mathf.Abs(fx) * 1.35f + Mathf.Abs(fy) * 0.95f;
                    float rim = Mathf.SmoothStep(0.38f, 0.54f, d);
                    float shade = 0.94f - rim * 0.26f + (1f - d) * 0.06f;
                    float noise = Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.07f;
                    float val = Mathf.Clamp01(shade + noise);
                    tex.SetPixel(x, y, new Color(val, val, val, 1f));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            tex.wrapMode = TextureWrapMode.Repeat;
            EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssets();
            return tex;
        }

        private static Mesh EnsureMesh(string path, Func<Mesh> builder)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = builder();
            m.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(m, path);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Material EnsureFishMaterial(string path, Color back, Color belly,
            Texture2D scaleTex, float scaleStrength, float amplitude)
        {
            Shader sh = Shader.Find("ForestDecor/RealisticFish");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");

            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                m.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.shader != sh) m.shader = sh;
            m.SetColor("_BaseColor", back);
            m.SetColor("_BellyColor", belly);
            m.SetColor("_Color", back);
            if (scaleTex != null) m.SetTexture("_ScaleTex", scaleTex);
            m.SetFloat("_ScaleStrength", scaleStrength);
            m.SetFloat("_SwimAmplitude", amplitude);
            m.SetFloat("_SwimFreq", 7f);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Material EnsureSimpleMaterial(string path, Color color)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
                m.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ---------------- Smooth fish body mesh ----------------

        private static Mesh CreateBodyMesh()
        {
            // Control profile from snout (+Z) to caudal peduncle (-Z): z, half-width, half-height.
            float[,] profile = new float[,]
            {
                {  0.50f, 0.012f, 0.016f },
                {  0.45f, 0.055f, 0.058f },
                {  0.36f, 0.096f, 0.104f },
                {  0.22f, 0.126f, 0.142f },
                {  0.05f, 0.136f, 0.156f },
                { -0.10f, 0.114f, 0.130f },
                { -0.26f, 0.074f, 0.084f },
                { -0.40f, 0.034f, 0.040f },
                { -0.50f, 0.018f, 0.022f }
            };
            const int rings = 20;
            const int sides = 12;

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color> colors = new List<Color>();
            List<int> tris = new List<int>();

            for (int r = 0; r < rings; r++)
            {
                float t = (float)r / (rings - 1);
                float z = Mathf.Lerp(0.50f, -0.50f, t);
                float rx = SampleProfile(profile, z, 1);
                float ry = SampleProfile(profile, z, 2);

                for (int s = 0; s < sides; s++)
                {
                    float a = (Mathf.PI * 2f * s) / sides;
                    float sy = Mathf.Sin(a);
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, sy * ry, z));
                    uvs.Add(new Vector2((float)s / sides, t));

                    // Vertex color: r = belly mask (0 back, 1 belly), g = dorsal shading.
                    float belly = Mathf.Clamp01((1f - sy) * 0.5f);
                    float dorsalShade = Mathf.Lerp(0.70f, 1.0f, belly);
                    colors.Add(new Color(belly, dorsalShade, 0f, 1f));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                int a0 = r * sides, b0 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    // Winding chosen so surface normals point outward (Unity clockwise front face).
                    tris.Add(a0 + s); tris.Add(b0 + s); tris.Add(b0 + s2);
                    tris.Add(a0 + s); tris.Add(b0 + s2); tris.Add(a0 + s2);
                }
            }

            int nose = verts.Count;
            verts.Add(new Vector3(0f, 0f, 0.52f));
            uvs.Add(new Vector2(0.5f, 0f));
            colors.Add(new Color(0.5f, 0.9f, 0f, 1f));
            int tailCap = verts.Count;
            verts.Add(new Vector3(0f, 0f, -0.52f));
            uvs.Add(new Vector2(0.5f, 1f));
            colors.Add(new Color(0.5f, 0.8f, 0f, 1f));
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                tris.Add(nose); tris.Add(s); tris.Add(s2);
                int last = (rings - 1) * sides;
                tris.Add(tailCap); tris.Add(last + s2); tris.Add(last + s);
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetColors(colors);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static float SampleProfile(float[,] profile, float z, int col)
        {
            for (int i = 0; i < profile.GetLength(0) - 1; i++)
            {
                float z0 = profile[i, 0], z1 = profile[i + 1, 0];
                if (z <= z0 && z >= z1)
                {
                    float t = (z0 - z) / (z0 - z1);
                    t = t * t * (3f - 2f * t); // smoothstep
                    return Mathf.Lerp(profile[i, col], profile[i + 1, col], t);
                }
            }
            return profile[profile.GetLength(0) - 1, col];
        }

        /// <summary>Dorsal, pectoral, pelvic and anal fins (without the tail fin).</summary>
        private static Mesh CreateFinsMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> t = new List<int>();

            // Dorsal fin: swept triangle with a slightly curved top edge.
            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3(0f, 0.14f, 0.16f),
                    new Vector3(0f, 0.18f, 0.02f),
                    new Vector3(0f, 0.14f, -0.14f),
                    new Vector3(0f, 0.10f, -0.28f)
                },
                new Vector3[] {
                    new Vector3(0f, 0.29f, 0.07f),
                    new Vector3(0f, 0.31f, -0.06f),
                    new Vector3(0f, 0.25f, -0.20f),
                    new Vector3(0f, 0.14f, -0.30f)
                });

            // Pectoral fins (left & right)
            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3( 0.11f, -0.02f,  0.22f),
                    new Vector3( 0.12f, -0.04f,  0.13f)
                },
                new Vector3[] {
                    new Vector3( 0.30f, -0.10f,  0.02f),
                    new Vector3( 0.26f, -0.12f, -0.04f)
                });
            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3(-0.11f, -0.02f,  0.22f),
                    new Vector3(-0.12f, -0.04f,  0.13f)
                },
                new Vector3[] {
                    new Vector3(-0.30f, -0.10f,  0.02f),
                    new Vector3(-0.26f, -0.12f, -0.04f)
                });

            // Pelvic fins
            AddFinStrip(v, uv, col, t,
                new Vector3[] { new Vector3( 0.07f, -0.09f,  0.00f), new Vector3( 0.05f, -0.09f, -0.06f) },
                new Vector3[] { new Vector3( 0.17f, -0.17f, -0.16f), new Vector3( 0.12f, -0.16f, -0.20f) });
            AddFinStrip(v, uv, col, t,
                new Vector3[] { new Vector3(-0.07f, -0.09f,  0.00f), new Vector3(-0.05f, -0.09f, -0.06f) },
                new Vector3[] { new Vector3(-0.17f, -0.17f, -0.16f), new Vector3(-0.12f, -0.16f, -0.20f) });

            // Anal fin
            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3(0f, -0.09f, -0.20f),
                    new Vector3(0f, -0.06f, -0.32f)
                },
                new Vector3[] {
                    new Vector3(0f, -0.19f, -0.30f),
                    new Vector3(0f, -0.12f, -0.40f)
                });

            return FinishMesh("FishFins", v, uv, col, t);
        }

        /// <summary>Forked caudal fin, pivot at (0,0,0) attached at z = -0.47.</summary>
        private static Mesh CreateTailMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> t = new List<int>();

            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3(0f, 0.025f, 0.02f),
                    new Vector3(0f, 0.015f, -0.08f)
                },
                new Vector3[] {
                    new Vector3(0f, 0.24f, -0.34f),
                    new Vector3(0f, 0.11f, -0.22f)
                });
            AddFinStrip(v, uv, col, t,
                new Vector3[] {
                    new Vector3(0f, -0.015f, -0.08f),
                    new Vector3(0f, -0.025f, 0.02f)
                },
                new Vector3[] {
                    new Vector3(0f, -0.10f, -0.22f),
                    new Vector3(0f, -0.23f, -0.33f)
                });

            return FinishMesh("FishTail", v, uv, col, t);
        }

        private static void AddFinStrip(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> t,
            Vector3[] root, Vector3[] tip)
        {
            int n = Mathf.Min(root.Length, tip.Length);
            int baseIdx = v.Count;
            for (int i = 0; i < n; i++)
            {
                v.Add(root[i]); uv.Add(new Vector2((float)i / Mathf.Max(1, n - 1), 0f));
                col.Add(new Color(0.6f, 0.85f, 0f, 1f));
            }
            for (int i = 0; i < n; i++)
            {
                v.Add(tip[i]); uv.Add(new Vector2((float)i / Mathf.Max(1, n - 1), 1f));
                col.Add(new Color(0.8f, 0.95f, 0f, 1f));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = baseIdx + i, b = baseIdx + i + 1;
                int c = baseIdx + n + i + 1, d = baseIdx + n + i;
                t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d);
                t.Add(a); t.Add(c); t.Add(b); t.Add(a); t.Add(d); t.Add(c);
            }
        }

        private static Mesh CreateEyeMesh()
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3( 1, 0, 0), new Vector3(-1, 0, 0),
                new Vector3( 0, 1, 0), new Vector3( 0,-1, 0),
                new Vector3( 0, 0, 1), new Vector3( 0, 0,-1)
            };
            List<Vector2> uv = new List<Vector2>(new Vector2[6]);
            List<Color> col = new List<Color>(new Color[6]);
            int[] baseTris = new int[]
            {
                0,2,4,  4,2,1,  1,2,5,  5,2,0,
                0,4,3,  4,1,3,  1,5,3,  5,0,3
            };
            List<int> t = new List<int>(baseTris);
            for (int i = 0; i < baseTris.Length; i += 3)
            {
                t.Add(baseTris[i + 2]); t.Add(baseTris[i + 1]); t.Add(baseTris[i]);
            }
            return FinishMesh("FishEye", v, uv, col, t);
        }

        private static Mesh FinishMesh(string name, List<Vector3> v, List<Vector2> uv,
            List<Color> col, List<int> t)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(col);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void WriteLog(string text)
        {
            try { File.WriteAllText(LogPath, text, System.Text.Encoding.UTF8); }
            catch { /* ignore */ }
        }
    }
}
