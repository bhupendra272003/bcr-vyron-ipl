# BCR's IPL
**Designed by BCR Group** — offline-first Unity mobile cricket franchise game.

## Setup
Open repository root in Unity Hub using Unity 2022.3 LTS. Install Android Build Support (SDK/NDK + OpenJDK); iOS builds require macOS, iOS Build Support and Xcode. Wait for URP packages to resolve, then run **BCR Group → Setup Project** once to create the URP asset, main scene and build settings. Select Android in Build Settings and build APK/AAB. Set bundle ID `com.bcrgroup.bcrsipl`.

## Architecture
`Assets/BCR/Runtime/{Data,Core,AI,UI,Audio,SaveSystem}` separate data, rules, simulation, decision logic, presentation, sound and local persistence. `Assets/BCR/Editor` creates the project scene/pipeline. `Assets/BCR/Tests/EditMode` contains rules tests. Editable rosters live at `Assets/StreamingAssets/Data/teams.json`.

## Offline
No network calls, login, telemetry or remote configuration. Career saves use JSON under `Application.persistentDataPath`.

## Roster snapshot
Published 2027 retentions plus the 9 Dec PBKS–GT trade; auction list as published 3 Dec. Auction scheduled for 16 Dec 2026, so no future auction results are fabricated. Ratings are gameplay estimates. Pakistan and Bangladesh players are excluded. RR is Rajputana Royals; LSG is replaced by Assam Guardians.

## Validation
Run Window → General → Test Runner → EditMode. Android build requires licensed Unity 2022.3 LTS and installed Android modules.

## Roadmap and limits
Phase 1: career data, squad rules, trade/auction decision logic, season formats, shared deterministic sim engine, 14 league matches per team, six-team playoffs, awards and local save foundation. Phase 2: live 3D batting/bowling/fielding, touch controls and physics. Phase 3: detailed stadiums, kits, player models, animations, audio and optimisation. Phase 1 does not claim production-grade 3D gameplay.

## Legal
Fan-made game for personal use. IPL names and logos belong to their owners.
