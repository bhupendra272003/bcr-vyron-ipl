using System;
using System.Collections.Generic;

namespace IPLLegends.Franchise
{
    public enum FranchiseAcquisitionType { Created, Acquired }
    public enum StaffRole
    {
        ChiefExecutiveOfficer, Director, TeamManager, HeadCoach, AssistantCoach,
        BattingCoach, BowlingCoach, FieldingCoach, Analyst, Scout, Physiotherapist,
        FitnessTrainer, TeamDoctor, MediaManager, OperationsManager
    }

    [Serializable]
    public sealed class FranchiseBranding
    {
        public string franchiseName;
        public string shortName;
        public string city;
        public string ownerName;
        public string primaryColor = "#142B52";
        public string secondaryColor = "#F5B83D";
        public string logoAssetKey = "logos/default";
        public string homeGroundId;
        public List<string> homeGroundIds = new List<string>();
        public string homeGroundName;
        public string homeGroundCity;
        public string homeKitAssetKey = "kits/default-home";
        public string awayKitAssetKey = "kits/default-away";

        public void NormalizeHomeGrounds()
        {
            if (homeGroundIds == null) homeGroundIds = new List<string>();
            if (!string.IsNullOrWhiteSpace(homeGroundId) && !homeGroundIds.Contains(homeGroundId))
                homeGroundIds.Insert(0, homeGroundId);
            homeGroundIds.RemoveAll(string.IsNullOrWhiteSpace);
            if (homeGroundIds.Count > 0) homeGroundId = homeGroundIds[0];
        }
    }

    [Serializable]
    public sealed class StaffContract
    {
        public string contractId;
        public string staffMemberId;
        public StaffRole role;
        public string displayName;
        public long annualSalary;
        public int seasonsRemaining;
        public long signedUtcTicks;

        public static StaffContract Create(StaffRole role, string displayName, long annualSalary, int seasons)
        {
            return new StaffContract
            {
                contractId = Guid.NewGuid().ToString("N"),
                staffMemberId = Guid.NewGuid().ToString("N"),
                role = role,
                displayName = displayName == null ? string.Empty : displayName.Trim(),
                annualSalary = annualSalary,
                seasonsRemaining = seasons,
                signedUtcTicks = DateTime.UtcNow.Ticks
            };
        }
    }

    [Serializable]
    public sealed class FranchiseFinance
    {
        public long startingBudget;
        public long remainingBudget;
        public long playerPurse;
        public long staffSalaryCommitment;
        public long operationsReserve;
        public long tournamentPrizeEarnings;
        public long tradeWindowBonusRemaining;
        public string tradeWindowBonusSeasonId;
        public bool tradeWindowBonusGranted;

        public static FranchiseFinance Create(long startingBudget, long playerPurse, long operationsReserve)
        {
            return new FranchiseFinance
            {
                startingBudget = startingBudget,
                remainingBudget = startingBudget - playerPurse - operationsReserve,
                playerPurse = playerPurse,
                operationsReserve = operationsReserve,
                staffSalaryCommitment = 0
            };
        }
    }

    [Serializable]
    public sealed class FranchiseRecord
    {
        public string franchiseId;
        public FranchiseAcquisitionType acquisitionType;
        public FranchiseBranding branding = new FranchiseBranding();
        public FranchiseFinance finance = new FranchiseFinance();
        public List<StaffContract> staff = new List<StaffContract>();
        public long createdUtcTicks;
        public int seasonsOwned;

        public static FranchiseRecord Create(FranchiseBranding branding, FranchiseFinance finance, FranchiseAcquisitionType acquisitionType)
        {
            return new FranchiseRecord
            {
                franchiseId = Guid.NewGuid().ToString("N"),
                acquisitionType = acquisitionType,
                branding = branding,
                finance = finance,
                staff = new List<StaffContract>(),
                createdUtcTicks = DateTime.UtcNow.Ticks,
                seasonsOwned = 0
            };
        }
    }
}
