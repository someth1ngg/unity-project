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
    /// Applies an animated, translucent flowing-water shader to all lake/water
    /// surfaces in Demo_01 and attaches FlowingWaterAnimator so ripples move in
    /// both Edit mode and Play mode.
    /// Menu: Tools -> Forest Decor -> Apply Flowing Water
    /// </summary>
    [InitializeOnLoad]
    public static class FlowingWaterSetup
    {
        private const string PrefsKey = "ForestDecor.FlowingWater.Demo01.v1";
        private const string TargetScene = "Demo_01";
        private const string ShaderName = "ForestDecor/StylizedFlowingWater";
        private const string MaterialPath = "Assets/_Project/Materials/FlowingWater.mat";

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "flowing_water_result.txt");

        static FlowingWaterSetup()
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
                Debug.LogError("[FlowingWater] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Apply Flowing Water")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[FlowingWater] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[FlowingWater] " + e); }
        }

        private static void Build(Scene scene)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                string msg = "Shader not found: " + ShaderName;
                WriteLog("ERROR: " + msg);
                Debug.LogError("[FlowingWater] " + msg);
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                EnsureFolder("Assets/_Project/Materials");
                mat = new Material(shader);
                mat.name = "FlowingWater";
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", new Color(0.36f, 0.72f, 0.92f, 0.62f));
            mat.SetColor("_CrestColor", new Color(0.86f, 0.97f, 1.0f, 1.0f));
            mat.SetFloat("_FlowSpeed", 0.75f);
            mat.SetFloat("_WaveScale", 1.1f);
            mat.SetFloat("_WaveHeight", 0.028f);
            mat.SetFloat("_RippleStrength", 0.55f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            List<string> updated = new List<string>();
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                string n = r.gameObject.name;
                string matName = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                bool isWater = n.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               matName == "PP_Water";
                if (!isWater) continue;

                r.sharedMaterial = mat;
                FlowingWaterAnimator anim = r.gameObject.GetComponent<FlowingWaterAnimator>();
                if (anim == null) anim = r.gameObject.AddComponent<FlowingWaterAnimator>();
                anim.enabled = true;
                EditorUtility.SetDirty(r.gameObject);
                updated.Add(n);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Water surfaces updated: " + updated.Count + "\n" +
                            "Objects: " + string.Join("; ", updated) + "\n" +
                            "Material: " + MaterialPath + "\n" +
                            "Shader: " + ShaderName + "\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[FlowingWater] " + report);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void WriteLog(string text)
        {
            try { File.WriteAllText(LogPath, text, System.Text.Encoding.UTF8); }
            catch { /* ignore */ }
        }
    }
}
