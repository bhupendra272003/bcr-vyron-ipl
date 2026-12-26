# M62 — Main Menu presentation and official BCR branding

## Branding source of truth
The game uses the exact owner-supplied `bcr logo.png`, mirrored byte-for-byte to `Assets/Resources/BCRGroupLogo.png`. The existing `BCRBrandingOverlay` uses this asset for the startup splash, scene transitions, compact front-end identity and credits. The existing mobile chrome also resolves the same Resources texture. No alternate crest was generated.

## Main Menu presentation
- Added the official BCR crest above the game title using `Resources.Load<Texture2D>("BCRGroupLogo")`.
- Added a centered IPL LEGENDS title and gold/ivory brand hierarchy.
- Added concise offline gameplay messaging and BCR Studios attribution.
- Increased primary action tap targets and vertical spacing for touch use.
- Kept Continue Career and New Franchise routed through the existing scene/navigation APIs.

## Verification boundary
- Source change committed to the requested feature branch.
- Existing official logo resource and runtime splash integration were inspected and reused.
- Unity Editor import/compile, visual review at device aspect ratios, touch testing, splash timing review and Android build are pending. No APK is claimed.
