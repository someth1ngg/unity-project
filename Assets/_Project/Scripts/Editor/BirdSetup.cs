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
    /// Adds circling flying birds in the sky and perched (static) birds on tree crowns
    /// in Demo_01. Perched birds are placed with a downward raycast onto the tree
    /// collider so they sit on the canopy instead of floating.
    /// Menu: Tools -> Forest Decor -> Add Birds
    /// </summary>
    [InitializeOnLoad]
    public static class BirdSetup
    {
        private const string PrefsKey = "ForestDecor.Birds.Demo01.v1";
        private const string TargetScene = "Demo_01";
        private const string RootName = "Birds_Generated";
        private const int FlyingBirdCount = 10;
        private const int PerchedBirdCount = 16;

        private const string MeshDir = "Assets/_Project/Meshes/Birds";
        private const string MatDir = "Assets/_Project/Materials/Birds";

        private static readonly Color[] FlyingColors = new Color[]
        {
            new Color(0.20f, 0.23f, 0.28f), // dark slate
            new Color(0.94f, 0.94f, 0.96f), // white
            new Color(0.55f, 0.38f, 0.26f), // brown
            new Color(0.18f, 0.26f, 0.38f)  // blue-black
        };

        private static readonly Color[] PerchedColors = new Color[]
        {
            new Color(0.62f, 0.44f, 0.28f), // sparrow brown
            new Color(0.42f, 0.54f, 0.65f), // blue-grey
            new Color(0.88f, 0.72f, 0.24f), // yellow
            new Color(0.70f, 0.30f, 0.22f), // rufous
            new Color(0.86f, 0.85f, 0.80f)  // pale grey
        };

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "bird_setup_result.txt");

        static BirdSetup()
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
                Debug.LogError("[Birds] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Add Birds")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[Birds] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[Birds] " + e); }
        }

        [MenuItem("Tools/Forest Decor/Remove Birds")]
        public static void MenuRemove()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            foreach (Transform root in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (root.name == RootName) UnityEngine.Object.DestroyImmediate(root.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Birds] Removed all generated birds.");
        }

        private static void Build(Scene scene)
        {
            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);

            Mesh flyBody = EnsureMesh(MeshDir + "/FlyingBirdBody.asset", CreateFlyingBodyMesh);
            Mesh wingL = EnsureMesh(MeshDir + "/FlyingBirdWing_L.asset", () => CreateWingMesh(-1f));
            Mesh wingR = EnsureMesh(MeshDir + "/FlyingBirdWing_R.asset", () => CreateWingMesh(1f));
            Mesh perchMesh = EnsureMesh(MeshDir + "/PerchedBird.asset", CreatePerchedMesh);

            Material[] flyMats = new Material[FlyingColors.Length];
            for (int i = 0; i < FlyingColors.Length; i++)
                flyMats[i] = EnsureMaterial(MatDir + "/FlyingBirdMat_" + i + ".asset", FlyingColors[i]);
            Material[] perchMats = new Material[PerchedColors.Length];
            for (int i = 0; i < PerchedColors.Length; i++)
                perchMats[i] = EnsureMaterial(MatDir + "/PerchedBirdMat_" + i + ".asset", PerchedColors[i]);

            Transform oldRoot = GameObject.Find(RootName) != null ? GameObject.Find(RootName).transform : null;
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot.gameObject);

            GameObject root = new GameObject(RootName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            GameObject flyingRoot = new GameObject("FlyingBirds");
            flyingRoot.transform.SetParent(root.transform, false);
            GameObject perchedRoot = new GameObject("PerchedBirds");
            perchedRoot.transform.SetParent(root.transform, false);

            Physics.SyncTransforms();

            // Gather tree crowns for perched birds and flight center.
            List<Bounds> treeBounds = new List<Bounds>();
            Vector3 sum = Vector3.zero;
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (!(n.StartsWith("PP_Tree_", StringComparison.OrdinalIgnoreCase) ||
                      n.StartsWith("PP_Birch_Tree_", StringComparison.OrdinalIgnoreCase))) continue;
                Bounds b = r.bounds;
                if (b.size.y < 1f) continue;
                treeBounds.Add(b);
                sum += b.center;
            }
            Vector3 center = treeBounds.Count > 0 ? sum / treeBounds.Count : new Vector3(-3f, 0f, 2f);

            System.Random rng = new System.Random(20261228);
            ShuffleBounds(treeBounds, rng);

            // 1) Flying birds circling high above the map.
            for (int i = 0; i < FlyingBirdCount; i++)
            {
                float radius = 9f + (float)rng.NextDouble() * 17f;
                float ratio = 0.68f + (float)rng.NextDouble() * 0.24f;
                float speed = (0.10f + (float)rng.NextDouble() * 0.09f) * (i % 2 == 0 ? 1f : -1f);
                float altitude = 9f + (float)rng.NextDouble() * 6f;
                float phase = (Mathf.PI * 2f * i) / FlyingBirdCount + (float)rng.NextDouble() * 0.4f;
                float size = 0.85f + (float)rng.NextDouble() * 0.45f;

                GameObject bird = CreateFlyingBird(flyingRoot.transform, "FlyingBird_" + (i + 1).ToString("00"),
                    flyBody, wingL, wingR, flyMats[i % flyMats.Length], size);

                FlyingBird ctrl = bird.GetComponent<FlyingBird>();
                ctrl.orbitCenter = new Vector3(center.x, 0f, center.z);
                ctrl.orbitRadius = radius;
                ctrl.ellipseRatio = ratio;
                ctrl.orbitSpeed = speed;
                ctrl.phase = phase;
                ctrl.altitude = altitude;
                ctrl.bobAmplitude = 0.35f + (float)rng.NextDouble() * 0.45f;
                ctrl.bobSpeed = 0.55f + (float)rng.NextDouble() * 0.45f;
                ctrl.bankAngle = 12f + (float)rng.NextDouble() * 10f;
                ctrl.flapFrequency = 4.4f + (float)rng.NextDouble() * 2.2f;
                ctrl.flapAmplitude = 26f + (float)rng.NextDouble() * 12f;
                ctrl.Update();
            }

            // 2) Static perched birds on tree crowns.
            int perched = 0;
            foreach (Bounds b in treeBounds)
            {
                if (perched >= PerchedBirdCount) break;

                Vector3 origin = new Vector3(b.center.x + (float)(rng.NextDouble() - 0.5) * b.size.x * 0.45f,
                                             b.max.y + 2.5f,
                                             b.center.z + (float)(rng.NextDouble() - 0.5) * b.size.z * 0.45f);
                Vector3 spot;
                RaycastHit hit;
                if (Physics.Raycast(origin, Vector3.down, out hit, b.size.y + 5f,
                        ~0, QueryTriggerInteraction.Ignore) &&
                    (hit.collider.gameObject.name.StartsWith("PP_Tree_", StringComparison.OrdinalIgnoreCase) ||
                     hit.collider.gameObject.name.StartsWith("PP_Birch_Tree_", StringComparison.OrdinalIgnoreCase)))
                {
                    spot = hit.point + Vector3.up * 0.02f;
                }
                else
                {
                    spot = new Vector3(b.center.x, b.max.y - 0.25f, b.center.z);
                }

                float size = 0.24f + (float)rng.NextDouble() * 0.10f;
                CreatePerchedBird(perchedRoot.transform, "PerchedBird_" + (perched + 1).ToString("00"),
                    perchMesh, perchMats[perched % perchMats.Length],
                    spot, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), size);
                perched++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Flying birds: " + FlyingBirdCount + " (altitude 9-15m, flapping wings, circling)\n" +
                            "Perched birds: " + perched + " (static, on tree crowns)\n" +
                            "Assets: " + MeshDir + ", " + MatDir + "\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[Birds] " + report);
        }

        private static GameObject CreateFlyingBird(Transform parent, string name,
            Mesh bodyMesh, Mesh wingLMesh, Mesh wingRMesh,
            Material bodyMat, float size)
        {
            GameObject bird = new GameObject(name);
            bird.transform.SetParent(parent, false);
            bird.transform.localScale = Vector3.one * size;

            AddPart(bird.transform, "Body", bodyMesh, bodyMat, Vector3.zero);
            AddPart(bird.transform, "Wing_L", wingLMesh, bodyMat, new Vector3(-0.06f, 0.02f, 0.02f));
            AddPart(bird.transform, "Wing_R", wingRMesh, bodyMat, new Vector3(0.06f, 0.02f, 0.02f));

            bird.AddComponent<FlyingBird>();
            return bird;
        }

        private static GameObject CreatePerchedBird(Transform parent, string name,
            Mesh mesh, Material bodyMat,
            Vector3 worldPos, Quaternion rotation, float size)
        {
            GameObject bird = new GameObject(name);
            bird.transform.SetParent(parent, false);
            bird.transform.position = worldPos;
            bird.transform.rotation = rotation;
            bird.transform.localScale = Vector3.one * size;
            AddPart(bird.transform, "BirdMesh", mesh, bodyMat, Vector3.zero);
            return bird;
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

        private static Material EnsureMaterial(string path, Color color)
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

        private static void ShuffleBounds(List<Bounds> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Bounds tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        /// <summary>Flying bird body (+Z forward) with tail fan and eyes baked into the mesh.</summary>
        private static Mesh CreateFlyingBodyMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();

            float[,] rings = new float[,]
            {
                {  0.24f, 0.012f, 0.015f }, // beak base / head tip
                {  0.15f, 0.070f, 0.070f }, // head
                {  0.02f, 0.085f, 0.080f }, // chest
                { -0.13f, 0.050f, 0.050f }, // rear
                { -0.24f, 0.020f, 0.022f }  // tail base
            };
            const int sides = 6;
            for (int r = 0; r < rings.GetLength(0); r++)
            {
                float z = rings[r, 0], rx = rings[r, 1], ry = rings[r, 2];
                for (int s = 0; s < sides; s++)
                {
                    float a = (Mathf.PI * 2f * s) / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, z));
                }
            }
            for (int r = 0; r < rings.GetLength(0) - 1; r++)
            {
                int a0 = r * sides, b0 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    AddQuadDouble(v, t, a0 + s, a0 + s2, b0 + s2, b0 + s);
                }
            }
            int nose = v.Count; v.Add(new Vector3(0f, 0f, 0.27f));
            int tailEnd = v.Count; v.Add(new Vector3(0f, 0f, -0.26f));
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                AddTriDouble(v, t, nose, s, s2);
                int last = (rings.GetLength(0) - 1) * sides;
                AddTriDouble(v, t, tailEnd, last + s2, last + s);
            }
            // Tail fan
            AddTriDouble(v, t,
                new Vector3(0f, 0f, -0.21f),
                new Vector3(-0.14f, 0.01f, -0.40f),
                new Vector3(0.14f, 0.01f, -0.40f));
            // Beak and small eyes
            AddOctahedron(v, t, new Vector3(0f, 0f, 0.30f), 0.028f);
            AddOctahedron(v, t, new Vector3(-0.058f, 0.032f, 0.16f), 0.015f);
            AddOctahedron(v, t, new Vector3(0.058f, 0.032f, 0.16f), 0.015f);

            return FinishMesh("FlyingBirdBody", v, t);
        }

        /// <summary>Single wing extending along +/-X from pivot at origin.</summary>
        private static Mesh CreateWingMesh(float side)
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            AddTriDouble(v, t,
                new Vector3(0f, 0f, 0.09f),
                new Vector3(side * 0.58f, 0f, -0.02f),
                new Vector3(side * 0.40f, 0f, -0.18f));
            AddTriDouble(v, t,
                new Vector3(0f, 0f, 0.09f),
                new Vector3(side * 0.40f, 0f, -0.18f),
                new Vector3(0f, 0f, -0.15f));
            return FinishMesh(side < 0f ? "FlyingBirdWing_L" : "FlyingBirdWing_R", v, t);
        }

        /// <summary>Static perched bird with folded wings, tail, beak, eyes and legs.</summary>
        private static Mesh CreatePerchedMesh()
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();

            // Plump body (+Z forward, slightly upright)
            float[,] rings = new float[,]
            {
                {  0.20f, 0.012f, 0.015f },
                {  0.12f, 0.085f, 0.085f },
                {  0.00f, 0.115f, 0.110f },
                { -0.14f, 0.075f, 0.075f },
                { -0.24f, 0.025f, 0.030f }
            };
            const int sides = 7;
            for (int r = 0; r < rings.GetLength(0); r++)
            {
                float z = rings[r, 0], rx = rings[r, 1], ry = rings[r, 2];
                float yOff = 0.14f; // body sits above the feet
                for (int s = 0; s < sides; s++)
                {
                    float a = (Mathf.PI * 2f * s) / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * rx, yOff + Mathf.Sin(a) * ry, z));
                }
            }
            for (int r = 0; r < rings.GetLength(0) - 1; r++)
            {
                int a0 = r * sides, b0 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    AddQuadDouble(v, t, a0 + s, a0 + s2, b0 + s2, b0 + s);
                }
            }
            int nose = v.Count; v.Add(new Vector3(0f, 0.14f, 0.23f));
            int back = v.Count; v.Add(new Vector3(0f, 0.14f, -0.27f));
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                AddTriDouble(v, t, nose, s, s2);
                int last = (rings.GetLength(0) - 1) * sides;
                AddTriDouble(v, t, back, last + s2, last + s);
            }
            // Folded wings on both sides
            AddTriDouble(v, t,
                new Vector3(0.10f, 0.18f, 0.06f),
                new Vector3(0.135f, 0.10f, -0.16f),
                new Vector3(0.095f, 0.14f, -0.18f));
            AddTriDouble(v, t,
                new Vector3(-0.10f, 0.18f, 0.06f),
                new Vector3(-0.095f, 0.14f, -0.18f),
                new Vector3(-0.135f, 0.10f, -0.16f));
            // Upturned tail
            AddTriDouble(v, t,
                new Vector3(0f, 0.14f, -0.22f),
                new Vector3(-0.075f, 0.19f, -0.42f),
                new Vector3(0.075f, 0.19f, -0.42f));
            // Beak and eyes
            AddOctahedron(v, t, new Vector3(0f, 0.14f, 0.25f), 0.028f);
            AddOctahedron(v, t, new Vector3(-0.068f, 0.19f, 0.14f), 0.017f);
            AddOctahedron(v, t, new Vector3(0.068f, 0.19f, 0.14f), 0.017f);
            // Two thin legs down to y = 0
            AddQuadDouble(v, t,
                new Vector3(-0.045f, 0.00f, 0.00f), new Vector3(-0.035f, 0.00f, 0.00f),
                new Vector3(-0.040f, 0.07f, 0.02f), new Vector3(-0.045f, 0.07f, -0.02f));
            AddQuadDouble(v, t,
                new Vector3(0.035f, 0.00f, 0.00f), new Vector3(0.045f, 0.00f, 0.00f),
                new Vector3(0.045f, 0.07f, -0.02f), new Vector3(0.040f, 0.07f, 0.02f));

            return FinishMesh("PerchedBird", v, t);
        }

        private static void AddOctahedron(List<Vector3> v, List<int> t, Vector3 c, float r)
        {
            int i = v.Count;
            v.Add(c + new Vector3(r, 0, 0)); v.Add(c + new Vector3(-r, 0, 0));
            v.Add(c + new Vector3(0, r, 0)); v.Add(c + new Vector3(0, -r, 0));
            v.Add(c + new Vector3(0, 0, r)); v.Add(c + new Vector3(0, 0, -r));
            int[] idx = new int[]
            {
                0,2,4,  4,2,1,  1,2,5,  5,2,0,
                0,4,3,  4,1,3,  1,5,3,  5,0,3
            };
            for (int k = 0; k < idx.Length; k += 3)
            {
                t.Add(i + idx[k]); t.Add(i + idx[k + 1]); t.Add(i + idx[k + 2]);
                t.Add(i + idx[k + 2]); t.Add(i + idx[k + 1]); t.Add(i + idx[k]);
            }
        }

        private static Mesh FinishMesh(string name, List<Vector3> v, List<int> t)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void AddQuadDouble(List<Vector3> v, List<int> t, int a, int b, int c, int d)
        {
            AddTriDouble(v, t, v[a], v[b], v[c]);
            AddTriDouble(v, t, v[a], v[c], v[d]);
        }

        private static void AddQuadDouble(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddTriDouble(v, t, a, b, c);
            AddTriDouble(v, t, a, c, d);
        }

        private static void AddTriDouble(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int i0 = v.Count; v.Add(a); v.Add(b); v.Add(c);
            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1);
        }

        private static void AddTriDouble(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            AddTriDouble(v, t, v[a], v[b], v[c]);
        }

        private static void WriteLog(string text)
        {
            try { File.WriteAllText(LogPath, text, System.Text.Encoding.UTF8); }
            catch { /* ignore */ }
        }
    }
}
