using System;
using IPLLegends.Players;
using IPLLegends.Tournament;

namespace IPLLegends.Rules
{
    public enum MatchSessionPhase
    {
        NotStarted,
        FirstInnings,
        FirstInningsAwaitingClose,
        InningsBreak,
        SecondInnings,
        SecondInningsAwaitingClose,
        Completed
    }

    public enum MatchResultType { FirstBattingTeamWonByRuns, SecondBattingTeamWonByWickets, Tie, SuperOverWinner }

    [Serializable]
    public sealed class MatchResult
    {
        public string matchId;
        public string winnerTeamId;
        public string firstBattingTeamId;
        public string secondBattingTeamId;
        public int firstInningsRuns;
        public int firstInningsWickets;
        public int secondInningsRuns;
        public int secondInningsWickets;
        public int oversPerSide;
        public int firstInningsLegalBalls;
        public int secondInningsLegalBalls;
        public bool firstInningsAllOut;
        public bool secondInningsAllOut;
        public MatchResultType resultType;
        public int winningMargin;
        public string summary;
        public SuperOverSeriesSnapshot superOverSeries;
    }

    [Serializable]
    public sealed class MatchDeliveryEvent
    {
        public string matchId;
        public string deliveryId;
        public int inningsNumber;
        public string battingTeamId;
        public string bowlingTeamId;
        public DeliveryOutcome outcome;
        public InningsSnapshot score;
        public MatchSessionPhase phase;
    }

    /// <summary>
    /// Deterministic two-innings match lifecycle. The scene coordinator supplies active batter
    /// identities and drives this model after umpire adjudication; this class owns innings order,
    /// target, scoring-engine replacement and the shared season performance ledger.
    /// </summary>
    public sealed class MatchSessionCoordinator
    {
        private readonly string matchId;
        private readonly string teamOneId;
        private readonly string teamTwoId;
        private readonly string firstBattingTeamId;
        private readonly int oversPerSide;
        private readonly int maxWickets;
        private readonly PlayerPerformanceLedger performanceLedger;
        private InningsScoringEngine scoring;
        private int firstInningsRuns;
        private int firstInningsWickets;
        private int secondInningsRuns;
        private int secondInningsWickets;
        private int firstInningsLegalBalls;
        private int secondInningsLegalBalls;
        private bool firstInningsAllOut;
        private bool secondInningsAllOut;
        private string currentOverBowlerId = string.Empty;
        private int currentOverBowlerConcededRuns;
        private int currentOverLegalBalls;
        private int currentOverNumber = 1;
        private int currentInningsNumber = 1;

        public MatchSessionPhase Phase { get; private set; } = MatchSessionPhase.NotStarted;
        public string BattingTeamId { get; private set; }
        public string BowlingTeamId { get; private set; }
        public int Target => Phase == MatchSessionPhase.SecondInnings ||
                             Phase == MatchSessionPhase.SecondInningsAwaitingClose ? firstInningsRuns + 1 : 0;
        public InningsSnapshot CurrentScore => scoring == null ? default : scoring.Snapshot;
        public PlayerPerformanceLedger Performance => performanceLedger;
        public int GetBatterRuns(string playerId) => scoring == null ? 0 : scoring.GetBatterRuns(playerId);
        public int GetBatterBalls(string playerId) => scoring == null ? 0 : scoring.GetBatterBalls(playerId);
        public int GetBowlerLegalBalls(string playerId) => scoring == null ? 0 : scoring.GetBowlerLegalBalls(playerId);
        public int GetBowlerConcededRuns(string playerId) => scoring == null ? 0 : scoring.GetBowlerConcededRuns(playerId);
        public int GetBowlerWickets(string playerId) => scoring == null ? 0 : scoring.GetBowlerWickets(playerId);
        public MatchResult Result { get; private set; }

        /// <summary>Raised after authoritative score and season-performance updates are committed.</summary>
        public event Action<MatchDeliveryEvent> DeliveryRegistered;
        public event Action<MatchResult> MatchCompleted;
        public event Action<MatchResult> MatchResultUpdated;
        public event Action<Exception> DeliveryObserverFailed;

