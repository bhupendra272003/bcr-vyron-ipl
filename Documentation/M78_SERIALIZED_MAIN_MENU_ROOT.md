# M78 — Serialized Main Menu content root

## Changes
- Added `Assets/Resources/MainMenuCanvasRoot.prefab`, a lightweight content-free UI RectTransform root with stretch anchors.
- Added its stable Unity PrefabImporter metadata.
- Updated `FrontEndMainMenuCanvas` to load and instantiate the prefab through `Resources.Load<GameObject>("MainMenuCanvasRoot")`.
- Retained a safe RectTransform fallback when the resource is unavailable.
- Existing Canvas, CanvasScaler, GraphicRaycaster, safe-area fitter, live labels, buttons, saved-career lookup and navigation remain owned by the runtime presenter.
- Added Editor contract tests for prefab importability, root geometry and presenter integration.

## Scope
This is a real serialized prefab consumed by the Main Menu runtime. It is intentionally a content root, not a fully serialized Canvas or a static screen: live career information and button actions must continue to come from the existing offline application services.

No player IDs, roster entries, career saves, or external online dependencies are serialized into this asset. Existing scene files and EditorBuildSettings are not changed in this milestone.

## Validation boundary
The files and branch commits were verified through GitHub. Tests are authored but not executed. Unity Editor import, C# compilation, prefab instantiation in Play Mode, scene navigation and Android device validation remain pending. No APK is claimed.
