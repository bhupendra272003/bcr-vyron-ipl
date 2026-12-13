using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Application;
using IPLLegends.Franchise;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Tournament;
namespace IPLLegends.Persistence
{
    [Serializable]
    public sealed class CareerSave
    {
        public int schemaVersion = 7;
        public string careerId;
        public string careerName;
        public GameMode gameMode;
        public string seasonId;
        public long createdUtcTicks;
        public long modifiedUtcTicks;
        public int currentSeasonNumber = 1;
        public FranchiseRecord franchise;
        public List<PlayerRecord> squad = new List<PlayerRecord>();
        public PlayingXISelection playingXI;
        public PlayerPerformanceLedgerSnapshot seasonPerformance = new PlayerPerformanceLedgerSnapshot();
        public TournamentSnapshot tournament = new TournamentSnapshot();
        public AuctionRoomSnapshot auction;
        public bool directTradeWindowClosed;
        public TournamentRewardLedgerSnapshot careerRewardLedger = new TournamentRewardLedgerSnapshot();
        public MatchDeliveryEvent latestMatchDelivery;
        public MatchResult latestMatchResult;
        public List<string> completedMilestones = new List<string>();
        public static CareerSave Create(string careerName, GameMode gameMode, string seasonId, FranchiseRecord franchise)
        {
            var now = DateTime.UtcNow.Ticks;
            return new CareerSave
            {
                careerId = Guid.NewGuid().ToString("N"), careerName = careerName.Trim(),
                gameMode = gameMode, seasonId = seasonId == null ? string.Empty : seasonId.Trim(),
                createdUtcTicks = now, modifiedUtcTicks = now, franchise = franchise,
                squad = new List<PlayerRecord>(), playingXI = null, completedMilestones = new List<string>(),
                seasonPerformance = new PlayerPerformanceLedgerSnapshot(), tournament = new TournamentSnapshot(), auction = null,
                careerRewardLedger = new TournamentRewardLedgerSnapshot()
            };
        }
    }
}