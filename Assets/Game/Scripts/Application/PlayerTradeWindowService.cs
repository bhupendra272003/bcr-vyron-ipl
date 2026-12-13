using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    /// <summary>Validates and applies a pre-season Direct Tournament reserve-player trade.</summary>
    public static class PlayerTradeWindowService
    {
        public const int MaximumSquadSize = 25;
        public const int MaximumOverseasPlayers = 8;

        public static bool TryTrade(CareerSave buyer, CareerSave seller, string playerId,
            long transferFee, bool tradeWindowOpen, out string error)
        {
            error = null;
            if (!tradeWindowOpen) return Fail("The Direct Tournament trade window is closed.", out error);
            if (!IsDirectTournamentCareer(buyer) || !IsDirectTournamentCareer(seller))
                return Fail("Both teams must belong to Direct Tournament careers.", out error);
            if (buyer.careerId == seller.careerId || buyer.franchise.franchiseId == seller.franchise.franchiseId)
                return Fail("A team cannot trade with itself.", out error);
            if (!string.Equals(buyer.seasonId, seller.seasonId, StringComparison.Ordinal))
                return Fail("Players can only be traded between teams in the same tournament season.", out error);
            if (transferFee <= 0) return Fail("Transfer fee must be greater than zero.", out error);
            if (buyer.franchise.finance.playerPurse < transferFee)
                return Fail("The buying team does not have enough purse remaining.", out error);

            buyer.squad = buyer.squad ?? new List<PlayerRecord>();
            seller.squad = seller.squad ?? new List<PlayerRecord>();
            if (buyer.squad.Count >= MaximumSquadSize)
                return Fail("The buying team has reached the maximum squad size.", out error);

            PlayerRecord player = seller.squad.Find(p => p != null && p.playerId == playerId);
            if (player == null || player.contract == null || !player.contract.IsActive ||
                player.contract.franchiseId != seller.franchise.franchiseId)
                return Fail("The player is not actively contracted to the selling team.", out error);
            if (buyer.squad.Exists(p => p != null && p.playerId == playerId))
                return Fail("The buying team already has this player.", out error);
            if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
                return Fail("This player's nationality is not eligible for this game season.", out error);
            if (IsInPlayingXI(seller.playingXI, playerId) || IsInPlayingXI(buyer.playingXI, playerId))
                return Fail("Only non-playing/reserve players can be traded; remove the player from every Playing XI first.", out error);

            int buyerOverseas = CountOverseas(buyer.squad);
            bool incomingOverseas = PlayerEligibilityPolicy.CountsAsOverseas(player.countryCode);
            if (incomingOverseas && buyerOverseas >= MaximumOverseasPlayers)
                return Fail("The buying team has reached its overseas-player limit.", out error);

            // All checks are complete. Mutate both career objects together; caller persists both saves.
            seller.squad.Remove(player);
            buyer.squad.Add(player);
            player.contract.franchiseId = buyer.franchise.franchiseId;
            buyer.franchise.finance.playerPurse -= transferFee;
            seller.franchise.finance.playerPurse += transferFee;
            return true;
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

        private static int CountOverseas(List<PlayerRecord> squad)
        {
            int count = 0;
            foreach (PlayerRecord player in squad)
                if (player != null && PlayerEligibilityPolicy.CountsAsOverseas(player.countryCode)) count++;
            return count;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}