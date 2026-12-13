using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Runtime graphics presets for Android. High is a visual target, not a promise
    /// that every device can sustain it; Low prioritizes stable frame pacing and memory.
    /// </summary>
    public enum MobileGraphicsPreset
    {
        Low = 0,
        Balanced = 1,
        High = 2
    }

    public static class MobileGraphicsQuality
    {
        private const string PreferenceKey = "BCR.IPLLegends.GraphicsPreset";
        public static MobileGraphicsPreset Current { get; private set; } = MobileGraphicsPreset.Balanced;

        public static void ApplySavedOrDefault()
        {
            int fallback = SystemInfo.systemMemorySize <= 4096 ? (int)MobileGraphicsPreset.Low :
                (int)MobileGraphicsPreset.Balanced;
            int value = PlayerPrefs.GetInt(PreferenceKey, fallback);
            Apply((MobileGraphicsPreset)Mathf.Clamp(value, 0, 2), true);
        }

        public static void Apply(MobileGraphicsPreset preset)
        {
            Apply(preset, false);
        }

        private static void Apply(MobileGraphicsPreset preset, bool skipSave)
        {
            Current = preset;
            QualitySettings.vSyncCount = 0;
            QualitySettings.anisotropicFiltering = preset == MobileGraphicsPreset.High
                ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;

            switch (preset)
            {
                case MobileGraphicsPreset.Low:
                    UnityEngine.Application.targetFrameRate = 30;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = 22f;
                    QualitySettings.lodBias = 0.75f;
                    QualitySettings.maximumLODLevel = 1;
                    break;
                case MobileGraphicsPreset.High:
                    UnityEngine.Application.targetFrameRate = 60;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = 65f;
                    QualitySettings.lodBias = 1.5f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
                default:
                    UnityEngine.Application.targetFrameRate = 45;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = 38f;
                    QualitySettings.lodBias = 1f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
            }

            if (!skipSave)
            {
                PlayerPrefs.SetInt(PreferenceKey, (int)preset);
                PlayerPrefs.Save();
            }
        }
    }
}