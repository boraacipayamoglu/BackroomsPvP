# Authored voice room bounds

**Current FACILITY-v42 layout:** The current footprint is x[-45,45], z[-5,85], with the original x=-5/+5 sector planes and adjacent radio chain. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Current room content: **SERVICE-LOOP-v41**. Original arena: **LIGHT-v11**. The supplied scene already contains the required reference; no new manual setup is required.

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

The current scene additionally binds RoomLayout.Communication to its saved three-room asset. Live profiles combine this explicit definition with the existing spatial frame. Missing/unsupported topology denies spatial voice and startup/reset; shared lobby/results voice is preserved. The spatial footprint still has three rooms. See [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md). Its 75-command fixture extends the earlier 57-command evidence with asset, restoration and actual admission checks.
