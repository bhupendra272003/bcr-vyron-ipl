# M54 — Safe-area front-end content handoff

## Delivered
- The existing front-end controller now positions its IMGUI interaction panel using the actual device safe area.
- The layout reserves the responsive BCR header height introduced in M53, preventing the Canvas overlay from covering the first menu/form controls.
- The panel remains capped at 720 logical pixels wide and adapts to portrait, landscape, display cut-outs and bottom gesture insets.
- The legacy two-argument layout API remains available for callers that do not supply safe-area data.
- Added focused EditMode tests for portrait, landscape, narrow-safe-area and legacy-layout behavior.

## Scope and integration
This is a targeted compatibility bridge: the career, squad, Playing XI and match setup flows continue to call their existing local persistence and validation services. It does not introduce sample players, alter saved careers, or replace the existing IMGUI screens with a disconnected mock Canvas.

## Validation status
Tests are authored but have not been executed in Unity. Unity import/compile, device safe-area visual checks, touch playthrough and Android build remain required. No APK is claimed.
