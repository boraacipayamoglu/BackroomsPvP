# Authored voice areas

## Current labyrinth

The two-floor journey selects **Floor 2 voice bounds** and **FloorTwoCommunication** when everyone confirms Ready in the elevator. The four sectors divide the ventilation maze at X = 0 m and Z = 42 m. North and east sectors own the shared faces under the higher sector ID rule. Same-sector radio works within A, B, C and D. The junction signs appear during Floor 2. [Journey guide](JourneyTestGuide.md)

The **Voice room bounds** object in Room Greybox has three explicit local volumes. Each volume assigns a radio sector and an acoustic area. Several touching or separate volumes can share an area, so an area can follow a bend or branch in a later layout. An explicitly marked area ID of **−1** keeps its radio sector and has no proximity coverage. This is available to layout authors. The saved labyrinth uses areas 1–3 throughout its three sectors.

The host uses players' body positions to assign the areas. Shared faces go to the higher sector ID, then the higher acoustic area ID within a sector. Points outside all volumes are unassigned. The Editor rejects volumes with overlapping interiors, invalid dimensions, or labels that disagree with the communication asset. A rejected set blocks starting a room session and disables spatial voice. Shared lobby, intermission and results voice has its own rules.

1. In Unity, open **Room Greybox** and select **Room Session > Voice room bounds** outside Play mode.
2. Expand **Regions** in the Inspector. Each entry has a **Room**, **Area**, and local **Min** and **Max**. With Gizmos on, the selected object shows the three boxes.
3. Choose **BackroomsPvP > Layout Trial > Validate Current Voice Areas** after an authoring change to check this scene's volumes against its communication asset. **Run Voice Bounds Checks** runs the separate geometry regression cases.

The saved scene already uses the authored areas. The menu **BackroomsPvP > Layout Trial > Convert Voice Bounds to Authored Areas** converts an older stripe-based Room Greybox scene using its saved boundaries. Earlier saved layouts can still use their stripe data. [Verification](Verification/VoiceAreasEvidence.txt)

## Earlier footprint checkpoints

FACILITY-v42 used a footprint of X −45…45 and Z −5…85 with sector planes at X −5 and 5. That checkpoint used adjacent-sector radio. [Earlier facility layout](FacilityLevelGuide.md)

The SERVICE-LOOP-v41 checkpoint introduced the saved bounds reference. The technical arena was LIGHT-v11 at that point.

Live room assignment now uses **RoomLayout.VoiceBounds**, a child RoomVoiceBounds component. Its local minimum/maximum and two X boundaries describe the current three-room communication footprint. Server-owned player feet are transformed into this frame; the server sends the resulting room/area profiles to clients. Clients do not assign permissions from their own camera or local bounds.

The original footprint is X −15…15, Y −1…4, Z −5…5, split at X −5 and 5. Outer faces are included. A doorway plane belongs to the higher numbered room. Outside points are room 0 / acoustic area −1. Acoustic areas still match rooms; proximity remains 8 m within one area, and radio remains the adjacent 1↔2↔3 chain. Roles, life restrictions, body positions, mute and party voice are unchanged. This slice does not add separate acoustic partitions or a radio graph editor.

Required data must be active, finite, nonempty, correctly ordered and below the bound layout in a nonsingular transform hierarchy. No runtime coordinate or object-name fallback exists. Invalid definitions prevent hosting, admission and round reset before player/world mutation. If author data becomes invalid during a round, spatial profiles become unassigned and spatial voice is denied; the approved shared lobby/results channel remains available.

This is a communication binding. The static RoomLayout.RoomAt method remains a physical validator for the original greybox's spawn/capture/camera/wall contracts. Moving this volume alone does not move physical rooms, interactions or the rest of the level. A coherent second-layout test remains a later foundation task.

## Optional Unity authoring steps

1. Stop Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Select **Room Session** and inspect **Room Layout > Voice Bounds**. It points to the supplied **Voice room bounds** child. Select that child to inspect local bounds and its selected gizmo.
3. Keep the component active, under Room Session, with finite ordered limits and distinct interior boundaries. Transforming its frame moves its communication footprint. Repeated Editor setup preserves existing valid values and references, including a renamed or moved root. Existing malformed data needs explicit repair.
4. Choose **BackroomsPvP > Run Voice Bounds Checks** for isolated definition checks. The room build also validates repeated setup and admission. Save author changes; the local-client launcher then requires a matching checked client when its receipt is stale. Ordinary unchanged Play sessions reuse the existing client.

## Repeatable engineering checks

```powershell
.\Scripts\Test-VoiceBounds.ps1 -SessionTrace
.\Scripts\Test-VoiceBounds.ps1 -NetworkConditions -SessionTrace -Port 8221
```

The four-process fixture checks doorway edges, outside assignment, a renamed server-only translation, replicated profiles, actual synthetic proximity/radio packets, mute, missing/invalid data, shared results voice, capture/rescue/elimination, rejected reset/host, reconnect and rehost. Synthetic PCM does not open microphones or establish listening quality. Run suites sequentially with matching development players.

See [VoiceBoundsEvidence.txt](Verification/VoiceBoundsEvidence.txt) for compilation, selected process tests and limitations. Physical listening, four-friend balance and 1440p/120 FPS remain separate acceptance work.

## Required topology binding

The current scene additionally binds RoomLayout.Communication to its saved three-room asset. Live profiles combine this explicit definition with the existing spatial frame. Missing/unsupported topology denies spatial voice and startup/reset; shared lobby/results voice is preserved. The base footprint has three sectors. Floor 2 has a separate four-sector footprint. See [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md). Its 75-command fixture extends the earlier 57-command evidence with asset, restoration and actual admission checks.
