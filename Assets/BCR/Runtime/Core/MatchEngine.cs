using System;
using System.Linq;
using System.Collections.Generic;
using BCR.IPL.Data;
using UnityEngine;

namespace BCR.IPL.Core
{
    [Serializable]
    public struct DeliveryIntent
    {
        [Range(0,1)] public float timing, power, line, length, pace, swing, spin;
        public bool loft, defend, run, powerplay;
        public string variation;
    }

    [Serializable]
    public struct DeliveryOutcome
    {
        public int batterRuns, extras;
        public bool wicket, wide, noBall;
        public int TotalRuns => batterRuns + extras;
        public bool Legal => !wide && !noBall;
        public bool Four => batterRuns == 4;
        public bool Six => batterRuns == 6;
    }

    public sealed class InningsState
    {
        public int runs, wickets, legalBalls, extras;
        public int strikerIndex, nonStrikerIndex = 1, nextBatterIndex = 2;
        public Dictionary<string,int> bowlerBalls = new Dictionary<string,int>();
        public bool Complete(int max) => legalBalls >= max || wickets >= 10;

        public void AdvanceBatters(int completedBatterRuns, bool wicket, bool endOfOver, int battingCount)
        {
            if (wicket)
                strikerIndex = nextBatterIndex < battingCount ? nextBatterIndex++ : -1;
            else if ((completedBatterRuns & 1) == 1)
                SwapStrike();

            if (endOfOver && strikerIndex >= 0)
                SwapStrike();
        }

        void SwapStrike()
        {
            if (strikerIndex < 0 || nonStrikerIndex < 0) return;
            int previousStriker = strikerIndex;
            strikerIndex = nonStrikerIndex;
            nonStrikerIndex = previousStriker;
        }
    }

    public static class MatchEngine
    {
        public static float Nrr(int rf, int bf, int ra, int ba) =>
            bf <= 0 || ba <= 0 ? 0f : rf * 6f / bf - ra * 6f / ba;

        public static DeliveryOutcome ResolveDelivery(
            PlayerData batter, PlayerData bowler, DeliveryIntent intent,
            Difficulty difficulty, System.Random rng, bool freeHit = false)
        {
            var outcome = new DeliveryOutcome();
            float line = Mathf.Clamp01(intent.line);
            float timing = Mathf.Clamp01(intent.timing);
            float power = Mathf.Clamp01(intent.power);

            outcome.wide = line < .035f || line > .965f || rng.NextDouble() < .018;
            outcome.noBall = !outcome.wide &&
                (intent.variation == "NoBall" || rng.NextDouble() < .009);

            float battingSkill = ((batter?.ratings.batting ?? 55) +
                                  (batter?.ratings.timing ?? 55)) / 200f;
            float bowlingSkill = (bowler?.ratings.accuracy ?? 55) / 100f;
            float difficultyBias = difficulty == Difficulty.Easy ? -.018f :
                                   difficulty == Difficulty.Hard ? .025f : 0f;
            float mistime = 1f - timing;
            float variationBoost = intent.variation == "Yorker" ? .018f :
                                   intent.variation == "Bouncer" ? .012f : 0f;
            float wicketChance = Mathf.Clamp(
                .018f + bowlingSkill * .065f - battingSkill * .035f +
                mistime * .07f + difficultyBias + variationBoost, .008f, .22f);

            if (!freeHit && !outcome.wide && !outcome.noBall &&
                rng.NextDouble() < wicketChance)
                outcome.wicket = true;

            if (!outcome.wicket && !outcome.wide)
            {
                if (intent.defend)
                {
                    outcome.batterRuns = rng.NextDouble() < .72 ? 0 : 1;
                }
                else
                {
                    double roll = rng.NextDouble();
                    float boundaryBoost = power * .12f + timing * .13f +
                        (intent.loft ? .06f : 0f) + (intent.powerplay ? .08f : 0f);

                    if (roll < .13 - boundaryBoost * .25f) outcome.batterRuns = 0;
                    else if (roll < .48 - boundaryBoost * .2f) outcome.batterRuns = 1;
                    else if (roll < .67) outcome.batterRuns = 2;
                    else if (roll < .73) outcome.batterRuns = 3;
                    else if (roll < .91 - boundaryBoost * .45f) outcome.batterRuns = 4;
                    else if (timing > .45f && power > .45f) outcome.batterRuns = 6;
                    else outcome.batterRuns = 4;

                    if (intent.run && outcome.batterRuns <= 1)
                        outcome.batterRuns++;
                }
            }

            outcome.extras = outcome.wide || outcome.noBall ? 1 : 0;

            if (batter != null)
            {
                if (!outcome.wide) batter.seasonStats.ballsFaced++;
                batter.seasonStats.runs += outcome.batterRuns;
                if (outcome.Four) batter.seasonStats.fours++;
                if (outcome.Six) batter.seasonStats.sixes++;
            }

            if (bowler != null)
            {
                bowler.seasonStats.runsConceded += outcome.TotalRuns;
                if (outcome.Legal) bowler.seasonStats.ballsBowled++;
                if (outcome.wicket) bowler.seasonStats.wickets++;
            }

            return outcome;
        }

