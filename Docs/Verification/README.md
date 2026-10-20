# Verification snapshots

Filtered results from the completed development steps are retained here so the initial repository preserves evidence without committing generated Unity logs or built players.

- `VoiceTestEvidence.txt`: Windows/Mac compilation and local synthetic voice/movement checks, recorded before the physical voice acceptance.
- `FlashlightTestEvidence.txt`: Windows compilation, final flashlight/render checks and the movement/voice regressions before the final brightness-only adjustment.
- `../VoiceAcceptance.md`: the user's physical Windows/Mac voice results from 2026-10-20.

Machine-specific absolute paths in these historical records identify the original local runs; they are not requirements for a fresh checkout. The runtime scripts and Editor checks are included in `Assets/BackroomsPvP`. Portable build/test commands are documented in the root README.

The portable scripts were added during repository preparation. On 2026-10-20, `Scripts/Test-Prototype.ps1 -Suite Flashlight -PlayerPath <existing Windows build>` passed all six phases with both processes exiting 0 and 15,683 brightened render pixels. This rerun required local networking outside the restricted agent sandbox; the restricted attempt failed to connect. The build helper was syntax checked but has not itself been executed. These checks do not replace the historical Unity build results. The user subsequently confirmed that F toggling works; changes to lighting behavior/design are deferred. See `../Progress.md` for the scope of that confirmation.
