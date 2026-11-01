# Journey roster checkpoint - 2026-11-01

**Implemented, compiled and automatically verified.** Base `b4957d5`; room **JOURNEY-ROSTER-v52**, arena **LIGHT-v12**. Windows handoffs and evidence are saved. No Mac build or ZIP.

The server now records original participant IDs/roles separately from connection bindings and modes. It prepares a valid candidate before reset and commits only after a successful start. Missing identity mappings block the start atomically. Injury, imprisonment, rescue and elimination do not rewrite membership. Accepted results close the roster; lobby activity cannot resume that snapshot. Fresh round/despawn/rehost boundaries are checked.

Life state and connection state remain separate: a bound original player may be imprisoned/eliminated. BoundCount is not the free-survivor count. The future spectator-rebind primitive never restores playable mode; it is not called by live admission. Current runtime still ends on any disconnect and rejects running-round joins. Future special-rescue eligibility remains selected, with promotion details unimplemented.

## Checked

- 138 roster cases, 116 identity cases, nine Rules checks over 15 selected types and 86 development/release checks pass; no C# warnings/errors in final build.
- Normal/simulated 47-command roster tests exercise missing-mapping atomicity, real capture/rescue/elimination, survivor/monster departures, frozen result retention, lobby rejoin, new rounds and rehosting. Existing identity (28 commands), round lifecycle (30), neutral solve/exit/restart, v51 rejection/v52 admission, three build-flavor pairings and arena voice also pass. There are 20 normal game exits 0; intentional offline restart/observation processes are separate.
- Editor four cycles / 108 assertions pass with actual launcher clients, both domain-reload modes and normal/simulated transport. Search error count and retained logs are in [evidence](Verification/JourneyRosterEvidence.txt); this is not a blanket clean Editor claim.
- Roster stays private/server-only; release contains no call to future spectator rebinding. Network declarations remain four NetworkBehaviours / 14 NetworkVariables / 10 RPCs. Scene/materials/prefabs/settings/packages unchanged. Validation matches 620 files; both Windows handoffs match 394 schema-3 inputs and both DLL hashes.

The initial native test failed because its disconnected peer waited for a Local player before acknowledging a server-only check. Corrected fixture and failed evidence are retained separately. The earlier intermittent simulated pre-approval join stall remains unresolved; no retry/timeout/transport policy changed, and these passes are not reliable crash-recovery acceptance.

No Inspector setup or manual gate. [Instructions](JourneyRosterGuide.md). Next: integrate participation into authoritative actions, survivor counts, voice/station cleanup and spectator admission together, after addressing the known join-stall reliability limit. Keep future journey ownership outside floor content before adding a loader; retain original monster/roster across floors. Physical voice, visual/balance and standalone 1440p/120 FPS remain separately pending. New puzzles/gates/items/floors, Steam and jumpscares remain deferred; AI/PvE remains outside scope.
