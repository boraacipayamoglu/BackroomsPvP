# Integrated Records / Relay / Power blockout

**Historical layout milestone:** the earlier 30 m layout described below has been expanded to the approved 90 m facility. Current station locations, 120-second escape rules and numbered Unity steps are in [FacilityLevelGuide.md](FacilityLevelGuide.md). This document retains the earlier geometry and verification scope.

Milestone room protocol: **SERVICE-LOOP-v41**. Open `Assets/BackroomsPvP/Scenes/RoomGreybox.unity`. This is the expanded30x30m playable map, with the implemented systems in the front rooms and Archives/Maintenance/Generator Gallery behind them. See [ServiceLoopGuide.md](ServiceLoopGuide.md) for the new routes and current verification. It is a blockout for testing, with placeholder art and unchanged objective rules. It is not another floor or the final Backrooms environment.

## What is in the scene

| Area | Purpose and integrated features | Spatial choice |
| --- | --- | --- |
| 01 Records | Four player spawns, symbol clue, CCTV station, defense activation switch, three holding/rescue spots, E test panel | Filing cover divides the north side while preserving the spawn area, rescue approaches, south clue wall and the Room 1–2 passage |
| 02 Relay | Translator clue and breakable/repairable defense fuse | A central service baffle breaks the old uninterrupted cross-map sightline. North and south paths reconnect before the Power doorway; the fuse and translator remain accessible from the south |
| 03 Power | Code terminal, defense slow zone, exit warning lamps, locked door and bounded landing | Relay cabinets provide cover on the north side, leaving the terminal/defense area and exit approach clear |
| Across the map | Room-specific voice/acoustic areas, adjacent-room radio, three CCTV views and warning lamps, safe automatic shifting wall at the first doorway | The three-room boundaries and 1↔2↔3 radio chain remain intact; cover changes visibility, not acoustic membership |

The existing lobby/random roles, owned movement, flashlight, attacks, injury/capture/held rescue/elimination, voice/mute/microphone setup, first-person eliminated-player spectating, escape outcomes/countdown and connected restart all use this map. There is no separate scene to assemble for each feature.

Geometry, ceilings, fixtures, landmarks, route markers, objective/clue objects and required anchors/prefab references are saved. **Players, holding markers, electrical defense devices, CCTV console/lamps, shifting wall and escape warning lamps are created by the existing session code when hosting.** They therefore appear in the running scene rather than as duplicate permanent actors in the stopped Hierarchy. Defense is visible in a PvP round. Eliminated players spectate players; only free survivors use the CCTV station.

![Runtime cutaway of the integrated blockout](Verification/IntegratedLevelOverview.png)

Steam, elevator travel, additional floors, prisoner-return/revival/reward mechanics, simultaneous puzzles/solo fallback, security cards/remote door or trap controls, special monster variants and jumpscares remain deferred. AI/PvE remains outside scope. This level includes every **implemented** feature. The future mechanics remain recorded in [DeferredFeatures.md](DeferredFeatures.md).

## Layout intent

Records → Relay → Power → exit is still the information and escape progression. Each room has a recognizable name/color and public landmark so friends can describe their position. The relay baffle gives both pursuer and survivor a route decision and removes the old 30 m sight axis. Cover is deliberately sparse enough to observe the first chase tests and avoid hiding interaction stations behind prop clutter.

The front rooms keep their original10m width/depth and device positions. The rear spaces extend each zone to30m total depth. Ceilings are3m above the floor;18 fluorescent fixtures and a tile grid enclose the space. Nine total environment point lights are used, without additional real-time shadows. Their presence is not a 120 FPS performance result. Overview camera excludes layer 29 `LevelCeiling` for a cutaway; live players/CCTV still see the ceiling. Layer 30 remains exclusively the private CCTV clue filter.

![Rendered player-height view of Relay](Verification/IntegratedLevelPlayerView.png)

Main, north, service-circuit and three rear-alternative Transform paths are editor/test data. Selecting `Prototype level - Records Relay Power` with Scene Gizmos enabled shows the cyan main path/yellow Relay detour, orange rear circuit and green/magenta/red alternatives. The main path finishes before the locked gate; the separately tested landing path is available after solving the code. The shifting wall retains its two 1.5 m passages, occupancy wait and five-second automatic cooldown.

## Open and use it in Unity

1. Exit Play mode if necessary. Choose **BackroomsPvP > Open Room Greybox**. The saved scene is already wired; no manual prefab dragging or regeneration is needed.
2. Inspect the level root with Scene Gizmos enabled. The ceiling is visible in Scene view; the stopped Game/overview view shows a cutaway. Choose **BackroomsPvP > Checks > Run Integrated Level Checks** to repeat the geometry/reference audit outside Play mode.
3. Press **Play**, then **Host** for a solo walk around the layout. This is enough to inspect passage clearance, station placement, ceiling height and clue readability. PvP role/outcome/defense checks require **Host PvP** and four joined players.
4. For multiplayer on this PC, use **Host PvP**, then **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Wait until the host lobby shows **4/4 players ready**, then click **Start PvP test** in the Editor. The launcher validates the matching Windows build receipt. No download or Mac build is needed. See [LocalPvpTestGuide.md](LocalPvpTestGuide.md).
5. Stop Play mode when finished; use **Local PvP > Stop Launched Clients** if any launched windows remain. Existing state cleanup/restart behavior still applies.

## Repeat the automated level check

After **Build Windows Room Test**, run:

```powershell
.\Scripts\Test-LevelLayout.ps1
.\Scripts\Test-LevelLayout.ps1 -NetworkConditions -Port 8171
```

This explicitly enabled development fixture launches four actual processes. A client-controlled survivor and then a client-controlled monster walk all six saved paths using ordinary owner input and server CharacterController movement. It solves the code through the owner request, walks through the unlocked exit, inspects all three real station feeds/private redaction and repeats presentation after rehosting. Test teleports only arrange the starting positions between independent cases; they do not substitute for walking the tested routes. It does not open microphones.

The build also checks all four spawn/three capture capsules, continuous supported main/detour paths, connectivity from Records to all fifteen objective standing points, integrated references, sightline break and ceiling/private-layer separation. The exit leaf is temporarily opened for the offline connectivity audit and restored in `finally`; native tests separately verify code-controlled opening.

Current verification and original failure records: [Verification/IntegratedLevelEvidence.txt](Verification/IntegratedLevelEvidence.txt). Human chase/rescue balance, ambiance, listening and 1440p/120 FPS remain pending. A solo Editor walk is the next useful human check; only multiplayer behavior needs multiple players.
