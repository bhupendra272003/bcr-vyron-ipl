using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    /// <summary>Validates and applies pre-season Direct Tournament player transfers and swaps.</summary>
    public static class PlayerTradeWindowService
    {
        public const int MinimumSquadSize = 18;
        public const int MaximumSquadSize = 25;
        public const int MaximumOverseasPlayers = 8;
        public const int MaximumOverseasMatchPlayers = 4;
        public const long FullSquadTradeWindowBonus = 20000000L;

        public static long PrepareTradeWindow(CareerSave career)
        {
            if (career == null || career.gameMode != GameMode.DirectTournament ||
                career.franchise == null || career.franchise.finance == null ||
                career.squad == null || string.IsNullOrWhiteSpace(career.seasonId)) return 0L;
            var finance = career.franchise.finance;
            if (!string.Equals(finance.tradeWindowBonusSeasonId, career.seasonId, StringComparison.Ordinal))
            {
                finance.tradeWindowBonusSeasonId = career.seasonId;
                finance.tradeWindowBonusRemaining = 0L;
                finance.tradeWindowBonusGranted = false;
            }
            // Fixed additional ₹2 crore trade-window credit; released-player proceeds are tracked separately.
            if (!finance.tradeWindowBonusGranted)
            {
                finance.tradeWindowBonusRemaining = FullSquadTradeWindowBonus;
                finance.tradeWindowBonusGranted = true;
            }
            return finance.tradeWindowBonusRemaining;
        }

        public static long GetAvailableTradeWindowBudget(CareerSave career)
        {
            if (career == null || career.franchise == null || career.franchise.finance == null) return 0L;
            PrepareTradeWindow(career);
            return career.franchise.finance.playerPurse + career.franchise.finance.tradeWindowBonusRemaining;
        }

        private static bool TryPayTradeFee(CareerSave buyer, long amount)
        {
            PrepareTradeWindow(buyer);
            var finance = buyer.franchise.finance;
            long bonusUsed = Math.Min(finance.tradeWindowBonusRemaining, amount);
            long purseUsed = amount - bonusUsed;
            if (purseUsed > finance.playerPurse) return false;
            finance.tradeWindowBonusRemaining -= bonusUsed;
            finance.playerPurse -= purseUsed;
            return true;
        }

        public static bool TryTrade(CareerSave buyer, CareerSave seller, string playerId,
            long transferFee, bool tradeWindowOpen, out string error)
        {
            error = null;
            if (!tradeWindowOpen) return Fail("The Direct Tournament trade window is closed.", out error);
            if (!AreValidTradeTeams(buyer, seller, out error)) return false;
            if (transferFee <= 0) return Fail("Transfer fee must be greater than zero.", out error);
            if (GetAvailableTradeWindowBudget(buyer) < transferFee)
                return Fail("The buying team does not have enough purse plus trade-window allowance.", out error);
            PlayerRecord player = FindContractedPlayer(seller, playerId, out error);
            if (player == null) return false;
            if (IsInPlayingXI(seller.playingXI, playerId))
                return Fail("Only a non-playing/reserve player can be transferred.", out error);
            if (buyer.squad.Exists(p => p != null && p.playerId == playerId))
                return Fail("The buying team already has this player.", out error);
            if (buyer.squad.Count >= MaximumSquadSize)
                return Fail("The buying team has reached the maximum squad size.", out error);
            if (seller.squad.Count <= MinimumSquadSize)
                return Fail("The selling team must retain at least 18 players. Propose a two-way player swap instead.", out error);
            var buyerAfter = new List<PlayerRecord>(buyer.squad) { player };
            var sellerAfter = new List<PlayerRecord>(seller.squad);
            sellerAfter.Remove(player);
            if (!SquadCompositionPolicy.ValidateComplete(buyerAfter).IsValid)
                return Fail("The buying team's squad would violate squad composition rules.", out error);
            if (!SquadCompositionPolicy.ValidateComplete(sellerAfter).IsValid)
                return Fail("The selling team's squad would violate squad composition rules.", out error);
            seller.squad.Remove(player);
            buyer.squad.Add(player);
            player.contract.franchiseId = buyer.franchise.franchiseId;
            if (!TryPayTradeFee(buyer, transferFee)) throw new InvalidOperationException("Trade budget changed during validation.");
            seller.franchise.finance.playerPurse += transferFee;
            return true;
        }

        public static bool TrySwap(CareerSave teamA, string playerAId, CareerSave teamB, string playerBId,
            long cashAdjustment, bool tradeWindowOpen, out string error)
        {
            error = null;
            if (!tradeWindowOpen) return Fail("The Direct Tournament trade window is closed.", out error);
            if (!AreValidTradeTeams(teamA, teamB, out error)) return false;
            if (cashAdjustment < 0) return Fail("Cash adjustment cannot be negative.", out error);
            if (GetAvailableTradeWindowBudget(teamA) < cashAdjustment)
                return Fail("The paying team does not have enough purse plus trade-window allowance.", out error);
            PlayerRecord playerA = FindContractedPlayer(teamA, playerAId, out error);
            if (playerA == null) return false;
            PlayerRecord playerB = FindContractedPlayer(teamB, playerBId, out error);
            if (playerB == null) return false;
            if (playerAId == playerBId || IsInPlayingXI(teamA.playingXI, playerAId) ||
                IsInPlayingXI(teamB.playingXI, playerBId))
                return Fail("Both players must be different non-playing/reserve players.", out error);
            var aAfter = new List<PlayerRecord>(teamA.squad);
            var bAfter = new List<PlayerRecord>(teamB.squad);
            aAfter.Remove(playerA); aAfter.Add(playerB);
            bAfter.Remove(playerB); bAfter.Add(playerA);
            if (!SquadCompositionPolicy.ValidateComplete(aAfter).IsValid ||
                !SquadCompositionPolicy.ValidateComplete(bAfter).IsValid)
                return Fail("The proposed swap would violate a squad size or nationality limit.", out error);
            teamA.squad.Remove(playerA); teamB.squad.Remove(playerB);
            teamA.squad.Add(playerB); teamB.squad.Add(playerA);
            playerA.contract.franchiseId = teamB.franchise.franchiseId;
            playerB.contract.franchiseId = teamA.franchise.franchiseId;
            if (!TryPayTradeFee(teamA, cashAdjustment)) throw new InvalidOperationException("Trade budget changed during validation.");
            teamB.franchise.finance.playerPurse += cashAdjustment;
            return true;
        }

        private static bool AreValidTradeTeams(CareerSave a, CareerSave b, out string error)
        {
            error = null;
            if (!IsDirectTournamentCareer(a) || !IsDirectTournamentCareer(b))
                return Fail("Both teams must belong to Direct Tournament careers.", out error);
            if (a.careerId == b.careerId || a.franchise.franchiseId == b.franchise.franchiseId)
                return Fail("A team cannot trade with itself.", out error);
            if (!string.Equals(a.seasonId, b.seasonId, StringComparison.Ordinal))
                return Fail("Players can only be traded between teams in the same tournament season.", out error);
            a.squad = a.squad ?? new List<PlayerRecord>();
            b.squad = b.squad ?? new List<PlayerRecord>();
            if (!SquadCompositionPolicy.ValidateComplete(a.squad).IsValid ||
                !SquadCompositionPolicy.ValidateComplete(b.squad).IsValid)
                return Fail("Both teams must have valid 18–25 player squads, no more than eight overseas players and at least one Associate player.", out error);
            return true;
        }

        private static PlayerRecord FindContractedPlayer(CareerSave career, string playerId, out string error)
        {
            error = null;
            PlayerRecord player = career.squad.Find(p => p != null && p.playerId == playerId);
            if (player == null || player.contract == null || !player.contract.IsActive ||
                player.contract.franchiseId != career.franchise.franchiseId)
            {
                Fail("The player is not actively contracted to the stated franchise.", out error);
                return null;
            }
            if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
            {
                Fail("This player's nationality is not eligible for this game season.", out error);
                return null;
            }
            return player;
        }

        private static bool IsDirectTournamentCareer(CareerSave career)
        {
            return career != null && career.gameMode == GameMode.DirectTournament &&
                career.franchise != null && career.franchise.finance != null &&
                !string.IsNullOrWhiteSpace(career.franchise.franchiseId);
        }
        private static bool IsInPlayingXI(PlayingXISelection xi, string playerId)
        {
            return xi != null && xi.playerIds != null && xi.playerIds.Contains(playerId);
        }
        private static bool Fail(string message, out string error) { error = message; return false; }
    }

    public sealed class SquadCompositionResult
    {
        public int SquadSize { get; internal set; }
        public int IndianPlayers { get; internal set; }
        public int OverseasPlayers { get; internal set; }
        public int AssociatePlayers { get; internal set; }
        public List<string> Errors { get; } = new List<string>();
        public bool IsValid => Errors.Count == 0;
    }

    public static class SquadCompositionPolicy
    {
        public const int MinimumSquadSize = 18;
        public const int MaximumSquadSize = 25;
        public const int MaximumOverseasPlayers = 8;
        public static SquadCompositionResult ValidateComplete(IList<PlayerRecord> squad)
        {
            var result = new SquadCompositionResult();
            if (squad == null) { result.Errors.Add("Squad is missing."); return result; }
            result.SquadSize = squad.Count;
            if (result.SquadSize < MinimumSquadSize) result.Errors.Add("A tournament squad must contain at least 18 players.");
            if (result.SquadSize > MaximumSquadSize) result.Errors.Add("A squad cannot contain more than 25 players.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRecord player in squad)
            {
                if (player == null) { result.Errors.Add("Squad contains an empty player record."); continue; }
                if (string.IsNullOrWhiteSpace(player.playerId) || !ids.Add(player.playerId))
                    result.Errors.Add("Squad contains a missing or duplicate player ID.");
                if (player.contract == null || !player.contract.IsActive)
                    result.Errors.Add("Every tournament squad player must have an active contract.");
                if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
                    result.Errors.Add("Player " + player.displayName + " has an ineligible nationality.");
                else if (PlayerEligibilityPolicy.CountsAsOverseas(player.countryCode))
                {
                    result.OverseasPlayers++;
                    if (PlayerEligibilityPolicy.IsAssociateCountry(player.countryCode)) result.AssociatePlayers++;
                }
                else result.IndianPlayers++;
            }
            if (result.OverseasPlayers > MaximumOverseasPlayers)
                result.Errors.Add("A squad may contain no more than eight overseas players, including Associate-nation players.");
            if (result.AssociatePlayers < 1)
                result.Errors.Add("A tournament squad must include at least one Associate-nation player.");
            return result;
        }
    }
}