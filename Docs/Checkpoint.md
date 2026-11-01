# LAN participant identity checkpoint - 2026-11-01

**Implemented, compiled and automatically verified.** Base `8e7c05f`; room **IDENTITY-v51**, arena **LIGHT-v12**. Windows handoffs and verification records are saved. No Mac build or ZIP.

Saved local LAN profiles now map to host-assigned participant IDs independently of NGO connection IDs. The Editor launcher assigns three distinct local profiles. Duplicate active claims are rejected without consuming another participant/spawn slot. Rejoining retains the participant mapping until the host stops; host shutdown clears all active and remembered mappings. These public LAN claims do not authenticate an account.

Bora selected LAN before Steam and future special-rescue eligibility for returning spectators (decision 079). Reconnection alone will grant spectator access, with a separate later rescue needed for promotion. Rescue details remain open. **Live spectator rejoining is not activated**: current runtime still ends on any disconnect and rejects active-round joins. Stable identities are not yet integrated into journey roster/life/participation tracking.

## Checked

- 116 identity cases, nine Rules dependency checks over 11 selected types, and 86 development/release checks pass. Final build has no C# warnings/errors.
- Normal and simulated 28-command identity tests cover distinct participants, duplicate rejection, released connection IDs, stable rejoin mapping, a real offline client process restart and host reset. Existing regressions also pass: round lifecycle (30 commands), CCTV station (63), two-peer puzzle/exit/restart, three release/development pairings, old-v50 rejection/current-v51 admission and arena voice. There are 20 normal game exits 0; intentional offline client terminations and observation-only processes are recorded separately.
- Editor four Play cycles / 108 assertions pass using the actual three-client launcher, both domain-reload modes and normal/simulated transport. The three known Unity Search errors recurred and remain in [evidence](Verification/LanIdentityEvidence.txt); this is not a clean Editor run.
- Network declarations remain four NetworkBehaviours / 14 NetworkVariables / 10 RPCs. Whole scene, materials, prefabs, packages and settings are unchanged. Validation matches 611 source/script files; both refreshed Windows handoffs match 388 schema-3 inputs and both DLL hashes.

**Known limitation:** one candidate simulated run failed before approval at initial join. The host reported pending connection 1 closed remotely; client 1 never synchronized. An unchanged candidate repeat and the final selected simulated run pass, but the cause remains unresolved. No connection retries, timeouts or transport settings were changed. This is not reliable crash-recovery acceptance.

No Inspector setup or manual gate is needed. [LAN profile instructions](LanIdentityGuide.md). Next foundation: separate the original journey roster from active connections and participation, then integrate spectator admission and stale action/lease/voice cleanup. Investigate the pre-approval stall before claiming reliable recovery. Physical voice, current visual/balance preferences and standalone 1440p/120 FPS remain separately pending. New puzzles, gates, items, floors, Steam and jumpscares remain deferred; AI/PvE stays outside scope.
