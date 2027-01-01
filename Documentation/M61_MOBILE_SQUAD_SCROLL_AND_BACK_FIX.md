# M61 — Mobile Squad Registration Scroll and Back Navigation

## User-reported symptoms
- Player registration appeared to stop after approximately 20 entries.
- The Team Selection screen could not reliably scroll down to the registration controls.
- The back/change-career action was inaccessible.

## Repository findings
- `CareerSquadService.DefaultMaximumSquadSize` is 25, not 20.
- `CareerSquadService.DefaultMaximumOverseasPlayers` is 8.
- Team Selection renders the squad list, registration form, Playing XI controls, and readiness actions in one IMGUI scroll view.
- The prior back/change-career action was inside that same long content area.

## Changes
- Kept the Team Selection content in an explicitly vertical scroll view.
- Reserved a fixed footer outside the scroll view with a persistent **BACK TO FRANCHISE HUB** button.
- Added Android system Back / Escape handling: Team Selection → Franchise Hub; Match Setup → Team Selection; Franchise Hub → Main Menu; Stadium Preview → Match Setup.
- Added a layout policy for calculating the scroll viewport after reserving the footer.
- Preserved the existing 25-player squad cap and 8-overseas-player cap. No registration limits were silently increased and no sample player data was introduced.

## Verification status
- Source and focused EditMode tests are committed.
- Unity Editor compilation, scene import, EditMode execution, touch-scroll playtesting, and Android device validation have not yet been run.
- The fix is intended to keep navigation visible even when the user has scrolled through a long squad. Actual touch gesture behavior must still be verified on device.
