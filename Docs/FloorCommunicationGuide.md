> Current room capability: **CONTENT-ID-v46**. The following [entry/map change](FloorEntryAndNavigationGuide.md) retains same-sector-only routing. Earlier version/count evidence below remains historical.

> Current floor update: same-sector-only radio (1→1, 2→2, 3→3), with all cross-sector radio disabled. The technical arena retains its old chain. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md) for current behavior and verification; earlier numbers/results below are historical foundation evidence.

# Floor communication definition

Current room content: **SECTOR-RADIO-v44**. Original arena: **LIGHT-v11**. No new Inspector reference or manual migration is required.

Current integration update: [the saved communication asset](FloorCommunicationAssetGuide.md) now supplies live room/area/radio data. The static prototype remains a legacy/technical adapter. The first model slice below preserves its original scope; custom live graphs remain unsupported.

Bora selected floor-specific rooms, layouts and radio links. This first foundation slice separates room IDs, acoustic-area membership and direct radio links in an immutable engine-independent FloorCommunicationDefinition. In that original slice, radio eligibility and RoomLayout.AreaForRoom consumed the named ThreeRoomPrototype adapter: rooms 1, 2, 3; areas 1, 2, 3; direct bidirectional links 1-2 and 2-3. Existing proximity range, roles, life restrictions, party voice, mute and physical positions are preserved.

The definition accepts sparse room IDs, multiple acoustic areas in a room, and areas shared by rooms. It copies inputs into private collections. Invalid IDs, unknown endpoints/membership, duplicate/reversed links are rejected; explicitly authored same-endpoint links enable within-sector radio. An explicit empty link list means no radio; an explicit empty area list means no proximity coverage. There is no automatic multi-hop relay or numeric-adjacency rule. A room with multiple areas has no arbitrary single-area fallback.

The current definition format bounds room IDs to 1-254 and area IDs to 0-254. Room 0 and area -1 mean unassigned. These are technical data bounds, not a promise of playable map size. The live spatial component and wire parser still implement the three-room prototype. Alternate graphs are verified as data only. Selecting another floor, authoring arbitrary spatial regions, and transmitting their IDs require separate integration steps. No new floor, radio editor, map, revival, reward, keycard, trap or Steam feature is added.

## Optional Editor checks

1. Open the project in Unity 6000.6.6f1 and let imports/compilation finish. Leave the supplied scene and references as they are.
2. Outside Play mode, choose **BackroomsPvP > Checks > Run Floor Communication Definition Checks**. The Console reports **554 checks**. Both room and original-arena builds run them too.
3. Choose **BackroomsPvP > Open Room Greybox**, enter Play and use the usual Host/Host PvP flow. There is no new gameplay control. Matching local clients already carry COMM-DEFINITION-v37; older room builds are rejected. Rebuild local clients only when the Editor launcher reports a stale receipt, not on every Play session.

No new manual acceptance gate was introduced. The separate pending microphone/listening and play-feel checks remain pending.

## Verification boundaries

- **Written and compiled:** two value structs and an immutable definition in BackroomsPvP.Rules; no engine/project/plugin dependency. The existing input/revision algorithms stay unchanged. Current radio/default-area adapters consume the definition.
- **Automatically verified:** 554 definition/default-routing cases, 9 architecture checks, 2,995 existing voice-scope cases, 84 compiled flavor checks, 18 receipt cases. Normal/simulated four-peer spatial voice runs each pass 57 commands; continuity 48, party voice 51, neutral-room restart and original-arena voice normal/simulated pass. 22 selected game processes exit 0. Old room rejection/current admission and three release/mixed joins are observed separately.
- **Editor:** four real Play-mode reload/cleanup cycles, 108 assertions, exit 0. Known Unity Search indexing errors remain separately recorded; this is not an engine-error-free claim.
- **Not verified or implemented:** physical listening quality, four-friend balance, 1440p/120 FPS, custom live graphs/regions, additional floors and procedural generation. The earlier independent intermittent simulated rejoin timeout remains unconfirmed/unfixed.

See [FloorCommunicationEvidence.txt](Verification/FloorCommunicationEvidence.txt), [CurrentRules.md](CurrentRules.md) and decision 056. The explicit saved binding is now implemented; spatial/packet expansion remains the next checked step.
