# M64 — Registration Touch Target Isolation and IPL LEGENDS Icon Concept

## Confirmed symptom
The user confirmed the REGISTER button itself stopped responding around 20 squad entries.

## UI correction
- The previous dedicated registration screen still rendered inside the general IMGUI scroll view.
- Registration is now rendered outside all scroll views in its own fixed content area.
- Form fields use compact horizontal label/input rows to fit typical portrait mobile layouts.
- REGISTER PLAYER is a large dedicated touch target; the persistent BACK TO TEAM footer remains separate.
- Successful registration refreshes the active career from local persistence and returns to Team Selection so the squad count is immediately visible.
- Registration exceptions are caught and surfaced as an on-screen message instead of escaping the GUI event.
- The authoritative CareerSquadService remains unchanged: 25 total players and 8 overseas players.

## Regression coverage
- Added a test that creates 20 records, registers player 21, then loads a fresh CareerSquadService from the same save directory and verifies 21 persisted records.
- Existing boundary test still verifies 25 accepted and 26th rejected.

## App icon
- Generated a square IPL LEGENDS visual concept using navy/gold cricket trophy, crossed bats, red ball, stadium lighting and BCR GROUP branding.
- The generated concept is not yet committed as a Unity-importable PNG or assigned to Android Player Settings. The existing official BCR GROUP crest remains canonical company branding.
- Android launcher/adaptive icon configuration and device appearance verification remain pending.

## Verification
- Source and EditMode test changes committed to feature/m34-two-innings-fielding-bridge.
- Unity Editor compile, EditMode execution, Android touch interaction, and persistence on device have not been run.
