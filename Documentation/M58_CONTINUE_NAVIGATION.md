# M58 — Continue Career Navigation Correction

## Repository audit
- Main Menu, Franchise Hub, Team Selection and Match Setup are present in the build settings and scene catalog.
- The existing controller loads local careers from CareerSaveService.ListCareers().
- Team Selection and Match Setup use CareerSquadService, PlayingXISelectionService, MatchBootstrapService and MatchBootstrapContext.
- M57 creates lightweight scene shells, not complete authored UI scenes; its rebuild action still requires Unity Editor verification.

## Change
- Corrected Main Menu Continue Career: if a saved career exists, it selects the first career returned by the local save service and opens Team Selection directly.
- If no saved career exists, Continue Career opens Franchise Hub.
- Added a pure navigation policy and two focused EditMode tests.
- No player records, IDs, contracts, match data, or save files are fabricated or modified.

## Verification
Source-level only. Unity compilation, EditMode execution, scene import, runtime navigation, and Android device validation have not been run here.
