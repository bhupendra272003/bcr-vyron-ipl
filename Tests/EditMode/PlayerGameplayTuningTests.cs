using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class PlayerGameplayTuningTests
    {
        [Test]
        public void NeutralAttributesProduceNeutralGameplayMultipliers()
        {
            var attributes = new PlayerAttributes
            {
                power = 50, technique = 50, pace = 50, swing = 50, spin = 50, accuracy = 50
            };
            Assert.AreEqual(1f, PlayerGameplayTuning.BattingPowerMultiplier(attributes), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.TimingToleranceMultiplier(attributes), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.BowlingSpeedMultiplier(attributes), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.SwingMultiplier(attributes), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.SpinMultiplier(attributes), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.AccuracySpreadMultiplier(attributes), 0.0001f);
        }

        [Test]
        public void HighAndLowAttributesStayWithinDesignedGameplayBounds()
        {
            var low = new PlayerAttributes { power = 0, technique = 0, pace = 0, swing = 0, spin = 0, accuracy = 0 };
            var high = new PlayerAttributes { power = 100, technique = 100, pace = 100, swing = 100, spin = 100, accuracy = 100 };

            Assert.AreEqual(0.78f, PlayerGameplayTuning.BattingPowerMultiplier(low), 0.0001f);
            Assert.AreEqual(1.22f, PlayerGameplayTuning.BattingPowerMultiplier(high), 0.0001f);
            Assert.AreEqual(0.8f, PlayerGameplayTuning.TimingToleranceMultiplier(low), 0.0001f);
            Assert.AreEqual(1.2f, PlayerGameplayTuning.TimingToleranceMultiplier(high), 0.0001f);
            Assert.AreEqual(0.88f, PlayerGameplayTuning.BowlingSpeedMultiplier(low), 0.0001f);
            Assert.AreEqual(1.12f, PlayerGameplayTuning.BowlingSpeedMultiplier(high), 0.0001f);
            Assert.AreEqual(0.65f, PlayerGameplayTuning.SwingMultiplier(low), 0.0001f);
            Assert.AreEqual(1.35f, PlayerGameplayTuning.SwingMultiplier(high), 0.0001f);
            Assert.AreEqual(1.3f, PlayerGameplayTuning.AccuracySpreadMultiplier(low), 0.0001f);
            Assert.AreEqual(0.7f, PlayerGameplayTuning.AccuracySpreadMultiplier(high), 0.0001f);
        }


        [Test]
        public void FieldingAndCatchingAttributesProduceBoundedMultipliers()
        {
            var low = new PlayerAttributes { fielding = 0, catching = 0 };
            var neutral = new PlayerAttributes { fielding = 50, catching = 50 };
            var high = new PlayerAttributes { fielding = 100, catching = 100 };

            Assert.AreEqual(0.82f, PlayerGameplayTuning.FieldingMovementMultiplier(low), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.FieldingMovementMultiplier(neutral), 0.0001f);
            Assert.AreEqual(1.18f, PlayerGameplayTuning.FieldingMovementMultiplier(high), 0.0001f);
            Assert.AreEqual(0.75f, PlayerGameplayTuning.CatchingControlMultiplier(low), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.CatchingControlMultiplier(neutral), 0.0001f);
            Assert.AreEqual(1.25f, PlayerGameplayTuning.CatchingControlMultiplier(high), 0.0001f);
        }

        [Test]
        public void MissingAttributesUseNeutralTuning()
        {
            Assert.AreEqual(1f, PlayerGameplayTuning.BattingPowerMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.TimingToleranceMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.BowlingSpeedMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.SwingMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.SpinMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.AccuracySpreadMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.FieldingMovementMultiplier(null), 0.0001f);
            Assert.AreEqual(1f, PlayerGameplayTuning.CatchingControlMultiplier(null), 0.0001f);
        }
    }
}