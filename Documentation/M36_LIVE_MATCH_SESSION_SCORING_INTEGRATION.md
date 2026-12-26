# M36 — Live match scene uses the two-innings match session

## Delivered
- `MatchFlowCoordinator.Awake` now creates and starts one `MatchSessionCoordinator`, sharing the existing season `PlayerPerformanceLedger`.
- Ordinary umpire-adjudicated deliveries commit through `MatchSessionCoordinator.RegisterDelivery`.
- Catch/run-out/crease adjudication commits through the existing `FieldingDeliveryPipeline.ResolveAndRegister(..., MatchSessionCoordinator, nonStrikerId)` overload.
- The scene no longer owns or updates a second `InningsScoringEngine`. Score, batter/bowler figures, legal-ball quotas, completed-over records, maiden accounting and season performance are owned by the match session.
- Added session query methods for current-innings batter and bowler figures so the HUD/commentary can read from the same scoring authority.
- Added `MatchFlowCoordinator.StartSecondInnings(...)`. It closes innings one, starts the session chase, reopens the shared delivery state machine, swaps team roles, accepts the selected opening players, resets innings-local commentary/partnership counters, starts the M34 fielding phase for innings two, and refreshes the HUD with the target.
- Exposes session phase and final match result from the scene coordinator.
- Added two EditMode tests for session-backed batter/bowler figures and innings-two score reset while preserving match performance history.

## Ownership
`MatchSessionCoordinator` is now the only scoring authority in the live scene. `MatchFlowCoordinator` retains presentation state, player-slot/strike transitions, commentary aggregation, and Unity input/physics orchestration. `MatchFlowStateMachine` remains the delivery-state gate and is shared with `MatchFlowSessionBridge`.

Both ordinary and fielding-resolved deliveries update the same session. The scene no longer separately registers deliveries, completed overs, or innings closure in a parallel performance ledger path.

## Scene integration contract
The scene's innings-break / team-selection UI must call:

```csharp
matchFlowCoordinator.StartSecondInnings(
    strikerId, strikerName,
    nonStrikerId, nonStrikerName,
    openingBowlerId, openingBowlerName);
```

The call returns false unless the first innings is complete, the session is awaiting innings close, and all three player IDs are valid and distinct where required. The first-innings close and second-innings start are performed synchronously by the coordinator/bridge. The caller remains responsible for presenting the selection UI and supplying roster-valid player IDs.

When the chase ends, the scene should call `matchFlowCoordinator.FinalizeMatch()`. It closes the second innings in the session and exposes the completed `MatchResult` through `MatchFlowCoordinator.MatchResult`.

## Validation and remaining work
Two EditMode tests have been authored but not executed in Unity. This environment has not run Unity compilation, EditMode/PlayMode suites, Android ARM64 build, airplane-mode/device validation, or performance profiling. The innings-break selection UI still needs to be built and wired to this public method in the actual scene. No APK is produced by this milestone.
