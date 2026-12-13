# BHUPENDRA IPL LEGENDS — Fresh Completion Track

This branch is an isolated delivery track. It is based on the latest inspected development commit and does not modify `main` or merge the existing draft pull request.

## Product contract

- Android-first, offline-first cricket game.
- Product identity: **BHUPENDRA IPL LEGENDS** by **BCR GROUP**.
- Use the repository's approved `bcr logo.png` as the brand source of truth; do not redraw or substitute it.
- Original game assets and fictional/unlicensed player/team data unless the project has documented rights to use licensed material.
- Reference benchmarks: Real Cricket (match presentation and control depth), Dream Cricket (player presentation and shot variety), WCC3 (career/tournament progression), Wicket Cricket Manager (auction and franchise management), Stick Cricket Clash (quick readable controls). These are design references, not assets or code sources to copy.

## Required game flows

### Direct Tournament — no auction
1. New game creates one tournament save.
2. The game provisions all participating teams and their squads from bundled, locally available roster data.
3. The player selects a team; no player registration or opponent-career creation is required.
4. AI Playing XIs, captain, wicketkeeper, bowling plan and fixtures are generated deterministically and validated.
5. Fixtures, results, standings, playoffs, final, awards and trophy cabinet progress from match results.
6. Save/reload resumes at the same tournament state without duplicate fixtures or rewards.

### Franchise Owner / Player Auction
1. Create a franchise and enter a complete auction.
2. AI franchises are provisioned automatically.
3. Human and AI bids obey purse, squad-size, overseas-player and player-eligibility constraints.
4. Unsold players, pass/withdraw, tie handling, bid increments and auction completion are explicit states.
5. All franchises finish with valid squads; Playing XIs are selected or generated before a match.
6. Season progression, player statistics, contracts, finances, awards and trophies persist safely.

## Quality gates — required for every milestone

- Compile in the pinned Unity Editor version.
- EditMode and PlayMode tests pass; test result XML is parsed and checked, not merely that the Unity process exits.
- Android ARM64 build succeeds and APK exists, is non-empty, and has a recorded SHA-256.
- Fresh-install and upgrade-save paths are tested.
- No missing scripts, missing scenes, missing required resources, duplicate IDs, invalid squads, invalid Playing XIs, duplicate fixtures or duplicate reward transactions.
- Low-memory Android profile is tested; graphics presets must be explicit and safe for the Oppo A16 class of device.
- Manual device acceptance remains a separate gate. CI success is not proof of device compatibility.

## Known release blockers from the inspected M137 source

- Both game modes still route through the same manual franchise creation flow.
- Team Selection always renders manual squad registration and manual Playing XI selection.
- Match Setup searches for another saved career with a valid Playing XI as the opponent.
- The Direct Tournament mode description still promises a manually assembled team, contrary to the agreed product behavior.
- The latest M137 run had EditMode and PlayMode passing at the last check, but Android ARM64 build, APK verification and upload were still in progress. Re-check before treating it as a releasable build.
- The earlier registration/scroll fixes have not been confirmed on a physical Android device.

## Implementation sequence

1. **M138 — game-mode orchestration and automatic tournament provisioning.**
2. **M139 — complete human/AI auction and squad validation.**
3. **M140 — end-to-end season progression, fixtures, standings, playoffs and awards.**
4. **M141 — match presentation, controls, animation, audio and stadium polish.**
5. **M142 — mobile performance, graphics presets, memory and lifecycle hardening.**
6. **M143 — regression, save migration, fresh install, upgrade and release audit.**

Do not mark a feature complete until its behavior is covered by tests and the relevant quality gates have passed. Never merge this branch to `main` without explicit owner approval.
