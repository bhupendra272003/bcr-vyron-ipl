# M46 — Offline opponent selection and match bootstrap

## Delivered
- Added `MatchBootstrapService`, a pure validation/build step for two saved career records.
- Requires two distinct franchise identities and a supported 5-, 10- or 20-over format.
- Requires both career Playing XIs to pass the M44/M45 validation policy before a match setup can be created.
- Resolves both XIs to actual player records from their respective saved career squads and rejects duplicate player IDs across teams.
- Supports either team batting first and derives opening striker, non-striker and opening bowler from the saved Playing XI role assignments.
- Added local opponent selection to Match Setup. Only other saved careers with a valid Playing XI are selectable.
- Added a batting-order/toss choice so either the home franchise or opponent can bat first.
- Added a runtime context and stadium-scene bridge that configures the match coordinator and supplies both real team rosters to `MatchLifecycleScreenPresenter.Configure`.
- Added `MatchFlowCoordinator.ConfigureMatchBootstrap` to replace placeholder scene IDs/names/overs/opening players with the validated match data before the first delivery.
- Aligned innings-break opening-bowler eligibility with the shared Playing XI bowling policy, including attribute-qualified bowling-capable players.
- Added EditMode tests for valid two-team bootstrap, either batting order, missing opponent XI, same-franchise rejection and unsupported match formats.

## Match setup rules retained
- 5 overs per innings: maximum 1 over per bowler.
- 10 overs per innings: maximum 2 overs per bowler.
- 20 overs per innings: maximum 4 overs per bowler.
- Each team supplies exactly 11 contracted players from its own saved career squad, with required role assignments and the four-overseas limit.

## Runtime integration
- The editor scene builder now adds `MatchBootstrapSceneBridge` beside the match systems and targets the registered `IPLLegends_Match_Blockout.unity` build-settings scene.
- On stadium-scene startup, the bridge reads the validated in-memory match context, configures the coordinator, then supplies the second-innings batting XI and first-innings batting XI to the lifecycle presenter.
- The match context is process-local and intentionally does not create a persistent match save until a later match-result persistence milestone.

## Boundaries and validation
- The existing stadium is still a graybox/blockout scene; this milestone connects saved team identities and match-session setup, not finished 3D player rigs, animations, broadcast presentation or production gameplay polish.
- The project does not bundle official/licensed real-world player rosters. The user must enter roster data they are entitled to use.
- Tests are authored but have not been executed in Unity.
- No Unity Editor compile/import, scene playthrough, Android build or APK has been performed or claimed.
