Create Boot, MainMenu, FranchiseCreation, Management, AuctionRoom, SquadManagement, TournamentHub, Match and Results scenes in Unity Editor. Add Boot to Build Profiles first. M1 avoids hand-authoring fragile Unity YAML scene files.


The generated graybox match scene is created with **IPLLegends → M33 → Build Match Scene Graybox**. M39 adds the two-innings lifecycle Canvas and presenter wiring to that builder. See `Documentation/M39_MATCH_SCENE_LIFECYCLE_UI_BOOTSTRAP.md` for scene regeneration and the required real-roster handoff. The innings-break UI intentionally remains disabled until the selected match teams supply their actual player records.