        static InningsState Innings(
            TeamData batting, TeamData bowling, SeasonSettings settings,
            System.Random rng, int? target, int oversOverride = 0)
        {
            var state = new InningsState();
            if (batting.players == null) batting.players = new List<PlayerData>();
            if (bowling.players == null) bowling.players = new List<PlayerData>();
            if (batting.players.Count == 0)
                batting.players.Add(new PlayerData { id = "virtual-batter", ratings = new PlayerRatings() });
            state.nonStrikerIndex = batting.players.Count > 1 ? 1 : -1;

            int overs = oversOverride > 0 ? oversOverride : MatchRules.Overs(settings.format);
            int maxBalls = overs * 6;
            int quotaOvers = oversOverride > 0 ? 1 : MatchRules.BowlerQuota(settings.format);
            int bowlerQuota = quotaOvers * 6;

            var bowlers = bowling.players
                .Where(p => p.role == PlayerRole.Bowler || p.role == PlayerRole.AllRounder)
                .ToList();
            int requiredOptions = Mathf.CeilToInt((float)overs / quotaOvers);
            if (bowlers.Count < requiredOptions) bowlers = bowling.players.ToList();
            if (bowlers.Count == 0)
                bowlers.Add(new PlayerData { id = "virtual-bowler", ratings = new PlayerRatings() });

            bool freeHit = false;
            while (!state.Complete(maxBalls) && state.strikerIndex >= 0 &&
                   (!target.HasValue || state.runs <= target.Value))
            {
                int over = state.legalBalls / 6;
                PlayerData bowler = null;

                for (int k = 0; k < bowlers.Count; k++)
                {
                    var candidate = bowlers[(over + k) % bowlers.Count];
                    int used = state.bowlerBalls.TryGetValue(candidate.id, out int balls) ? balls : 0;
                    if (used < bowlerQuota)
                    {
                        bowler = candidate;
                        break;
                    }
                }

                if (bowler == null) break;
                int legalBallsAtOverStart = state.legalBalls;

                while (state.legalBalls < Math.Min(maxBalls, (over + 1) * 6) &&
                       !state.Complete(maxBalls) && state.strikerIndex >= 0 &&
                       (!target.HasValue || state.runs <= target.Value))
                {
                    var striker = batting.players[state.strikerIndex];
                    var intent = new DeliveryIntent
                    {
                        timing = (float)rng.NextDouble(),
                        power = (float)rng.NextDouble(),
                        line = .25f + (float)rng.NextDouble() * .5f,
                        length = (float)rng.NextDouble(),
                        pace = .45f + (float)rng.NextDouble() * .5f,
                        loft = rng.NextDouble() > .65,
                        defend = false,
                        variation = "",
                        powerplay = state.legalBalls / 6 < settings.Powerplay
                    };

                    var outcome = ResolveDelivery(striker, bowler, intent,
                        settings.difficulty, rng, freeHit);
                    state.runs += outcome.TotalRuns;
                    state.extras += outcome.extras;
                    if (outcome.wicket) state.wickets++;

                    if (outcome.Legal)
                    {
                        state.legalBalls++;
                        state.bowlerBalls[bowler.id] =
                            state.bowlerBalls.TryGetValue(bowler.id, out int used) ? used + 1 : 1;
                        freeHit = false;
                    }
                    else if (outcome.noBall)
                    {
                        freeHit = true;
                    }

                    bool endOfOver = outcome.Legal && state.legalBalls % 6 == 0;
                    state.AdvanceBatters(outcome.batterRuns, outcome.wicket,
                        endOfOver, batting.players.Count);
                }

                // A sequence of illegal deliveries must never silently end an innings.
                if (state.legalBalls == legalBallsAtOverStart)
                    continue;
            }

            return state;
        }

        public static MatchResult Simulate(TeamData home, TeamData away, SeasonSettings settings, int seed)
        {
            var rng = new System.Random(seed);
            var first = Innings(home, away, settings, rng, null);
            var second = Innings(away, home, settings, rng, first.runs);
            bool superOver = first.runs == second.runs;
            string winner = second.runs > first.runs ? away.id : home.id;

            if (superOver)
            {
                var superSettings = new SeasonSettings
                {
                    format = TournamentFormat.FiveOver,
                    difficulty = settings.difficulty
                };
                var superFirst = Innings(home, away, superSettings, rng, null, 1);
                var superSecond = Innings(away, home, superSettings, rng, superFirst.runs, 1);
                winner = superSecond.runs > superFirst.runs ? away.id :
                         superSecond.runs < superFirst.runs ? home.id :
                         (rng.Next(2) == 0 ? home.id : away.id);
            }

            foreach (var player in home.players) player.seasonStats.matches++;
            foreach (var player in away.players) player.seasonStats.matches++;
            var playerOfMatch = home.players.Concat(away.players)
                .OrderByDescending(p => p.seasonStats.runs + p.seasonStats.wickets * 20 +
                                        p.ratings.Overall)
                .FirstOrDefault();

            return new MatchResult
            {
                matchId = Guid.NewGuid().ToString("N"),
                homeTeamId = home.id,
                awayTeamId = away.id,
                winnerTeamId = winner,
                homeRuns = first.runs,
                homeWickets = first.wickets,
                homeBalls = first.legalBalls,
                awayRuns = second.runs,
                awayWickets = second.wickets,
                awayBalls = second.legalBalls,
                homeNrrBalls = first.wickets >= 10 ? MatchRules.MaxLegalBalls(settings.format) : first.legalBalls,
                awayNrrBalls = second.wickets >= 10 ? MatchRules.MaxLegalBalls(settings.format) : second.legalBalls,
                wasSuperOver = superOver,
                playerOfMatchId = playerOfMatch?.id
            };
        }
    }
}