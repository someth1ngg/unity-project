using UnityEngine;

namespace PCVRController
{
    /// <summary>
    /// 无需修改任何场景：点击 Play 后自动在场景中加入电脑端 VR 手柄 rig。
    /// 仅当真实 VR 头显已激活时才让位给官方 XRI 流程；否则在电脑端强制启用并关闭 XROrigin 自带相机，
    /// 避免场景里残留 XROrigin 时（如 Demo_01）电脑端无法行走的问题。
    /// </summary>
    public static class PCVRRigBootstrap
    {
        private const string RigPrefabResourcePath = "PC VR Controller Rig";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void EnsureRig()
        {
            // 已经手动放置了 rig，不重复创建
            if (Object.FindObjectOfType<PCVRControllerRig>() != null)
                return;

            // 只有真实 VR 设备激活时才交给官方 XR 流程，仅把射线改成红色
            if (IsRealVRActive())
            {
                PCVRRayColorizer.ApplyRedRays();
                return;
            }

            DisableXROriginCameras();
            PCVRRayColorizer.DisableLineVisuals();

            GameObject prefab = Resources.Load<GameObject>(RigPrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning("[PCVRController] 找不到资源 " + RigPrefabResourcePath +
                                 "，请确认 Assets/PCVRController/Resources/PC VR Controller Rig.prefab 已导入。");
                return;
            }

            GameObject rig = Object.Instantiate(prefab);
            rig.name = "PC VR Controller Rig (Auto)";
            Debug.Log("[PCVRController] 电脑端 VR 手柄已启动：WASD 行走，鼠标转向，按住鼠标左/右键抓起石头，松开扔出。");
        }

        private static bool IsRealVRActive()
        {
#if ENABLE_VR
            try { return UnityEngine.XR.XRSettings.isDeviceActive; }
            catch { return false; }
#else
            return false;
#endif
        }

        private static void DisableXROriginCameras()
        {
            System.Type xrOriginType = System.Type.GetType(
                "UnityEngine.XR.Interaction.Toolkit.XROrigin, Unity.XR.Interaction.Toolkit", false);
            if (xrOriginType == null) return;
            UnityEngine.Object origin = Object.FindObjectOfType(xrOriginType);
            if (origin == null) return;
            Component root = (Component)origin;
            Camera[] cams = root.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cams.Length; i++) cams[i].enabled = false;
            AudioListener[] listeners = root.GetComponentsInChildren<AudioListener>(true);
            for (int i = 0; i < listeners.Length; i++) listeners[i].enabled = false;
        }
    }
}
