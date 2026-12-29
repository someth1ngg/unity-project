using UnityEngine;

namespace PCVRController
{
    /// <summary>
    /// 把场景中 XR Interaction Toolkit 的射线（XRInteractorLineVisual）统一改为柔和的浅暖色，
    /// 并缩短射线，避免出生点看到刺眼的红光/红线穿树。
    /// 使用反射访问，避免在没有安装 XRI 的项目里编译报错。
    /// </summary>
    public static class PCVRRayColorizer
    {
        public static readonly Color Red = new Color(1f, 0.9f, 0.72f, 0.45f);
        public const float MaxLineLength = 2.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void OnSceneLoaded()
        {
            ApplyRedRays();
        }

        /// <summary>电脑端模拟手柄自带射线时，关闭 XRI 原始射线，避免场景中出现两条重叠的长红线。</summary>
        public static void DisableLineVisuals()
        {
            System.Type lineVisualType = GetLineVisualType();
            if (lineVisualType == null) return;

            Object[] visuals = Object.FindObjectsOfType(lineVisualType, true);
            if (visuals == null) return;
            foreach (Object obj in visuals)
            {
                if (obj is Behaviour behaviour) behaviour.enabled = false;
            }
            if (visuals.Length > 0)
                Debug.Log("[PCVRController] 已关闭 " + visuals.Length + " 条 XRI 原始射线（电脑端使用自带柔和射线）。");
        }

        static System.Type GetLineVisualType()
        {
            string[] candidates =
            {
                "UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual, Unity.XR.Interaction.Toolkit",
                "UnityEngine.XR.Interaction.Toolkit.XRInteractorLineVisual, Unity.XR.Interaction.Toolkit"
            };
            foreach (string name in candidates)
            {
                System.Type t = System.Type.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        public static void ApplyRedRays()
        {
            System.Type lineVisualType = GetLineVisualType();
            if (lineVisualType == null) return;

            Object[] visuals = Object.FindObjectsOfType(lineVisualType, true);
            if (visuals == null || visuals.Length == 0) return;

            Gradient redGradient = new Gradient();
            redGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Red, 0f),
                    new GradientColorKey(Red, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.45f, 0f),
                    new GradientAlphaKey(0.25f, 1f)
                });

            var setFlag = lineVisualType.GetProperty("setLineColorGradient");
            var validProp = lineVisualType.GetProperty("validColorGradient");
            var invalidProp = lineVisualType.GetProperty("invalidColorGradient");
            var blockedProp = lineVisualType.GetProperty("blockedColorGradient");
            var lengthProp = lineVisualType.GetProperty("lineLength");

            foreach (Object obj in visuals)
            {
                if (setFlag != null && setFlag.CanWrite) setFlag.SetValue(obj, true, null);
                if (validProp != null && validProp.CanWrite) validProp.SetValue(obj, redGradient, null);
                if (invalidProp != null && invalidProp.CanWrite) invalidProp.SetValue(obj, redGradient, null);
                if (blockedProp != null && blockedProp.CanWrite) blockedProp.SetValue(obj, redGradient, null);
                if (lengthProp != null && lengthProp.CanWrite)
                {
                    float current = System.Convert.ToSingle(lengthProp.GetValue(obj, null));
                    if (current > MaxLineLength) lengthProp.SetValue(obj, MaxLineLength, null);
                }
            }

            Debug.Log("[PCVRController] 已将 " + visuals.Length + " 条 XRI 交互射线柔化并缩短。");
        }
    }
}
