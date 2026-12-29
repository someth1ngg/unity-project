using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PCVRController;

/// <summary>
/// 森林疗愈 Demo 一键增强（可重复执行，先清理上次生成的内容）：
/// 1) 给 5 个疗愈点补 AudioClip、关闭调试日志；
/// 2) 每个疗愈点挂柔和光环/萤火；
/// 3) 用现成 Pure Poly 花朵/草/蘑菇沿点与道路散布；
/// 4) 添加可拾取花朵、五点完成度提示与下一个点引导光点；
/// 5) 湖面添加扔石入水涟漪；
/// 6) 确保 Demo_01 在 Build Settings 中。
/// 菜单：Tools > Forest Healing > Enhance Demo Scene
/// </summary>
public static class DemoEnhancementSetup
{
    const string GeneratedRoot = "DemoEnhancements_Generated";
    const string PrefabDir = "Assets/Pure Poly/Free Low Poly Nature Pack/Prefabs";
    const string AudioDir = "Assets/_Project/Audio/Points";
    const string DemoScene = "Assets/Pure Poly/Free Low Poly Nature Pack/Scenes/Demo_01.unity";

    [MenuItem("Tools/Forest Healing/Enhance Demo Scene")]
    public static void Enhance()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Forest Healing", "请先退出 Play Mode 再执行增强。", "OK");
            return;
        }

        GameObject pointsRoot = GameObject.Find("HealingPoints");
        if (pointsRoot == null)
        {
            Debug.LogError("[DemoEnhance] 找不到 HealingPoints，请先运行 Setup Healing Interaction System。");
            return;
        }

        HealingPoint[] points = pointsRoot.GetComponentsInChildren<HealingPoint>(true);
        if (points.Length == 0)
        {
            Debug.LogError("[DemoEnhance] HealingPoints 下没有 HealingPoint。");
            return;
        }
        System.Array.Sort(points, (a, b) => string.CompareOrdinal(a.pointId, b.pointId));

        AudioClip[] clips = LoadAudioClips();
        AudioClip chime = LoadPackClip("Magic Spell_Simple Swoosh_6.wav");
        if (chime == null) chime = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/VRTemplateAssets/Audio/Button_14_hover.wav");
        AudioClip enterChime = LoadPackClip("Magic Spell_Short Reverse_1.wav");
        AudioClip completionChime = LoadPackClip("Magic Spell_Coins_2.wav");
        AudioClip stoneImpact = LoadPackClip("Heavy Object Impact 4.wav");

        // 清理上次生成的内容
        GameObject old = GameObject.Find(GeneratedRoot);
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject(GeneratedRoot);
        Undo.RegisterCreatedObjectUndo(root, "Create Demo Enhancements");
        GameObject foliageRoot = new GameObject("Foliage");
        foliageRoot.transform.SetParent(root.transform, false);
        GameObject pickRoot = new GameObject("PickableFlowers");
        pickRoot.transform.SetParent(root.transform, false);

        // 1) 修复音频 + 关闭调试日志 + 光环
        int audioFixed = 0;
        for (int i = 0; i < points.Length; i++)
        {
            HealingPoint hp = points[i];
            hp.debugLog = false;
            hp.enterChime = enterChime;
            hp.enterChimeVolume = 0.16f;
            AudioSource src = hp.source != null ? hp.source : hp.GetComponent<AudioSource>();
            if (src != null && src.clip == null && clips.Length > 0)
            {
                src.clip = clips[i % clips.Length];
                audioFixed++;
            }
            if (hp.GetComponent<HealingPointAura>() != null)
                Undo.DestroyObjectImmediate(hp.GetComponent<HealingPointAura>());
            hp.gameObject.AddComponent<HealingPointAura>();
            EditorUtility.SetDirty(hp);
        }

        // 2) 总控（进度、完成度、引导光点）
        HealingExperienceController controller = root.AddComponent<HealingExperienceController>();
        controller.completionClip = completionChime;
        controller.completionVolume = 0.22f;

        // 3) 载入现成植物预制体
        GameObject daffodil = LoadPrefab("PP_Daffodil_03.prefab");
        GameObject hyacinth = LoadPrefab("PP_Hyacinth_04.prefab");
        GameObject sunflower = LoadPrefab("PP_Sunflower_04.prefab");
        GameObject grassA = LoadPrefab("PP_Grass_11.prefab");
        GameObject grassB = LoadPrefab("PP_Grass_15.prefab");
        GameObject mushOrange = LoadPrefab("PP_Mushroom_Fantasy_Orange_09.prefab");
        GameObject mushPurple = LoadPrefab("PP_Mushroom_Fantasy_Purple_05.prefab");

        GameObject[] flowers = Valid(new[] { daffodil, hyacinth, sunflower });
        GameObject[] grasses = Valid(new[] { grassA, grassB });
        GameObject[] mushrooms = Valid(new[] { mushOrange, mushPurple });

        int placed = 0;
        // 每个疗愈点周围布置花丛 / 草 / 蘑菇
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 center = points[i].transform.position;
            for (int k = 0; k < 5 && flowers.Length > 0; k++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(1.4f, 4.2f);
                placed += TryPlace(flowers[Random.Range(0, flowers.Length)],
                    new Vector3(center.x + Mathf.Cos(ang) * r, 0f, center.z + Mathf.Sin(ang) * r),
                    Random.Range(0.32f, 0.55f), foliageRoot.transform);
            }
            for (int k = 0; k < 2 && grasses.Length > 0; k++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(1.2f, 4.6f);
                placed += TryPlace(grasses[Random.Range(0, grasses.Length)],
                    new Vector3(center.x + Mathf.Cos(ang) * r, 0f, center.z + Mathf.Sin(ang) * r),
                    Random.Range(0.22f, 0.42f), foliageRoot.transform);
            }
            for (int k = 0; k < 2 && mushrooms.Length > 0; k++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(1.1f, 3.6f);
                placed += TryPlace(mushrooms[Random.Range(0, mushrooms.Length)],
                    new Vector3(center.x + Mathf.Cos(ang) * r, 0f, center.z + Mathf.Sin(ang) * r),
                    Random.Range(0.22f, 0.45f), foliageRoot.transform);
            }

            // 可拾取花朵（放在点位附近 1.2m，带 PCVRGrabbable）
            if (flowers.Length > 0)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * 1.15f, 0f, Mathf.Sin(ang) * 1.15f);
                PlacePickableFlower(flowers[0], p, chime, pickRoot.transform);
            }
        }

        // 沿出生点到各点之间的道路两侧补充散布
        Vector3 spawn = GetSpawnPosition();
        Vector3 forward = GetSpawnForward();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        for (int i = 0; i < 32; i++)
        {
            float dist = Random.Range(2f, 32f);
            float side = (Random.Range(0, 2) == 0 ? -1f : 1f) * Random.Range(1.8f, 5.5f);
            Vector3 p = spawn + forward * dist + right * side;
            bool closeToPoint = false;
            foreach (var hp in points)
            {
                Vector3 d = hp.transform.position - p;
                if (d.x * d.x + d.z * d.z < 1.6f) { closeToPoint = true; break; }
            }
            if (closeToPoint) continue;

            GameObject prefab = Random.Range(0, 4) == 0 && mushrooms.Length > 0
                ? mushrooms[Random.Range(0, mushrooms.Length)]
                : (Random.Range(0, 2) == 0 && grasses.Length > 0
                    ? grasses[Random.Range(0, grasses.Length)]
                    : (flowers.Length > 0 ? flowers[Random.Range(0, flowers.Length)] : null));
            if (prefab == null) continue;
            placed += TryPlace(prefab, p, Random.Range(0.25f, 0.5f), foliageRoot.transform);
        }

        // 4) 湖面涟漪触发区
        int ripples = SetupWaterRipple(root.transform, clips, stoneImpact);

        // 5) Build Settings
        EnsureBuildSettings();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        Debug.Log($"[DemoEnhance] 完成：修复 {audioFixed} 个音频，散布 {placed} 株植物，{points.Length} 个光环，{points.Length} 朵可拾取花，{ripples} 个水域涟漪区，已保存场景。");
    }

    static AudioClip[] LoadAudioClips()
    {
        string[] names =
        {
            "dragon-studio-dry-leaves-rustling-482874.mp3",
            "soundreality-nature-forest-sound-537925.mp3",
            "sspsurvival-the-sound-of-a-stream-a-spring-stream-the-sound-of-water-109237.mp3",
            "storegraphic-soft-wind-477404.mp3"
        };
        List<AudioClip> list = new List<AudioClip>();
        foreach (string n in names)
        {
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + n);
            if (c != null) list.Add(c);
        }
        return list.ToArray();
    }

    const string PackAudioDir = "Assets/Free Pack";

    static AudioClip LoadPackClip(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(PackAudioDir + "/" + fileName);
    }

    static GameObject LoadPrefab(string file)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + file);
    }

    static GameObject[] Valid(GameObject[] arr)
    {
        List<GameObject> list = new List<GameObject>();
        foreach (var g in arr) if (g != null) list.Add(g);
        return list.ToArray();
    }

    static Vector3 GetSpawnPosition()
    {
        GameObject rig = GameObject.Find("XR Origin (XR Rig)");
        if (rig != null) return rig.transform.position;
        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

    static Vector3 GetSpawnForward()
    {
        Camera cam = Camera.main;
        Vector3 f = cam != null ? cam.transform.forward : Vector3.forward;
        f.y = 0f;
        return f.sqrMagnitude < 0.0001f ? Vector3.forward : f.normalized;
    }

    static int TryPlace(GameObject prefab, Vector3 flatPos, float targetHeight, Transform parent)
    {
        RaycastHit hit;
        if (!Physics.Raycast(new Vector3(flatPos.x, 60f, flatPos.z), Vector3.down, out hit, 120f))
            return 0;
        if (Vector3.Angle(hit.normal, Vector3.up) > 38f) return 0;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = prefab.name + "_Enh";
        go.transform.SetParent(parent, true);
        go.transform.position = hit.point - Vector3.up * 0.02f;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        NormalizeHeight(go, targetHeight * Random.Range(0.85f, 1.15f));
        return 1;
    }

    static void PlacePickableFlower(GameObject prefab, Vector3 flatPos, AudioClip chime, Transform parent)
    {
        RaycastHit hit;
        Vector3 pos = flatPos;
        if (Physics.Raycast(new Vector3(flatPos.x, 60f, flatPos.z), Vector3.down, out hit, 120f))
            pos = hit.point + Vector3.up * 0.02f;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = "PickableFlower_" + prefab.name;
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        NormalizeHeight(go, 0.5f);

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.15f;
        rb.useGravity = false;
        rb.isKinematic = false;

        SphereCollider col = go.GetComponent<SphereCollider>();
        if (col == null) col = go.AddComponent<SphereCollider>();
        col.radius = 0.25f;
        col.center = Vector3.up * 0.25f;

        if (go.GetComponent<PCVRGrabbable>() == null) go.AddComponent<PCVRGrabbable>();
        FlowerPickup pickup = go.GetComponent<FlowerPickup>();
        if (pickup == null) pickup = go.AddComponent<FlowerPickup>();
        pickup.chime = chime;
    }

    static void NormalizeHeight(GameObject go, float targetHeight)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        if (b.size.y > 0.001f)
            go.transform.localScale *= targetHeight / b.size.y;
    }

    static int SetupWaterRipple(Transform parent, AudioClip[] clips, AudioClip impactClip)
    {
        GameObject forest = GameObject.Find("Free_Forest");
        if (forest == null) return 0;

        Bounds lake = new Bounds();
        bool found = false;
        foreach (Renderer r in forest.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.gameObject.name.Contains("Lake")) continue;
            if (!found) { lake = r.bounds; found = true; }
            else lake.Encapsulate(r.bounds);
        }
        if (!found) return 0;

        GameObject zone = new GameObject("WaterRippleZone");
        zone.transform.SetParent(parent, false);
        zone.transform.position = new Vector3(lake.center.x, lake.min.y + 0.12f, lake.center.z);
        BoxCollider box = zone.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(Mathf.Max(1f, lake.size.x), 0.5f, Mathf.Max(1f, lake.size.z));
        WaterRippleTrigger trigger = zone.AddComponent<WaterRippleTrigger>();
        if (clips.Length > 2) { trigger.splashClip = clips[2]; trigger.volume = 0.35f; }
        trigger.impactClip = impactClip;
        trigger.impactVolume = 0.25f;
        return 1;
    }

    static void EnsureBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == DemoScene))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(DemoScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
