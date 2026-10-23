# Verification snapshots

Filtered results from the completed development steps are retained here so the repository preserves evidence without committing generated Unity logs or built players.

- `AttackEvidence.txt`: ATTACK-v12/LIGHT-v5 compilation in an isolated source copy while the user's Editor stayed open, 39 attack geometry checks, 19-phase four-peer attack test plus an ordinary-Host rejection check, full lobby/rejection regression, and Run/Symbols/Movement regressions. All 17 final processes exited 0. Includes the rejected-connection voice-state fix and source equivalence. Manual attack input/readability and latency fairness remain unverified. No Mac build or ZIP.

- `PvpLobbyEvidence.txt`: LOBBY-v11 and original-arena compilation, 34 roster/serialization checks, a 12-phase four-player role/lobby run, two extra rejected-join probes, plus Run, Symbols, Movement and Voice regressions. All 14 processes exited 0. Human lobby/symbol acceptance was pending at that handoff and subsequently confirmed on 2026-10-23; the snapshot is unchanged. No ZIP or Mac build was created.

- `SymbolMessageEvidence.txt`: SYMBOLS-v10 room and original-arena compilation, 1,051 bounded message cases, 16-phase symbol routing/validation/mute/reconnect/restart check, plus 12-phase Run, 10-phase Rooms and 12-phase Voice regressions. All eight processes exited 0. The user subsequently confirmed symbols work on 2026-10-23, then requested microphone-focused play; the pad is now technical-mode only. No ZIP or Mac build was created.

- `PuzzleMappingEvidence.txt`: PUZZLE-v9 room compilation, exhaustive checks for 720 mappings including 72 leading-zero answers, 12-phase mapping/restart checks, 14-phase terminal validation and 8-phase exit collision regression. All six processes exited 0. Human variable-key acceptance was pending at that handoff and was subsequently confirmed on 2026-10-22; the snapshot is unchanged. No ZIP or Mac build was created.

- `TestRunEvidence.txt`: RUN-v8 room and LIGHT-v4 original-arena compilation, real 12-phase shared completion/restart test, 14-phase code regression, isolated 8-phase exit collision regression, owned movement and six-phase flashlight regressions. All ten processes exited 0. Manual exit/result/cursor acceptance was explicitly deferred and remains pending the combined Editor check. No ZIP or Mac build was created.

- `ExitTestEvidence.txt`: EXIT-v7 compilation, gate/landing geometry checks, 8-phase two-player gate/collision/reconnect test and 14-phase code-terminal regression, four successful process exits and tested runtime hash. Human visible-opening/passage acceptance remains pending; no download package or Mac build was created.

- `CodeTestEvidence.txt`: CODE-v6 compilation, terminal/geometry/policy checks, 14-phase code submission and 10-phase E-panel regression with four process exits and tested runtime hash. Manual typing and visual feedback acceptance remain separate; no ZIP or Mac build was created.

- `VoiceTestEvidence.txt`: Windows/Mac compilation and local synthetic voice/movement checks, recorded before the physical voice acceptance.
- `FlashlightTestEvidence.txt`: Windows compilation, final flashlight/render checks and the movement/voice regressions before the final brightness-only adjustment.
- `RoomTestEvidence.txt`: the final room build's geometry/policy/audio checks, two-instance room integration results, and original-scene regressions for the shared changes.
- `RoomBuildEvidence.json`: final Windows room ZIP integrity, archive/runtime/source hashes and the human walkthrough status at build handoff. The user subsequently reported functional room acceptance on 2026-10-21; see `../Progress.md` for the separate unresolved host smoothness observation. The historical build snapshot is unchanged.
- `../VoiceAcceptance.md`: the user's physical Windows/Mac voice results from 2026-10-20.
- `ViewTestEvidence.txt` and `ViewBuildEvidence.json`: Windows host camera smoothing, frame-cadence comparison, room/arena regressions and the separate VIEW-v1 ZIP. Manual acceptance was pending at that handoff; the later user preference is recorded in `../Progress.md`. Earlier room and voice build snapshots are preserved.
- `InteractionTestEvidence.txt` and `InteractionBuildEvidence.json`: the subsequent INTERACT-v5 panel build, two-process validation and regression results, direct panel renders and archive hashes. Physical E/prompt acceptance is separate. The user accepted smoothing ON after the VIEW-v1 handoff; its historical files remain unchanged.

Machine-specific absolute paths in these historical records identify the original local runs; they are not requirements for a fresh checkout. The runtime scripts and Editor checks are included in `Assets/BackroomsPvP`. Portable build/test commands are documented in the root README.

The portable scripts were added during repository preparation. On 2026-10-20, `Scripts/Test-Prototype.ps1 -Suite Flashlight -PlayerPath <existing Windows build>` passed all six phases with both processes exiting 0 and 15,683 brightened render pixels. This rerun required local networking outside the restricted agent sandbox; the restricted attempt failed to connect. The build helper was only syntax checked at that point; it was subsequently executed for both Windows scenes during room implementation. These checks do not replace the historical Unity build results. The user subsequently confirmed that F toggling works; changes to lighting behavior/design are deferred. See `../Progress.md` for the scope of that confirmation.
