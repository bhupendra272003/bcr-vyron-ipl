# M79 — Serialized Team Selection and Match Setup roots

## Changes
- Added lightweight stretch-anchored RectTransform prefabs at `Assets/Resources/TeamSelectionCanvasRoot.prefab` and `Assets/Resources/MatchSetupCanvasRoot.prefab`.
- Updated the native Team Selection and Match Setup presenters to instantiate those roots beneath the existing safe-area fitter and parent their screen header/scroll viewport under the instantiated root.
- The presenters retain runtime-generated controls and continue to use the existing persisted career, squad, Playing XI, opponent eligibility and MatchBootstrapService APIs. No roster data or player IDs are embedded in either prefab.
- Added EditMode contract tests for prefab structure, stable AssetDatabase GUIDs and presenter resource-key wiring.

## Validation boundary
These are source/prefab commits only. Unity Editor import, C# compilation, EditMode execution, Play Mode navigation, Android touch/safe-area validation and APK production have not been run in this environment.
