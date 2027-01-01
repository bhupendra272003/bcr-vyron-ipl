# M42 — Career squad persistence and registration boundary

## Problem found during M41 follow-up

The project already had PlayerRecord, player registration validation, contract models and local career JSON saves. However, CareerSave did not own a squad list, so Team Selection had no durable source for player selection. There was also no player-catalog/repository service from which to load an authentic opponent roster.

## Delivered

- Added CareerSave.squad and advanced the save schema to version 4.
- Added CareerSquadService for reading a career squad, registering a contracted player and releasing a player.
- Registration requires an existing PlayerRecord with a unique ID, valid name/country/age, an active contract, and a contract franchise ID matching the career's franchise.
- Reuses PlayerRegistrationValidator; defaults are 25 squad members and 8 overseas players, and callers can supply alternate limits.
- Releasing a player removes the record from the active squad and marks its contract Released.
- Older saves with no squad field migrate in memory to an empty list and are rewritten as schema 4 on their next save.
- Added EditMode tests for persistence, contract ownership, duplicate IDs, overseas limits and release behavior.

## Deliberate boundaries

- This is a persistence and domain-service milestone, not a player database or auction catalogue.
- It does not invent player names, IDs, attributes or opponent squads.
- It does not deduct auction fees or alter the franchise purse; auction transactions need their own validated service.
- Team Selection and match bootstrap are not yet connected to this service.
- Unity compilation and EditMode execution remain pending; tests are authored, not reported as passed.
