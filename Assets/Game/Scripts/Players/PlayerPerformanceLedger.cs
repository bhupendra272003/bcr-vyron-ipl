using System;
using System.Collections.Generic;
using IPLLegends.Rules;

namespace IPLLegends.Players
{
    public enum PerformanceCategory { OrangeCap, PurpleCap, MostFours, MostSixes, BestStrikeRate, BestBattingAverage, BestEconomy, BestBowlingFigures, MostDotBalls, MostMaidens, MostCatches, MostRunOuts, MostStumpings, TopFielder }

    [Serializable]
    public sealed class PlayerPerformanceRecord
    {
        public string playerId, teamId, displayName;
        public int matches, battingInnings, runs, ballsFaced, fours, sixes, dismissals, notOuts;
        public int bowlingInnings, legalBallsBowled, runsConceded, wickets, wides, noBalls, dotBalls, maidens;
        public int catches, runOuts, stumpings, fieldingAssists;
        public float StrikeRate => ballsFaced == 0 ? 0f : runs * 100f / ballsFaced;
        public float BattingAverage => dismissals == 0 ? (runs > 0 ? runs : 0f) : (float)runs / dismissals;
        public float Economy => legalBallsBowled == 0 ? 0f : runsConceded * 6f / legalBallsBowled;
        public float BowlingAverage => wickets == 0 ? 0f : (float)runsConceded / wickets;
        public float BowlingStrikeRate => wickets == 0 ? 0f : (float)legalBallsBowled / wickets;
        public int FieldingDismissals => catches + runOuts + stumpings;
        public int FieldingImpact => catches * 2 + runOuts * 2 + stumpings * 2 + fieldingAssists;
    }

    [Serializable]
    public sealed class MatchPlayerPerformance
    {
        public string matchId, playerId, teamId;
        public int runs, ballsFaced, fours, sixes, wickets, legalBallsBowled, runsConceded, catches, runOuts, stumpings, fieldingAssists, dismissals, notOuts, dotBalls, wides, noBalls, battingInnings, bowlingInnings, maidens;
        public string displayName;
        public float StrikeRate => ballsFaced == 0 ? 0f : runs * 100f / ballsFaced;
        public float Economy => legalBallsBowled == 0 ? 0f : runsConceded * 6f / legalBallsBowled;
    }

    public sealed class LeaderboardEntry
    {
        public int rank;
        public PlayerPerformanceRecord performance;
        public float primaryValue;
    }

    /// <summary>Records only validated outcomes after umpire adjudication.</summary>
    public sealed partial class PlayerPerformanceLedger
    {
        private readonly List<PlayerPerformanceRecord> players = new List<PlayerPerformanceRecord>();
        private readonly List<MatchPlayerPerformance> matchHistory = new List<MatchPlayerPerformance>();
        private readonly List<string> inningsParticipants = new List<string>();
        private readonly List<string> inningsBowlers = new List<string>();
        private readonly List<string> inningsDismissed = new List<string>();
        private readonly List<string> matchIds = new List<string>();
        private readonly List<string> completedOverIds = new List<string>();
        private string currentMatchId = string.Empty;
        private bool inningsOpen;
        private bool canMarkNotOut = true;

        public IReadOnlyList<PlayerPerformanceRecord> Players => players;
        public IReadOnlyList<MatchPlayerPerformance> MatchHistory => matchHistory;
        public bool HasOpenInnings => inningsOpen;

        public void BeginMatch(string matchId)
        {
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match id is required.", nameof(matchId));
            if (inningsOpen) throw new InvalidOperationException("End the current innings before starting another match.");
            string normalizedId = matchId.Trim();
            if (matchIds.Contains(normalizedId))
                throw new InvalidOperationException("This match ID has already been recorded in the season ledger.");
            currentMatchId = normalizedId;
            matchIds.Add(normalizedId);
            BeginInnings();
        }

        public void BeginInnings()
        {
            if (string.IsNullOrWhiteSpace(currentMatchId))
                throw new InvalidOperationException("BeginMatch must be called before beginning an innings.");
            if (inningsOpen)
                throw new InvalidOperationException("End the current innings before beginning another innings.");
            inningsParticipants.Clear();
            inningsBowlers.Clear();
            inningsDismissed.Clear();
            canMarkNotOut = true;
            inningsOpen = true;
        }

        public void RegisterBatterParticipation(string playerId, string teamId)
        {
            if (!inningsOpen) throw new InvalidOperationException("BeginMatch must be called before registering batters.");
            if (string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(teamId))
                throw new ArgumentException("Player and team IDs are required.");
            if (inningsParticipants.Contains(playerId)) return;
            inningsParticipants.Add(playerId);
            GetOrCreate(playerId, teamId).battingInnings++;
            GetOrCreateMatch(playerId, teamId).battingInnings++;
        }

