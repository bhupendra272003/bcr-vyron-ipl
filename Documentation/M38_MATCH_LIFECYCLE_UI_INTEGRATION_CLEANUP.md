# M38 — Match Lifecycle UI Integration Cleanup

## Purpose

M38 consolidates the M37 innings-break and final-result UI around one canonical component:
`MatchLifecycleScreenPresenter`.

## Canonical runtime component

- Source: `Assets/Game/Scripts/Presentation/MatchLifecycleScreenPresenter.cs`
- Selection policy: `InningsBreakSelectionPolicy` (declared alongside the presenter)
- Tests: `Tests/EditMode/M37InningsBreakSelectionPolicyTests.cs`

The presenter owns the two innings lifecycle panels, consumes `MatchFlowCoordinator.StateChanged`, renders the first-innings score and target, validates the opening lineup, calls `StartSecondInnings(...)`, and calls `FinalizeMatch()` after the second innings completes.

The caller must provide the actual second-innings batting and bowling rosters. The presenter filters duplicate/blank player IDs and rejects opening bowlers who are injured or do not have a bowling-capable role.

## Cleanup

Removed the earlier duplicate `M37InningsBreakAndResultPanel` implementation, its isolated summary-formatting test, and the duplicate UI document. Keeping two separate presenters for the same lifecycle had created ambiguity about which component should be wired into the Unity scene.

## Scene integration contract

1. Add `MatchLifecycleScreenPresenter` to the match scene's persistent UI object.
2. Assign the live `MatchFlowCoordinator`, both `CanvasGroup` panels, score/result `Text` fields, three `Dropdown` fields, and the Start Second Innings button.
3. Call `Configure(coordinator, secondInningsBattingRoster, secondInningsBowlingRoster)` after the match teams and player records are loaded.
4. Ensure the roster arguments are scoped to the two actual match teams.
5. Validate both panel transitions in a Unity scene run.

No scene YAML or prefab was changed in this milestone because the repository inspection did not establish a safe, existing serialized scene target to wire.

## Validation status

- The duplicate runtime UI and duplicate test/documentation files were removed from the feature branch.
- Existing M37 selection-policy EditMode tests remain in place.
- Unity compilation, EditMode/PlayMode execution, scene playthrough, and Android build/device validation have **not** been run here.
- PR #40 remains a draft and must not be merged until Unity validation and actual scene wiring are completed.
