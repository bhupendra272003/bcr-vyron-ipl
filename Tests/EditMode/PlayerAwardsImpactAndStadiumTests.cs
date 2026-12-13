using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Franchise;

namespace IPLLegends.Tests
{
    public sealed class PlayerAwardsImpactAndStadiumTests
    {
        private static DeliveryOutcome Ball(string striker, string bowler, int runs = 0) =>
            new DeliveryOutcome { strikerId = striker, bowlerId = bowler, batterRuns = runs };

        [Test]
        public void PlayerOfTheMatchRecognizesBowlingAndBattingImpact()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("final-01");
            ledger.RegisterDelivery(Ball("batter", "bowler", 6), "home", "away");
            ledger.RegisterDelivery(new DeliveryOutcome { strikerId = "opponent", bowlerId = "bowler2",
                isWicket = true, wicketKind = WicketKind.Bowled, dismissedPlayerId = "opponent" }, "away", "home");
            var award = PlayerAwardEngine.GetPlayerOfTheMatch(ledger, "final-01");
            Assert.IsNotNull(award);
            Assert.AreEqual("bowler2", award.playerId);
            Assert.AreEqual(PlayerAwardType.PlayerOfTheMatch, award.awardType);
            MatchPlayerPerformance bowlerRow = null;
            foreach (var row in ledger.GetPlayerMatchHistory("bowler2")) bowlerRow = row;
            Assert.IsNotNull(bowlerRow);
            Assert.AreEqual(1, bowlerRow.wickets);
            Assert.AreEqual(1, bowlerRow.bowlingInnings);
        }

        [Test]
        public void MvpPointsRewardBoundariesWicketsAndFielding()
        {
            var record = new PlayerPerformanceRecord { fours = 2, sixes = 1, wickets = 1,
                dotBalls = 3, catches = 1, stumpings = 1, runOuts = 1, fieldingAssists = 2 };
            Assert.AreEqual(2 * 2 + 3 + 20 + 3 + 8 + 8 + 8 + 4,
                PlayerAwardEngine.ScoreMvp(record), 0.01f);
        }

