# M41 — Offline front-end scene navigation

Four committed scenes provide a Main Menu → Franchise Hub → Team Selection → Match Setup flow. The Hub creates and lists careers through the existing `FranchiseService` and `CareerSaveService`; Team Selection reads the selected saved `FranchiseRecord`; Match Setup creates a validated `MatchRuleset` using the shared `BowlingRules` quota authority.

The final navigation action opens the committed `IPLLegends_Match_Blockout` scene as a stadium preview. The repository has `PlayerRecord` models but no connected career squad/player-catalog provider or opponent roster source. The UI explicitly withholds player selection and does not invent player IDs or squads. This is not yet a playable match launch.

The front-end uses Unity built-in `OnGUI` controls to avoid adding runtime UI package dependencies. Career persistence remains local through `CareerSaveService`.

Tests were authored for 5/10/20-over quotas and unsupported formats. Unity import, compilation, EditMode execution, scene playthrough, Android build, and device validation have not been run in this environment.
