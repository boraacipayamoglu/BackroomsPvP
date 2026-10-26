# Foundation checkpoint — 2026-10-26

Bora requires automatic continuation across resolved steps; stop for a necessary manual check or consequential decision. **Current stop: required actual microphone/listening acceptance after scoped voice changes.** See [VoiceContinuityGuide.md](VoiceContinuityGuide.md). No Mac/second computer is required for this local check.

- Latest checked work: lifecycle/result checkpoint **be96a08**, then scoped voice context/continuity in the newest main commit. Important changes must be committed and pushed; verify latest main and clean tree when resuming.
- Current room **VOICE-CONTEXT-v27**, original arena **LIGHT-v10**; both tested local Windows builds supplied.
- Implemented: ordered input, authored exit/spawns, initial one-floor lifecycle/reset helpers and immutable original result, scoped voice revision/buffer invalidation. Existing gameplay/policy/capture controls preserved; no floors/recovery/rewards/Steam added.
- Voice verified: 96 pure checks, both builds, 10 receipt checks, 48-step normal/simulated continuity/privacy fixtures and existing voice/capture/lobby/station/lifecycle/room/movement regressions. **32 exits 0** including expected rejected joins. 378 source/config/script files matched; 264 receipt inputs/runtime verified.
- Pending: short live mic/listening check for updated routing/buffers. Earlier mic setup is accepted; no fresh hardware/audio quality claim. Other old finale/menu/mouse/wall-feel/four-friend checks stay pending. Earlier fixture failures and unexplained old spawn reconnect timeout remain historical records, not passing runs/proven fixes.

## Resume after Bora reports the listening result

If it passes, record the specific acceptance and continue the next small foundation boundary (feature state/presentation or another authored room/acoustic/device binding), with behavior-preserving checks. If it fails, diagnose the actual symptoms before more audio changes. Preserve explicit microphone enable and focus-stop behavior. Do not infer new journey/floor/recovery/reward rules; unresolved future decisions remain in [CurrentRules.md](CurrentRules.md).

Project: `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`; isolated validation: `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`. Unity 6000.6.6f1. Repeat `Scripts/Test-VoiceContinuity.ps1` (optionally `-NetworkConditions -Port 8111`). Scratch matrix is `work/run-voice-validation.ps1`; its single-use recorder must not be rerun blindly. Current local mic test requires ordinary Host and one matching local standalone client; read the guide for application-focus re-enable steps.
