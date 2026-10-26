# Foundation checkpoint — 2026-10-26

Continue resolved work even when a manual check is needed/pending; never mark it passed from continuation. Ask about consequential unresolved gameplay. No deferred mechanics are automatically approved.

- Base `c86414b`; latest slice introduces BackroomsPvP.Rules with two byte-identical policies/metas and schema-3 receipts for both game DLLs. Commit/push checked changes; verify remote/clean tree.
- Room **DEFENSE-ZONE-v29**, arena **LIGHT-v10**. No wire/routing/role policy, package/settings/scene/prefab change. All 4 NetworkBehaviours/14 fields/9 RPC signatures remain in their original identities. Both development Windows handoffs supplied, new rules DLL included. No Mac/shipping release.
- Verified: **9 architecture / 74 flavor / 18 receipt checks**; normal/simulated input46 and voice48; Run/ArenaMovement = **20 game exits 0**; 3 release/mixed join pairs; Editor4/108 exit0. **407 source/config/scripts**, **277 receipt inputs and both DLL hashes** match. Evidence: [RulesAssemblyEvidence.txt](Verification/RulesAssemblyEvidence.txt).
- Editor limitation: **3 exact Unity Search indexing exceptions** recorded separately, not resolved or a clean Editor result. Other errors fail. Source settings restored. First authored-type checker and copied-wrapper invocation were corrected without changing policy code.
- Performance target selected: **1440p / 120 FPS** (8.33 ms nominal), standalone host/client separately on current PC. Hardware snapshot in PerformanceNotes.md; no benchmark/graphics/OS/tick change claimed.
- Latest explicit UI approval: hide other players' normal PvP voice-panel role/life/room/area diagnostics; preserve own role/life, mute and existing CCTV/spectator controls. **Not implemented yet** by this assembly slice. Proceed next.
- Live microphone/listening, UI/feel and group balance remain pending; not stop gates. Floors/revival/rewards remain unimplemented future design.

## Next approved slice

Implement the selected PvP panel information hiding as a separate small UI change. Keep normal Host diagnostics, voice packet/permission behavior and existing station/spectator behavior. Use common tested label projection; verify real peers across role/life changes. The received profile data still exists on trusted clients, so do not claim anti-cheat/secrecy. Use a matching room content capability if needed, keep original arena technical mode intact.

Project `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`; validation `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`; Unity 6000.6.6f1. Scratch rules matrix/recorders are single-use. Source sync now handles staged paths and exact file deletions but never recursive removal. Old policy paths must not remain in validation. Current client receipt is schema3; old schema2 clients are stale to the Editor launcher. Run the Editor lifecycle wrapper from the source project, pointing to the validation copy.
