# M75 — Franchise Hub squad registration

## Existing foundation inspected
- The repository already contained a runtime-generated native Franchise Hub Canvas, a serialized Franchise Hub scene, FranchiseService, CareerSaveService, and CareerSquadService.
- The Team Selection Canvas consumes persisted career squad records and does not fabricate roster entries.
- Before this milestone, the native Franchise Hub created careers and listed saved careers but did not expose the player-registration flow needed to populate the squad used by Team Selection.

## Changes
- Adds a per-career expandable player registration form to the native Franchise Hub.
- Registration calls CareerSquadService.CreateAndRegisterPlayer; the service validates supplied player details, creates player and contract IDs, enforces the 25-player and 8-overseas squad limits, and persists the career.
- Saved-career cards show persisted squad count and Playing XI readiness derived from PlayingXISelectionPolicy.
- New franchise form fields start blank rather than silently creating a career with generic placeholder identity and venue values.
- Adds FranchiseHubSquadSummaryPolicy and EditMode tests for null/malformed records, readiness display, franchise identity and the 25-player registration boundary.
- No sample player IDs, synthetic production roster, or network dependency is introduced.

## Validation boundary
- GitHub source and commit presence are verified remotely.
- Unity import, C# compilation, EditMode test execution, scene playthrough and Android device validation have not been executed.
- No APK is produced or claimed.
