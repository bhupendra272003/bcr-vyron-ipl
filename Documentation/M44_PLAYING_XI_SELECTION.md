# M44 — Career playing XI selection and validation

## Delivered
- Added a serializable PlayingXISelection checkpoint containing eleven player IDs plus captain, wicketkeeper, opening striker, non-striker and opening bowler assignments.
- Added validation for exactly eleven unique career-squad members, active contracts belonging to the selected franchise, eligible nationality, a maximum of four overseas players, a valid wicketkeeper, distinct opening batters and an available bowling-capable opening bowler.
- Added PlayingXISelectionService to validate and persist the selection in the career save.
- Added five EditMode tests covering persistence, count/duplicates, contract ownership, overseas cap and role assignments.

## Compatibility and boundary
- Career save schema advances from 4 to 5. Existing saves without a playing XI remain valid.
- Existing career squad limits remain unchanged; the four-player overseas cap applies to the selected XI.
- This milestone persists a validated XI, but does not invent an opponent squad or claim that the live match bootstrap is complete. Actual selected-team and opponent rosters still need to be passed into MatchLifecycleScreenPresenter.Configure.

## Validation
Tests are authored but not executed. No Unity Editor compile/import, scene playthrough or Android build was performed.
