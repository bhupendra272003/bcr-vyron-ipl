# M73 — Native Team Selection Canvas

## Implementation

- Adds a runtime-generated, touch-first uGUI Team Selection screen for the existing `IPLLegends_TeamSelection` scene.
- Reads the selected local career through `FrontEndSceneController.SelectedCareerId`, then loads the actual persisted squad and Playing XI using `CareerSaveService`, `CareerSquadService`, and `PlayingXISelectionService`.
- Displays persisted squad members only; no sample players, fabricated player IDs, or online roster dependencies are introduced.
- Supports selecting/deselecting players up to the existing 11-player cap and cycling through the five required role assignments. The opening-bowler assignment only cycles through players accepted by `PlayingXISelectionPolicy.CanBowl`.
- Saves through `PlayingXISelectionService.Save`; the shared `PlayingXISelectionPolicy` remains authoritative for active contracts, nationality eligibility, four-overseas limit, wicketkeeper capability, distinct opening batters, and bowling availability.
- Enables Match Setup only when the selected career has a valid persisted Playing XI. The existing Match Setup and match bootstrap services remain authoritative.
- Keeps the old controller enabled on other scenes. On Team Selection, the native Canvas owns presentation while using the same local persistence/domain services.

## Focused tests

- Adds `FrontEndTeamSelectionCanvasPolicyTests` for the 11-player selection boundary, including deselection at capacity and rejecting a twelfth selection.
- Tests are authored and committed but have not been executed in Unity in this run.

## Validation boundary

- GitHub source files and commit SHAs are verified.
- Unity Editor import, C# compilation, EditMode execution, Play Mode touch/navigation, and Android device validation remain pending.
- No Android APK was built or produced.
