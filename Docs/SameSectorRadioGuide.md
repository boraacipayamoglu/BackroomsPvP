# Same-sector-only survivor radio

Bora selected this provisional rule on 2026-10-29: **radio works only within the sender's current sector**. Cross-sector radio is disabled, including previously adjacent sectors. This supersedes the old 1↔2↔3 chain for RoomGreybox. Current room protocol is **CONTENT-ID-v46**; old room clients, including v45, are rejected. The radio rule was introduced and verified in historical SECTOR-RADIO-v44; [the following entry/map step](FloorEntryAndNavigationGuide.md) preserves it. The original technical arena keeps **LIGHT-v11** and its existing routing.

| Sender → listener | Sector 1 | Sector 2 | Sector 3 |
| --- | --- | --- | --- |
| Sector 1 | Radio allowed | Blocked | Blocked |
| Sector 2 | Blocked | Radio allowed | Blocked |
| Sector 3 | Blocked | Blocked | Radio allowed |

Radio has no distance limit inside the covered sector. Security, Records and Holding are in sector 1; Maintenance and northern Relay are in sector 2; Control and Loading are in sector 3. Sector membership comes from server-owned body feet and the current three authored x regions, not the room name or selected camera. The floor still has many physical rooms within each sector. This does not create room-by-room acoustic partitions.

Hold **B** for radio. Healthy/injured and imprisoned survivors can send/hear it; monsters and eliminated survivors cannot. Existing microphone opt-in, focus-loss behavior, push-to-talk, speaker/all mute and self-echo rejection remain. **V** nearby voice still uses its existing acoustic area and 8 m range. Lobby/results **V** voice still reaches all joined players. No radio items, batteries, new UI channel, wall occlusion or automatic relay were added.

## Optional Unity check later

1. Open **BackroomsPvP > Open Room Greybox**, enter Play and choose **Host PvP**. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients** and start at 4/4. Roles stay random.
2. Put two free survivors in Security and Records, farther than 8 m apart. A third survivor can stay in Maintenance. Radio from Security should reach Records and should not reach Maintenance. Repeat a long-distance pair in the central or eastern sector when convenient.
3. At the Security CCTV station, press **E** and select feed 10 with **0**. Radio still uses sector 1, even while the displayed camera is in Loading/sector 3. Leave with E/Esc.
4. In a planned live listening test, explicitly enable the desired microphone and hold B, with headphones. Check speaker/all mute. This is a future listening/feel check; exact packet audiences are automatically checked without opening a microphone.

No Inspector migration, Mac build or new physical two-computer acceptance gate is required. Matching local Windows handoffs are refreshed and hash checked; the Editor launcher validates its saved-source receipt. Rebuild only if it reports a stale receipt, rather than before every Play session.

## Implementation and verification

The existing floor communication asset now explicitly declares links **1→1, 2→2, 3→3**. The immutable graph accepts explicitly authored same-endpoint links; it does not implicitly enable radio in every room. Cross-sector links were removed from this floor. The live capability guard requires exactly the current three-sector mapping and three within-sector links. Missing/malformed/unsupported definitions fail closed. The old chain remains valid generic data and remains the technical arena default, while it is unsupported current-floor data.

The bounded generic graph capacity includes explicit self-links, with unique known endpoints and duplicate/reversed-pair rejection retained. No network behaviour, variable, RPC or voice-packet layout is added. Both DLLs are included in the existing schema-3 receipt; the Rules DLL intentionally changes in this slice. All ten CCTV views, warning rules, geometry, life/rescue and escape rules remain.

The new pure check uses the actual saved asset and an independent role/life/sector matrix at long distance. Four-peer development checks use a separate literal audience oracle: long-distance pairs in all three sectors, adjacent/nonadjacent/outside rejection, physical station radio while watching another sector, individual/all mute, monster denial, actual imprisonment/rescue/elimination, host/client role swap and round/rejoin/rehost. Existing spatial bounds, voice continuity, party voice, station privacy and technical symbol/arena routing checks are retained. Fixtures send silent PCM and never open a microphone.

**Compiled and automatically verified:** 3,621 same-sector policy, 555 graph, 42 asset and 84 build-flavor checks pass. Normal and verified simulated four-peer radio runs each pass 53 commands. Both spatial-boundary and continuity runs, shared lobby/results voice, station privacy, technical symbols, old/current and mixed-build admission, original-arena voice and real Editor cleanup pass. The selected matrix has 36 normal game exits 0; the Editor passes four Play cycles / 108 assertions, retaining three known Search indexing errors separately. [Verification/SameSectorRadioEvidence.txt](Verification/SameSectorRadioEvidence.txt) records final results, the corrected initial unit fixture and an interrupted incomplete continuity run. Physical listening quality, group balance and 1440p/120 FPS remain unverified and do not stop resolved work. This rule is provisional; further floor/radio design remains separate.
