using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestDecor.Editor
{
    /// <summary>
    /// Places two wooden warning signs reading "不要跳下去" on the road near the
    /// map boundary of Demo_01. Runs automatically once after script compilation
    /// so the open Unity Editor picks it up immediately.
    /// Menu: Tools -> Forest Decor -> Place Two Edge-Road Signs
    /// </summary>
    [InitializeOnLoad]
    public static class EdgeRoadSignsSetup
    {
        private const string PrefsKey = "ForestDecor.EdgeRoadSigns.Demo01.v1";
        private const string RootName = "EdgeRoadSigns_Generated";
        private const string TargetScene = "Demo_01";
        private const string SignText = "不要跳下去";
        private const string FontAssetPath = "Assets/_Project/Fonts/SimHei SDF.asset";
        private const string AltFontAssetPath = "Assets/Fonts/SimHei SDF.asset";
        private const string MaterialRoot = "Assets/ForestDecor/Materials";
        private const string TriangleMeshPath = "Assets/ForestDecor/Meshes/WarningTriangle.asset";

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "edge_road_signs_result.txt");

        static EdgeRoadSignsSetup()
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
                Debug.LogError("[EdgeRoadSigns] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Place Two Edge-Road Signs (不要跳下去)")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[EdgeRoadSigns] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[EdgeRoadSigns] " + e); }
        }

        [MenuItem("Tools/Forest Decor/Remove Edge-Road Signs")]
        public static void MenuRemove()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            GameObject old = GameObject.Find(RootName);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[EdgeRoadSigns] Removed the generated signs.");
            }
            EditorPrefs.SetBool(PrefsKey, false);
        }

        private static void Build(Scene scene)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject root = new GameObject(RootName);
            TMP_FontAsset font = LoadChineseFont();
            Material woodDarkMat = GetFlatMaterial("Wood_Dark", new Color(0.36f, 0.23f, 0.13f));
            Material woodMidMat = GetFlatMaterial("Wood_Mid", new Color(0.56f, 0.38f, 0.21f));
            Material boardMat = GetFlatMaterial("Sign_Board", new Color(0.95f, 0.89f, 0.72f));
            Material warnYellowMat = GetFlatMaterial("Warning_Yellow", new Color(0.98f, 0.78f, 0.16f));
            Material warnInkMat = GetFlatMaterial("Warning_Ink", new Color(0.22f, 0.13f, 0.08f));
            Mesh triangleMesh = AssetDatabase.LoadAssetAtPath<Mesh>(TriangleMeshPath);
            if (triangleMesh == null) triangleMesh = BuildWarningTriangle();
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

            List<KeyValuePair<Vector3, Vector2>> spots = FindTwoEdgeRoadSpots();
            if (spots.Count == 0)
            {
                WriteLog("ERROR: No road tiles near the map boundary were found in Demo_01.");
                Debug.LogError("[EdgeRoadSigns] No road tiles near the map boundary were found.");
                return;
            }

            for (int i = 0; i < spots.Count; i++)
            {
                CreateSign(root.transform, "EdgeRoadSign_" + (i + 1) + "_" + SignText,
                    spots[i].Key, spots[i].Value, cube, triangleMesh, font, woodDarkMat, woodMidMat,
                    boardMat, warnYellowMat, warnInkMat);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Signs placed: " + spots.Count + "\n" +
                            "Sign text: " + SignText + "\n" +
                            "Positions: " + string.Join("; ", spots.ConvertAll(p => p.Key.ToString("F2"))) + "\n" +
                            "Font asset: " + (font != null ? font.name : "MISSING") + "\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[EdgeRoadSigns] " + report);
        }

        // ---------------------------------------------------------------------
        // Locate the road (PP_Meadow_Path_05) closest to the map boundary
        // ---------------------------------------------------------------------

        private static List<KeyValuePair<Vector3, Vector2>> FindTwoEdgeRoadSpots()
        {
            List<Transform> paths = new List<Transform>();
            foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (t.name.StartsWith("PP_Meadow_Path")) paths.Add(t);
            }

            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                string n = r.gameObject.name;
                if (!(n.StartsWith("PP_Meadow_08") || n.StartsWith("PP_Meadow_07") ||
                      n.StartsWith("PP_Lake_Ground") || n.StartsWith("PP_Floor_Tile")))
                    continue;
                Bounds b = r.bounds;
                minX = Mathf.Min(minX, b.min.x);
                maxX = Mathf.Max(maxX, b.max.x);
                minZ = Mathf.Min(minZ, b.min.z);
                maxZ = Mathf.Max(maxZ, b.max.z);
            }

            List<KeyValuePair<Transform, float>> ranked = new List<KeyValuePair<Transform, float>>();
            foreach (Transform t in paths)
            {
                Vector3 p = t.position;
                float groundY;
                if (!TryGroundHeight(new Vector2(p.x, p.z), out groundY)) continue;
                float edgeDist = Mathf.Min(p.x - minX, maxX - p.x, p.z - minZ, maxZ - p.z);
                ranked.Add(new KeyValuePair<Transform, float>(t, edgeDist));
            }
            ranked.Sort((a, b) => a.Value.CompareTo(b.Value));

            List<KeyValuePair<Vector3, Vector2>> chosen = new List<KeyValuePair<Vector3, Vector2>>();
            foreach (KeyValuePair<Transform, float> entry in ranked)
            {
                Vector3 p = entry.Key.position;
                Vector2 outward = GetOutwardDirection(new Vector2(p.x, p.z), minX, maxX, minZ, maxZ);
                Vector2 shoulder = new Vector2(p.x, p.z) + outward * 0.65f;
                float h;
                if (!TryGroundHeight(shoulder, out h)) h = p.y;

                Vector3 candidate = new Vector3(shoulder.x, h, shoulder.y);
                bool tooClose = false;
                foreach (KeyValuePair<Vector3, Vector2> prev in chosen)
                {
                    if (Vector3.Distance(new Vector3(prev.Key.x, 0f, prev.Key.z), new Vector3(candidate.x, 0f, candidate.z)) < 4.5f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                chosen.Add(new KeyValuePair<Vector3, Vector2>(candidate, outward));
                if (chosen.Count == 2) break;
            }
            return chosen;
        }

        private static Vector2 GetOutwardDirection(Vector2 p, float minX, float maxX, float minZ, float maxZ)
        {
            float dWest = p.x - minX;
            float dEast = maxX - p.x;
            float dSouth = p.y - minZ;
            float dNorth = maxZ - p.y;
            float m = Mathf.Min(Mathf.Min(dWest, dEast), Mathf.Min(dSouth, dNorth));
            if (m == dWest) return Vector2.left;
            if (m == dEast) return Vector2.right;
            if (m == dSouth) return Vector2.down;
            return Vector2.up;
        }

        private static bool TryGroundHeight(Vector2 xz, out float height)
        {
            height = 0f;
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(xz.x, 60f, xz.y), Vector3.down, 120f);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                string n = hit.collider.gameObject.name;
                if (n.StartsWith("PP_Meadow") || n.StartsWith("PP_Lake_Ground") || n.StartsWith("PP_Floor_Tile"))
                {
                    height = hit.point.y;
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------------
        // Sign construction
        // ---------------------------------------------------------------------

        private static void CreateSign(Transform parent, string name, Vector3 position, Vector2 outward,
            Mesh cube, Mesh triangleMesh, TMP_FontAsset font,
            Material woodDarkMat, Material woodMidMat, Material boardMat,
            Material warnYellowMat, Material warnInkMat)
        {
            GameObject sign = new GameObject(name);
            sign.transform.SetParent(parent, false);
            sign.transform.position = position;

            // Face the player coming from inside the map (toward the road).
            Vector3 faceDir = new Vector3(-outward.x, 0f, -outward.y);
            sign.transform.rotation = Quaternion.LookRotation(faceDir.normalized, Vector3.up);

            AddMeshPart(sign.transform, "Post", cube, woodDarkMat,
                new Vector3(0f, 0.80f, 0f), Quaternion.identity, new Vector3(0.13f, 1.60f, 0.13f));
            AddMeshPart(sign.transform, "BoardFrame", cube, woodMidMat,
                new Vector3(0f, 1.38f, 0f), Quaternion.identity, new Vector3(1.62f, 0.68f, 0.09f));
            AddMeshPart(sign.transform, "BoardFace", cube, boardMat,
                new Vector3(0f, 1.38f, 0.050f), Quaternion.identity, new Vector3(1.48f, 0.55f, 0.018f));
            AddMeshPart(sign.transform, "TopRail", cube, woodDarkMat,
                new Vector3(0f, 1.74f, 0.03f), Quaternion.identity, new Vector3(1.68f, 0.06f, 0.13f));
            AddMeshPart(sign.transform, "BottomRail", cube, woodDarkMat,
                new Vector3(0f, 1.02f, 0.03f), Quaternion.identity, new Vector3(1.68f, 0.06f, 0.13f));

            AddMeshPart(sign.transform, "WarningTriangle", triangleMesh, warnYellowMat,
                new Vector3(-0.56f, 1.38f, 0.064f), Quaternion.identity, Vector3.one);
            AddMeshPart(sign.transform, "Exclamation", cube, warnInkMat,
                new Vector3(-0.56f, 1.40f, 0.068f), Quaternion.identity, new Vector3(0.024f, 0.09f, 0.008f));
            AddMeshPart(sign.transform, "ExclamationDot", cube, warnInkMat,
                new Vector3(-0.56f, 1.325f, 0.068f), Quaternion.identity, new Vector3(0.024f, 0.024f, 0.008f));

            GameObject textGo = new GameObject("WarningText_" + SignText);
            textGo.transform.SetParent(sign.transform, false);
            textGo.transform.localPosition = new Vector3(0.14f, 1.38f, 0.068f);
            TextMeshPro tmp = textGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = SignText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.50f, 0.10f, 0.06f);
            tmp.fontSize = 24f;
            tmp.characterSpacing = 2f;
            tmp.enableWordWrapping = false;
            tmp.ForceMeshUpdate();
            Vector3 tb = tmp.textBounds.size;
            float scale = tb.x > 0.01f ? Mathf.Min(1.5f, 1.06f / tb.x) : 1f;
            textGo.transform.localScale = Vector3.one * scale;
            textGo.transform.localPosition = new Vector3(0.14f, 1.38f - tb.y * scale * 0.5f + 0.16f, 0.068f);
            // 3D TextMeshPro is readable from -Z; rotate so it reads correctly from +Z front face
            textGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private static GameObject AddMeshPart(Transform parent, string name, Mesh mesh, Material mat,
            Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static TMP_FontAsset LoadChineseFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font != null) return font;
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AltFontAssetPath);
            if (font != null) return font;
            Font ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/simhei.ttf");
            if (ttf == null) ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/simhei.ttf");
            if (ttf == null) throw new Exception("Chinese font not found (simhei.ttf).");
            TMP_FontAsset generated = TMP_FontAsset.CreateFontAsset(
                ttf, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024, 1024, TMPro.AtlasPopulationMode.Dynamic, true);
            generated.name = "SimHei SDF";
            AssetDatabase.CreateAsset(generated, FontAssetPath);
            AssetDatabase.SaveAssets();
            return generated;
        }

        private static Material GetFlatMaterial(string name, Color color)
        {
            string path = MaterialRoot + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = name;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Mesh BuildWarningTriangle()
        {
            Vector3[] v =
            {
                new Vector3(0f, 0.093f, 0f),
                new Vector3(-0.17f, -0.057f, 0f),
                new Vector3(0.17f, -0.057f, 0f)
            };
            Mesh m = new Mesh { name = "WarningTriangle" };
            m.vertices = v;
            m.triangles = new[] { 0, 1, 2, 0, 2, 1 };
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
