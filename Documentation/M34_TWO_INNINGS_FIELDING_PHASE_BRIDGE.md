# M34 — Two-innings fielding phase bridge

## Purpose

The M33 fielding-phase schedule reads one live innings score from the current Unity
`MatchFlowCoordinator`. The repository also has the M22 `MatchSessionCoordinator`
domain service for a two-innings match, but the existing scene coordinator has not
yet been converted to drive both innings. This increment adds an explicit adapter
that can be driven by the authoritative match-session lifecycle without treating a
score reset as proof of a new innings.

## Integration contract

1. Configure `M34FieldingPhaseInningsBridge` with the selected, validated
   `IPLSeasonRuleProfile` and the match overs.
2. Call `BeginInnings(1)` only when the first innings actually starts.
3. After each accepted delivery, call `UpdateLegalBalls(1, score.legalBalls)`
   with the authoritative legal-ball count from that innings.
4. Call `CompleteInnings(1)` only after the innings is complete and closed.
5. After the innings break, call `BeginInnings(2)`; this resets the phase schedule
   to the start of the second innings.
6. Forward accepted second-innings legal-ball progress with innings number 2 and
   close it with `CompleteInnings(2)`.

The bridge rejects skipped/repeated innings starts, stale innings IDs, regressing
ball counts, and progress beyond the configured innings length. The phase ID includes
the innings number so downstream diagnostics can distinguish both powerplays.

## Scope and limitations

- The bridge is now discoverable by `MatchFlowCoordinator` on the same scene GameObject.
  Assign a validated season profile in the coordinator inspector, or call
  `ConfigureFieldingPhaseRules(profile)` before the first delivery. The coordinator
  forwards accepted score snapshots' legal-ball counts and closes the bridge when its
  innings-completed event fires.
- The existing M22 `MatchSessionCoordinator` remains the authoritative reusable
  two-innings domain service; this bridge does not create another scoring engine.
- The current live `MatchFlowCoordinator` remains a single-innings scene flow. This
  commit wires its first-innings lifecycle only; the M22 `MatchSessionCoordinator` still
  needs to become the scene's authoritative two-innings owner before innings two can
  drive the bridge from gameplay. Second-innings player selection, bowling rotation,
  target HUD, innings-break UI, and resumable checkpoints remain pending.
- The profile still must be selected and validated by the match setup flow; no
  default/custom-format rule values are invented.

## Tests and validation

Six EditMode tests cover profile compatibility, powerplay reset between innings,
stale/regressing progress, invalid innings/progress transitions, and live coordinator
configuration/legal-ball forwarding. They are authored but have not been executed in Unity. Unity compilation, PlayMode validation, generated
scene inspection, Android ARM64 build, airplane-mode validation, and device profiling
remain pending.
