# Continuous labyrinth trial

## Industrial finish

Room **INDUSTRIAL-v56** adds cast concrete walls, worn concrete flooring, brushed steel and yellow safety paint to the existing 90 × 90 m labyrinth. The entrance frame, steel Security frontage and three yellow risers are the three main landmarks. The corridors between them repeat the same materials. The collision layout and Security map match the previous room scene. Floor 2 reuses this same scene in the journey test.

The ten **WALL-ANCHOR-v57** cameras share a worn steel finish with a dark optic, recessed-looking vents and safety-yellow markings. The slim textured brackets attach behind the housings. The active camera still flashes its red LED. The artwork is already saved in Room Greybox and is visible when hosting PvP. [Camera finish verification](Verification/CctvFinishEvidence.txt)

1. In Unity, open **Room Greybox**, enter Play mode and choose **Host** for a solo walk.
2. Find the yellow entrance frame, the steel wall at Security and the three yellow pipes. Walk away from each and see whether you can describe where you are using those landmarks and the sector signs.
3. For a shared playtest, use **Host PvP** and **BackroomsPvP > Local PvP > Launch 3 Local Clients** with the matching room build. [Local client setup](LocalPvpTestGuide.md)

## Original blockout checkpoint

Started 2026-10-30, completed 2026-10-31, based on commit `02864f5`. Implemented, compiled and automatically verified. See [Checkpoint.md](Checkpoint.md) for the final status.

Bora requested a very large continuous room with a labyrinth-like layout instead of the repeated square-room facility. This is a reversible blockout trial of the existing floor, with neutral **Sector A/B/C** signs and **Camera 01–10** labels. It is not another floor, a runtime generator or an authored-variant selection system.

## What changed

- One continuous 90 × 90 m carpet and ceiling replace the old modular floors, perimeter voids and room frames. Staggered partition runs, return fins, loops and open pockets interrupt sightlines without making a grid of enclosed square rooms.
- The existing puzzle, console, switch/fuse, holding anchors, survivor/monster entries and gated exit keep their interaction positions. The old landing floor keeps its collision support but its overlapping renderer is disabled to prevent flicker under the continuous carpet. Holding retains two side approaches. The saved inspection routes and static map were rebuilt against the new collision geometry.
- Three communication sectors and same-sector-only radio remain. These are communication memberships within the large space, not nine new acoustic rooms. Labels use A/B/C; internal numeric sector IDs remain 1/2/3.
- Existing provisional gameplay rules remain, including the 120-second escape, all remaining free survivors reaching the landing, prisoners/eliminated players not blocking victory, and defeat for everyone on timeout. There is no monster speed boost.
- Thirty-six unshadowed ceiling lights and the existing prototype materials provide a readable blockout. Art/atmosphere, navigation taste, chase balance and standalone 1440p/120 FPS acceptance still require later work or human checks.

## CCTV correction and active camera

The old feeds used a 12 m far clip, slicing distant walls and revealing the background. The new far clip is 150 m, covering this floor's diagonal while retaining the existing near clip, field of view and private-display mask. The native suite captures both settings from the same live feed for comparison; actual players remain visible in feeds.

Each physical camera has a red LED. Only the feed acknowledged by the server blinks, once per second (half a second on/off), while a survivor uses the station. All joined players see the activity. Leaving, capture, elimination, disconnect, round end/restart or rehost clears it. The existing yellow warning signal remains a separate interaction with its three-second flash/shared 45-second cooldown.

The station's existing atomic snapshot now includes the selected camera. One owner-only selection RPC validates round stamp, life epoch, operator lease and camera range on the server. Warning requests must also match the acknowledged feed. Camera changes retain the operator lease; entry/release changes its epoch. Gameplay still has four NetworkBehaviours and 14 NetworkVariables, now **10 declared RPCs**. This is an intentional network change: current room **LABYRINTH-CCTV-v47**, technical arena **LIGHT-v12**. Use matching refreshed Windows clients; older builds are rejected. No Mac package is produced for this check.

## Try it in Unity

1. Exit Play mode, let compilation finish, then choose **BackroomsPvP > Open Room Greybox**. The new layout is already saved; no generation or Inspector setup is needed.
2. Enter Play mode and choose ordinary **Host** to walk the maze by yourself. Check its scale, branches and sightlines; use the static map beside the CCTV console. No second computer is needed for this layout check.
3. To test CCTV activity, use **Host PvP**, launch three local clients from the Editor and start the round. Use a survivor window to hold the physical station; another window can watch a camera's red LED.
4. Select feeds with 1–9/0 or the buttons. The feed and physical indicator follow the server-acknowledged choice. Check distant walls, camera changes and leaving the station; R still controls the separate yellow warning.
5. Tell me whether the labyrinth feels too open, too dense or worth keeping. Navigation preference and balance are still yours to assess; automated connectivity is not human acceptance.

## Restore the previous layout

The original room facility is preserved in Git at **`layout-facility-rooms-2026-10-30`**, commit `02864f5`. We can restore its saved scene and map without undoing the CCTV clipping/activity code. Ask me to restore the old facility and I will apply the saved geometry, reconcile current labels/clue text, rerun its geometry checks and refresh matching clients. This avoids discarding later work. No reset of the whole repository is needed.

Verification details: [Verification/LabyrinthTrialEvidence.txt](Verification/LabyrinthTrialEvidence.txt). Current work and deferred mechanics: [Checklist.md](Checklist.md), [DeferredFeatures.md](DeferredFeatures.md).


## Recorded verification

- Development/release builds pass **5,595 level**, **333 CCTV**, **38 room-layout**, **86 build-flavor** and existing checks without C# warnings/errors.
- The 91-command four-peer level run passes **29 real route walks**, including both holding approaches, client-owned survivor/monster movement, station interaction, voice, code/exit and restart/rehost.
- Normal and verified delayed-network station runs each pass **63 commands**. All ten actual actor/private-display renders pass; all four peers observe both blink phases for every selected feed. Unauthorized, invalid-index, stale round/life/lease requests, warning sharing, injury/capture/release, rescue/elimination/spectating, physical station voice and rehost pass. Real 12 m/150 m image comparisons restore over 100 pixels in every feed.
- Defense presentation and actual 120-second escape timeout/on-time win/reset pass. Old v46 is rejected; current v47 is admitted. Three release/development join combinations pass as limited admission checks. Arena voice remains verified separately; its legacy radio graph is unchanged.
- **26 selected normal game processes exit 0**, including a final four-peer snapshot. Compatibility fixtures are intentionally terminated and excluded. The isolated Editor completes **four Play cycles / 108 assertions / exit 0**, with the same **three known Unity Search errors** recorded separately.
- **571 source/script files**, **366 schema-3 receipt inputs** and both gameplay DLLs match the refreshed room/arena Windows handoffs. The final exit-floor refinement changes one Renderer flag and preserves all other 1,917 scene blocks, all colliders and both gameplay DLL bytes from the full native matrix; final builds, normal station tests and the final snapshot recheck that scene.

These checks do not establish human layout preference, chase/rescue balance, physical listening or 1440p/120 FPS. No final art, Mac package or new floor is included.

![Native labyrinth overview](Verification/LabyrinthOverview.png)

![Native first-person blockout](Verification/LabyrinthWalk.png)


For deliberate wall edits, run the Editor authoring method `BackroomsPvP.Editor.LabyrinthFitAssets.RebuildWallSurfaces` in a working copy. It rebuilds both wall meshes and refreshes the Floor 1 Security map. Review the geometry before bringing the edits into the playable level.
