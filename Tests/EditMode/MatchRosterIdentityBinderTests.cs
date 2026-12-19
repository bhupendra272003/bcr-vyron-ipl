using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class MatchRosterIdentityBinderTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject instance in objects)
                if (instance != null) Object.DestroyImmediate(instance);
            objects.Clear();
        }

        [Test]
        public void ConfigureMapsSelectedOpeningBattersToCreaseAndAnimationIdentities()
        {
            MatchFlowCoordinator coordinator = NewObject("Coordinator").AddComponent<MatchFlowCoordinator>();
            GameObject strikerRoot = NewObject("StrikerEnd");
            BatterGroundingIdentity strikerIdentity = strikerRoot.AddComponent<BatterGroundingIdentity>();
            FieldingEvidenceAnimationRelay strikerRelay = strikerRoot.AddComponent<FieldingEvidenceAnimationRelay>();
            GameObject nonStrikerRoot = NewObject("NonStrikerEnd");
            BatterGroundingIdentity nonStrikerIdentity = nonStrikerRoot.AddComponent<BatterGroundingIdentity>();
            FieldingEvidenceAnimationRelay nonStrikerRelay = nonStrikerRoot.AddComponent<FieldingEvidenceAnimationRelay>();
            GameObject binderRoot = NewObject("RosterBinder");
            MatchRosterIdentityBinder binder = binderRoot.AddComponent<MatchRosterIdentityBinder>();
            SetObject(binder, "strikerEndIdentity", strikerIdentity);
            SetObject(binder, "nonStrikerEndIdentity", nonStrikerIdentity);
            SetObject(binder, "strikerEndRelay", strikerRelay);
            SetObject(binder, "nonStrikerEndRelay", nonStrikerRelay);

            List<PlayerRecord> firstXI = CreateXI("Home");
            List<PlayerRecord> secondXI = CreateXI("Away");
            var data = new MatchBootstrapData
            {
                matchId = "test-match",
                oversPerInnings = 5,
                firstBattingTeamId = "home",
                secondBattingTeamId = "away",
                firstBattingTeamName = "Home",
                secondBattingTeamName = "Away",
                firstBattingXI = firstXI,
                secondBattingXI = secondXI,
                openingStrikerId = firstXI[1].playerId,
                openingNonStrikerId = firstXI[2].playerId,
                openingBowlerId = secondXI[8].playerId
            };

            Assert.IsTrue(coordinator.ConfigureMatchBootstrap(data));
            Assert.IsTrue(binder.Configure(coordinator));
            Assert.AreEqual(data.openingStrikerId, strikerIdentity.BatterId);
            Assert.AreEqual(data.openingStrikerId, strikerRelay.BatterId);
            Assert.AreEqual(data.openingNonStrikerId, nonStrikerIdentity.BatterId);
            Assert.AreEqual(data.openingNonStrikerId, nonStrikerRelay.BatterId);

            SetCoordinatorField(coordinator, "strikerId", data.openingNonStrikerId);
            SetCoordinatorField(coordinator, "nonStrikerId", data.openingStrikerId);
            Assert.IsTrue(binder.ApplyActiveIdentities());
            Assert.AreEqual(data.openingNonStrikerId, strikerIdentity.BatterId);
            Assert.AreEqual(data.openingNonStrikerId, strikerRelay.BatterId);
            Assert.AreEqual(data.openingStrikerId, nonStrikerIdentity.BatterId);
            Assert.AreEqual(data.openingStrikerId, nonStrikerRelay.BatterId);
        }

        [Test]
        public void RejectsMissingSceneIdentityReferences()
        {
            GameObject binderRoot = NewObject("IncompleteBinder");
            MatchRosterIdentityBinder binder = binderRoot.AddComponent<MatchRosterIdentityBinder>();
            GameObject coordinatorRoot = NewObject("Coordinator");
            MatchFlowCoordinator coordinator = coordinatorRoot.AddComponent<MatchFlowCoordinator>();
            Assert.IsFalse(binder.Configure(coordinator));
        }

        private GameObject NewObject(string name)
        {
            var instance = new GameObject(name);
            objects.Add(instance);
            return instance;
        }

        private static List<PlayerRecord> CreateXI(string prefix)
        {
            var result = new List<PlayerRecord>();
            for (int i = 0; i < 11; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.WicketKeeperBatter :
                    (i >= 8 ? PlayerRole.Bowler : PlayerRole.Batter);
                result.Add(PlayerRecord.Create(prefix + " Player " + i, "IND", "India", 24, role));
            }
            return result;
        }

        private static void SetCoordinatorField(MatchFlowCoordinator coordinator, string field, string value)
        {
            typeof(MatchFlowCoordinator).GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(coordinator, value);
        }

        private static void SetObject(object target, string field, Object value)
        {
            typeof(MatchRosterIdentityBinder).GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}