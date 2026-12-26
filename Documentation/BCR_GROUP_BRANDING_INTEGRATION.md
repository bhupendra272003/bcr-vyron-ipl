# BCR Group branding integration

## Identity
- Parent company: **BCR GROUP**
- Studio label: **BCR STUDIOS**
- Game: **IPL LEGENDS**
- Established line: **SINCE 2026**
- Creator credit: **Bhupendra Singh Deora**
- Family acknowledgement: **Chandan Singh Deora** and **Rekha Kunwar**

## Runtime placements
`BCRBrandingOverlay` is installed before the first scene and persists across scene loads:
1. Startup splash: BCR Group crest, BCR Studios presents, IPL LEGENDS.
2. Scene transition/loading card: BCR Group identity and loading label.
3. Front-end and match scenes: compact BCR Group crest and studio/game label.
4. Credits panel: creator credit and family acknowledgement.

## Official artwork asset
The owner-supplied root file `bcr logo.png` is now mirrored byte-for-byte to:

`Assets/Resources/BCRGroupLogo.png`

The Unity resource name is `BCRGroupLogo` (without extension), matching `Resources.Load<Texture2D>("BCRGroupLogo")` in the runtime overlay. The root source and Resources copy share the same Git blob SHA, so the crest has not been recreated, recoloured, cropped or recompressed. The texture importer is configured as a regular Texture2D with mipmaps disabled and a 2048-pixel maximum size for a lightweight UI asset.

## Verification boundary
- The official PNG is committed at the exact Resources path and has Unity metadata.
- A focused EditMode test checks that Unity can resolve the named Resources texture after import.
- The test is authored but has **not** been executed in Unity.
- Unity Editor import/compile, actual splash and transition visual review, mobile safe-area review, scene-by-scene playthrough and Android packaging are still pending.
- Do not claim an APK exists until an actual Android build artifact is produced.
