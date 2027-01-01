# M62 — Squad Registration Boundary and App Identity

## Squad registration
- The authoritative CareerSquadService limit remains 25 players and 8 overseas players.
- Added a persistence-backed EditMode boundary test: players 1–25 must save; player 26 must be rejected without changing the saved 25-player squad.
- Team Selection now displays registered count, remaining slots, and overseas count, and explicitly labels a full squad.
- Existing registration errors remain visible in the front-end message area. A rejected registration does not replace or discard saved squad entries.

## App logo direction
A new square IPL LEGENDS app-icon concept was generated: premium navy-and-gold shield, trophy, crossed bats, red cricket ball, stadium lights, and the BCR GROUP crest. It is a visual concept only at this stage; it has not been committed as a Unity texture or assigned to Player Settings / Android adaptive icon. The official owner-supplied BCR GROUP logo remains the canonical company crest and must not be redrawn or replaced.

## Validation status
- Source and test changes committed.
- Unity EditMode tests not executed in this environment.
- Android launcher icon import, adaptive icon configuration, and device appearance validation remain pending.