        public void RegisterPlayerDisplayName(string playerId, string teamId, string displayName)
        {
            if (string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(teamId) || string.IsNullOrWhiteSpace(displayName)) return;
            string normalizedName = displayName.Trim();
            GetOrCreate(playerId, teamId).displayName = normalizedName;
            // Name registration is metadata, not match participation. Update an existing
            // match row if one exists, but do not create a zero-stat appearance.
            foreach (var item in matchHistory)
                if (item.matchId == currentMatchId && item.playerId == playerId && item.teamId == teamId)
                    item.displayName = normalizedName;
        }

        public void RegisterDelivery(DeliveryOutcome outcome, string battingTeamId, string bowlingTeamId)
        {
            if (!inningsOpen) throw new InvalidOperationException("BeginMatch must be called before recording deliveries.");
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            outcome.Validate();
            if (string.IsNullOrWhiteSpace(battingTeamId) || string.IsNullOrWhiteSpace(bowlingTeamId))
                throw new ArgumentException("Both team IDs are required.");

            var batter = GetOrCreate(outcome.strikerId, battingTeamId);
            var bowler = GetOrCreate(outcome.bowlerId, bowlingTeamId);
            var batterMatch = GetOrCreateMatch(outcome.strikerId, battingTeamId);
            var bowlerMatch = GetOrCreateMatch(outcome.bowlerId, bowlingTeamId);
            RegisterBatterParticipation(outcome.strikerId, battingTeamId);
            batter.runs += outcome.batterRuns;
            batterMatch.runs += outcome.batterRuns;
            if (outcome.CountsAsBallFaced) { batter.ballsFaced++; batterMatch.ballsFaced++; }
            if (outcome.batterRuns == 4) { batter.fours++; batterMatch.fours++; }
            if (outcome.batterRuns == 6) { batter.sixes++; batterMatch.sixes++; }
            if (outcome.isWicket)
            {
                var dismissed = GetOrCreate(outcome.dismissedPlayerId, battingTeamId);
                MatchPlayerPerformance dismissedMatch = GetOrCreateMatch(outcome.dismissedPlayerId, battingTeamId);
                if (!inningsParticipants.Contains(outcome.dismissedPlayerId))
                {
                    inningsParticipants.Add(outcome.dismissedPlayerId);
                    dismissed.battingInnings++;
                    dismissedMatch.battingInnings++;
                }
                dismissed.dismissals++;
                GetOrCreateMatch(outcome.dismissedPlayerId, battingTeamId).dismissals++;
                if (!inningsDismissed.Contains(outcome.dismissedPlayerId)) inningsDismissed.Add(outcome.dismissedPlayerId);
            }

            if (!inningsBowlers.Contains(outcome.bowlerId))
            {
                inningsBowlers.Add(outcome.bowlerId);
                bowler.bowlingInnings++;
                bowlerMatch.bowlingInnings++;
            }
            if (outcome.IsLegalBall) { bowler.legalBallsBowled++; bowlerMatch.legalBallsBowled++; }
            bowler.runsConceded += outcome.BowlerConcededRuns;
            bowlerMatch.runsConceded += outcome.BowlerConcededRuns;
            if (outcome.TotalRuns == 0) { bowler.dotBalls++; bowlerMatch.dotBalls++; }
            if (outcome.extraType == ExtraType.Wide) { bowler.wides++; bowlerMatch.wides++; }
            if (outcome.IsNoBall) { bowler.noBalls++; bowlerMatch.noBalls++; }
            if (outcome.CreditsBowlerWithWicket) { bowler.wickets++; bowlerMatch.wickets++; }

            if (!string.IsNullOrWhiteSpace(outcome.fielderId))
            {
                var fielder = GetOrCreate(outcome.fielderId, bowlingTeamId);
                var fielderMatch = GetOrCreateMatch(outcome.fielderId, bowlingTeamId);
                if (outcome.isWicket && outcome.wicketKind == WicketKind.Caught) { fielder.catches++; fielderMatch.catches++; }
                else if (outcome.isWicket && outcome.wicketKind == WicketKind.RunOut) { fielder.runOuts++; fielderMatch.runOuts++; }
                else if (outcome.isWicket && outcome.wicketKind == WicketKind.Stumped) { fielder.stumpings++; fielderMatch.stumpings++; }
                else if (outcome.isWicket) { fielder.fieldingAssists++; fielderMatch.fieldingAssists++; }
            }
            if (!string.IsNullOrWhiteSpace(outcome.assistFielderId) && outcome.isWicket && outcome.assistFielderId != outcome.fielderId)
            {
                GetOrCreate(outcome.assistFielderId, bowlingTeamId).fieldingAssists++;
                GetOrCreateMatch(outcome.assistFielderId, bowlingTeamId).fieldingAssists++;
            }
        }

