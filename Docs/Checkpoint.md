# Foundation checkpoint — 2026-10-26

Bora requires continued work across automatically verified steps. Stop only for a consequential blocking decision or necessary hands-on test. Important changes must be committed and pushed; confirm the latest main revision/clean tree when resuming.

- Baseline commit: 882194a (authored spawns). The latest commit contains initial one-floor lifecycle/result ownership.
- Current room: **ROUND-STATE-v26**; original arena: **LIGHT-v9**. Both tested Windows builds are supplied; no Mac build unless planned.
- Implemented: ordered input, authored exit/spawn bindings, pure transition rules, complete reset preflight/once-applied plan, callback guard and immutable server-written original round result. Existing one-floor gameplay/scene/player payloads preserved.
- Verified: pre-extraction 30-step baseline; 212 checks; both builds; 10 receipt checks; normal/simulated 30-step lifecycle; Run/Capture/Lobby/Escape/Finale/Station/Wall/AutomaticWall/InputOrdering/SpawnBinding/ArenaMovement. **50 final exits 0** including expected rejected joins. 369 matched source/config/script files; 258 verified room receipt inputs/runtime.
- Earlier role-expectation test failure/intentional fixture abort are preserved in [evidence](Verification/RoundLifecycleEvidence.txt). Earlier spawn reconnect timeout remains unexplained; current rejoin tests passed and it has not been presented as a proven fix.
- No new manual check for this slice. Existing human finale/menu/mouse/wall-feel/four-friend checks remain pending.

## Continue next

Investigate scoped voice invalidation: the current global revision/stream clear interrupts unrelated conversations whenever another participant's spatial/life profile changes. Preserve old-context rejection, mutes and role/acoustic/radio policy while proving unaffected stream continuity with synthetic network fixtures. An actual microphone/listening check is required after changing audible routing; never auto-enable a microphone.

Other room/acoustic/device/holding bindings, feature presentation extraction and full session/journey/floor ownership remain pending. Do not implement floors/recovery/rewards or infer unresolved policies. See [CurrentRules.md](CurrentRules.md), [FoundationPlan.md](FoundationPlan.md) and [RoundLifecycleGuide.md](RoundLifecycleGuide.md).

Project: `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`. Isolated validation: `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`. Unity 6000.6.6f1 executable is under `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor`. Repeat `Scripts/Test-RoundLifecycle.ps1` (optionally `-NetworkConditions -Port 8101`). Scratch `work/run-round-validation.ps1` holds the matrix; the single-use recorder must not be rerun blindly.