        public MatchSessionCoordinator(string matchId, string teamOneId, string teamTwoId,
            string firstBattingTeamId, int oversPerSide, int maxWickets = 10,
            PlayerPerformanceLedger sharedSeasonLedger = null)
        {
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match ID is required.", nameof(matchId));
            if (string.IsNullOrWhiteSpace(teamOneId) || string.IsNullOrWhiteSpace(teamTwoId))
                throw new ArgumentException("Two different team IDs are required.");
            string normalizedTeamOne = teamOneId.Trim();
            string normalizedTeamTwo = teamTwoId.Trim();
            string normalizedFirstBatting = firstBattingTeamId == null ? string.Empty : firstBattingTeamId.Trim();
            if (string.Equals(normalizedTeamOne, normalizedTeamTwo, StringComparison.Ordinal))
                throw new ArgumentException("Two different team IDs are required.");
            if (normalizedFirstBatting != normalizedTeamOne && normalizedFirstBatting != normalizedTeamTwo)
                throw new ArgumentException("The first batting team must be one of the match teams.", nameof(firstBattingTeamId));
            if (oversPerSide != 5 && oversPerSide != 10 && oversPerSide != 20)
                throw new ArgumentOutOfRangeException(nameof(oversPerSide));
            if (maxWickets < 1 || maxWickets > 10) throw new ArgumentOutOfRangeException(nameof(maxWickets));

            this.matchId = matchId.Trim();
            this.teamOneId = normalizedTeamOne;
            this.teamTwoId = normalizedTeamTwo;
            this.firstBattingTeamId = normalizedFirstBatting;
            this.oversPerSide = oversPerSide;
            this.maxWickets = maxWickets;
            performanceLedger = sharedSeasonLedger ?? new PlayerPerformanceLedger();
        }

        public void Start()
        {
            EnsurePhase(MatchSessionPhase.NotStarted);
            performanceLedger.BeginMatch(matchId);
            BattingTeamId = firstBattingTeamId;
            BowlingTeamId = OtherTeam(firstBattingTeamId);
            scoring = new InningsScoringEngine(oversPerSide, maxWickets);
            Phase = MatchSessionPhase.FirstInnings;
        }

        public InningsSnapshot RegisterDelivery(DeliveryOutcome outcome, string nonStrikerId)
        {
            return RegisterDelivery(outcome, nonStrikerId, null);
        }

        public InningsSnapshot RegisterDelivery(DeliveryOutcome outcome, string nonStrikerId, string deliveryId)
        {
            if (Phase != MatchSessionPhase.FirstInnings && Phase != MatchSessionPhase.SecondInnings)
                throw new InvalidOperationException("The match is not accepting deliveries in its current phase.");
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (string.IsNullOrWhiteSpace(nonStrikerId) || nonStrikerId == outcome.strikerId)
                throw new ArgumentException("A different non-striker ID is required.", nameof(nonStrikerId));

            outcome.Validate();
            if (!string.IsNullOrWhiteSpace(currentOverBowlerId) && currentOverBowlerId != outcome.bowlerId)
                throw new InvalidOperationException("The bowler cannot change before the current over is complete.");
            if (string.IsNullOrWhiteSpace(outcome.strikerId) || string.IsNullOrWhiteSpace(outcome.bowlerId))
                throw new ArgumentException("The delivery must identify its striker and bowler.", nameof(outcome));
            if (outcome.isWicket && outcome.dismissedPlayerId != outcome.strikerId &&
                outcome.dismissedPlayerId != nonStrikerId)
                throw new InvalidOperationException("The dismissed player must be one of the active batters.");
            // Commit authoritative scoring first so a quota rejection cannot add a phantom batter innings.
            InningsSnapshot snapshot = scoring.RegisterDelivery(outcome);
            performanceLedger.RegisterBatterParticipation(nonStrikerId, BattingTeamId);
            performanceLedger.RegisterDelivery(outcome, BattingTeamId, BowlingTeamId);
            if (string.IsNullOrWhiteSpace(currentOverBowlerId)) currentOverBowlerId = outcome.bowlerId;
            currentOverBowlerConcededRuns += outcome.BowlerConcededRuns;
            if (outcome.IsLegalBall) currentOverLegalBalls++;
            if (currentOverLegalBalls == 6)
            {
                performanceLedger.RegisterCompletedOver(matchId + "|I" + currentInningsNumber + "|O" + currentOverNumber,
                    currentOverBowlerId, BowlingTeamId, currentOverLegalBalls, currentOverBowlerConcededRuns);
                currentOverNumber++;
                currentOverBowlerId = string.Empty;
                currentOverBowlerConcededRuns = 0;
                currentOverLegalBalls = 0;
            }
            if (snapshot.isComplete)
                Phase = Phase == MatchSessionPhase.FirstInnings
                    ? MatchSessionPhase.FirstInningsAwaitingClose
                    : MatchSessionPhase.SecondInningsAwaitingClose;

            PublishDeliveryRegistered(new MatchDeliveryEvent
            {
                matchId = matchId,
                deliveryId = deliveryId,
                inningsNumber = currentInningsNumber,
                battingTeamId = BattingTeamId,
                bowlingTeamId = BowlingTeamId,
                outcome = outcome,
                score = snapshot,
                phase = Phase
            });
            return snapshot;
        }

