# M55 — Native Franchise Hub

## Delivered
- Added a native Unity uGUI Franchise Hub for the existing `IPLLegends_FranchiseHub` scene.
- Replaced the IMGUI controller on this scene only while the native hub is active; other front-end scenes retain the existing controller.
- Added touch-sized input fields for career name, franchise name, short name, city, home ground ID and home ground name.
- Career creation uses the existing `FranchiseService.CreateFranchise` and `CareerSaveService.CreateCareer` APIs and their existing validation/persistence behavior.
- Saved career cards are populated from `CareerSaveService.ListCareers`; selecting one uses the existing controller's career selection/navigation entry point.
- The page uses a safe-area-aware scroll view and the established dark navy/gold BCR palette.

## Data integrity
- No sample careers or player records are inserted.
- Existing save files are read through the authoritative career-save service.
- Franchise budget values are the same established defaults used by the prior front-end form.

## Validation
- Added an EditMode contract test for the franchise budget allocation passed to the existing service.
- Source/API wiring was inspected against the current branch.
- Unity compilation, EditMode execution, visual playthrough, touch input and Android build have not been run in this environment.
