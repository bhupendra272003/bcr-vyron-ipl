using System.Collections.Generic;
using System.Linq;
using BCR.IPL.Data;

namespace BCR.IPL.Core
{
    public static class AwardsService
    {
        public static List<SeasonAward> Calculate(IEnumerable<PlayerData> players)
        {
            var eligible = (players ?? Enumerable.Empty<PlayerData>())
                .Where(p => p != null && p.seasonStats != null)
                .ToList();
            var awards = new List<SeasonAward>();

            void Add(string name, PlayerData player, float value)
            {
                if (player == null) return;
                awards.Add(new SeasonAward
                {
                    awardName = name,
                    playerId = player.id,
                    playerName = player.fullName,
                    value = value
                });
            }

            var runLeader = eligible.Where(p => p.seasonStats.runs > 0)
                .OrderByDescending(p => p.seasonStats.runs)
                .ThenByDescending(p => p.seasonStats.StrikeRate)
                .FirstOrDefault();
            Add("Orange Cap", runLeader, runLeader == null ? 0 : runLeader.seasonStats.runs);

            var wicketLeader = eligible.Where(p => p.seasonStats.wickets > 0)
                .OrderByDescending(p => p.seasonStats.wickets)
                .ThenBy(p => p.seasonStats.Economy)
                .FirstOrDefault();
            Add("Purple Cap", wicketLeader, wicketLeader == null ? 0 : wicketLeader.seasonStats.wickets);

            var sixLeader = eligible.Where(p => p.seasonStats.sixes > 0)
                .OrderByDescending(p => p.seasonStats.sixes)
                .ThenByDescending(p => p.seasonStats.runs)
                .FirstOrDefault();
            Add("Most Sixes", sixLeader, sixLeader == null ? 0 : sixLeader.seasonStats.sixes);

            var fourLeader = eligible.Where(p => p.seasonStats.fours > 0)
                .OrderByDescending(p => p.seasonStats.fours)
                .ThenByDescending(p => p.seasonStats.runs)
                .FirstOrDefault();
            Add("Most Fours", fourLeader, fourLeader == null ? 0 : fourLeader.seasonStats.fours);

            var strikeRateLeader = eligible.Where(p => p.seasonStats.ballsFaced >= 30)
                .OrderByDescending(p => p.seasonStats.StrikeRate)
                .ThenByDescending(p => p.seasonStats.runs)
                .FirstOrDefault();
            Add("Best Strike Rate", strikeRateLeader,
                strikeRateLeader == null ? 0 : strikeRateLeader.seasonStats.StrikeRate);

            var economyLeader = eligible.Where(p => p.seasonStats.ballsBowled >= 24)
                .OrderBy(p => p.seasonStats.Economy)
                .ThenByDescending(p => p.seasonStats.wickets)
                .FirstOrDefault();
            Add("Best Economy", economyLeader,
                economyLeader == null ? 0 : economyLeader.seasonStats.Economy);

            var playerOfTournament = eligible.Where(p => p.seasonStats.matches > 0)
                .OrderByDescending(p => p.seasonStats.runs + p.seasonStats.wickets * 20)
                .ThenByDescending(p => p.seasonStats.runs)
                .FirstOrDefault();
            Add("Player of the Tournament", playerOfTournament,
                playerOfTournament == null ? 0 :
                playerOfTournament.seasonStats.runs + playerOfTournament.seasonStats.wickets * 20);

            var emergingPlayer = eligible.Where(p => p.age <= 23 && p.seasonStats.matches > 0)
                .OrderByDescending(p => p.seasonStats.runs + p.seasonStats.wickets * 20)
                .ThenByDescending(p => p.seasonStats.runs)
                .FirstOrDefault();
            Add("Emerging Player", emergingPlayer,
                emergingPlayer == null ? 0 :
                emergingPlayer.seasonStats.runs + emergingPlayer.seasonStats.wickets * 20);

            return awards;
        }
    }
}