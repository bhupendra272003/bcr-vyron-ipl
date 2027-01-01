# M74 — Native Match Setup Canvas

## Implementation
- Adds a runtime-generated, touch-first uGUI Match Setup interface to the existing `IPLLegends_MatchSetup` scene.
- Loads the selected home career and local career list through `CareerSaveService`; it does not introduce sample teams, player IDs, or network dependencies.
- Filters opponents with the existing `FrontEndMatchSetupPolicy.IsEligibleOpponent`, requiring a different saved franchise and a valid persisted Playing XI.
- Exposes the existing 5/10/20-over formats and home/opponent batting-order choice. Bowling quotas continue to come from the shared ruleset authority through `FrontEndMatchSetupPolicy.CreateRuleset` and `BowlingRules`.
- Re-reads both selected career records immediately before starting, then calls `MatchBootstrapService.Create` for final validation and resolution of the actual 22 saved `PlayerRecord` instances. Only a valid result is stored in `MatchBootstrapContext`.
- Starts the existing `IPLLegends_Match_Blockout` scene through `SceneNavigator`; the existing `MatchBootstrapSceneBridge` remains responsible for configuring the runtime coordinator and lifecycle presenter.
- Adds Android Back/Escape navigation to Team Selection. The old IMGUI controller is disabled only on Match Setup while this Canvas owns that screen.

## Focused tests
- Adds tests for supported innings formats and the three-part Start Match gate (home career, opponent career, validated bootstrap).

## Validation boundary
- Source and commit presence are verified on the feature branch.
- Unity Editor import, C# compilation, EditMode execution, Play Mode navigation, Android touch/Back validation and APK build remain pending.
- No APK is claimed.
