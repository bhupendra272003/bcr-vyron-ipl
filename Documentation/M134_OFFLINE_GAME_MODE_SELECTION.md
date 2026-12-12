# M134 — Offline Game Mode Selection

## Implemented
- Main menu exposes a dedicated **NEW GAME** mode chooser.
- **Franchise Owner / Player Auction** and **Direct Tournament — No Auction** are separate choices.
- The selected mode is carried into franchise/career creation and stored through the existing `CareerSaveService.CreateCareer` game-mode field.
- Reopening a saved career restores its stored mode.
- Added EditMode policy coverage for distinct mode labels and descriptions.

## Important scope boundary
This milestone adds the missing mode-selection entry point and persists the selected mode. It does **not** claim that the full auction bidding room, complete direct-tournament fixture progression, or mode-specific roster rules are finished. Those require follow-on integration with `PlayerAuctionService`, `TournamentService`, and match-result progression.

## Validation
- Source-level inspection only at commit time.
- Unity EditMode/PlayMode execution and Android device validation must be completed by CI/device testing before this milestone is treated as verified.
- A new Android APK must be built from this branch; the older M92 artifact is not the M134 build.
