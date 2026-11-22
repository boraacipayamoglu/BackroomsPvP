# Floor-aware voice-state validation

Current room protocol: **FACILITY-v42**. Original arena: **LIGHT-v11**. No new gameplay key or Inspector setup is required. This coding step prepares the receiver for future room layouts while preserving the current map and permission rules.

Previously, the voice-state receiver accepted room/area numbers through fixed upper bounds of three. For a room scene it now reads the bound communication asset and validates the **pair**: a known room with an acoustic area belonging to that room, or a known room with area -1 when no acoustic region is assigned. Outside coverage is room0/area-1. Room255 is reserved; room IDs1-254 and area IDs0-254 fit the existing byte format. Area255 on the wire still means -1.

Party and unavailable session snapshots keep bounded diagnostic fields without requiring a floor asset. Shared lobby/results voice remains independent of spatial coverage. The original arena keeps its previous room0-3/area-1-3 decoder contract. Existing role/life, sender, session, revision, since-window, count and exact-length validation remains in place.

All entries are checked before committing a snapshot. Unknown rooms, wrong room/area memberships or inconsistent outside profiles cannot replace participant state, advance its revision or interrupt a valid stream. Packet size and network behavior identities/fields/RPCs are unchanged.

The generic decoder can validate sparse IDs, shared acoustic areas and partitioned-room data. **Hosting, admission, floor lookup and spatial routing still require the supported three-room configuration.** This step does not make another topology or floor playable. Variable spatial coverage and topology-change voice fencing remain separate work.

## Repeat checks

1. Outside Play mode, choose **BackroomsPvP > Checks > Run Voice Profile Checks**. The351 assertions exercise the actual receiver, including valid-prefix/invalid-suffix atomicity, sparse/multiple-area definitions, high IDs, missing/malformed data, session independence and the legacy arena contract. Both room and arena build checks also run them.
2. Use **Build Windows Room Test** when the launcher reports a stale receipt. Matching current Windows clients are supplied after verification; no download or Mac build is needed for normal Editor work.
3. For the optional developer regression, run:

```powershell
.\Scripts\Test-VoiceContinuity.ps1
.\Scripts\Test-VoiceContinuity.ps1 -NetworkConditions -Port 8191
```

The four-process fixture now has50 commands. It sends five malformed floor profiles during a live conversation, before and after rehosting, and verifies that the existing stream identity, reception, revision and roster survive. No microphone is opened. Other bounds, party, symbols, legacy arena, compatibility and Editor checks are recorded in [Verification/VoiceProfileEvidence.txt](Verification/VoiceProfileEvidence.txt).

Fresh physical listening, UI feel, the current level's human balance and1440p/120 FPS remain separate pending checks. This decoder extraction adds no required human acceptance gate.
