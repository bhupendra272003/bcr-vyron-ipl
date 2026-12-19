# M45 — Playing XI front-end integration

## Delivered
- Added an offline Playing XI selection panel to the existing Team Selection screen.
- Loads a career's previously saved XI and role assignments when opening that career.
- Allows selection only from the currently saved career squad and caps the selected list at eleven.
- Provides role assignment controls for captain, wicketkeeper, opening striker, opening non-striker and opening bowler.
- The opening-bowler list is restricted to selected players accepted by the shared bowling-capability policy.
- Saves through PlayingXISelectionService, so the M44 policy remains authoritative for exact count, unique IDs, active franchise contracts, nationality eligibility, four-overseas limit, wicketkeeper capability, distinct openers and bowler availability.
- Removes stale player IDs and clears role assignments when a player is deselected.
- Releasing a player who belongs to the saved XI safely invalidates that XI, preventing career-save validation from failing or retaining an invalid team.
- Blocks navigation from Team Selection to Match Setup until a valid XI has been persisted.
- Match Setup displays the saved XI validation state and clearly retains the pending opposition-roster and match-session bootstrap boundary.

## Tests
- Added EditMode coverage that an invalid save does not overwrite an existing valid XI.
- Added EditMode coverage requiring all five starting-role assignments.
- Existing M44 Playing XI policy and persistence tests remain in place.

## Scope boundary
- This does not create player identities, populate a licensed real-world roster, invent an opposition, or start a playable match.
- The second-innings presenter still requires actual selected-team and opponent rosters to be supplied by a future match-bootstrap integration.
- Tests are authored but have not been executed in Unity. No Unity Editor compile/import, scene playthrough, Android build or APK is claimed.
