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
    /// Makes the player sink slightly into the water instead of walking on top of it.
    /// Turns the visible water collider into a trigger and adds an invisible walkable
    /// floor 0.35m below the water surface (same mesh shape), so the CharacterController
    /// stands with its feet submerged while the lake bed remains further below.
    /// Menu: Tools -> Forest Decor -> Apply Water Sink
    /// </summary>
    [InitializeOnLoad]
    public static class WaterSinkSetup
    {
        private const string PrefsKey = "ForestDecor.WaterSink.Demo01.v1";
        private const string TargetScene = "Demo_01";
        private const string FloorObjectName = "WaterSinkFloor";
        private const float SinkDepth = 0.35f;

        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "water_sink_result.txt");

        static WaterSinkSetup()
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
                Debug.LogError("[WaterSink] " + e);
            }
        }

        [MenuItem("Tools/Forest Decor/Apply Water Sink")]
        public static void MenuApply()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != TargetScene)
            {
                Debug.LogWarning("[WaterSink] Please open the Demo_01 scene first.");
                return;
            }
            try { Build(scene); }
            catch (Exception e) { WriteLog("ERROR: " + e); Debug.LogError("[WaterSink] " + e); }
        }

        private static void Build(Scene scene)
        {
            List<string> updated = new List<string>();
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

                // Remove any previously generated sink floor and rebuild cleanly.
                Transform oldFloor = waterGo.transform.Find(FloorObjectName);
                if (oldFloor != null) UnityEngine.Object.DestroyImmediate(oldFloor.gameObject);

                // Disable the surface collider so the player no longer stands on top of the water.
                Collider surfaceCollider = waterGo.GetComponent<Collider>();
                if (surfaceCollider != null)
                {
                    surfaceCollider.isTrigger = true;
                    EditorUtility.SetDirty(surfaceCollider);
                }

                // Invisible walkable floor slightly below the visible water surface.
                GameObject floor = new GameObject(FloorObjectName);
                floor.transform.SetParent(waterGo.transform, false);
                floor.transform.localPosition = new Vector3(0f, -SinkDepth, 0f);
                floor.transform.localRotation = Quaternion.identity;
                floor.transform.localScale = Vector3.one;

                MeshFilter floorMf = floor.AddComponent<MeshFilter>();
                floorMf.sharedMesh = mf.sharedMesh;
                MeshCollider floorCollider = floor.AddComponent<MeshCollider>();
                floorCollider.sharedMesh = mf.sharedMesh;
                floorCollider.isTrigger = false;
                floorCollider.convex = false;

                EditorUtility.SetDirty(waterGo);
                updated.Add(n);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = "Applied to scene: " + scene.name + "\n" +
                            "Water surfaces updated: " + updated.Count + "\n" +
                            "Objects: " + string.Join("; ", updated) + "\n" +
                            "Sink depth: " + SinkDepth.ToString("F2") + " m below water surface\n" +
                            "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            WriteLog(report);
            Debug.Log("[WaterSink] " + report);
        }

        private static void WriteLog(string text)
        {
            try { File.WriteAllText(LogPath, text, System.Text.Encoding.UTF8); }
            catch { /* ignore */ }
        }
    }
}
