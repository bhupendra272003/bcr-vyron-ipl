# M66 — Front-end scene asset contract

M66 adds Editor-side regression checks for the four committed front-end Unity scenes.

## Checks added

- Each canonical front-end scene resolves as a Unity SceneAsset.
- Each scene contains a serialized reference to the real FrontEndSceneController script.
- Unity resolves a stable asset GUID for every front-end scene.
- Build Settings contains exactly the four front-end scenes in navigation order, followed by the existing match blockout scene.
- All five build entries are enabled and resolve to imported assets.

These checks protect scene files and their .meta / Build Settings wiring against accidental deletion, rename, duplicate registration, or broken script references.

## Scope and validation boundary

The tests use UnityEditor.AssetDatabase and EditorBuildSettings; they execute only in the Unity EditMode test environment. They have been authored and committed, but have **not** been run in Unity in this workflow. They do not prove successful import/compilation, visual layout, touch interaction, scene navigation at runtime, or Android device compatibility.

No player records, player IDs, sample careers, or roster data are introduced. Existing CareerSaveService, CareerSquadService, PlayingXISelectionService, and MatchBootstrapService remain the authoritative data paths.
