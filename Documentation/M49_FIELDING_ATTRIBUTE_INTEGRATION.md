# M49 — Fielding player attributes and fielder chase integration

## Delivered
- Extended `PlayerGameplayTuning` with bounded fielding movement and catching-control multipliers derived from the selected player's 0–100 ratings.
- Updated `FielderChaseController` so fielding rating scales both chase movement speed and turn response. Existing stopping-distance and physical evidence rules remain unchanged.
- Added explicit fielder identity and `ConfigurePlayer(PlayerRecord)` so each generated fielder proxy can be associated with a real selected XI player.
- `MatchFlowCoordinator` binds its serialized fielder proxy array to the active fielding XI in array order. The first proxy uses XI slot 0, second proxy slot 1, and so on; proxies beyond the available roster are ignored. The binding refreshes through the existing active-player tuning path, including innings changes.
- Added EditMode coverage for low, neutral and high fielding/catching multipliers and null-attribute fallbacks.

## Tuning bounds
| Attribute | Rating 0 | Rating 50 | Rating 100 |
|---|---:|---:|---:|
| Fielding movement | 0.82× | 1.00× | 1.18× |
| Catching control profile | 0.75× | 1.00× | 1.25× |

## Integrity and boundaries
- The catching-control multiplier is exposed on the fielder controller for a future catch-attempt simulation. It does not change the current evidence-based catch adjudication: a catch still requires confirmed physical control before ground contact.
- Fielder proxies remain graybox scene objects. This milestone does not add full fielder positional AI, diving/slide animations, throw decision logic, keeper-specific behavior, or finished player rigs.
- Scene fielder array ordering must match the order of the selected fielding XI.
- Tests are authored but have not been run in Unity. No Unity compilation, scene playthrough or Android APK build is claimed.
