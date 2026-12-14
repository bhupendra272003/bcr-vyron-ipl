using System;
using System.Collections.Generic;

namespace IPLLegends.Players
{
    public enum PlayerRole { Batter, WicketKeeperBatter, AllRounder, BowlingAllRounder, Bowler }
    public enum BattingHand { Right, Left }
    public enum BowlingStyle { None, RightArmFast, LeftArmFast, RightArmMedium, LeftArmMedium, OffSpin, LegSpin, LeftArmOrthodox, Chinaman }
    public enum PlayerContractStatus { Unsigned, Active, Released, Expired }
    public enum PlayerInjuryStatus { Fit, ManagingInjury, Injured, Recovering }
    public enum PlayerRosterVerificationStatus { UserProvided, SourceCited, ManuallyReviewed }

    [Serializable]
    public sealed class PlayerRosterProvenance
    {
        public string sourceName;
        public string sourceUrl;
        public string season;
        public long importedUtcTicks;
        public PlayerRosterVerificationStatus verificationStatus = PlayerRosterVerificationStatus.UserProvided;
        public string reviewedBy;
        public string reviewNotes;
        public long reviewedUtcTicks;
    }

    [Serializable]
    public sealed class PlayerAttributes
    {
        public int batting = 50;
        public int technique = 50;
        public int power = 50;
        public int timing = 50;
        public int running = 50;
        public int bowling = 50;
        public int pace = 50;
        public int swing = 50;
        public int spin = 50;
        public int accuracy = 50;
        public int fielding = 50;
        public int catching = 50;
        public int wicketKeeping = 0;
        public int temperament = 50;
        public int leadership = 50;

        public void Clamp()
        {
            batting = Clamp01Hundred(batting); technique = Clamp01Hundred(technique);
            power = Clamp01Hundred(power); timing = Clamp01Hundred(timing);
            running = Clamp01Hundred(running); bowling = Clamp01Hundred(bowling);
            pace = Clamp01Hundred(pace); swing = Clamp01Hundred(swing);
            spin = Clamp01Hundred(spin); accuracy = Clamp01Hundred(accuracy);
            fielding = Clamp01Hundred(fielding); catching = Clamp01Hundred(catching);
            wicketKeeping = Clamp01Hundred(wicketKeeping);
            temperament = Clamp01Hundred(temperament); leadership = Clamp01Hundred(leadership);
        }

        private static int Clamp01Hundred(int value) => Math.Max(0, Math.Min(100, value));
    }

    [Serializable]
    public sealed class PlayerCondition
    {
        public int fitness = 100;
        public int fatigue;
        public int form = 50;
        public int morale = 70;
        public PlayerInjuryStatus injuryStatus = PlayerInjuryStatus.Fit;
        public int injuryRecoveryDays;

        public void Clamp()
        {
            fitness = Clamp01Hundred(fitness);
            fatigue = Clamp01Hundred(fatigue);
            form = Clamp01Hundred(form);
            morale = Clamp01Hundred(morale);
            injuryRecoveryDays = Math.Max(0, injuryRecoveryDays);
        }

        private static int Clamp01Hundred(int value) => Math.Max(0, Math.Min(100, value));
    }

    [Serializable]
    public sealed class PlayerContract
    {
        public string contractId;
        public string franchiseId;
        public long salary;
        public int seasonsRemaining;
        public PlayerContractStatus status = PlayerContractStatus.Unsigned;
        public long signedUtcTicks;

        public bool IsActive => status == PlayerContractStatus.Active && !string.IsNullOrWhiteSpace(franchiseId);

        public static PlayerContract Create(string franchiseId, long salary, int seasons)
        {
            return new PlayerContract
            {
                contractId = Guid.NewGuid().ToString("N"),
                franchiseId = franchiseId == null ? string.Empty : franchiseId.Trim(),
                salary = salary,
                seasonsRemaining = seasons,
                status = PlayerContractStatus.Active,
                signedUtcTicks = DateTime.UtcNow.Ticks
            };
        }
    }

    [Serializable]
    public sealed class PlayerRecord
    {
        public string playerId;
        public string displayName;
        public string countryCode;
        public string countryName;
        public int age = 20;
        public PlayerRole role;
        public BattingHand battingHand = BattingHand.Right;
        public BowlingStyle bowlingStyle;
        public PlayerAttributes attributes = new PlayerAttributes();
        public PlayerCondition condition = new PlayerCondition();
        public PlayerContract contract = new PlayerContract();
        public List<string> secondaryRoles = new List<string>();
        public PlayerRosterProvenance rosterProvenance;
        public long createdUtcTicks;

        public static PlayerRecord Create(string displayName, string countryCode, string countryName,
            int age, PlayerRole role)
        {
            return new PlayerRecord
            {
                playerId = Guid.NewGuid().ToString("N"),
                displayName = displayName == null ? string.Empty : displayName.Trim(),
                countryCode = countryCode == null ? string.Empty : countryCode.Trim().ToUpperInvariant(),
                countryName = countryName == null ? string.Empty : countryName.Trim(),
                age = age,
                role = role,
                attributes = new PlayerAttributes(),
                condition = new PlayerCondition(),
                contract = new PlayerContract(),
                secondaryRoles = new List<string>(),
                createdUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        public void Normalize()
        {
            displayName = displayName == null ? string.Empty : displayName.Trim();
            countryCode = countryCode == null ? string.Empty : countryCode.Trim().ToUpperInvariant();
            countryName = countryName == null ? string.Empty : countryName.Trim();
            attributes = attributes ?? new PlayerAttributes();
            condition = condition ?? new PlayerCondition();
            contract = contract ?? new PlayerContract();
            secondaryRoles = secondaryRoles ?? new List<string>();
            attributes.Clamp();
            condition.Clamp();
        }
    }
}