        public void CloseInnings(string strikerId, string nonStrikerId)
        {
            if (Phase != MatchSessionPhase.FirstInningsAwaitingClose &&
                Phase != MatchSessionPhase.SecondInningsAwaitingClose)
                throw new InvalidOperationException("The innings must be complete before it can be closed.");

            performanceLedger.EndInnings(strikerId, nonStrikerId);
            InningsSnapshot finished = scoring.Snapshot;
            if (Phase == MatchSessionPhase.FirstInningsAwaitingClose)
            {
                firstInningsRuns = finished.runs;
                firstInningsWickets = finished.wickets;
                firstInningsLegalBalls = finished.legalBalls;
                firstInningsAllOut = finished.completionReason == "All out";
                Phase = MatchSessionPhase.InningsBreak;
            }
            else
            {
                secondInningsRuns = finished.runs;
                secondInningsWickets = finished.wickets;
                secondInningsLegalBalls = finished.legalBalls;
                secondInningsAllOut = finished.completionReason == "All out";
                Result = BuildResult();
                Phase = MatchSessionPhase.Completed;
                PublishMatchResult(MatchCompleted, Result);
            }
        }

        /// <summary>Attaches the completed or abandoned Super Over series to a tied regulation result.</summary>
        public void ResolveTieWithSuperOver(SuperOverSeriesService series)
        {
            if (Phase != MatchSessionPhase.Completed || Result == null || Result.resultType != MatchResultType.Tie)
                throw new InvalidOperationException("Only a completed regulation tie can enter a Super Over.");
            if (series == null) throw new ArgumentNullException(nameof(series));
            if (series.Status != SuperOverSeriesStatus.Completed && series.Status != SuperOverSeriesStatus.Abandoned)
                throw new InvalidOperationException("The Super Over series must be completed or abandoned before resolving the regulation tie.");

            SuperOverSeriesSnapshot snapshot = series.ExportSnapshot();
            bool teamsMatch = (snapshot.teamOneId == teamOneId && snapshot.teamTwoId == teamTwoId) ||
                              (snapshot.teamOneId == teamTwoId && snapshot.teamTwoId == teamOneId);
            if (!teamsMatch || snapshot.matchId != matchId)
                throw new InvalidOperationException("The Super Over series must belong to this regulation match and its two teams.");
            if (snapshot.regulationSecondBattingTeamId != Result.secondBattingTeamId)
                throw new InvalidOperationException("The Super Over first-batting order does not match the regulation match.");

            if (series.Status == SuperOverSeriesStatus.Completed)
            {
                if (series.WinnerTeamId != teamOneId && series.WinnerTeamId != teamTwoId)
                    throw new InvalidOperationException("The Super Over winner is not one of the regulation match teams.");
                Result.winnerTeamId = series.WinnerTeamId;
                Result.resultType = MatchResultType.SuperOverWinner;
                Result.winningMargin = 0;
                Result.summary = series.WinnerTeamId + " won after a Super Over.";
            }
            else
            {
                Result.winnerTeamId = null;
                Result.resultType = MatchResultType.Tie;
                Result.summary = "Match tied after the Super Over was abandoned.";
            }
            Result.superOverSeries = snapshot;
            PublishMatchResult(MatchResultUpdated, Result);
        }

