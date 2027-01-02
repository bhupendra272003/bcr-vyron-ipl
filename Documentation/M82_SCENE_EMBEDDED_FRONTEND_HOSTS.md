# M82 — Scene-embedded front-end Canvas and EventSystem hosts

## Scope

M82 moves ownership of the shared front-end UI roots into the four serialized front-end scenes. Each scene now contains exactly one root named `FrontEndCanvasHost` with a serialized uGUI `Canvas` component and the `FrontEndCanvasHost` behaviour, plus one `FrontEndEventSystemHost` root.

Affected scenes:

- `Assets/Scenes/IPLLegends_MainMenu.unity`
- `Assets/Scenes/IPLLegends_FranchiseHub.unity`
- `Assets/Scenes/IPLLegends_TeamSelection.unity`
- `Assets/Scenes/IPLLegends_MatchSetup.unity`

## Runtime handoff

- `FrontEndCanvasHost.Create` first adopts the scene-owned host. It only instantiates the Resources prefab or creates a fallback host when a scene has no serialized host.
- The host ensures `CanvasScaler` and `GraphicRaycaster` components during Awake / adoption, then the active presenter configures render mode, sorting order and scale settings.
- `FrontEndEventSystemHost` ensures a single `EventSystem` and `StandaloneInputModule`. The shared helper adopts that scene host rather than instantiating a duplicate.
- Existing screen content remains presenter-generated. Career, franchise, squad, Playing XI and match bootstrap data continue to come from the existing local application services; no player IDs or roster rows were added.

## Regression coverage

`FrontEndSceneCanvasHostContractTests` checks all four scene assets, one serialized Canvas host and EventSystem host per scene, script GUID references, Canvas component serialization and scene-root registration.

## Validation boundary

The source and scene YAML are committed. This repository-only run did not execute Unity Editor import, C# compilation, EditMode tests, Play Mode navigation, or Android device validation. In particular, Unity must still import the scene YAML and confirm the serialized Canvas fields against the project's exact Unity version. No APK is claimed.
