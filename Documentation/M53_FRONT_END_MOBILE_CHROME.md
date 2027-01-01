# M53 — Front-end mobile chrome

## Scope
A presentation-only Unity uGUI header is generated at runtime for:
- `IPLLegends_MainMenu`
- `IPLLegends_FranchiseHub`
- `IPLLegends_TeamSelection`
- `IPLLegends_MatchSetup`

It loads the exact official `BCRGroupLogo` texture from Resources, adds a dark navy header with gold accent, studio/game identity and an OFFLINE label, and fits the header inside the existing `SafeAreaFitter`. The Canvas uses a 1080×1920 reference resolution and a screen-space overlay.

## Ownership boundary
This layer does not create careers, alter squad data, invent player records, select opponents or launch matches. Those workflows remain in `FrontEndSceneController` and the existing application services. The current IMGUI content remains active beneath the header; replacing those forms with native uGUI controls is a separate follow-up task.

## Verification
- Runtime source, Unity metadata, focused policy tests and this documentation are committed.
- Tests are authored but not executed.
- Unity 6.3 Editor import/compile, scene-by-scene visual inspection, touch interaction and Android device validation remain pending.