        public void StartSecondInnings()
        {
            EnsurePhase(MatchSessionPhase.InningsBreak);
            BattingTeamId = OtherTeam(firstBattingTeamId);
            BowlingTeamId = firstBattingTeamId;
            performanceLedger.BeginInnings();
            currentInningsNumber = 2;
            currentOverNumber = 1;
            currentOverBowlerId = string.Empty;
            currentOverBowlerConcededRuns = 0;
            currentOverLegalBalls = 0;
            scoring = new InningsScoringEngine(oversPerSide, maxWickets, checked(firstInningsRuns + 1));
            Phase = MatchSessionPhase.SecondInnings;
        }

        private void PublishDeliveryRegistered(MatchDeliveryEvent deliveryEvent)
        {
            Action<MatchDeliveryEvent> handlers = DeliveryRegistered;
            if (handlers == null) return;
            foreach (Action<MatchDeliveryEvent> handler in handlers.GetInvocationList())
            {
                try { handler(deliveryEvent); }
                catch (Exception exception)
                {
                    Action<Exception> failures = DeliveryObserverFailed;
                    if (failures == null) continue;
                    foreach (Action<Exception> failure in failures.GetInvocationList())
                    {
                        try { failure(exception); }
                        catch { /* Observer failures must never roll back a committed delivery. */ }
                    }
                }
            }
        }

        private void PublishMatchResult(Action<MatchResult> handlers, MatchResult result)
        {
            if (handlers == null) return;
            foreach (Action<MatchResult> handler in handlers.GetInvocationList())
            {
                try { handler(result); }
                catch (Exception exception)
                {
                    Action<Exception> failures = DeliveryObserverFailed;
                    if (failures == null) continue;
                    foreach (Action<Exception> failure in failures.GetInvocationList())
                    {
                        try { failure(exception); }
                        catch { /* Observer failures must never roll back a committed match result. */ }
                    }
                }
            }
        }

        private MatchResult BuildResult()
        {
            var result = new MatchResult
            {
                matchId = matchId,
                firstBattingTeamId = firstBattingTeamId,
                secondBattingTeamId = OtherTeam(firstBattingTeamId),
                firstInningsRuns = firstInningsRuns,
                firstInningsWickets = firstInningsWickets,
                secondInningsRuns = secondInningsRuns,
                secondInningsWickets = secondInningsWickets,
                oversPerSide = oversPerSide,
                firstInningsLegalBalls = firstInningsLegalBalls,
                secondInningsLegalBalls = secondInningsLegalBalls,
                firstInningsAllOut = firstInningsAllOut,
                secondInningsAllOut = secondInningsAllOut
            };

            if (secondInningsRuns >= firstInningsRuns + 1)
            {
                result.winnerTeamId = result.secondBattingTeamId;
                result.resultType = MatchResultType.SecondBattingTeamWonByWickets;
                result.winningMargin = maxWickets - secondInningsWickets;
                result.summary = result.winnerTeamId + " won by " + result.winningMargin + " wickets.";
            }
            else if (secondInningsRuns == firstInningsRuns)
            {
                result.resultType = MatchResultType.Tie;
                result.summary = "Match tied.";
            }
            else
            {
                result.winnerTeamId = firstBattingTeamId;
                result.resultType = MatchResultType.FirstBattingTeamWonByRuns;
                result.winningMargin = firstInningsRuns - secondInningsRuns;
                result.summary = result.winnerTeamId + " won by " + result.winningMargin + " runs.";
            }
            return result;
        }

        private string OtherTeam(string teamId) => teamId == teamOneId ? teamTwoId : teamOneId;

        private void EnsurePhase(MatchSessionPhase expected)
        {
            if (Phase != expected) throw new InvalidOperationException("Expected match phase " + expected + " but was " + Phase + ".");
        }
    }
}