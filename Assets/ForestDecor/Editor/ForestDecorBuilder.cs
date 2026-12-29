using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace ForestDecor.Editor
{
    /// <summary>
    /// Builds low-poly birds perched on the forest trees and Chinese warning signposts
    /// at the map boundary of Demo_01.
    ///
    /// Runs once automatically after script compilation (domain reload) so the changes
    /// appear in the currently open Unity Editor. Can also be re-run or removed from
    /// the menu: Tools -> Forest Decor.
    /// </summary>
    [InitializeOnLoad]
    public static class ForestDecorBuilder
    {
        private const string PrefsKey = "ForestDecor.Applied.Demo01.v4";
        private const string RootName = "ForestDecor_Generated";
        private const string TargetScene = "Demo_01";
        private const string FontPath = "Assets/Fonts/simhei.ttf";
        private const string TmpFontPath = "Assets/Fonts/SimHei SDF.asset";
        private const string AssetRoot = "Assets/ForestDecor";

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "forest_decor_result.txt");

        static ForestDecorBuilder()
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
            try
            {
                Build(scene);
            }
            catch (Exception e)
            {
                WriteLog("ERROR: " + e);
                Debug.LogError("[ForestDecor] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Apply Birds And Boundary Signs")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[ForestDecor] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[ForestDecor] " + e); }
        }

        [MenuItem("Tools/Forest Decor/Remove Generated Decor")]
        public static void MenuRemove()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            GameObject root = GameObject.Find(RootName);
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[ForestDecor] Removed generated decor.");
            }
            EditorPrefs.SetBool(PrefsKey, false);
        }

        private static void Build(Scene scene)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject root = new GameObject(RootName);
            GameObject birdsRoot = new GameObject("Birds_On_Trees");
            birdsRoot.transform.SetParent(root.transform, false);
            GameObject signsRoot = new GameObject("Boundary_Warning_Signs");
            signsRoot.transform.SetParent(root.transform, false);

            EnsureFolders();

            TMP_FontAsset chineseFont = GetChineseFont();
            Material woodDarkMat = GetFlatMaterial("Wood_Dark", new Color(0.36f, 0.23f, 0.13f));
            Material woodMidMat = GetFlatMaterial("Wood_Mid", new Color(0.56f, 0.38f, 0.21f));
            Material boardMat = GetFlatMaterial("Sign_Board", new Color(0.93f, 0.86f, 0.68f));
            Material warnYellowMat = GetFlatMaterial("Warning_Yellow", new Color(0.98f, 0.78f, 0.16f));
            Material warnInkMat = GetFlatMaterial("Warning_Ink", new Color(0.22f, 0.13f, 0.08f));
            Material beakMat = GetFlatMaterial("Bird_Beak", new Color(0.98f, 0.65f, 0.18f));
            Material eyeMat = GetFlatMaterial("Bird_Eye", new Color(0.08f, 0.08f, 0.10f));
            Material legMat = GetFlatMaterial("Bird_Leg", new Color(0.35f, 0.26f, 0.16f));
            Material[] birdMats =
            {
                GetFlatMaterial("Bird_Yellow", new Color(0.96f, 0.78f, 0.24f)),
                GetFlatMaterial("Bird_SkyBlue", new Color(0.30f, 0.66f, 0.88f)),
                GetFlatMaterial("Bird_Coral", new Color(0.92f, 0.42f, 0.34f)),
                GetFlatMaterial("Bird_Cream", new Color(0.96f, 0.92f, 0.80f)),
                GetFlatMaterial("Bird_Teal", new Color(0.25f, 0.72f, 0.63f))
            };

            Mesh bodyMesh = GetMesh("BirdBody", () => BuildOctahedron("BirdBody", 0.085f, 0.075f, 0.155f));
            Mesh headMesh = GetMesh("BirdHead", () => BuildOctahedron("BirdHead", 0.062f, 0.060f, 0.062f));
            Mesh eyeMesh = GetMesh("BirdEye", () => BuildOctahedron("BirdEye", 0.013f, 0.013f, 0.013f));
            Mesh beakMesh = GetMesh("BirdBeak", () => BuildPyramid("BirdBeak", 0.026f, 0.022f, 0.065f));
            Mesh tailMesh = GetMesh("BirdTail", () => BuildWedge("BirdTail"));
            Mesh wingMesh = GetMesh("BirdWing", () => BuildWing("BirdWing"));
            Mesh legMesh = GetMesh("BirdLeg", () => BuildPrism("BirdLeg", 0.008f, 0.008f, 4));
            Mesh branchMesh = GetMesh("BirdBranch", () => BuildPrism("BirdBranch", 0.022f, 0.016f, 5));
            Mesh triangleMesh = GetMesh("WarningTriangle", () => BuildTriangle("WarningTriangle", 0.17f, 0.15f));

            List<Transform> trees = FindTrees();
            Vector3 viewer = GetPreferredViewerPosition();
            int birdCount = PlaceBirds(birdsRoot.transform, trees, viewer, bodyMesh, headMesh, eyeMesh,
                beakMesh, tailMesh, wingMesh, legMesh, branchMesh, woodMidMat, beakMat, eyeMat, legMat, birdMats);

            List<Vector3> signSpots = FindBoundarySignSpots();
            int signCount = PlaceSigns(signsRoot.transform, signSpots, chineseFont,
                woodDarkMat, woodMidMat, boardMat, warnYellowMat, warnInkMat, triangleMesh);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Trees found: " + trees.Count + "\n" +
                            "Birds placed: " + birdCount + "\n" +
                            "Boundary signs placed: " + signCount + "\n" +
                            "Sign positions: " + string.Join("; ", signSpots.ConvertAll(p => p.ToString("F2"))) + "\n" +
                            "Viewer reference: " + viewer.ToString("F2") + "\n" +
                            "Font asset: " + TmpFontPath + "\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[ForestDecor] " + report);
        }

        // ---------------------------------------------------------------------
        // Birds
        // ---------------------------------------------------------------------

        private static List<Transform> FindTrees()
        {
            GameObject forest = GameObject.Find("Free_Forest");
            Transform parent = forest != null ? forest.transform : null;
            List<Transform> result = new List<Transform>();
            Transform[] all = parent != null ? parent.GetComponentsInChildren<Transform>(true) : UnityEngine.Object.FindObjectsOfType<Transform>();
            foreach (Transform t in all)
            {
                string n = t.name;
                if (n.StartsWith("PP_Tree_") || n.StartsWith("PP_Birch_Tree"))
                {
                    if (t.GetComponentInChildren<Renderer>() != null)
                        result.Add(t);
                }
            }
            return result;
        }

        private static Vector3 GetPreferredViewerPosition()
        {
            // Prefer the XR player start position (a stable reference in this scene).
            GameObject rig = GameObject.Find("XR Origin (XR Rig)");
            if (rig != null) return rig.transform.position + Vector3.up * 1.6f;

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null && sv.camera != null)
            {
                Vector3 p = sv.camera.transform.position;
                if (p.sqrMagnitude > 1f && p.y < 45f) return p;
            }
            return new Vector3(5f, 3.6f, 0f);
        }

        private static int PlaceBirds(Transform parent, List<Transform> trees, Vector3 viewer,
            Mesh bodyMesh, Mesh headMesh, Mesh eyeMesh, Mesh beakMesh, Mesh tailMesh,
            Mesh wingMesh, Mesh legMesh, Mesh branchMesh, Material branchMat,
            Material beakMat, Material eyeMat, Material legMat, Material[] birdMats)
        {
            if (trees.Count == 0) return 0;

            // Rank trees by distance to viewer and spread birds across different trees.
            List<Transform> ordered = new List<Transform>(trees);
            ordered.Sort((a, b) => Vector3.SqrMagnitude(a.position - viewer).CompareTo(Vector3.SqrMagnitude(b.position - viewer)));

            int[] perTree = { 2, 1, 2, 1, 1, 1, 1, 1 };
            int treeIndex = 0;
            int birdIndex = 0;
            int placed = 0;

            foreach (int count in perTree)
            {
                if (treeIndex >= ordered.Count) break;
                Transform tree = ordered[treeIndex++];
                Bounds bounds = GetWorldBounds(tree);
                if (bounds.size.y < 1f) continue;

                Vector3 canopyCenter = bounds.center;
                float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                Vector3 toViewer = viewer - canopyCenter;
                toViewer.y = 0f;
                if (toViewer.sqrMagnitude < 0.001f) toViewer = Vector3.right;
                toViewer.Normalize();

                for (int k = 0; k < count; k++)
                {
                    float angleOffset = (k == 0 ? -22f : 28f) * Mathf.Deg2Rad;
                    Vector3 dir = Quaternion.AngleAxis(angleOffset * Mathf.Rad2Deg, Vector3.up) * toViewer;
                    float canopyY = bounds.max.y - bounds.size.y * (0.44f + 0.13f * k);

                    Vector3 inner = canopyCenter + dir * (radius * 0.52f);
                    inner.y = canopyY + 0.10f;
                    Vector3 outer = canopyCenter + dir * (radius * 0.92f);
                    outer.y = canopyY - 0.04f;
                    inner.y = Mathf.Max(inner.y, tree.position.y + 1.2f);
                    outer.y = Mathf.Max(outer.y, tree.position.y + 1.1f);

                    CreateBranch(parent, "BirdBranch_" + (birdIndex + 1), inner, outer, branchMesh, branchMat);

                    Vector3 perch = outer + (outer - inner).normalized * 0.07f + Vector3.up * 0.075f;
                    Quaternion facing = Quaternion.LookRotation(dir, Vector3.up);
                    float yawJitter = (birdIndex % 2 == 0 ? 18f : -24f);
                    facing *= Quaternion.Euler(0f, yawJitter, 0f);

                    CreateBird(parent, "Bird_" + (birdIndex + 1), perch, facing,
                        bodyMesh, headMesh, eyeMesh, beakMesh, tailMesh, wingMesh, legMesh,
                        beakMat, eyeMat, legMat, birdMats[birdIndex % birdMats.Length], birdIndex);
                    birdIndex++;
                    placed++;
                }
            }
            return placed;
        }

        private static void CreateBird(Transform parent, string name, Vector3 position, Quaternion rotation,
            Mesh bodyMesh, Mesh headMesh, Mesh eyeMesh, Mesh beakMesh, Mesh tailMesh,
            Mesh wingMesh, Mesh legMesh, Material beakMat, Material eyeMat, Material legMat,
            Material mainMat, int index)
        {
            GameObject bird = new GameObject(name);
            bird.transform.SetParent(parent, false);
            bird.transform.position = position;
            bird.transform.rotation = rotation;
            float scale = 0.95f + (index % 3) * 0.12f;
            bird.transform.localScale = Vector3.one * scale;

            GameObject pivot = new GameObject("BodyPivot");
            pivot.transform.SetParent(bird.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.095f, 0f);

            AddMeshPart(pivot.transform, "Body", bodyMesh, mainMat, Vector3.zero, Quaternion.identity);
            AddMeshPart(pivot.transform, "Tail", tailMesh, mainMat, new Vector3(0f, 0.005f, -0.145f), Quaternion.identity);

            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(pivot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.070f, 0.110f);
            AddMeshPart(headPivot.transform, "Head", headMesh, mainMat, Vector3.zero, Quaternion.identity);
            AddMeshPart(headPivot.transform, "Beak", beakMesh, beakMat, new Vector3(0f, -0.008f, 0.065f), Quaternion.identity);
            AddMeshPart(headPivot.transform, "Eye_L", eyeMesh, eyeMat, new Vector3(0.047f, 0.018f, 0.030f), Quaternion.identity);
            AddMeshPart(headPivot.transform, "Eye_R", eyeMesh, eyeMat, new Vector3(-0.047f, 0.018f, 0.030f), Quaternion.identity);

            GameObject leftWing = new GameObject("Wing_L");
            leftWing.transform.SetParent(pivot.transform, false);
            leftWing.transform.localPosition = new Vector3(0.068f, 0.025f, -0.005f);
            AddMeshPart(leftWing.transform, "WingMesh", wingMesh, mainMat, Vector3.zero, Quaternion.identity);

            GameObject rightWing = new GameObject("Wing_R");
            rightWing.transform.SetParent(pivot.transform, false);
            rightWing.transform.localPosition = new Vector3(-0.068f, 0.025f, -0.005f);
            rightWing.transform.localScale = new Vector3(-1f, 1f, 1f);
            AddMeshPart(rightWing.transform, "WingMesh", wingMesh, mainMat, Vector3.zero, Quaternion.identity);

            AddMeshPart(pivot.transform, "Leg_L", legMesh, legMat, new Vector3(0.030f, -0.080f, 0.010f), Quaternion.identity);
            AddMeshPart(pivot.transform, "Leg_R", legMesh, legMat, new Vector3(-0.030f, -0.080f, 0.010f), Quaternion.identity);

            LowPolyBird anim = bird.AddComponent<LowPolyBird>();
            anim.bodyPivot = pivot.transform;
            anim.leftWing = leftWing.transform;
            anim.rightWing = rightWing.transform;
            anim.headPivot = headPivot.transform;
            anim.phase = index * 1.37f;
        }

        private static void CreateBranch(Transform parent, string name, Vector3 from, Vector3 to, Mesh mesh, Material mat)
        {
            Vector3 mid = (from + to) * 0.5f;
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return;
            GameObject go = AddMeshPart(parent, name, mesh, mat, mid, Quaternion.FromToRotation(Vector3.up, delta));
            go.transform.localScale = new Vector3(1f, length, 1f);
        }

        private static GameObject AddMeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static Bounds GetWorldBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(root.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ---------------------------------------------------------------------
        // Boundary warning signs
        // ---------------------------------------------------------------------

        private static List<Vector3> FindBoundarySignSpots()
        {
            List<Renderer> grounds = new List<Renderer>();
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                string n = r.gameObject.name;
                if (n.StartsWith("PP_Meadow") || n.StartsWith("PP_Lake_Ground") || n.StartsWith("PP_Floor_Tile"))
                    grounds.Add(r);
            }

            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            List<float> heights = new List<float>();
            foreach (Renderer r in grounds)
            {
                Bounds b = r.bounds;
                minX = Mathf.Min(minX, b.min.x);
                maxX = Mathf.Max(maxX, b.max.x);
                minZ = Mathf.Min(minZ, b.min.z);
                maxZ = Mathf.Max(maxZ, b.max.z);
                float h;
                if (GroundHeightAt(new Vector2(b.center.x, b.center.z), out h)) heights.Add(h);
            }

            heights.Sort();
            float plateauY = heights.Count > 0 ? heights[heights.Count / 2] : 0.76f;
            Vector3 center = new Vector3((minX + maxX) * 0.5f, plateauY, (minZ + maxZ) * 0.5f);

            // For each of the four sides, pick the point with the largest drop-off
            // just outside the walkable ground. This places a warning sign wherever
            // the player could step/jump off the edge of the map.
            List<Vector3> chosen = new List<Vector3>();
            float inset = 1.2f;
            float sampleOut = 3.0f;
            float[] fractions = { 0.15f, 0.32f, 0.50f, 0.68f, 0.85f };
            Vector3 focus = GetPreferredViewerPosition();

            for (int side = 0; side < 4; side++)
            {
                Vector2 outward = side == 0 ? Vector2.right : side == 1 ? Vector2.left : side == 2 ? Vector2.up : Vector2.down;
                Vector3 best = Vector3.zero;
                float bestScore = float.MinValue;
                bool found = false;

                foreach (float f in fractions)
                {
                    Vector2 edgePt;
                    if (side < 2)
                        edgePt = new Vector2(side == 0 ? maxX - inset : minX + inset, Mathf.Lerp(minZ, maxZ, f));
                    else
                        edgePt = new Vector2(Mathf.Lerp(minX, maxX, f), side == 2 ? maxZ - inset : minZ + inset);

                    // Step inward until we stand on walkable meadow ground.
                    Vector2 basePt = edgePt;
                    float innerH = float.NaN;
                    for (int step = 0; step < 7; step++)
                    {
                        if (GroundHeightAt(basePt, out innerH)) break;
                        basePt -= outward * 2.0f;
                        if (step == 6) { innerH = float.NaN; }
                    }
                    if (float.IsNaN(innerH)) continue;

                    float outerH;
                    bool hasOuter = GroundHeightAt(basePt + outward * sampleOut, out outerH);
                    float drop = hasOuter ? (innerH - outerH) : 8.0f;
                    float score = drop - Mathf.Abs(innerH - plateauY) * 0.4f
                                       - Vector3.SqrMagnitude(new Vector3(basePt.x, innerH, basePt.y) - focus) * 0.0008f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = new Vector3(basePt.x, innerH, basePt.y);
                        found = true;
                    }
                }
                if (found) chosen.Add(best);
            }

            return chosen;
        }

        private static bool GroundHeightAt(Vector2 xz, out float height)
        {
            height = 0f;
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(xz.x, 60f, xz.y), Vector3.down, 120f);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in hits)
            {
                string n = h.collider.gameObject.name;
                if (n.StartsWith("PP_Meadow") || n.StartsWith("PP_Lake_Ground") || n.StartsWith("PP_Floor_Tile"))
                {
                    height = h.point.y;
                    return true;
                }
            }
            return false;
        }

        private static int PlaceSigns(Transform parent, List<Vector3> spots, TMP_FontAsset font,
            Material woodDarkMat, Material woodMidMat, Material boardMat,
            Material warnYellowMat, Material warnInkMat, Mesh triangleMesh)
        {
            Vector3 mapCenter = new Vector3(0f, 0f, 4f);
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            int placed = 0;

            foreach (Vector3 spot in spots)
            {
                placed++;
                GameObject sign = new GameObject("BoundarySign_" + placed + "_不要往下跳");
                sign.transform.SetParent(parent, false);
                sign.transform.position = spot;

                Vector3 faceDir = mapCenter - spot;
                faceDir.y = 0f;
                if (faceDir.sqrMagnitude < 0.01f) faceDir = Vector3.forward;
                sign.transform.rotation = Quaternion.LookRotation(faceDir.normalized, Vector3.up);

                // Wooden post
                GameObject post = AddMeshPart(sign.transform, "Post", cube, woodDarkMat,
                    new Vector3(0f, 0.80f, 0f), Quaternion.identity);
                post.transform.localScale = new Vector3(0.13f, 1.60f, 0.13f);

                // Board frame + light plank face
                GameObject frame = AddMeshPart(sign.transform, "BoardFrame", cube, woodMidMat,
                    new Vector3(0f, 1.38f, 0f), Quaternion.identity);
                frame.transform.localScale = new Vector3(1.62f, 0.68f, 0.09f);

                GameObject face = AddMeshPart(sign.transform, "BoardFace", cube, boardMat,
                    new Vector3(0f, 1.38f, 0.050f), Quaternion.identity);
                face.transform.localScale = new Vector3(1.48f, 0.55f, 0.018f);

                // Top and bottom rails for a rustic low-poly look
                GameObject topRail = AddMeshPart(sign.transform, "TopRail", cube, woodDarkMat,
                    new Vector3(0f, 1.74f, 0.03f), Quaternion.identity);
                topRail.transform.localScale = new Vector3(1.68f, 0.06f, 0.13f);
                GameObject bottomRail = AddMeshPart(sign.transform, "BottomRail", cube, woodDarkMat,
                    new Vector3(0f, 1.02f, 0.03f), Quaternion.identity);
                bottomRail.transform.localScale = new Vector3(1.68f, 0.06f, 0.13f);

                // Yellow warning triangle on the left side of the board
                GameObject tri = AddMeshPart(sign.transform, "WarningTriangle", triangleMesh, warnYellowMat,
                    new Vector3(-0.56f, 1.38f, 0.064f), Quaternion.identity);
                GameObject excl = AddMeshPart(sign.transform, "Exclamation", cube, warnInkMat,
                    new Vector3(-0.56f, 1.40f, 0.068f), Quaternion.identity);
                excl.transform.localScale = new Vector3(0.024f, 0.09f, 0.008f);
                GameObject dot = AddMeshPart(sign.transform, "ExclamationDot", cube, warnInkMat,
                    new Vector3(-0.56f, 1.325f, 0.068f), Quaternion.identity);
                dot.transform.localScale = new Vector3(0.024f, 0.024f, 0.008f);

                // Chinese warning text: 不要往下跳
                GameObject textGo = new GameObject("WarningText_不要往下跳");
                textGo.transform.SetParent(sign.transform, false);
                textGo.transform.localPosition = new Vector3(0.14f, 1.38f, 0.068f);
                TextMeshPro tmp = textGo.AddComponent<TextMeshPro>();
                tmp.font = font;
                tmp.text = "不要往下跳";
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.50f, 0.10f, 0.06f);
                tmp.fontSize = 24f;
                tmp.characterSpacing = 2f;
                tmp.enableWordWrapping = false;
                tmp.ForceMeshUpdate();
                Vector3 tb = tmp.textBounds.size;
                if (tb.x > 0.01f)
                    textGo.transform.localScale = Vector3.one * Mathf.Min(1.5f, 1.06f / tb.x);
                // Keep text slightly above board center to compensate for font baseline
                textGo.transform.localPosition = new Vector3(0.14f, 1.38f - tb.y * textGo.transform.localScale.y * 0.5f + 0.16f, 0.068f);
                // 3D TextMeshPro is readable from -Z; rotate so it reads correctly from the sign's +Z front face
                textGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                // Extra floating prompt shown only when the player approaches
                GameObject prompt = new GameObject("ProximityPrompt");
                prompt.transform.SetParent(sign.transform, false);
                prompt.transform.localPosition = new Vector3(0f, 2.15f, 0.06f);
                TextMeshPro promptTmp = prompt.AddComponent<TextMeshPro>();
                promptTmp.font = font;
                promptTmp.text = "前方地图边界，不要往下跳！";
                promptTmp.alignment = TextAlignmentOptions.Center;
                promptTmp.color = new Color(0.95f, 0.22f, 0.12f);
                promptTmp.fontSize = 14f;
                promptTmp.enableWordWrapping = false;
                promptTmp.ForceMeshUpdate();
                Vector3 pb = promptTmp.textBounds.size;
                if (pb.x > 0.01f) prompt.transform.localScale = Vector3.one * Mathf.Min(1.2f, 1.7f / pb.x);
                prompt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                prompt.SetActive(false);

                BoundaryWarningSign behaviour = sign.AddComponent<BoundaryWarningSign>();
                behaviour.proximityPrompt = prompt;
                behaviour.triggerRadius = 3.2f;
            }
            return placed;
        }

        // ---------------------------------------------------------------------
        // Assets / helpers
        // ---------------------------------------------------------------------

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Fonts");
            EnsureFolder(AssetRoot);
            EnsureFolder(AssetRoot + "/Materials");
            EnsureFolder(AssetRoot + "/Meshes");
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static TMP_FontAsset GetChineseFont()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            if (existing != null) return existing;

            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new Exception("Chinese font not found at " + FontPath);

            TMP_FontAsset tmp = TMP_FontAsset.CreateFontAsset(
                font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            tmp.name = "SimHei SDF";
            AssetDatabase.CreateAsset(tmp, TmpFontPath);
            if (tmp.atlasTextures != null)
            {
                foreach (Texture2D tex in tmp.atlasTextures)
                {
                    if (tex == null) continue;
                    tex.name = "SimHei SDF Atlas";
                    AssetDatabase.AddObjectToAsset(tex, tmp);
                }
            }
            if (tmp.material != null)
            {
                tmp.material.name = "SimHei SDF Material";
                AssetDatabase.AddObjectToAsset(tmp.material, tmp);
            }
            EditorUtility.SetDirty(tmp);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return tmp;
        }

        private static Material GetFlatMaterial(string name, Color color)
        {
            string path = AssetRoot + "/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = name;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Mesh GetMesh(string name, Func<Mesh> factory)
        {
            string path = AssetRoot + "/Meshes/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = factory();
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh BuildFlatMesh(string name, List<Vector3> verts, List<int> tris, bool autoFlip)
        {
            List<Vector3> outVerts = new List<Vector3>();
            List<Vector3> outNormals = new List<Vector3>();
            List<int> outTris = new List<int>();

            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (autoFlip && Vector3.Dot(n, (a + b + c) / 3f) < 0f)
                {
                    Vector3 tmp = b; b = c; c = tmp;
                    n = -n;
                }
                n.Normalize();
                int idx = outVerts.Count;
                outVerts.Add(a); outVerts.Add(b); outVerts.Add(c);
                outNormals.Add(n); outNormals.Add(n); outNormals.Add(n);
                outTris.Add(idx); outTris.Add(idx + 1); outTris.Add(idx + 2);
            }

            Mesh m = new Mesh { name = name };
            m.SetVertices(outVerts);
            m.SetNormals(outNormals);
            m.SetTriangles(outTris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildOctahedron(string name, float rx, float ry, float rz)
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(rx, 0, 0), new Vector3(-rx, 0, 0),
                new Vector3(0, ry, 0), new Vector3(0, -ry, 0),
                new Vector3(0, 0, rz), new Vector3(0, 0, -rz)
            };
            List<int> t = new List<int>
            {
                0,2,4, 4,2,1, 1,2,5, 5,2,0,
                0,4,3, 4,1,3, 1,5,3, 5,0,3
            };
            return BuildFlatMesh(name, v, t, true);
        }

        private static Mesh BuildPyramid(string name, float rx, float ry, float length)
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(rx, 0, 0), new Vector3(0, ry, 0),
                new Vector3(-rx, 0, 0), new Vector3(0, -ry, 0),
                new Vector3(0, 0, length)
            };
            List<int> t = new List<int> { 0,1,4, 1,2,4, 2,3,4, 3,0,4, 0,3,2, 0,2,1 };
            return BuildFlatMesh(name, v, t, true);
        }

        private static Mesh BuildWedge(string name)
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(0.045f, 0.030f, 0.00f), new Vector3(-0.045f, 0.030f, 0.00f),
                new Vector3(0.035f, -0.010f, 0.00f), new Vector3(-0.035f, -0.010f, 0.00f),
                new Vector3(0.075f, 0.055f, -0.125f), new Vector3(-0.075f, 0.055f, -0.125f)
            };
            List<int> t = new List<int>
            {
                0,1,5, 0,5,4,
                0,4,2, 1,3,5,
                2,3,5, 2,5,4,
                0,2,3, 0,3,1
            };
            return BuildFlatMesh(name, v, t, false);
        }

        private static Mesh BuildWing(string name)
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(0f, 0.015f, 0.060f),
                new Vector3(0.085f, -0.010f, -0.020f),
                new Vector3(0.015f, -0.015f, -0.100f),
                new Vector3(0f, -0.018f, 0.010f)
            };
            List<int> t = new List<int> { 0,1,3, 1,2,3, 0,3,2 };
            return BuildFlatMesh(name, v, t, false);
        }

        private static Mesh BuildPrism(string name, float radiusBottom, float radiusTop, int sides)
        {
            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                v.Add(new Vector3(Mathf.Cos(a) * radiusBottom, -0.5f, Mathf.Sin(a) * radiusBottom));
                v.Add(new Vector3(Mathf.Cos(a) * radiusTop, 0.5f, Mathf.Sin(a) * radiusTop));
            }
            List<int> t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int b0 = i * 2, t0 = i * 2 + 1, b1 = next * 2, t1 = next * 2 + 1;
                t.Add(b0); t.Add(t0); t.Add(t1);
                t.Add(b0); t.Add(t1); t.Add(b1);
            }
            for (int i = 1; i < sides - 1; i++)
            {
                t.Add(1); t.Add(i * 2 + 1); t.Add((i + 1) * 2 + 1);
                t.Add(0); t.Add((i + 1) * 2); t.Add(i * 2);
            }
            return BuildFlatMesh(name, v, t, true);
        }

        private static Mesh BuildTriangle(string name, float halfWidth, float height)
        {
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(0f, height * 0.62f, 0f),
                new Vector3(-halfWidth, -height * 0.38f, 0f),
                new Vector3(halfWidth, -height * 0.38f, 0f)
            };
            List<int> t = new List<int> { 0,1,2, 0,2,1 };
            return BuildFlatMesh(name, v, t, false);
        }

        private static void WriteLog(string text)
        {
            try { File.WriteAllText(LogPath, text, System.Text.Encoding.UTF8); }
            catch { /* ignore log failures */ }
        }
    }
}
