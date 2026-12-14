# BCR's IPL
**Designed by BCR Group** — an offline-first Unity mobile cricket franchise prototype.

## Open the project
- Unity **2022.3.62f1** (URP 14.0.11).
- Open the repository root in Unity Hub and allow package import to finish.
- Run **BCR Group → Setup Project** once. This creates the URP renderer/pipeline, main-menu and live-match scenes, Android/iOS player settings, and build-scene list.
- Press Play from the generated main-menu scene.

## Android APK
Install Android Build Support (SDK, NDK and OpenJDK) in Unity Hub. Use **BCR Group → Build → Android APK** or run the GitHub Actions **Android APK build** workflow manually. The workflow uploads `BCRsIPL-Android-APK` as an artifact. The project is configured for ARM64, IL2CPP, Android API 26+, and package ID `com.bcrgroup.bcrsipl`.

## iOS
iOS export requires macOS, iOS Build Support and Xcode. Open the generated Xcode project in Xcode to sign and deploy.

## Folder map
- `Assets/BCR/Runtime/Data` — serializable player, team, season and match models.
- `Assets/StreamingAssets/Data/teams.json` — editable offline roster and auction pool.
- `Assets/BCR/Runtime/Core` — squad validation, delivery/match engine, fixtures, points, playoffs and awards.
- `Assets/BCR/Runtime/AI` — auction and trade decisions.
- `Assets/BCR/Runtime/Match3D` — procedural stadium, player rigs, ball physics, live match and input.
- `Assets/BCR/Runtime/UI` — splash, menus, career flow and live-match screens.
- `Assets/BCR/Runtime/Audio` — generated audio helpers.
- `Assets/BCR/Runtime/SaveSystem` — local JSON career persistence.
- `Assets/BCR/Editor` — project setup and Android/iOS build entry points.
- `Assets/BCR/Tests/EditMode` — squad, match-rules, NRR, fixtures and playoff tests.
- `Assets/Resources/BCRGroupLogo.png` — BCR splash/menu/app icon source.
- `ProjectSettings` and `Packages` — Unity version and package dependencies.

## Offline and saves
The game does not require a server or make runtime network calls. Career saves are written as JSON under `Application.persistentDataPath`. Large visual/audio source assets are covered by Git LFS through `.gitattributes`.

## Implemented in this build
- 10-team offline roster database, including Rajputana Royals (RR) and Assam Guardians (AG), with RR at BCR Cricket Stadium, Udaipur and AG in charcoal-grey/forest-green colours.
- Auction-player nationality, overseas flag, role, age and reserve-price metadata are populated for the curated 2027 player pool; official associate entries are distinguished from guest invites. The Resources and StreamingAssets JSON copies are kept in sync.
- Squad validation (18–25 players, maximum eight overseas, associate player requirement, 11-player selection with maximum four overseas and Impact Player candidate), trade decisions, local career save/resume, selectable 5/10/20-over formats.
- Full auction room with role-based sets, dynamic bid increments, AI bidding, unsold rounds, purse/squad/overseas checks and one-use RTM. The 84-player curated auction pool has 29 previous-franchise mappings based on the official 2027 final auction list; 26 map to franchises in this game's 10-team catalogue. Three records list LSG as their former 2026 team, so they do not offer RTM in this custom league. The two Associate-Nation entries on the official final list are labelled separately from 11 clearly marked guest-invite Associate players. [Official 2027 final auction list](https://www.iplt20.com/cms/files/jot2qw8s50z1/3gFAJ4z1USxcXYhaZVl65L/2a463a9c02a5bb7fd12fa3fbe91cc299/TATA_IPL_2027-_Release_Player_List.pdf?v=2).
- 14 league fixtures per team, points/NRR, six-team playoff bracket, simulation and qualified season awards. Playoffs remain locked until every league fixture is complete.
- Reference-led premium black/navy/gold UI: two-column career/quick-match/practice tiles, dark card navigation, broadcast-style scoreboard and commentary panels, context-aware batting/bowling controls, functional line/length sliders.
- Procedural 3D cricket ground, team-colour low-poly player rigs, swipe/tap batting, defend/loft/run, bowling line/length controls, pace/spin and variations, field layout toggle, camera toggle, ball trail/physics, DRS review prompt, generated SFX and BCR sponsor boards.
- Season statistics are copied from simulated and live match team instances into the persistent career save; regression tests cover live-match stats, impact-player bench stats and save recovery.
- Career saves use a temporary write and retain the previous valid save as a one-generation recovery file.
- Quick Match and Practice entry points.

## Known limits
This is an early playable Unity prototype, not a finished commercial-grade cricket simulator. Player models and stadiums are procedural low-poly representations; there are no captured real-player likenesses, motion-captured animations, full broadcast camera suite, online multiplayer, or official IPL assets. Fielding is simplified; the live-match gameplay and simulation share the delivery resolver, but the 3D match presentation still needs balancing and device-level testing. Roster ratings are gameplay estimates, and the dataset reflects the stated 2027 pre-auction snapshot rather than auction outcomes. The generated scene assets are created by the setup command and are not checked into source control.

## Validation
Run **Window → General → Test Runner → EditMode**. GitHub Actions uses the Unity license secrets. Recent CI attempts have stopped during Unity activation with `No ULF license found`, `Token not found in cache` and `TimeStamp validation failed`; they have not reached a confirmed successful test run. The latest validation run is [here](https://github.com/bhupendra272003/bcr-vyron-ipl/actions/runs/49223987417). No current APK has been built or device-tested from this revision. Refresh the Unity Personal license file/credentials in GitHub Actions and rerun validation before treating the project as verified.

## Legal
Fan-made game for personal use. IPL names and logos belong to their owners.
