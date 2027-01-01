# M47 — Live player identity and fielding-scene integration

## Delivered
- Added `MatchRosterIdentityBinder` to map the selected first-innings opening batters onto the two physical batter-end proxies when the validated match bootstrap completes.
- Added explicit runtime identity setters to `BatterGroundingIdentity` and `FieldingEvidenceAnimationRelay`.
- The binder listens to `MatchFlowCoordinator.StateChanged` and refreshes both physical-end identities from the active striker/non-striker IDs. This keeps crease-grounding and animation-event evidence aligned after strike rotation, batter replacement and the innings transition.
- Wired the binder to the striker/non-striker identity components and relays created by the registered match-scene builder.
- The M46 bootstrap scene bridge now requires successful identity binding before considering the match scene setup complete.
- Added EditMode tests for initial roster-to-scene mapping, strike rotation refresh and missing scene references.

## Why this milestone matters
Before M47, the M46 match bootstrap replaced the coordinator's placeholder batter IDs, but the graybox scene's crease/animation relays still carried the hardcoded `batter_01` and `batter_02` identities. That could make fielding/crease evidence refer to the wrong players. M47 closes this identity mismatch at the scene boundary.

## Boundaries
- The generated batter and fielder objects remain graybox physics proxies, not final animated player models.
- This does not add AI field placements, full player locomotion/animation, or a finished mobile control layout.
- Tests are authored but have not been run in Unity. No Unity compilation, scene playthrough or Android APK build is claimed.
