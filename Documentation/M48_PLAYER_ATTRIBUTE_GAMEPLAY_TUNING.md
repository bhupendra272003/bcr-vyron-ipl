# M48 — Player attribute-driven batting and bowling gameplay

## Delivered
- Added deterministic `PlayerGameplayTuning` functions mapping saved 0–100 player attributes to bounded gameplay multipliers.
- Batting now consumes the active striker's power and technique attributes:
  - Power scales outgoing shot speed within the controller's existing speed clamp.
  - Technique scales the timing tolerance; stronger technique widens the acceptable timing window.
- Bowling now consumes the active bowler's pace, swing, spin and accuracy attributes:
  - Pace scales delivery speed.
  - Swing and spin attributes scale the corresponding aerodynamic effect.
  - Accuracy reduces the line-offset spread around the selected target.
- `MatchFlowCoordinator` retains the two validated XI rosters, applies the correct striker/bowler attributes at match bootstrap, swaps batting/bowling rosters at the innings break, and refreshes tuning after batter/bowler changes and delivery resolution (including strike rotation).
- Missing attributes fall back to neutral multipliers so the legacy placeholder scene remains functional.
- Added EditMode tests for neutral values, minimum/maximum bounds and missing-attribute fallback.

## Tuning bounds
| Attribute | Low (0) | Neutral (50) | High (100) |
|---|---:|---:|---:|
| Batting power | 0.78× | 1.00× | 1.22× |
| Timing tolerance | 0.80× | 1.00× | 1.20× |
| Bowling pace | 0.88× | 1.00× | 1.12× |
| Swing / spin | 0.65× | 1.00× | 1.35× |
| Accuracy line spread | 1.30× | 1.00× | 0.70× |

These are initial gameplay tuning ranges, not claims of final competitive balance. They are centralized for later playtesting.

## Boundaries
- The current batting and bowling physics remain the existing graybox gameplay controllers.
- Fielding attributes, AI fielder reactions, catching, fatigue effects and full player animation are not part of M48.
- EditMode tests are authored but have not been run in Unity. No Unity compilation, runtime playthrough or Android APK build is claimed.
