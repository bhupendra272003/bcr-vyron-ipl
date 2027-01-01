# M35 — Match-flow/session innings lifecycle bridge

## Delivered
- Added `MatchFlowStateMachine.BeginNextInnings()`. It reopens delivery flow only from `InningsComplete`; all other states return false.
- Added `MatchFlowSessionBridge.CloseCompletedInnings(strikerId, nonStrikerId)`. It validates both the scene flow and authoritative session are awaiting innings close, then delegates closure to `MatchSessionCoordinator`.
- Added `MatchFlowSessionBridge.StartSecondInnings()`. It only starts from the first-innings break, delegates target/team/scoring reset to `MatchSessionCoordinator.StartSecondInnings()`, and reopens the delivery state machine.
- Clears transient batter-running/dismissal/over-end swap references at the innings boundary.
- Added three EditMode test cases covering the first-to-second innings transition, invalid early transition, and second-innings completion.

## Ownership and invariants
- `MatchSessionCoordinator` remains authoritative for innings score, target, batting/bowling team IDs, performance ledger, and final result.
- `MatchFlowStateMachine` owns delivery-state gating and can reopen only after the first innings has been closed.
- The bridge does not create another scoring engine or copy score values.
- The bridge does not silently reopen after the second innings; the match remains in `InningsComplete`.

## Integration boundary
This is a domain-level bridge extension. The current Unity `MatchFlowCoordinator` still uses its own `InningsScoringEngine` and is not yet wired to this session bridge. Scene-side player selection, innings-break HUD, team/player roster handoff, and replacement of the duplicated scoring path remain follow-up work. Do not treat this milestone as completed in-game two-innings gameplay.

## Validation
Three NUnit EditMode tests have been authored. They have not been executed in Unity in this environment. Unity compilation, PlayMode validation, Android ARM64 build, offline/device validation, and performance profiling remain outstanding.
