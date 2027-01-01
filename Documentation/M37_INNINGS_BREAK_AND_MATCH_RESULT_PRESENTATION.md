# M37 — Innings Break & Match Result Presentation

## Scope
M37 adds an inspector-wired Unity UI presenter for the two-innings lifecycle. It uses the existing `MatchFlowCoordinator` as the only authority for starting the chase and finalizing the result.

## Components
- `MatchLifecycleScreenPresenter`: controls innings-break and match-result CanvasGroups, score/target labels, three player Dropdowns, and the start button.
- `InningsBreakSelectionPolicy`: pure eligibility checks used by the presenter and EditMode tests.

## Scene integration
1. Add `MatchLifecycleScreenPresenter` to the match scene's UI systems object.
2. Assign the scene's `MatchFlowCoordinator`.
3. Create and assign separate CanvasGroups for the innings-break and result panels. Wire the listed Text, Dropdown, and Button references.
4. Call `Configure(coordinator, secondInningsBattingRoster, secondInningsBowlingRoster)` after the match teams and player records are loaded. Each list must already contain only players contracted/registered to the correct match team.
5. The presenter listens to `StateChanged`. On first-innings completion it displays the first-innings score and chase target. On second-innings completion it calls `FinalizeMatch()` and renders the returned `MatchResult`.

## Selection rules
- Two distinct opening batters are required.
- Opening bowler must have role `Bowler`, `BowlingAllRounder`, or `AllRounder`.
- A player marked `Injured` cannot be selected as the opening bowler.
- Duplicate or blank player IDs are discarded when rosters are loaded.
- No player IDs, names, team rosters, or result values are fabricated by the presenter.

## Validation status
Three EditMode tests are authored for selection policy. They have **not** been executed in Unity in this environment. The presenter is not yet serialized into a scene or prefab; inspector wiring and a Unity scene run remain required.
