# M59 — Team Selection readiness gate

## Implemented
- Added a front-end policy that validates the selected career's persisted Playing XI using the existing `PlayingXISelectionPolicy`.
- Team Selection now displays an explicit ready/not-ready status based on a fresh load from `CareerSaveService`.
- The Match Setup navigation control is disabled until the saved XI is valid.
- Match Setup independently rechecks the home career and routes an invalid selection back to Team Selection with the validation errors visible.
- Added focused EditMode tests for missing-career handling.

## Data integrity
- No sample players, fabricated player IDs, or default roster records are created.
- The authoritative career save and Playing XI validation services remain unchanged.
- Existing two-career match bootstrap remains responsible for validating both teams and globally unique player IDs.

## Verification limits
- Source was reviewed against the existing `CareerSaveService`, `PlayingXISelectionPolicy`, and `MatchBootstrapService` APIs.
- Tests were added but not executed because no Unity Editor/test runner is available in this run.
- Scene import, C# compilation, touch playthrough and Android build/device validation remain pending.


## M60 — Match Setup session isolation
- Clear any in-memory pending match bootstrap when a fresh front-end scene controller starts. Returning from a match to the front end therefore cannot leave an old match context available for an accidental direct stadium entry.
- Reset the selected opponent whenever the home career changes. An opponent chosen for one home franchise is not silently carried into a different home career.
- Added focused policy tests for opponent reset behavior (empty/changed/unchanged home career IDs).
- The existing MatchBootstrapService remains authoritative: both locally saved careers and their persisted Playing XIs are revalidated before the bootstrap context is set.
- Tests are authored but not executed in Unity. No Editor compilation, scene playthrough or Android build is claimed.
