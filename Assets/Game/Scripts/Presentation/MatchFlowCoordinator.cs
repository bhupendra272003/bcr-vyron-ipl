using System;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Bridges bowling launch, batting contact, fielding chase, umpire adjudication,
    /// authoritative innings scoring and HUD presentation.
    /// Physics contact never awards runs or wickets by itself.
    /// </summary>
    public sealed class MatchFlowCoordinator : MonoBehaviour
    {
        [Header("Match setup")]
        [SerializeField] private int inningsOvers = 20;
        [SerializeField] private string matchId = "match_01";
        [SerializeField, Min(0)] private int targetRuns;
        [SerializeField] private string battingTeam = "HOME";
        [SerializeField] private string bowlingTeam = "AWAY";
        private string battingTeamDisplayName = "HOME";
        private string bowlingTeamDisplayName = "AWAY";
        [SerializeField] private string strikerId = "batter_01";
        [SerializeField] private string nonStrikerId = "batter_02";
        [SerializeField] private string bowlerId = "bowler_01";
        [SerializeField] private string strikerName = "Striker";
        [SerializeField] private string nonStrikerName = "Non-striker";
        [SerializeField] private string bowlerName = "Bowler";

        [Header("Scene references")]
        [SerializeField] private BowlingDeliveryLaunchController bowlingLauncher;
        [SerializeField] private BattingContactController battingContact;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private MatchHudPresenter hudPresenter;
        [SerializeField] private MatchCommentaryPresenter commentaryPresenter;
        [SerializeField] private Transform ballTarget;
        [SerializeField] private FielderChaseController[] fielders;
        [SerializeField] private FieldingPositioningCoordinator fieldingPositioning;
        [Header("Season fielding rules")]
        [SerializeField] private IPLSeasonRuleProfile seasonRuleProfile;
        [SerializeField] private M34FieldingPhaseInningsBridge fieldingPhaseBridge;

        private int activeInningsNumber = 1;
        private MatchSessionCoordinator matchSession;
        private MatchFlowSessionBridge sessionBridge;
        private readonly FieldingDeliveryPipeline fieldingPipeline = new FieldingDeliveryPipeline();
        private BatterRunningState activeFieldingBatters;
        private string pendingFieldingDismissedId;
        private readonly PlayerPerformanceLedger performanceLedger = new PlayerPerformanceLedger();
        private readonly MatchFlowStateMachine flow = new MatchFlowStateMachine();
        private bool runIntent;
        private bool pendingBatterChange;
        private bool pendingBowlerChange;
        private bool strikerSlotEmpty;
        private int partnershipRuns;
        private int partnershipLegalBalls;
        private int currentOverRuns;
        private int currentOverWickets;
        private int currentOverLegalBalls;
        private string lastStatus = "Ready";
        private string activeDeliveryId;
        private List<PlayerRecord> activeBattingXI;
        private List<PlayerRecord> activeBowlingXI;

        public string ActiveDeliveryId => activeDeliveryId;
        public int InningsOvers => inningsOvers;
        public int ActiveInningsNumber => activeInningsNumber;
        public int TargetRuns => matchSession != null ? matchSession.CurrentScore.target : 0;
        public MatchSessionPhase SessionPhase => matchSession != null ? matchSession.Phase : MatchSessionPhase.NotStarted;
        public MatchResult MatchResult => matchSession != null ? matchSession.Result : null;
        public string ActiveOverId => matchId + "|I" + activeInningsNumber + "|O" + ((matchSession != null ? matchSession.CurrentScore.legalBalls : 0) / 6 + 1);

        public MatchFlowState State => flow.State;
        public string ActiveStrikerId => strikerId;
        public string ActiveNonStrikerId => nonStrikerId;
        public string ActiveBowlerId => bowlerId;
        public InningsSnapshot Score => matchSession != null ? matchSession.CurrentScore : default;
        public PlayerPerformanceLedger Performance => performanceLedger;
        public bool RunIntent => runIntent;

        /// <summary>
        /// Configures the season fielding-phase bridge before the first delivery.
        /// The profile must match this scene's selected innings format.
        /// </summary>
        public bool ConfigureFieldingPhaseRules(IPLSeasonRuleProfile profile)
        {
            if (profile == null || matchSession == null || matchSession.CurrentScore.legalBalls != 0 ||
                activeInningsNumber != 1 || fieldingPhaseBridge == null)
                return false;

            seasonRuleProfile = profile;
            if (!fieldingPhaseBridge.Configure(profile, inningsOvers))
                return false;
            return fieldingPhaseBridge.BeginInnings(activeInningsNumber);
        }

        /// <summary>
        /// Replaces the scene's placeholder setup with two validated, locally saved team XIs.
        /// Must be called before the first delivery.
        /// </summary>
        public bool ConfigureMatchBootstrap(MatchBootstrapData data)
        {
            if (data == null || data.firstBattingXI == null || data.secondBattingXI == null ||
                data.firstBattingXI.Count != 11 || data.secondBattingXI.Count != 11 ||
                string.IsNullOrWhiteSpace(data.matchId) ||
                string.IsNullOrWhiteSpace(data.firstBattingTeamId) ||
                string.IsNullOrWhiteSpace(data.secondBattingTeamId) ||
                data.firstBattingTeamId == data.secondBattingTeamId ||
                (data.oversPerInnings != 5 && data.oversPerInnings != 10 && data.oversPerInnings != 20) ||
                flow.State != MatchFlowState.ReadyForDelivery || matchSession == null ||
                matchSession.CurrentScore.legalBalls != 0 || activeInningsNumber != 1 ||
                string.IsNullOrWhiteSpace(data.openingStrikerId) ||
                string.IsNullOrWhiteSpace(data.openingNonStrikerId) ||
                string.IsNullOrWhiteSpace(data.openingBowlerId) ||
                data.openingStrikerId == data.openingNonStrikerId)
                return false;

            PlayerRecord striker = data.firstBattingXI.Find(p => p != null && p.playerId == data.openingStrikerId);
            PlayerRecord nonStriker = data.firstBattingXI.Find(p => p != null && p.playerId == data.openingNonStrikerId);
            PlayerRecord bowler = data.secondBattingXI.Find(p => p != null && p.playerId == data.openingBowlerId);
            if (striker == null || nonStriker == null || bowler == null || !PlayingXISelectionPolicy.CanBowl(bowler))
                return false;

            var matchPlayerIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRecord player in data.firstBattingXI)
                if (player == null || string.IsNullOrWhiteSpace(player.playerId) || !matchPlayerIds.Add(player.playerId))
                    return false;
            foreach (PlayerRecord player in data.secondBattingXI)
                if (player == null || string.IsNullOrWhiteSpace(player.playerId) || !matchPlayerIds.Add(player.playerId))
                    return false;

            activeBattingXI = new List<PlayerRecord>(data.firstBattingXI);
            activeBowlingXI = new List<PlayerRecord>(data.secondBattingXI);
            inningsOvers = data.oversPerInnings;
            matchId = data.matchId;
            battingTeam = data.firstBattingTeamId;
            bowlingTeam = data.secondBattingTeamId;
            battingTeamDisplayName = data.firstBattingTeamName;
            bowlingTeamDisplayName = data.secondBattingTeamName;
            strikerId = striker.playerId;
            strikerName = striker.displayName;
            nonStrikerId = nonStriker.playerId;
            nonStrikerName = nonStriker.displayName;
            bowlerId = bowler.playerId;
            bowlerName = bowler.displayName;
            targetRuns = 0;

            matchSession = new MatchSessionCoordinator(matchId, battingTeam, bowlingTeam,
                battingTeam, inningsOvers, 10, performanceLedger);
            matchSession.Start();
            sessionBridge = new MatchFlowSessionBridge(flow, matchSession, fieldingPipeline);
            performanceLedger.RegisterBatterParticipation(strikerId, battingTeam);
            performanceLedger.RegisterBatterParticipation(nonStrikerId, battingTeam);
            performanceLedger.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            performanceLedger.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            performanceLedger.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
            activeInningsNumber = 1;
            pendingBatterChange = false;
            pendingBowlerChange = false;
            strikerSlotEmpty = false;
            activeFieldingBatters = null;
            pendingFieldingDismissedId = null;
            partnershipRuns = partnershipLegalBalls = 0;
            currentOverRuns = currentOverWickets = currentOverLegalBalls = 0;
            activeDeliveryId = null;
            runIntent = false;
            ApplyActivePlayerTuning();
            lastStatus = "Match ready — " + data.firstBattingTeamName + " batting first";
            RenderHud();
            SetState(flow.State);
            return true;
        }

        public event Action<MatchFlowState> StateChanged;
        public event Action<InningsSnapshot> ScoreUpdated;
        public event Action<DeliveryOutcome> DeliveryScored;
        public event Action<string> DeliveryReleased;

        private void Awake()
        {
            if (inningsOvers != 5 && inningsOvers != 10 && inningsOvers != 20) inningsOvers = 20;
            string normalizedMatchId = string.IsNullOrWhiteSpace(matchId) ? "match_01" : matchId.Trim();
            matchId = normalizedMatchId;
            matchSession = new MatchSessionCoordinator(normalizedMatchId, battingTeam, bowlingTeam,
                battingTeam, inningsOvers, 10, performanceLedger);
            matchSession.Start();
            performanceLedger.RegisterBatterParticipation(strikerId, battingTeam);
            performanceLedger.RegisterBatterParticipation(nonStrikerId, battingTeam);
            performanceLedger.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            performanceLedger.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            performanceLedger.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
            sessionBridge = new MatchFlowSessionBridge(flow, matchSession, fieldingPipeline);
            if (fieldingPhaseBridge == null) fieldingPhaseBridge = GetComponent<M34FieldingPhaseInningsBridge>();
            if (fieldingPositioning == null) fieldingPositioning = GetComponent<FieldingPositioningCoordinator>();
            if (fieldingPositioning != null && ballTarget != null)
            {
                Rigidbody ballBody = ballTarget.GetComponent<Rigidbody>();
                if (ballBody == null) ballBody = ballTarget.GetComponentInParent<Rigidbody>();
                if (ballBody != null) fieldingPositioning.Configure(ballBody, fielders, GetFieldGroundY());
            }
            if (fieldingPhaseBridge != null && seasonRuleProfile != null &&
                fieldingPhaseBridge.Configure(seasonRuleProfile, inningsOvers))
                fieldingPhaseBridge.BeginInnings(activeInningsNumber);
            RenderHud();
        }

        private void OnEnable()
        {
            if (bowlingLauncher != null)
            {
                bowlingLauncher.DeliveryLaunched += HandleDeliveryLaunched;
                bowlingLauncher.BallSettled += HandleBallSettled;
            }
            if (battingContact != null) battingContact.ShotContactResolved += HandleShotContact;
            if (inputRouter != null)
            {
                inputRouter.RunIntentChanged += HandleRunIntent;
                inputRouter.DeliveryRequested += HandleDeliveryRequested;
            }
        }

        private void OnDisable()
        {
            if (bowlingLauncher != null)
            {
                bowlingLauncher.DeliveryLaunched -= HandleDeliveryLaunched;
                bowlingLauncher.BallSettled -= HandleBallSettled;
            }
            if (battingContact != null) battingContact.ShotContactResolved -= HandleShotContact;
            if (inputRouter != null)
            {
                inputRouter.RunIntentChanged -= HandleRunIntent;
                inputRouter.DeliveryRequested -= HandleDeliveryRequested;
            }
        }

        public bool TryStartDelivery(BowlingDeliveryCommand command)
        {
            if (command == null || matchSession == null || matchSession.CurrentScore.isComplete ||
                matchSession.Phase != MatchSessionPhase.FirstInnings && matchSession.Phase != MatchSessionPhase.SecondInnings) return false;
            if (pendingBatterChange || pendingBowlerChange || flow.State != MatchFlowState.ReadyForDelivery) return false;
            if (string.IsNullOrWhiteSpace(strikerId) || string.IsNullOrWhiteSpace(nonStrikerId) ||
                string.IsNullOrWhiteSpace(bowlerId) || bowlingLauncher == null) return false;
            if (!BowlingRules.CanStartOver(inningsOvers, matchSession.GetBowlerLegalBalls(bowlerId) / 6)) return false;
            if (!flow.TryStartDelivery()) return false;
            activeDeliveryId = Guid.NewGuid().ToString("N");

            if (!bowlingLauncher.TryLaunch(command))
            {
                flow.CancelUnlaunchedDelivery();
                activeDeliveryId = null;
                lastStatus = "Unable to launch — check ball setup";
                RenderHud();
                SetState(flow.State);
                return false;
            }
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(true);
            SetState(flow.State);
            DeliveryReleased?.Invoke(activeDeliveryId);
            return true;
        }

        /// <summary>Submit umpire/AI evidence only after BallSettled has fired.</summary>
        public InningsSnapshot SubmitAdjudication(DeliveryAdjudicationInput evidence)
        {
            ValidateAdjudicationRequest(evidence);
            if (evidence.isWicket && (evidence.wicketKind == WicketKind.Caught || evidence.wicketKind == WicketKind.RunOut))
                throw new InvalidOperationException("Caught and run-out dismissals must use SubmitFieldingAdjudication with fielding evidence.");
            if (evidence.isWicket && evidence.dismissedPlayerId != strikerId && evidence.dismissedPlayerId != nonStrikerId)
                throw new InvalidOperationException("The dismissed player must be one of the two active batters.");

            InningsSnapshot before = matchSession.CurrentScore;
            string commentaryStrikerId = strikerId;
            int previousBatterRuns = matchSession.GetBatterRuns(commentaryStrikerId);
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(evidence);
            InningsSnapshot snapshot = matchSession.RegisterDelivery(outcome, nonStrikerId, activeDeliveryId);
            return CompleteAcceptedDelivery(evidence, outcome, before, commentaryStrikerId, previousBatterRuns, snapshot);
        }

        /// <summary>
        /// Submit timestamped catch/run-out/crease evidence through the same live HUD,
        /// commentary, player-ledger and match-flow path used by ordinary deliveries.
        /// </summary>
        public InningsSnapshot SubmitFieldingAdjudication(string deliveryId,
            DeliveryAdjudicationInput evidence, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence)
        {
            ValidateAdjudicationRequest(evidence);
            if (batters == null) throw new ArgumentNullException(nameof(batters));
            if (evidence.isWicket)
                throw new InvalidOperationException("Fielding dismissals must be resolved from evidence, not pre-filled on the input.");
            if (batters.StrikerAtDeliveryStart != strikerId ||
                batters.NonStrikerAtDeliveryStart != nonStrikerId)
                throw new InvalidOperationException("Running state must identify the active batters at the start of this delivery.");
            if (evidence.boundary != BoundaryResult.None && batters.CompletedRuns > 0)
                throw new InvalidOperationException("This rules profile does not combine a boundary award with separately completed running runs.");

            var fieldingEvidence = new DeliveryAdjudicationInput
            {
                strikerId = batters.StrikerAtDeliveryStart,
                bowlerId = evidence.bowlerId,
                batterRuns = evidence.batterRuns,
                completedRuns = batters.CompletedRuns,
                runningExtraRuns = evidence.runningExtraRuns,
                runningExtraType = evidence.runningExtraType,
                call = evidence.call,
                boundary = evidence.boundary,
                isWicket = false,
                wicketKind = WicketKind.None
            };

            InningsSnapshot before = matchSession.CurrentScore;
            string commentaryStrikerId = strikerId;
            int previousBatterRuns = matchSession.GetBatterRuns(commentaryStrikerId);
            FieldingDeliveryResult fieldingResult = fieldingPipeline.ResolveAndRegister(
                deliveryId, fieldingEvidence, catchEvidence, batters, wicketBreak,
                groundingEvidence, matchSession, nonStrikerId);

            InningsSnapshot snapshot = CompleteAcceptedDelivery(fieldingEvidence,
                fieldingResult.Outcome, before, commentaryStrikerId, previousBatterRuns,
                fieldingResult.Snapshot);

            if (batters.AttemptState == RunningAttemptState.Running)
                batters.CancelRun();
            bool overEnded = OverProgress.HasOverCompleted(before.legalBalls, snapshot.legalBalls);
            if (!snapshot.isComplete && overEnded)
                batters.SwapStrikeForOverEnd();
            batters.ResetForNextDelivery();

            if (fieldingResult.Outcome.isWicket && !snapshot.isComplete)
            {
                activeFieldingBatters = batters;
                pendingFieldingDismissedId = fieldingResult.Outcome.dismissedPlayerId;
            }
            return snapshot;
        }

        private void ValidateAdjudicationRequest(DeliveryAdjudicationInput evidence)
        {
            if (flow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("Wait until the ball has settled before adjudicating.");
            if (evidence == null) throw new ArgumentNullException(nameof(evidence));
            if (evidence.strikerId != strikerId || evidence.bowlerId != bowlerId)
                throw new InvalidOperationException("Evidence player IDs must match the active striker and bowler.");
        }

        private InningsSnapshot CompleteAcceptedDelivery(DeliveryAdjudicationInput evidence,
            DeliveryOutcome outcome, InningsSnapshot before, string commentaryStrikerId,
            int previousBatterRuns, InningsSnapshot snapshot)
        {
            string commentaryStrikerName = outcome.isWicket && outcome.dismissedPlayerId == nonStrikerId
                ? nonStrikerName : strikerName;
            string commentaryBowlerName = bowlerName;
            int previousPartnershipRuns = partnershipRuns;
            partnershipRuns += outcome.TotalRuns;
            currentOverRuns += outcome.TotalRuns;
            if (outcome.IsLegalBall)
            {
                partnershipLegalBalls++;
                currentOverLegalBalls++;
            }
            if (outcome.isWicket) currentOverWickets++;
            bool overEnded = OverProgress.HasOverCompleted(before.legalBalls, snapshot.legalBalls);
            bool overComplete = !snapshot.isComplete && overEnded;
            bool batterChange = outcome.isWicket && !snapshot.isComplete;

            bool dismissedWasStriker = outcome.isWicket && outcome.dismissedPlayerId == strikerId;
            bool oddRunRotation = (GetStrikeChangingRuns(evidence, outcome) & 1) == 1;
            if (oddRunRotation) SwapStrike();
            if (overComplete) SwapStrike();

            pendingBatterChange = batterChange;
            pendingBowlerChange = overComplete;
            if (batterChange)
            {
                bool dismissedNowInStrikerSlot = dismissedWasStriker ^ oddRunRotation ^ overComplete;
                if (dismissedNowInStrikerSlot)
                {
                    strikerId = string.Empty;
                    strikerName = "Select batter";
                    strikerSlotEmpty = true;
                }
                else
                {
                    nonStrikerId = string.Empty;
                    nonStrikerName = "Select batter";
                    strikerSlotEmpty = false;
                }
            }

            flow.MarkDeliveryScored(snapshot.isComplete, overComplete, batterChange);
            lastStatus = snapshot.isComplete ? snapshot.completionReason :
                batterChange && overComplete ? "Select batter, then change bowler" :
                batterChange ? "Select replacement batter" :
                overComplete ? "Over complete — change bowler" : "Ready";

            if (commentaryPresenter != null)
            {
                var commentaryContext = new MatchCommentaryContext
                {
                    strikerName = commentaryStrikerName,
                    bowlerName = commentaryBowlerName,
                    runs = snapshot.runs,
                    wickets = snapshot.wickets,
                    legalBalls = snapshot.legalBalls,
                    totalOvers = snapshot.totalOvers,
                    target = snapshot.target,
                    inningsComplete = snapshot.isComplete,
                    completionReason = snapshot.completionReason,
                    previousTeamRuns = before.runs,
                    previousBatterRuns = previousBatterRuns,
                    batterRuns = matchSession.GetBatterRuns(commentaryStrikerId),
                    batterBalls = matchSession.GetBatterBalls(commentaryStrikerId),
                    previousPartnershipRuns = previousPartnershipRuns,
                    partnershipRuns = partnershipRuns,
                    partnershipBalls = partnershipLegalBalls,
                    partnershipEnded = outcome.isWicket,
                    endedPartnershipRuns = outcome.isWicket ? partnershipRuns : 0,
                    endedPartnershipBalls = outcome.isWicket ? partnershipLegalBalls : 0,
                    overCompleted = overEnded,
                    overRuns = currentOverRuns,
                    overWickets = currentOverWickets,
                    overLegalBalls = currentOverLegalBalls
                };
                commentaryPresenter.Present(outcome, commentaryContext,
                    MatchCommentaryEngine.BuildMatchEvents(commentaryContext));
            }

            if (outcome.isWicket)
            {
                partnershipRuns = 0;
                partnershipLegalBalls = 0;
            }
            if (overEnded)
            {
                currentOverRuns = 0;
                currentOverWickets = 0;
                currentOverLegalBalls = 0;
            }

            if (battingContact != null) battingContact.ClearPendingShot();
            if (bowlingLauncher != null && !snapshot.isComplete) bowlingLauncher.ResetBall();
            runIntent = false;
            DeliveryScored?.Invoke(outcome);
            ApplyActivePlayerTuning();
            HandleScoreChanged(snapshot);
            SetState(flow.State);
            activeDeliveryId = null;
            return snapshot;
        }

        /// <summary>
        /// Closes the first innings and starts the chase using the session-owned scoring engine.
        /// Player identities are supplied by the scene's selection UI after the innings break.
        /// </summary>
        public bool StartSecondInnings(string nextStrikerId, string nextStrikerName,
            string nextNonStrikerId, string nextNonStrikerName,
            string nextBowlerId, string nextBowlerName)
        {
            if (matchSession == null || sessionBridge == null ||
                matchSession.Phase != MatchSessionPhase.FirstInningsAwaitingClose ||
                flow.State != MatchFlowState.InningsComplete)
                return false;
            if (string.IsNullOrWhiteSpace(nextStrikerId) || string.IsNullOrWhiteSpace(nextNonStrikerId) ||
                string.IsNullOrWhiteSpace(nextBowlerId) || nextStrikerId == nextNonStrikerId)
                return false;
            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsConfigured &&
                (fieldingPhaseBridge.IsInningsOpen || fieldingPhaseBridge.ActiveInnings != 1))
                return false;

            if (!sessionBridge.CloseCompletedInnings(strikerId, nonStrikerId)) return false;
            if (!sessionBridge.StartSecondInnings())
                throw new InvalidOperationException("The match session could not start its second innings.");

            activeInningsNumber = 2;
            List<PlayerRecord> previousBattingXI = activeBattingXI;
            activeBattingXI = activeBowlingXI;
            activeBowlingXI = previousBattingXI;
            string previousBattingTeam = battingTeam;
            battingTeam = bowlingTeam;
            bowlingTeam = previousBattingTeam;
            string previousBattingTeamName = battingTeamDisplayName;
            battingTeamDisplayName = bowlingTeamDisplayName;
            bowlingTeamDisplayName = previousBattingTeamName;
            strikerId = nextStrikerId;
            strikerName = string.IsNullOrWhiteSpace(nextStrikerName) ? nextStrikerId : nextStrikerName;
            nonStrikerId = nextNonStrikerId;
            nonStrikerName = string.IsNullOrWhiteSpace(nextNonStrikerName) ? nextNonStrikerId : nextNonStrikerName;
            bowlerId = nextBowlerId;
            bowlerName = string.IsNullOrWhiteSpace(nextBowlerName) ? nextBowlerId : nextBowlerName;

            matchSession.Performance.RegisterBatterParticipation(strikerId, battingTeam);
            matchSession.Performance.RegisterBatterParticipation(nonStrikerId, battingTeam);
            matchSession.Performance.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            matchSession.Performance.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            matchSession.Performance.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
            ApplyActivePlayerTuning();

            pendingBatterChange = false;
            pendingBowlerChange = false;
            strikerSlotEmpty = false;
            activeFieldingBatters = null;
            pendingFieldingDismissedId = null;
            partnershipRuns = 0;
            partnershipLegalBalls = 0;
            currentOverRuns = 0;
            currentOverWickets = 0;
            currentOverLegalBalls = 0;
            currentOverBowlerRuns = 0;
            activeDeliveryId = null;
            runIntent = false;

            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsConfigured &&
                !fieldingPhaseBridge.BeginInnings(activeInningsNumber))
                throw new InvalidOperationException("The fielding phase schedule could not begin for innings two.");
            lastStatus = "Second innings — target " + matchSession.CurrentScore.target;
            ScoreUpdated?.Invoke(matchSession.CurrentScore);
            RenderHud();
            SetState(flow.State);
            return true;
        }

        /// <summary>Closes a completed second innings and publishes the final match result.</summary>
        public bool FinalizeMatch()
        {
            if (matchSession == null || sessionBridge == null ||
                matchSession.Phase != MatchSessionPhase.SecondInningsAwaitingClose ||
                flow.State != MatchFlowState.InningsComplete)
                return false;
            if (!sessionBridge.CloseCompletedInnings(strikerId, nonStrikerId)) return false;
            lastStatus = matchSession.Result != null ? matchSession.Result.summary : "Match completed";
            RenderHud();
            SetState(flow.State);
            return true;
        }

        public bool SetNextBatter(string playerId, string displayName)
        {
            if (!pendingBatterChange || string.IsNullOrWhiteSpace(playerId) ||
                playerId == strikerId || playerId == nonStrikerId) return false;
            if (!string.IsNullOrWhiteSpace(pendingFieldingDismissedId))
            {
                if (activeFieldingBatters == null) return false;
                activeFieldingBatters.ReplaceBatter(pendingFieldingDismissedId, playerId);
                activeFieldingBatters = null;
                pendingFieldingDismissedId = null;
            }
            if (strikerSlotEmpty) { strikerId = playerId; strikerName = displayName; }
            else { nonStrikerId = playerId; nonStrikerName = displayName; }
            matchSession.Performance.RegisterBatterParticipation(playerId, battingTeam);
            matchSession.Performance.RegisterPlayerDisplayName(playerId, battingTeam, displayName);
            ApplyActivePlayerTuning();
            strikerSlotEmpty = false;
            pendingBatterChange = false;
            if (!flow.CompleteBatterChange()) return false;
            lastStatus = pendingBowlerChange ? "Change bowler" : "Ready";
            RenderHud(); SetState(flow.State);
            return true;
        }

        public bool SetNextBowler(string playerId, string displayName)
        {
            if (!pendingBowlerChange || string.IsNullOrWhiteSpace(playerId) || playerId == bowlerId) return false;
            if (!BowlingRules.CanStartOver(inningsOvers, matchSession.GetBowlerLegalBalls(playerId) / 6)) return false;
            bowlerId = playerId; bowlerName = displayName;
            matchSession.Performance.RegisterPlayerDisplayName(playerId, bowlingTeam, displayName);
            ApplyActivePlayerTuning();
            pendingBowlerChange = false;
            if (!flow.CompleteBowlerChange()) return false;
            lastStatus = "Ready";
            RenderHud(); SetState(flow.State);
            return true;
        }

        private float GetFieldGroundY()
        {
            if (fielders != null)
                foreach (FielderChaseController fielder in fielders)
                    if (fielder != null)
                    {
                        Collider collider = fielder.GetComponent<Collider>();
                        return collider != null ? collider.bounds.min.y : fielder.transform.position.y;
                    }
            return 0f;
        }

        private void ApplyActivePlayerTuning()
        {
            PlayerRecord striker = FindPlayer(activeBattingXI, strikerId);
            PlayerRecord bowler = FindPlayer(activeBowlingXI, bowlerId);
            if (battingContact != null)
                battingContact.ConfigurePlayerAttributes(striker != null ? striker.attributes : null);
            if (bowlingLauncher != null)
                bowlingLauncher.ConfigurePlayerAttributes(bowler != null ? bowler.attributes : null);

            // The serialized fielder array is ordered to match the selected fielding XI.
            // Each available graybox fielder proxy receives the corresponding real player.
            if (fielders != null && activeBowlingXI != null)
            {
                int count = Math.Min(fielders.Length, activeBowlingXI.Count);
                for (int i = 0; i < count; i++)
                    if (fielders[i] != null && activeBowlingXI[i] != null)
                        fielders[i].ConfigurePlayer(activeBowlingXI[i]);
            }
        }

        private static PlayerRecord FindPlayer(List<PlayerRecord> roster, string playerId)
        {
            if (roster == null || string.IsNullOrWhiteSpace(playerId)) return null;
            return roster.Find(player => player != null && player.playerId == playerId);
        }

        private void HandleDeliveryRequested(BowlingDeliveryCommand command) => TryStartDelivery(command);

        private void HandleDeliveryLaunched(BowlingDeliveryCommand command)
        {
            if (flow.State != MatchFlowState.BallInFlight) return;
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(true);
            for (int i = 0; fielders != null && i < fielders.Length; i++)
                if (fielders[i] != null && ballTarget != null) fielders[i].SetTarget(ballTarget);
            lastStatus = "Ball in play";
            RenderHud();
            SetState(flow.State);
        }

        private void HandleBallSettled(Vector3 position)
        {
            if (!flow.MarkBallSettled()) return;
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(false);
            lastStatus = "Ball settled — adjudicate";
            RenderHud();
            SetState(flow.State);
        }

        private void HandleShotContact(ShotContactResult result)
        {
            if (ballTarget == null || flow.State != MatchFlowState.BallInFlight) return;
            for (int i = 0; fielders != null && i < fielders.Length; i++)
                if (fielders[i] != null) fielders[i].SetTarget(ballTarget);
            lastStatus = "Shot played";
            RenderHud();
        }

        private void HandleRunIntent(bool running) => runIntent = running;
        private void HandleScoreChanged(InningsSnapshot snapshot)
        {
            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsInningsOpen)
                fieldingPhaseBridge.UpdateLegalBalls(activeInningsNumber, snapshot.legalBalls);
            ScoreUpdated?.Invoke(snapshot);
            if (snapshot.isComplete) HandleInningsCompleted(snapshot);
            RenderHud();
        }

        private void HandleInningsCompleted(InningsSnapshot snapshot)
        {
            lastStatus = snapshot.completionReason;
            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsInningsOpen)
                fieldingPhaseBridge.CompleteInnings(activeInningsNumber);
            RenderHud();
        }

        private static int GetStrikeChangingRuns(DeliveryAdjudicationInput evidence, DeliveryOutcome outcome)
        {
            if (evidence.boundary != BoundaryResult.None)
                return evidence.boundary == BoundaryResult.Six ? 6 : 4;
            if (evidence.call == DeliveryCall.Wide) return evidence.completedRuns;
            if (evidence.runningExtraType == ExtraType.Bye || evidence.runningExtraType == ExtraType.LegBye)
                return evidence.runningExtraRuns > 0 ? evidence.runningExtraRuns : evidence.completedRuns;
            return evidence.completedRuns > 0 ? evidence.completedRuns : outcome.batterRuns;
        }

        private void SwapStrike()
        {
            string id = strikerId; strikerId = nonStrikerId; nonStrikerId = id;
            string name = strikerName; strikerName = nonStrikerName; nonStrikerName = name;
        }

        private void SetState(MatchFlowState state) => StateChanged?.Invoke(state);

        private void RenderHud()
        {
            if (hudPresenter == null || matchSession == null) return;
            InningsSnapshot score = matchSession.CurrentScore;
            hudPresenter.Render(new MatchHudState
            {
                battingTeam = battingTeamDisplayName, bowlingTeam = bowlingTeamDisplayName,
                runs = score.runs, wickets = score.wickets, legalBalls = score.legalBalls,
                target = score.target, totalOvers = score.totalOvers,
                strikerName = strikerName, nonStrikerName = nonStrikerName, bowlerName = bowlerName,
                strikerRuns = matchSession.GetBatterRuns(strikerId), strikerBalls = matchSession.GetBatterBalls(strikerId),
                nonStrikerRuns = matchSession.GetBatterRuns(nonStrikerId), nonStrikerBalls = matchSession.GetBatterBalls(nonStrikerId),
                bowlerRuns = matchSession.GetBowlerConcededRuns(bowlerId),
                bowlerWickets = matchSession.GetBowlerWickets(bowlerId),
                bowlerLegalBalls = matchSession.GetBowlerLegalBalls(bowlerId),
                statusMessage = lastStatus
            });
        }
    }
}