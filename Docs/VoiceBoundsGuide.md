# Authored voice areas

## Current labyrinth

The two-floor journey selects **Floor 2 voice bounds** and **FloorTwoCommunication** when everyone confirms Ready in the elevator. The four sectors divide the ventilation maze at X = 0 m and Z = 42 m. North and east sectors own the shared faces under the higher sector ID rule. Same-sector radio works within A, B, C and D. The junction signs appear during Floor 2. [Journey guide](JourneyTestGuide.md)

The **Voice room bounds** object in Room Greybox has three explicit local volumes. Each volume assigns a radio sector and an acoustic area. Several touching or separate volumes can share an area, so an area can follow a bend or branch in a later layout. An explicitly marked area ID of **−1** keeps its radio sector and has no proximity coverage. This is available to layout authors. The saved labyrinth uses areas 1–3 throughout its three sectors.

Nearby voice stays inside one acoustic area and ends at 8 m. Within that it gets quieter with the distance (decision 135). The new Floor 1 has its own bounds and no radio: its communication asset, `Settings/NewFloorCommunication.asset`, says so. The voice through its two pipes counts only the distance to the open end, in any sector.

The host uses players' body positions to assign the areas. Shared faces go to the higher sector ID, then the higher acoustic area ID within a sector. Points outside all volumes are unassigned. The Editor rejects volumes with overlapping interiors, invalid dimensions, or labels that disagree with the communication asset. A rejected set blocks starting a room session and disables spatial voice. Shared lobby, intermission and results voice has its own rules.

1. In Unity, open **Room Greybox** and select **Room Session > Voice room bounds** outside Play mode.
2. Expand **Regions** in the Inspector. Each entry has a **Room**, **Area**, and local **Min** and **Max**. With Gizmos on, the selected object shows the three boxes.
3. Choose **BackroomsPvP > Checks > Validate Current Voice Areas** after an authoring change to check this scene's volumes against its communication asset. **Run Voice Bounds Checks** runs the separate geometry regression cases.

The saved labyrinth already uses authored areas. [Verification](Verification/VoiceAreasEvidence.txt)

## Repeatable engineering checks

```powershell
.\Scripts\Test-CctvLifecycle.ps1 -VoiceBounds
.\Scripts\Test-CctvLifecycle.ps1 -VoiceBounds -NetworkConditions
```

The four-process fixture checks doorway edges, outside assignment, a renamed server-only translation, replicated profiles, actual synthetic proximity/radio packets, mute, missing/invalid data, shared results voice, capture/rescue/elimination, rejected reset/host, reconnect and rehost. Synthetic PCM does not open microphones or establish listening quality. Run suites sequentially with matching development players.

Physical listening remains a separate hands-on check.
