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

## M67 — scene wiring and build identity regression coverage

- Strengthened the four-scene contract so each committed scene must serialize exactly one component reference to the actual `FrontEndSceneController` script GUID.
- Strengthened Build Settings validation so every registered scene GUID must equal the GUID imported from its matching Unity asset metadata. This catches stale or mismatched scene references even when the path exists.
- Confirmed by repository inspection that Main Menu, Franchise Hub, Team Selection and Match Setup each already contain one controller component, and the five build entries match their committed scene metadata GUIDs.
- The existing runtime controller continues to use `CareerSaveService`, `FranchiseService`, `CareerSquadService`, `PlayingXISelectionService` and `MatchBootstrapService`; no fake roster records or player IDs were added.
- The strengthened EditMode tests are authored and committed, but have not been run in Unity. Scene import, compilation, Play Mode navigation, Android validation and APK build remain outstanding.


## M67 — official runtime logo asset contract

- Added an EditMode asset contract that checks the official `Assets/Resources/BCRGroupLogo.png` file exists, has an imported AssetDatabase GUID, and imports as a `Texture2D` under the exact `BCRGroupLogo` resource name used by `Resources.Load<Texture2D>("BCRGroupLogo")` in the Main Menu.
- This catches missing files, missing metadata/import failures and resource-name drift before a Unity Editor build.
- The test is authored and committed but has not been executed in Unity. AssetDatabase import success, visual placement, scene playthrough and Android validation remain unverified.


## M68 — validated local opponent selection

- Extracted the Match Setup opponent eligibility rule into `FrontEndMatchSetupPolicy.IsEligibleOpponent`.
- A selectable opponent must be a different saved career and franchise, have complete franchise identity/branding, and have a valid persisted Playing XI.
- Match Setup now uses this single policy instead of maintaining an inline partial filter. Malformed career/franchise records are excluded before the UI reads their branding.
- Added EditMode coverage for valid opponents, same-career/same-franchise rejection, missing Playing XI, null records and malformed franchise branding.
- The match bootstrap service remains the final authoritative validation before navigation into the stadium scene.
- Tests are authored but have not been executed in Unity. Unity import/compile, Editor playthrough, Android validation and APK build remain pending.

## M69 — offline navigation and match-format policy tests

- Added EditMode regression coverage for the saved-career Continue destination, the four-scene catalog boundary, Android Back routing (including the open registration form), and the supported 5/10/20-over bowling quotas.
- Unsupported match formats are asserted to throw rather than silently falling back.
- These tests exercise the existing production policies; they add no player records, player IDs, roster rows, or career saves.

## Scene implementation audit

- The four front-end .unity files are committed scene assets with matching .meta GUIDs and enabled Build Settings entries. Each currently contains the same 23-object scene structure and one shared controller; their serialized camera rotation/position differs by scene. The FrontEndSceneController selects the screen implementation from the active scene name. This is a shared-controller/IMGUI design, not four separately art-directed Canvas/prefab layouts.
- The screens are currently drawn with Unity IMGUI (OnGUI) rather than independent Canvas prefabs. The files are valid repository text assets, but repository inspection alone cannot prove Unity import, runtime navigation, touch behavior, or Android rendering.
- A future visual UI pass should replace the shared IMGUI presentation with lightweight reusable Canvas/prefab components only after Unity Editor import and current controller behavior are verified.
- The existing manual player-registration form remains a local career-entry feature; it is not a verified official IPL roster importer. No test data is presented as real player data.


## M70 — native Main Menu Canvas

- Added `FrontEndMainMenuCanvas`, a runtime-generated uGUI overlay for the existing Main Menu scene. It provides a branded title/crest area and large touch targets for Continue Career and New Franchise.
- Continue Career reads the real local career count from `CareerSaveService.ListCareers()` and routes through `FrontEndMainMenuPolicy` / `FrontEndSceneCatalog`; no sample career or player data is created.
- The Main Menu's legacy IMGUI controller is disabled while the native Canvas is active; the existing controller remains enabled on other front-end pages. The existing Franchise Hub Canvas remains independently responsible for the Hub screen.
- Added focused EditMode tests for empty and non-empty saved-career routing.
- Script, metadata, tests and documentation are committed. Unity Editor import/compile, EditMode execution, scene playthrough, Android touch/safe-area validation and APK build have not been executed here. The logo uses the existing `Resources/BCRGroupLogo` contract and retains its fallback if the resource is unavailable.


## M71 — Main Menu Continue Career selection fix

- Fixed the native Main Menu's Continue Career action to select the first usable persisted career ID before opening Team Selection. Previously it only checked the career count and navigated, leaving the controller's selected career unset on this native UI path.
- Added a pure policy helper that safely skips null or malformed saved-career entries, plus EditMode regression tests for first-valid selection and empty/null collections.
- The UI continues to use CareerSaveService.ListCareers() and FrontEndSceneController.SelectCareerAndOpenTeams; no synthetic career or roster data is created.
- Changes are committed but Unity compilation, EditMode execution and runtime navigation remain unverified in this environment.


## M72 — Android front-end layout policy regression tests

- Added Tests/EditMode/FrontEndSceneLayoutPolicyTests.cs to cover the existing safe-area panel calculation, the reserved top header, the 720-point maximum panel width, and the fixed Team Selection navigation footer viewport.
- These tests exercise the shared production layout policy used by the IMGUI front-end; they do not imply that the Team Selection page has been converted to native uGUI.
- Added a Unity MonoImporter metadata file for the test script.
- The tests are authored and committed but have not been executed in Unity. Import, compilation, EditMode execution, Android rendering and touch interaction remain unverified.