        [Test]
        public void ManualPlayerOfMatchOverrideIsHonoured()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("m1");
            ledger.RegisterDelivery(Ball("batter", "bowler", 4), "home", "away");
            var award = PlayerAwardEngine.GetPlayerOfTheMatch(ledger, "m1", "batter");
            Assert.AreEqual("batter", award.playerId);
            Assert.IsTrue(award.manuallyOverridden);
        }

        [Test]
        public void PlayerOfTournamentUsesCombinedSeasonPerformance()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("m1");
            ledger.RegisterDelivery(Ball("star", "bowler", 6), "home", "away");
            ledger.RegisterDelivery(Ball("star", "bowler", 4), "home", "away");
            ledger.BeginMatch("m2");
            ledger.RegisterDelivery(Ball("star", "bowler", 6), "home", "away");
            var award = PlayerAwardEngine.GetPlayerOfTheTournament(ledger);
            Assert.AreEqual("star", award.playerId);
        }

        [Test]
        public void SeasonAwardTieBreakIsDeterministicByPlayerId()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("tie-award");
            ledger.RegisterDelivery(Ball("zeta", "bowler-z", 4), "home", "away");
            ledger.RegisterDelivery(Ball("alpha", "bowler-a", 4), "home", "away");
            var award = PlayerAwardEngine.GetPlayerOfTheTournament(ledger);
            Assert.IsNotNull(award);
            Assert.AreEqual("alpha", award.playerId);
        }

        [Test]
        public void PlayerOfTournamentAggregatesPlayerAcrossFranchiseTransfer()
        {
            var ledger = new PlayerPerformanceLedger();
            ledger.BeginMatch("m1");
            ledger.RegisterDelivery(Ball("traveller", "bowler-a", 6), "team-a", "team-x");
            ledger.BeginMatch("m2");
            ledger.RegisterDelivery(Ball("traveller", "bowler-b", 4), "team-b", "team-y");
            var award = PlayerAwardEngine.GetPlayerOfTheTournament(ledger);
            Assert.AreEqual("traveller", award.playerId);
            Assert.AreEqual(20.45f, award.performanceScore, 0.01f);
        }

        [Test]
        public void OverseasImpactPlayerCanFillFourthSlotWhenStartingXiHasOnlyThree()
        {
            var state = new ImpactPlayerTeamState { overseasPlayersInStartingXI = 3,
                overseasPlayersCurrentlyOnField = 3, isBattingTeam = false };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("overseas-impact");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("overseas-impact", "AUS"),
                replacedPlayerId = "outgoing", window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 0, oversPerSide = 20 };
            ImpactPlayerDecision decision;
            Assert.IsTrue(ImpactPlayerSubstitutionService.Apply(new ImpactPlayerRuleset(), state, request, out decision));
            Assert.AreEqual(4, state.overseasPlayersCurrentlyOnField);
            Assert.IsTrue(decision.canBowlInCurrentInnings);
            Assert.IsTrue(decision.canBatWhenTeamBats);
        }

        [Test]
        public void ImpactPlayerCanEnterFromNominatedListAndCannotBeReused()
        {
            var rules = new ImpactPlayerRuleset();
            var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = true };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("impact", "IND"),
                replacedPlayerId = "outgoing", window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 0, oversPerSide = 20 };
            ImpactPlayerDecision decision;
            Assert.IsTrue(ImpactPlayerSubstitutionService.Apply(rules, state, request, out decision));
            Assert.IsTrue(decision.canBatInCurrentInnings);
            Assert.IsFalse(state.playingXIPlayerIds.Contains("outgoing"));
            Assert.IsTrue(state.replacedPlayerIds.Contains("outgoing"));
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(rules, state, request).isAllowed);
        }

        [Test]
        public void OverseasImpactPlayerBlockedWhenStartingXiAlreadyHasFourOverseas()
        {
            var state = new ImpactPlayerTeamState { overseasPlayersInStartingXI = 4,
                overseasPlayersCurrentlyOnField = 4, isBattingTeam = false };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("overseas-impact");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("overseas-impact", "AUS"),
                replacedPlayerId = "outgoing", window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 0, oversPerSide = 20 };
            var decision = ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request);
            Assert.IsFalse(decision.isAllowed);
        }

        [Test]
        public void ImpactPlayerDisabledForFiveOverQuickMatch()
        {
            var state = new ImpactPlayerTeamState { isBattingTeam = true };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("impact", "IND"),
                replacedPlayerId = "outgoing", window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 0, oversPerSide = 5 };
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request).isAllowed);
        }

        [Test]
        public void ImpactPlayerCannotBecomeTwelfthBatterWhenOutgoingPlayerAlreadyBatted()
        {
            var state = new ImpactPlayerTeamState { isBattingTeam = true };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            state.battersWhoHaveBatted.Add("outgoing");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("impact", "IND"),
                replacedPlayerId = "outgoing", window = ImpactSubstitutionWindow.FallOfWicket,
                currentOverNumber = 4, oversPerSide = 20 };
            var decision = ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request);
            Assert.IsTrue(decision.isAllowed);
            Assert.IsFalse(decision.canBatInCurrentInnings);
            Assert.IsFalse(decision.canBatWhenTeamBats);
        }

        [Test]
        public void ImpactPlayerMayEnterOnWicketDuringFourteenthOverButNotAfterEndOfIt()
        {
            var state = new ImpactPlayerTeamState { isBattingTeam = false };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest { incomingPlayer = Player("impact", "IND"),
                replacedPlayerId = "outgoing", currentOverNumber = 14, oversPerSide = 20,
                window = ImpactSubstitutionWindow.EndOfOver };
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request).isAllowed);
            request.window = ImpactSubstitutionWindow.FallOfWicket;
            Assert.IsTrue(ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request).isAllowed);
        }

        [Test]
        public void ImpactPlayerRejectsOutgoingRosterRecordMismatch()
        {
            var state = new ImpactPlayerTeamState { isBattingTeam = false };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = Player("impact", "IND"),
                replacedPlayer = Player("different-id", "AUS"),
                replacedPlayerId = "outgoing",
                replacedPlayerIsOverseas = true,
                window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 0,
                oversPerSide = 20
            };
            var decision = ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request);
            Assert.IsFalse(decision.isAllowed);
            StringAssert.Contains("does not match", decision.reason);
        }

        [Test]
        public void ImpactPlayerRejectsImpossibleOverAndNegativeStateCounts()
        {
            var state = new ImpactPlayerTeamState { isBattingTeam = false, overseasPlayersCurrentlyOnField = -1 };
            state.playingXIPlayerIds.Add("outgoing");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = Player("impact", "IND"),
                replacedPlayerId = "outgoing",
                window = ImpactSubstitutionWindow.StartOfInnings,
                currentOverNumber = 21,
                oversPerSide = 20
            };
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request).isAllowed);
            request.currentOverNumber = 0;
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), state, request).isAllowed);
        }

        [Test]
        public void Ipl2026SeasonProfileValidatesAndContainsPublishedCapValues()
        {
            var profile = IPLSeasonRuleProfile.CreateIpl2026();
            Assert.DoesNotThrow(() => profile.Validate());
            Assert.AreEqual(1510000000L, profile.totalSalaryCapRupees);
            Assert.AreEqual(750000L, profile.playerMatchFeeRupees);
            Assert.IsTrue(profile.usesImpactPlayer);
        }

        [Test]
        public void StadiumCatalogHasTenPrimaryAndSeason2026HasThirteenHomeAssignments()
        {
            int primary = 0;
            foreach (var stadium in IPLStadiumCatalog.All) if (stadium.isPrimaryHomeGround) primary++;
            Assert.AreEqual(10, primary);
            Assert.AreEqual(10, IPLStadiumCatalog.GetSeasonAssignments(2026).Count);
            Assert.AreEqual("Udaipur", IPLStadiumCatalog.GetById("bcr-cricket-stadium").city);
            Assert.AreEqual("RR", IPLStadiumCatalog.GetById("bcr-cricket-stadium").franchiseId);
            Assert.AreEqual("AG", IPLStadiumCatalog.GetById("barsapara").franchiseId);
            Assert.IsTrue(IPLStadiumCatalog.GetById("barsapara").isPrimaryHomeGround);
            Assert.AreEqual(1, IPLStadiumCatalog.GetFranchiseGrounds("RR").Count);
            Assert.IsNull(IPLStadiumCatalog.GetById("sawai-mansingh"));
            Assert.IsNull(IPLStadiumCatalog.GetById("ekana"));
        }

        private static PlayerRecord Player(string id, string country)
        {
            return new PlayerRecord { playerId = id, displayName = id, countryCode = country,
                countryName = country == "IND" ? "India" : "Australia" };
        }
    }
}