        /// <summary>Records a completed six-legal-ball over and awards a maiden only when the bowler conceded zero runs.</summary>
        public bool RegisterCompletedOver(string overId, string bowlerId, string bowlingTeamId,
            int legalBalls, int bowlerConcededRuns)
        {
            if (!inningsOpen) throw new InvalidOperationException("BeginMatch must be called before recording overs.");
            if (string.IsNullOrWhiteSpace(overId) || string.IsNullOrWhiteSpace(bowlerId) ||
                string.IsNullOrWhiteSpace(bowlingTeamId))
                throw new ArgumentException("Over, bowler and bowling-team IDs are required.");
            if (legalBalls != 6 || bowlerConcededRuns < 0)
                throw new ArgumentOutOfRangeException(nameof(legalBalls), "A completed over must contain six legal balls and a non-negative conceded-run total.");
            if (completedOverIds.Contains(overId)) return false;
            completedOverIds.Add(overId);
            if (bowlerConcededRuns != 0) return false;
            GetOrCreate(bowlerId, bowlingTeamId).maidens++;
            GetOrCreateMatch(bowlerId, bowlingTeamId).maidens++;
            return true;
        }

        public void EndInnings(string strikerId, string nonStrikerId)
        {
            if (!inningsOpen) return;
            MarkNotOut(strikerId);
            if (nonStrikerId != strikerId) MarkNotOut(nonStrikerId);
            inningsOpen = false;
        }

        public List<LeaderboardEntry> GetLeaderboard(PerformanceCategory category, string teamId = null,
            int minimumBattingBalls = 10, int minimumBowlingBalls = 12)
        {
            var source = string.IsNullOrWhiteSpace(teamId) ? AggregateTournamentPlayers() : players;
            var eligible = new List<PlayerPerformanceRecord>();
            foreach (var p in source)
            {
                if (!string.IsNullOrWhiteSpace(teamId) && p.teamId != teamId) continue;
                if (category == PerformanceCategory.BestStrikeRate && p.ballsFaced < Math.Max(1, minimumBattingBalls)) continue;
                if (category == PerformanceCategory.BestBattingAverage && (p.ballsFaced < Math.Max(1, minimumBattingBalls) || p.dismissals == 0)) continue;
                if ((category == PerformanceCategory.BestEconomy || category == PerformanceCategory.BestBowlingFigures) && p.legalBallsBowled < Math.Max(1, minimumBowlingBalls)) continue;
                if (category == PerformanceCategory.BestBowlingFigures && p.wickets == 0) continue;
                if (category != PerformanceCategory.BestEconomy && category != PerformanceCategory.BestBowlingFigures && Value(category, p) <= 0f) continue;
                eligible.Add(p);
            }
            eligible.Sort((a, b) => Compare(category, a, b));
            var result = new List<LeaderboardEntry>(eligible.Count);
            float previousValue = float.NaN;
            int currentRank = 0;
            for (int i = 0; i < eligible.Count; i++)
            {
                float primary = Value(category, eligible[i]);
                if (i == 0 || Math.Abs(primary - previousValue) > 0.0001f) currentRank = i + 1;
                result.Add(new LeaderboardEntry { rank = currentRank, performance = eligible[i], primaryValue = primary });
                previousValue = primary;
            }
            return result;
        }

        public List<MatchPlayerPerformance> GetPlayerMatchHistory(string playerId)
        {
            var result = new List<MatchPlayerPerformance>();
            foreach (var item in matchHistory) if (item.playerId == playerId) result.Add(item);
            return result;
        }

        public List<PlayerPerformanceRecord> GetTournamentPlayerTotals()
        {
            return AggregateTournamentPlayers();
        }

