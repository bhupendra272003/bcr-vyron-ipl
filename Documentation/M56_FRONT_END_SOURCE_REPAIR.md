# M56 — Front-end source integrity repair

## Finding
A source audit of the active development branch found a literal backslash-n sequence embedded in the argument list for `FrontEndSceneLayoutPolicy.CalculatePanelRect` in `FrontEndSceneController.cs`. It was not a line break and would prevent the C# file from compiling.

## Repair
- Replaced the literal escape characters with a real source line break.
- Preserved the existing safe-area and branded-header layout arguments and behavior.
- Left the established Team Selection, CareerSquadService and PlayingXISelectionService flows unchanged.

## Verification
- Confirmed the exact malformed sequence existed in the fetched branch source before editing.
- Confirmed the malformed sequence is absent from the repaired source.
- Reviewed the existing safe-area EditMode tests and the player/squad/Playing XI service contracts.
- Unity compilation and EditMode execution are not available in this environment; this repair is source-level and still requires Unity Editor verification.
