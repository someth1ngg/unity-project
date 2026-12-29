using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

public static class SetupVRProject
{
    public static void Run()
    {
        // 1. Create URP renderer + pipeline asset
        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(renderer, "Assets/Settings/URP Renderer.asset");
        var urp = UniversalRenderPipelineAsset.Create(renderer);
        AssetDatabase.CreateAsset(urp, "Assets/Settings/URP Asset.asset");
        AssetDatabase.SaveAssets();

        GraphicsSettings.defaultRenderPipeline = urp;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        QualitySettings.SetQualityLevel(Mathf.Min(2, QualitySettings.names.Length - 1), false);
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // 2. Enable OpenXR plugin for Standalone
        var perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
        AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Standalone);
        var gen = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
        var mgr = ScriptableObject.CreateInstance<XRManagerSettings>();
        AssetDatabase.CreateAsset(mgr, "Assets/XR/XRManagerSettings.asset");
        gen.Manager = mgr;
        bool openxr = XRPackageMetadataStore.AssignLoader(mgr, "Unity.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Standalone);
        EditorUtility.SetDirty(gen);
        EditorUtility.SetDirty(mgr);
        AssetDatabase.SaveAssets();

        // 3. Verify key scenes load
        string[] scenes = new string[]
        {
            "Assets/Scenes/BasicScene.unity",
            "Assets/Scenes/SampleScene.unity",
            "Assets/Samples/XR Interaction Toolkit/3.1.2/Starter Assets/DemoScene.unity"
        };
        foreach (var s in scenes)
        {
            if (System.IO.File.Exists(s))
            {
                var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                Debug.Log("[SETUP] Loaded scene: " + s + " roots=" + scene.rootCount);
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("[SETUP] DONE. URP=" + (GraphicsSettings.defaultRenderPipeline != null) + " OpenXR=" + openxr);
    }
}
