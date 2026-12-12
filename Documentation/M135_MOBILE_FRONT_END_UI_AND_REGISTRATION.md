# M135 — Mobile Front-End UI and Player Registration

## Implemented
- Replaced the single full-screen scrolling front-end layout with a fixed brand header, safe-area-aware content panel, and fixed bottom action area on Team Selection.
- Applied a consistent dark-navy / BCR-gold visual theme with larger touch targets, readable text, clearer section hierarchy, and consistent input styling.
- Added a dedicated Player Registration page rather than placing registration fields at the bottom of the squad/Playing XI scroll.
- The registration page has a persistent bottom bar with separate Back to Squad and Register Player actions.
- Registration success reloads the career save, refreshes the squad, and returns to Team Selection. Validation failures remain visible on the registration page.
- Kept local save services and match setup logic as the data authority.

## Validation boundary
- Source changes are committed to the development branch.
- Unity CI must compile the code and pass EditMode and PlayMode gates before an APK can be considered build-ready.
- Visual acceptance still requires testing on a real Android device at small-screen dimensions and checking the touch targets, safe area, and Android Back behavior.
