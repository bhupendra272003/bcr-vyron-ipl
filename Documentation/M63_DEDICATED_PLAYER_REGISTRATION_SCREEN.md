# M63 — Dedicated Player Registration Screen

## User-confirmed symptom
The REGISTER button stopped responding once the squad list reached around 20 players. The user confirmed the button itself stopped responding, rather than reporting a service validation error.

## Root cause addressed at the UI structure level
The registration form and its button were rendered after every squad row inside the same long Team Selection IMGUI scroll view. This made the critical action dependent on reaching and interacting with the tail of a long mixed squad/Playing-XI screen on a mobile device.

## Changes
- Removed the registration form from the bottom of the squad list.
- Added a dedicated registration screen, opened using a fixed **ADD PLAYER +** footer button.
- The dedicated screen contains only the registration fields and the REGISTER PLAYER action, inside its own scroll viewport.
- Added a fixed **BACK TO TEAM** footer action.
- Android system Back/Escape from the registration screen returns to Team Selection first; it does not unexpectedly leave the franchise.
- Existing CareerSquadService remains the authority for validation, player IDs, 25-player capacity, 8 overseas limit, and persistence. No fake player data is introduced.

## Validation
- Source changes committed to feature/m34-two-innings-fielding-bridge.
- Unity Editor compilation, EditMode execution, on-device button tapping, scrolling, and registering players 21–25 remain unverified and must be tested.
