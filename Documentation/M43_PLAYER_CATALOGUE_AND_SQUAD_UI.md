# M43 — Player entry catalogue and career squad management UI

## Delivered

- Added a controlled local player-entry path to CareerSquadService. It accepts explicit player identity, nationality, age, role, salary and contract duration, creates a GUID-backed PlayerRecord and an active contract for the selected career's franchise, then reuses the existing registration validator and persistence.
- Extended the Team Selection screen with a career squad list, role/country display, release action and a manual Add Player Record form.
- Player data is entered by the user from roster information they are entitled to use. The game does not invent player names, ratings, nationality or an opponent squad.
- Added EditMode tests for generated identity and franchise contract ownership, invalid input rejection, and overseas squad limits.

## Scope boundary

This is a manual local catalogue-entry workflow, not an official IPL player database, auction market or opponent roster. It does not create a fake roster or claim licensing/accuracy for player data. Salary is recorded in the contract but this milestone does not deduct the franchise purse. Playing XI selection, opponent squad selection and match bootstrap remain subsequent work.

## Validation

Tests are authored but not executed. No Unity Editor compile/import, scene playthrough or Android build was performed.
