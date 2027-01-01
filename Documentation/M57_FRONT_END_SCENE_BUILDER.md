# M57 — Front-End Scene Shell Builder

## Repository audit
The four front-end scene assets already existed and were enabled in `ProjectSettings/EditorBuildSettings.asset`. Each scene contained a camera, directional light, blockout ground/pitch and a `FrontEndSceneController`; the Franchise Hub also has its runtime `FranchiseHubCanvas` bootstrap. They were lightweight scene shells, not four fully authored native UI scenes.

## Added
- `FrontEndSceneCatalog` centralizes the four front-end scene names and keeps the match blockout outside the rebuild set.
- `M57FrontEndSceneBuilder` adds Unity Editor menu actions to rebuild the four lightweight scene shells or check that their assets exist.
- The generator adds a camera, directional key light, low-cost ground/pitch geometry and the existing front-end controller to each shell.
- Two focused EditMode tests cover the scene catalog and protect the match blockout from front-end rebuilds.

## Preservation
The generator does not create careers, players, contracts, or Playing XI IDs. It does not edit the match blockout, M33 gameplay generator, build-settings list, or `main`.

## Verification status
Source and repository wiring only. The Unity Editor menu action has not been run here; therefore generated scene YAML, Unity import/compile, EditMode tests, runtime navigation, visual layout, and Android device behavior remain unverified. Existing scene assets and build-settings entries were confirmed in the branch before this change.
