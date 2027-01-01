# M51 — Front-end scene and Android layout polish

## Existing scene inventory verified
The working branch already contains four separate Unity scene assets and their individual .meta GUIDs:
- `Assets/Scenes/IPLLegends_MainMenu.unity`
- `Assets/Scenes/IPLLegends_FranchiseHub.unity`
- `Assets/Scenes/IPLLegends_TeamSelection.unity`
- `Assets/Scenes/IPLLegends_MatchSetup.unity`

All four scenes are enabled in `ProjectSettings/EditorBuildSettings.asset`, and each references the shared `FrontEndSceneController` script. M51 gives each scene its own camera composition: a wide menu view, medium franchise-hub view, closer team-selection view and tight match-setup view. The controller routes by active scene name and uses the existing career, franchise, squad, Playing XI and match-bootstrap services.

## M51 changes
- Added `FrontEndSceneLayoutPolicy.CalculatePanelRect` so the front-end panel is constrained to the screen width on common Android widths and capped at 720 logical pixels on larger screens.
- Applied a lightweight ivory-and-gold presentation theme with navy-toned controls, bold action labels and consistent input sizing. This uses Unity IMGUI only; no additional runtime UI package or network service is required.
- Added EditMode test cases for 320, 720 and 1080 pixel screen widths and a small-screen positive-layout guard.

## Verified data boundaries and flow
- Franchise creation and local persistence continue through `FranchiseService` and `CareerSaveService`.
- Squad and Playing XI screens read the selected career's actual saved `PlayerRecord` entries via `CareerSquadService` and `PlayingXISelectionService`.
- No prefilled/fabricated player IDs or roster data are introduced. Users must register players from a verified, licensed roster source before the Playing XI can validate.
- Match Setup requires two distinct local franchise careers with valid saved Playing XIs. It uses `MatchBootstrapService.Create` and passes the validated result to the existing stadium scene bridge.
- Supported match formats remain 5, 10 and 20 overs, with the shared bowler quota policy.

## BCR GROUP image
The original `bcr logo.png` is present at the repository root on both `main` and this working branch with the same Git blob SHA `8fe548013f398a927e7578c1e7a25607d09b37aa` (2,850,951 bytes). It was not recreated, renamed or duplicated into another folder in this phase. It is a repository-root source asset, not yet a Unity-imported `Assets/Resources` texture/sprite.

## Validation status
GitHub file/tree verification completed for the listed scenes, scene metadata, build-settings entries, front-end controller and the root logo blob. The new tests are authored but have not been run. Unity Editor import, C# compilation, scene playthrough, Android build and device validation remain outstanding.
