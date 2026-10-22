# Current development plan

Updated 2026-10-22. Reference: `Specification.md`; concise current design: `Design.md`.

1. **Completed:** inspect the existing URP project, pin networking dependencies, create the LAN scene and owned first-person movement, and compile Windows x64 and Apple Silicon clients. Local transport smoke checks passed.
2. **Accepted 2026-10-19:** the user confirmed Windows-Mac joining, independent controls, visible movement and disconnect/rejoin/rehost all work. See `Progress.md` for the evidence and remaining supplemental checks.
3. **Completed policy slice:** recorded the user-approved voice permission table, implemented its recipient filter, and compiled/passed 165 repeatable Editor checks. See `VoiceRouting.md`.
4. **Implemented:** host-routed push-to-talk audio using that filter, explicit mic activation, bounded playback, host-only diagnostic profiles and local muting. Windows/Mac development builds and automated evidence are recorded in `Progress.md`.
5. **Accepted 2026-10-20:** the user confirmed proximity boundary, acoustic separation, radio chain, monster, imprisoned, eliminated, mute and repeat checks on the physical Windows/Mac voice test. See `VoiceAcceptance.md`. Diagnostic room/role/life profiles remain distinct from future gameplay systems; voice recording and deception remain deferred.
6. **Implemented:** basic networked flashlight controls from Stage 2: F toggles the local player's server-owned light state; vertical aim joins the validated movement input. Local Windows host/client checks cover late join, independent toggles/aim, reconnect and cleanup. See `FlashlightTestGuide.md` and `Progress.md`.
7. **F toggle accepted 2026-10-20:** the user confirmed that F works fine. The six-phase local networking check already passed. Changes to the light's appearance/behavior are deferred until much later; no additional Mac or physical two-computer flashlight test is required now.
8. **Implemented:** a separate fixed three-room greybox with room/acoustic areas derived from authoritative player positions. Windows layout and local host/client checks are recorded in `Progress.md`. The original arena remains available for regression checks.
9. **Functionally accepted 2026-10-21:** the user reports that the room test works. They also report lower apparent FPS on the host with two standalone windows on this PC. No measured FPS or stationary mouse-look comparison is available yet. See `Progress.md` for the exact acceptance scope and source findings.
10. **Implemented:** owning-host camera interpolation, immediate mouse-look, local flashlight alignment and an FPS/frame-time panel with an F8 smoothing comparison. Automated checks and current build status are in `Progress.md`.
11. **Smoothing accepted 2026-10-21:** the user prefers ON and authorized the next step. Keep it enabled by default. No numerical FPS improvement or separately enumerated HUD/rehost check is claimed.
12. **Implemented:** an E-operated wall panel in Room 1, with host-validated reach/line of sight and a replicated on/off indicator. This prepares the interaction path for later puzzle terminals; it does not implement the puzzle or assign gameplay roles. Local validation and regressions are recorded in `Progress.md`.
13. **Accepted 2026-10-21:** the user confirmed E toggling, no repeat while held, and OFF reset after rehosting all passed in Unity.
14. **Accepted 2026-10-21:** the user checked both fixed clue boards and authorized the next step. Open room access, no assigned stations, station takeover and persistent clues/progress remain the approved provisional rules.
15. **Accepted 2026-10-21:** the user reports that everything in the code-terminal test works and authorized proceeding. This is general functional acceptance of the provided check; the automated results remain recorded separately.
16. **Current slice:** a basic exit gate in Room 3, automatically opened by the terminal's solved state, with a bounded landing and closed reset on a new hosted session. Check locked collision, wrong-code behavior, opening, passage and reset in one Editor instance using `ExitDoorTestGuide.md`. After acceptance, settle the minimal escape-result and restart rules before implementing match outcomes.

Build/test preference confirmed 2026-10-20: build Mac only when the user plans a Mac test. Check local features in the Editor or one Windows instance; use two local processes for multiplayer checks where sufficient. Reserve two physical computers for relevant multiplayer/network/platform validation.

Keep Steam identity/lobbies/transport as a separate compatibility spike. The framework decision and conditional integration recommendation are in `Decisions.md`. The Steam App ID and access to two test accounts are future inputs, not blockers to this LAN test.

Gameplay role assignment, exit/match outcomes, variable puzzles, combat, capture/rescue, results/restart, shifting walls, enhanced escape, CCTV and expanded player counts remain later work. Do not implement the remaining roadmap during this task.
