# M77 — Serialized Franchise Hub panel template

## Changes
- Added `Assets/Resources/FranchiseHubPanelTemplate.prefab`, a content-free UI RectTransform root suitable for the existing uGUI layout system.
- Updated `FranchiseHubCanvas` to load and instantiate this prefab for the Create Franchise and Saved Careers cards.
- The presenter continues to add live layout groups, colors, input controls and saved career/player data at runtime; no career, franchise or roster data is serialized into the prefab.
- A fallback RectTransform is retained if a local checkout omits the Resources prefab, avoiding a hard crash while making the serialized asset the normal path.
- Added editor contract tests for prefab importability, stable metadata and both presenter call sites.

## Scope and boundary
This is the first serialized reusable front-end UI prefab. It is a layout container, not a complete static screen or a replacement for the four committed scene assets. Main Menu, Team Selection and Match Setup still generate their detailed controls at runtime. Franchise Hub's dynamic saved data and forms remain runtime-bound to the existing local services.

## Validation
Tests are authored but not executed. Unity Editor import, compilation, prefab instantiation in Play Mode, full navigation and Android device checks remain pending. No APK is claimed.
