using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    /// <summary>
    /// Creates a new auction room from the selected saved franchise and explicitly
    /// configured AI opponents. Opponent identities are user-authored, not real IPL data.
    /// </summary>
    public static class AuctionRoomSetupService
    {
        public static AuctionRoomService CreateRoom(CareerSave ownerCareer,
            IList<FranchiseBranding> opponentBrandings)
        {
            if (ownerCareer == null) throw new ArgumentNullException(nameof(ownerCareer));
            if (ownerCareer.gameMode != GameMode.FranchiseAuction)
                throw new InvalidOperationException("Only Franchise Auction careers can create an auction room.");
            if (ownerCareer.franchise == null || ownerCareer.franchise.finance == null ||
                string.IsNullOrWhiteSpace(ownerCareer.franchise.franchiseId))
                throw new InvalidOperationException("The selected career has no valid franchise finance record.");
            if (opponentBrandings == null || opponentBrandings.Count < 1)
                throw new ArgumentException("Add at least one AI opponent franchise before starting the auction.", nameof(opponentBrandings));

            var franchises = new List<FranchiseRecord> { ownerCareer.franchise };
            var squads = new Dictionary<string, List<PlayerRecord>>(StringComparer.Ordinal)
            {
                { ownerCareer.franchise.franchiseId, ownerCareer.squad == null
                    ? new List<PlayerRecord>() : new List<PlayerRecord>(ownerCareer.squad) }
            };

            for (int i = 0; i < opponentBrandings.Count; i++)
            {
                FranchiseBranding branding = opponentBrandings[i];
                FranchiseService.ValidateBranding(branding);
                FranchiseFinance ownerFinance = ownerCareer.franchise.finance;
                long opponentStartingBudget = Math.Max(ownerFinance.startingBudget,
                    ownerFinance.playerPurse + ownerFinance.operationsReserve);
                long opponentPurse = ownerFinance.playerPurse;
                long opponentReserve = ownerFinance.operationsReserve;
                if (opponentPurse > opponentStartingBudget - opponentReserve)
                    throw new InvalidOperationException("The owner's current purse and reserve cannot be copied into an AI opponent budget.");

                FranchiseRecord opponent = FranchiseService.CreateFranchise(
                    branding, opponentStartingBudget, opponentPurse, opponentReserve,
                    FranchiseAcquisitionType.Created);
                franchises.Add(opponent);
                squads.Add(opponent.franchiseId, new List<PlayerRecord>());
            }

            return new AuctionRoomService(franchises, squads);
        }
    }
}