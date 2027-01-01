using System;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>Deterministic translation from saved 0-100 player attributes to gameplay tuning.</summary>
    public static class PlayerGameplayTuning
    {
        public static float BattingPowerMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.78f, 1.22f, Clamp01(attributes.power / 100f));
        }

        public static float TimingToleranceMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            // Better technique widens the acceptable timing window without guaranteeing contact.
            return Lerp(0.8f, 1.2f, Clamp01(attributes.technique / 100f));
        }

        public static float BowlingSpeedMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.88f, 1.12f, Clamp01(attributes.pace / 100f));
        }

        public static float SwingMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.65f, 1.35f, Clamp01(attributes.swing / 100f));
        }

        public static float SpinMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.65f, 1.35f, Clamp01(attributes.spin / 100f));
        }

        public static float AccuracySpreadMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(1.3f, 0.7f, Clamp01(attributes.accuracy / 100f));
        }

        public static float FieldingMovementMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.82f, 1.18f, Clamp01(attributes.fielding / 100f));
        }

        public static float CatchingControlMultiplier(PlayerAttributes attributes)
        {
            if (attributes == null) return 1f;
            return Lerp(0.75f, 1.25f, Clamp01(attributes.catching / 100f));
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}