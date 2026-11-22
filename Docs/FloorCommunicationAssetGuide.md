> Current room capability: **CONTENT-ID-v46**. The following [entry/map change](FloorEntryAndNavigationGuide.md) retains same-sector-only routing. Earlier version/count evidence below remains historical.

> Current floor update: same-sector-only radio (1→1, 2→2, 3→3), with all cross-sector radio disabled. The technical arena retains its old chain. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md) for current behavior and verification; earlier numbers/results below are historical foundation evidence.

# Authored floor communication binding

Current room: **SECTOR-RADIO-v44**. Original arena: **LIGHT-v11**. The supplied scene already references the saved asset; no manual migration is required.

RoomLayout.Communication points to Settings/ThreeRoomCommunication.asset. Its private serialized room IDs, acoustic memberships and direct links create a cached immutable FloorCommunicationDefinition. Runtime room/area lookup, audio radio routing and the retained technical symbol channel use this explicit data. The original standalone arena keeps its named legacy adapter. Missing room-scene data has no runtime prototype fallback.

Inspector edits or deserialization invalidate the cached copy. Unchanged reads reuse it; old snapshots remain immutable. Editor setup preserves valid saved references and refuses malformed/transient assets without overwriting them. New default setup assigns the checked prototype asset explicitly. The scene gains one reference and no geometry or new objects.

The packet receiver now validates profiles using the generic bound definition; see [VoiceProfileGuide.md](VoiceProfileGuide.md). Current spatial producers and playable capability still use the original three rooms and areas. The live capability guard therefore requires semantic equivalence to rooms/areas 1,2,3 and the three within-sector links 1-1,2-2,3-3; array order does not matter. Other valid graphs can be authored and checked as data, but cannot partly run in the current scene. Variable live spatial regions, packet limits and additional floors remain later integration steps.

Missing, malformed or unsupported topology denies hosting, admission and round reset before player/world mutation. Spatial profiles become room0/area-1, and proximity/radio are denied. Restoring the valid reference restores profiles through the existing revision fences. Shared lobby/results voice remains available. Existing voice-bounds errors keep their specific reason/trace; the asset has a separate communication-asset diagnostic. When the Editor is explicitly launched with -lanTrace, its local clients now inherit that opt-in diagnostic flag too; normal launching stays quiet.

## Optional Editor actions

1. Open the project in Unity 6000.6.6f1 and wait for compilation/imports.
2. Choose **BackroomsPvP > Open Room Greybox**. Select **Room Session** and inspect **Room Layout > Communication**. It already points to **ThreeRoomCommunication**; no assignment is needed.
3. Outside Play mode, choose **BackroomsPvP > Checks > Run Floor Communication Asset Checks** for the **40-case** check. The existing definition menu still runs 554 data cases. Room/arena builds run both automatically.
4. Use the usual Play/Host or Host PvP flow. There is no new gameplay key. Matching local clients carry SERVICE-LOOP-v41; rebuild only when the Editor launcher reports a stale receipt.

## Coordinated engineering voice check

Scripts/Test-Prototype.ps1 now creates a fresh local coordination folder for its two-process Voice suite. The host advances only after both peers apply profiles, capture baselines, finish 25 paced send attempts and pass their packet/playback checks. This replaces the old shared-clock measurement window. Allowed reception still needs at least 10 frames, forbidden/muted delivery stays 0, malformed/replay/rate assertions remain, and the 60-second overall timeout and network preset are unchanged. Controls/data live only in explicitly enabled development diagnostics. Timing logs are not a 1440p/120 FPS benchmark.

## Verified and pending

Both Windows build flavors compile. The selected matrix passes 40 asset, 554 definition, 51 admission/spawn, 9 rules-assembly, 2,995 voice-scope, 84 build-flavor and 18 receipt checks. Normal/simulated four-peer runs pass 75 commands each, including missing/unsupported server data, restored actual packet routing, invalid reset/host and a genuinely rejected join with the roster untouched. Continuity 48, party 51, round lifecycle 30, technical symbols, neutral room and arena voice normal/simulated pass: 28 selected game exits 0. Old v37 is rejected/new v38 admitted; three release/mixed joins are observed separately. Real Editor 4 cycles/ 108 assertions/exit 0 retain the known Search indexing exceptions separately.

Initial fixture failures and their fixes are preserved in [FloorCommunicationAssetEvidence.txt](Verification/FloorCommunicationAssetEvidence.txt): an invalid test context, loss of the old bounds-specific error text, an admission probe aimed at a still-connected client, and an immediate assertion that overlooked the existing offline settling gate. The probe now awaits that existing readiness condition. No transport, retries or timeouts were changed. Final Editor-only review also adds an occupied-file/directory guard: unreadable authoring data is preserved. The earlier build ran 37 cases; the final dual-flavor and arena builds both run 40. The Editor-only guard changed no runtime inputs. The subsequent diagnostic-only coordination change is described above, with the full final matrix repeated.

The old arena simulated run failed when its client skipped the phase9 measurement window; whether clock adjustment or scheduling caused that window miss is unconfirmed. Its raw logs are retained. The final acknowledged diagnostic passes normally and under simulation without weakening packet assertions or changing production routing.

The first Editor run completed 1 cycle/34 assertions, then a simulated-startup client never reached approval. Raw host/child logs are retained at EditorPlayLifecycle/2206c2ddc1984ae29449b5e20a114bb6. Added only opt-in child trace forwarding; the fresh 4-cycle/108 recheck passed without retry/timeout/transport changes. The original stall remains unconfirmed/unfixed; similarity to the older connection issue does not establish a shared cause.

No new manual acceptance gate. Fresh listening/UI feel, four-friend balance and 1440p/120 FPS remain pending independently. No Mac build, new map/floor, revival, reward, keycard, trap, jumpscare or Steam integration. Next foundation work is variable spatial communication coverage, packet validation and a permission-context fence for floor/topology changes, followed by remaining physical bindings, a coherent second-layout check and further session/run/floor separation. See [Checklist.md](Checklist.md).