        private List<PlayerPerformanceRecord> AggregateTournamentPlayers()
        {
            var aggregate = new List<PlayerPerformanceRecord>();
            foreach (var source in players)
            {
                PlayerPerformanceRecord target = null;
                foreach (var item in aggregate)
                    if (item.playerId == source.playerId) { target = item; break; }
                if (target == null)
                {
                    target = new PlayerPerformanceRecord { playerId = source.playerId, teamId = string.Empty, displayName = source.displayName };
                    aggregate.Add(target);
                }
                if (string.IsNullOrWhiteSpace(target.displayName)) target.displayName = source.displayName;
                target.matches += source.matches; target.battingInnings += source.battingInnings;
                target.runs += source.runs; target.ballsFaced += source.ballsFaced;
                target.fours += source.fours; target.sixes += source.sixes;
                target.dismissals += source.dismissals; target.notOuts += source.notOuts;
                target.bowlingInnings += source.bowlingInnings; target.legalBallsBowled += source.legalBallsBowled;
                target.runsConceded += source.runsConceded; target.wickets += source.wickets;
                target.wides += source.wides; target.noBalls += source.noBalls; target.dotBalls += source.dotBalls;
                target.catches += source.catches; target.runOuts += source.runOuts;
                target.stumpings += source.stumpings; target.fieldingAssists += source.fieldingAssists;
                target.maidens += source.maidens;
            }
            return aggregate;
        }

        private void MarkNotOut(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId) || !inningsParticipants.Contains(playerId)) return;
            string teamId = null;
            foreach (var matchRow in matchHistory)
                if (matchRow.matchId == currentMatchId && matchRow.playerId == playerId) { teamId = matchRow.teamId; break; }
            var record = Find(playerId, teamId);
            if (record != null && canMarkNotOut && !inningsDismissed.Contains(playerId)) { record.notOuts++; GetOrCreateMatch(playerId, teamId).notOuts++; }
        }
        private PlayerPerformanceRecord GetOrCreate(string playerId, string teamId)
        {
            var record = Find(playerId, teamId);
            if (record != null) return record;
            record = new PlayerPerformanceRecord { playerId = playerId, teamId = teamId };
            players.Add(record);
            return record;
        }
        private PlayerPerformanceRecord Find(string playerId, string teamId)
        {
            foreach (var p in players) if (p.playerId == playerId && (teamId == null || p.teamId == teamId)) return p;
            return null;
        }
        private MatchPlayerPerformance GetOrCreateMatch(string playerId, string teamId)
        {
            foreach (var p in matchHistory) if (p.matchId == currentMatchId && p.playerId == playerId && p.teamId == teamId) return p;
            var season = GetOrCreate(playerId, teamId);
            var created = new MatchPlayerPerformance
            {
                matchId = currentMatchId, playerId = playerId, teamId = teamId,
                displayName = season.displayName
            };
            matchHistory.Add(created);
            season.matches++;
            return created;
        }
        private static int Compare(PerformanceCategory c, PlayerPerformanceRecord a, PlayerPerformanceRecord b)
        {
            int order = Value(c, b).CompareTo(Value(c, a));
            if (c == PerformanceCategory.BestEconomy) order = Value(c, a).CompareTo(Value(c, b));
            if (order != 0) return order;
            if (c == PerformanceCategory.OrangeCap)
            {
                order = b.StrikeRate.CompareTo(a.StrikeRate);
                if (order != 0) return order;
            }
            if (c == PerformanceCategory.PurpleCap || c == PerformanceCategory.BestBowlingFigures ||
                c == PerformanceCategory.BestEconomy)
            {
                order = a.Economy.CompareTo(b.Economy);
                if (order != 0) return order;
            }
            order = b.runs.CompareTo(a.runs);
            return order != 0 ? order : string.Compare(a.playerId, b.playerId, StringComparison.Ordinal);
        }
        private static float Value(PerformanceCategory c, PlayerPerformanceRecord p)
        {
            switch (c)
            {
                case PerformanceCategory.OrangeCap: return p.runs;
                case PerformanceCategory.PurpleCap: return p.wickets;
                case PerformanceCategory.MostFours: return p.fours;
                case PerformanceCategory.MostSixes: return p.sixes;
                case PerformanceCategory.BestStrikeRate: return p.StrikeRate;
                case PerformanceCategory.BestBattingAverage: return p.BattingAverage;
                case PerformanceCategory.BestEconomy: return p.Economy;
                case PerformanceCategory.BestBowlingFigures: return p.wickets * 1000f - p.runsConceded;
                case PerformanceCategory.MostDotBalls: return p.dotBalls;
                case PerformanceCategory.MostMaidens: return p.maidens;
                case PerformanceCategory.MostCatches: return p.catches;
                case PerformanceCategory.MostRunOuts: return p.runOuts;
                case PerformanceCategory.MostStumpings: return p.stumpings;
                case PerformanceCategory.TopFielder: return p.FieldingImpact;
                default: return 0f;
            }
        }
    }
}
