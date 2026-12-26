# IPL LEGENDS Unity scenes

The Build Settings list the offline front-end navigation flow: Main Menu → Franchise Hub → Team Selection → Match Setup → Stadium Blockout.

The first four scenes attach `FrontEndSceneController`, which draws lightweight touch-friendly UI using Unity's built-in GUI. Career creation and loading use the existing local `FranchiseService` and `CareerSaveService`. Match format rules use the shared `BowlingRules` authority.

Team Selection intentionally does not fabricate a squad: a career player-catalog/squad provider and opponent roster are not yet connected. Match Setup opens the stadium blockout as a preview only, not a playable match.

The richer M33 gameplay scene is generated in Unity Editor through **IPLLegends → M33 → Build Match Scene Graybox**. Unity import, compilation, scene playthrough, and Android build validation remain required.
