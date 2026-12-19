# M39 — Match Scene Lifecycle UI Bootstrap

## Delivered

The M33 editor scene builder now creates and serializes the M37 lifecycle presenter and its screen controls as part of the generated graybox scene.

Updated source:
- `Assets/Editor/M33MatchSceneBuilder.cs`

Generated scene path:
- `Assets/Scenes/M33_MatchScene.unity`

The builder now adds:
- Screen-space overlay Canvas with a 1920×1080 reference resolution and scale-with-screen-size behavior.
- EventSystem and StandaloneInputModule for legacy Unity UI input.
- Innings-break panel with first-innings score, chase target, opening striker, non-striker and bowler dropdowns, selection status, and Start Second Innings button.
- Match-result panel with summary, both innings scorelines, and winner/tie details.
- `MatchLifecycleScreenPresenter` with all serialized UI references and the generated `MatchFlowCoordinator` assigned.

## Build the scene

1. Open the Unity project in the Editor.
2. Select **IPLLegends → M33 → Build Match Scene Graybox**.
3. Confirm replacement only if you intend to regenerate the graybox scene.
4. Open `Assets/Scenes/M33_MatchScene.unity` and inspect the `MatchLifecycleCanvas` hierarchy.
5. Add the generated scene to Build Profiles only after reviewing the project’s startup/menu scene configuration.

The generated scene is still an editable graybox. This change does not create final stadium art, player rigs, animations, or a production match menu.

## Required runtime roster handoff

The generated presenter is wired to the scene coordinator, but the repository does not yet expose a single authoritative selected-match roster provider that can be safely called from this scene builder. The match/team selection flow must pass actual records when it is ready:

```csharp
lifecyclePresenter.Configure(
    matchFlowCoordinator,
    secondInningsBattingRoster,
    secondInningsBowlingRoster);
```

The two lists must be sourced from the selected match teams. Do not pass the entire player database or invent player IDs. The presenter validates distinct opening batters and filters opening bowlers by role and injury state.

Until that roster handoff exists, the screen remains intentionally unconfigured and will not permit starting the chase. This prevents a graybox scene from silently inventing or selecting placeholder player identities.

## Validation status

- Source and serialized-reference generation were updated on the feature branch.
- No Unity Editor was available in this workflow to execute the menu item or inspect the generated scene.
- No Unity compile, EditMode/PlayMode tests, scene playthrough, Android build, or device test is claimed.
- The existing repository has no committed `.unity` or `.prefab` files; the scene is generated locally by the Editor menu command.
