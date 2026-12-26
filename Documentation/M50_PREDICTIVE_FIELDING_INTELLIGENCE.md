# M50 — Predictive fielding intelligence

## Delivered
- Added `FieldingTrajectoryPredictor`, a deterministic ballistic solver that estimates the first ground-plane intercept from current ball position, velocity and vertical gravity.
- Added a bounded prediction horizon to avoid assigning fielders to distant or invalid future points.
- Added `FieldingPositioningCoordinator`: it selects the nearest available fielder as the primary interceptor and sends the remaining available fielder proxies to support positions around the predicted landing point.
- Extended `FielderChaseController` with world-space targets so AI can move toward predicted points without requiring a temporary scene Transform.
- Fixed the non-Rigidbody movement path to apply the configured player's fielding movement multiplier, matching the Rigidbody path.
- Wired the positioning coordinator into `MatchFlowCoordinator`; the M33 stadium scene builder now creates the component and assigns the ball Rigidbody and all 11 generated fielder proxies. If the optional coordinator is absent, the legacy chase behaviour remains available.
- Added EditMode tests for level-ball prediction, horizon rejection, already-grounded balls and a zero-gravity upward ball with no valid landing.

## Integration requirements
- The M33 stadium scene builder now adds `FieldingPositioningCoordinator` beside `MatchFlowCoordinator` and assigns the generated ball Rigidbody and fielder array.
- The coordinator obtains its runtime ground-plane height from the lowest point of the first available fielder collider. This assumes the generated fielder colliders rest on the field surface.
- The solver currently models constant vertical gravity for a short prediction horizon. It does not yet compensate for drag, swing, spin, bounce, terrain variation or boundary geometry.

## Integrity boundaries
- The primary fielder is selected by current distance to the predicted landing point; no full role-aware tactical formation or learned decision model is included.
- Support positions are deterministic offsets around the intercept, not a complete cricket fielding formation.
- This presentation AI does not decide catches, run-outs, boundaries or runs. Existing timestamped physical evidence and match adjudication remain authoritative.
- Tests are authored but not executed in Unity. No Unity compilation, scene playthrough or Android APK build is claimed.
