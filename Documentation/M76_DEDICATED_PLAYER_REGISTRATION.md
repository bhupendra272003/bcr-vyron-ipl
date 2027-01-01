# M76 — Dedicated Franchise Hub player registration

## Problem addressed
M75 placed each franchise's registration form inside the saved-career list ScrollRect. On long career lists, the form and its submit button could be scrolled deep into the same content surface. This repeated a class of touch-target isolation issue previously addressed on Team Selection.

## Changes committed
- Added `FranchiseHubPlayerRegistrationCanvas`, a separate full-screen uGUI registration surface with its own scroll viewport and fixed Back action.
- Changed each saved-career card to open the dedicated registration surface rather than embedding six inputs and the Register action inside the career-list content.
- Registration still reloads the selected local career, checks the existing 25-player squad boundary, and calls `CareerSquadService.CreateAndRegisterPlayer`.
- Successful registration reloads the Franchise Hub scene so its saved squad count and Playing XI readiness summary are read again from persistence.
- Added `FranchiseHubPlayerRegistrationInputPolicy` for positive numeric age, salary and contract-duration parsing, plus focused EditMode tests.
- Domain validation, player/contract ID creation, overseas squad limits and persistence remain owned by `CareerSquadService`; the presentation policy does not replace domain rules.

## Files
- `Assets/Game/Scripts/Presentation/FranchiseHubPlayerRegistrationCanvas.cs` and its Unity metadata.
- Updated `Assets/Game/Scripts/Presentation/FranchiseHubCanvas.cs`.
- `Tests/EditMode/FranchiseHubPlayerRegistrationInputPolicyTests.cs` and its Unity metadata.

## Validation boundary
- GitHub source contents and commit SHAs are verified remotely.
- The tests are authored, not executed.
- Unity import, C# compilation, EditMode execution, runtime touch interaction, scene navigation and Android device validation remain pending.
- No APK has been built or is claimed.
