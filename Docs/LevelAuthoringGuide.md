# Authored level bindings

**Current FACILITY-v42 layout:** The saved facility includes explicit RoomDeviceLayout anchors for CCTV/switch/fuse positions and local holding bounds. Edit outside Play; preserve bound data. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

The exit landing, four player spawns and three fixed CCTV view poses use authored scene bindings. Current room protocol: **FACILITY-v42**; original arena **LIGHT-v11**. The existing scene is already wired. No manual setup, download or Mac build is required to keep testing it.

The playable environment now includes the Records / Relay / Power blockout. See [IntegratedLevelGuide.md](IntegratedLevelGuide.md) for the feature inventory, route intent, ceiling cutaway and Editor steps. The spatial bindings below remain in use.

## Exit landing

`Room 3 exit` now has an `ExitLandingVolume` component, referenced by `RoomExitDoor.Landing`. The component defines inclusive foot-position bounds in its own local space. The shipped values preserve the existing region exactly: x 16.5–19.3, y -0.15–0.5, z -1.5–1.5 at the current identity transform. These values are data on the scene object, no longer coordinates inside the team-outcome rule.

Both neutral completion and PvP arrival counts use the referenced volume. The unlocked-exit requirement, free-survivor rules, timeout priority and disconnected-roster behavior stay the same. Missing, disabled, malformed or degenerate bounds fail closed, and round start/restart is blocked when the required binding is invalid.

Moving/rotating/scaling the exit root moves its geometry, landing rule and escape warning lamps together. This is a content-authoring capability; it does not add an in-game moving-exit ability. Other map systems still have their own prototype coordinates. A moved exit needs a connected route and floor layout; this first binding is not a general map generator or proof that an arbitrary moved map is playable.

To inspect or edit a future layout:

1. Exit Play mode and open **BackroomsPvP > Open Room Greybox**.
2. Select **Room 3 exit** in the Hierarchy. Its `ExitLandingVolume` shows `Local Min` and `Local Max`; the exit's `Landing` reference points to it.
3. Enable Scene-view **Gizmos** to see the cyan wire volume when selected. Move the whole exit root to move the region and geometry together. Changing bounds alone changes only the finish region.
4. Run **BackroomsPvP > Checks > Run Exit Landing Checks**. The room build also checks wiring, blocking/open geometry and floor continuity. Check the full playable route when authoring an actual new layout; room/acoustic zones, cells and devices remain separate future bindings.

The migration preserves existing geometry and placement. When the builder finds an already bound volume, it validates and preserves it. It only creates the legacy default automatically for recognized original landing geometry; a custom unbound exit must be authored explicitly rather than overwritten with guessed bounds.

## Player spawns

`Room Session > Player spawns` contains a `RoomSpawnSet` with four explicit child Transform references (`Slot 0` through `Slot 3`). `RoomLayout.Spawns` points to that set. Defaults preserve the existing four foot positions: (-12, 0.1, -2), (-9, 0.1, -2), (-12, 0.1, 2), (-9, 0.1, 2). Both connection admission and connected-player round resets use the same validated definition. The heading stays east (90 degrees); rotating an anchor does not author a new heading.

The whole set must be valid before any slot is returned: four active child anchors, finite positions inside the current Room 1, feet between y=0 and 0.5, and at least 0.9 m horizontal separation. An invalid set rejects admission before allocating a slot, blocks hosting before starting the network, and blocks round reset before changing any player's life/position or the puzzle. Editor geometry checks also verify capsule clearance and supporting floor. Runtime lookup does not perform an obstacle search or infer alternative spawns; authored placement must pass the build checks.

This is an incremental binding for the present map. Room/acoustic regions still use prototype coordinates, so a spawn must stay inside current Room 1. The anchors do not implement a new floor, a monster-specific spawn system or runtime Transform replication.

To inspect future spawn edits (no setup is required for the shipped scene):

1. Exit Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Expand **Room Session > Player spawns**. Select the root to inspect all four references or move individual **Slot** children to edit foot positions.
3. Keep the points on clear Room 1 floor, separated from walls, devices and each other. Select the root with Gizmos enabled for its cyan/red markers.
4. Run **BackroomsPvP > Checks > Run Spawn Binding Checks**, then **Build Windows Room Test** to check actual scene references, clearance and floor support. Existing authored references are preserved; the migration does not repair malformed custom data by guessing.

```powershell
.\Scripts\Test-SpawnBinding.ps1
.\Scripts\Test-SpawnBinding.ps1 -NetworkConditions -Port 8091
```

The opt-in four-process fixture applies the same (+1 x, -1 z) authoring offset to each peer. It checks original positions, invalid reset atomicity, moved reset/rejoin/rehost positions, fixed heading, host-start rejection, slot reuse and restoration. These are synthetic checks; they do not claim a new human playtest or microphone test. See `Verification/SpawnBindingEvidence.txt` for final run status.

Unity references checked 2026-10-26: [hierarchy containment](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Transform.IsChildOf.html) and [world-space capsule queries](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.CheckCapsule.html).

## Exit binding verification

```powershell
.\Scripts\Test-ExitBinding.ps1
.\Scripts\Test-ExitBinding.ps1 -NetworkConditions -Port 8081
```

The four-process fixture applies the same test placement to every peer, shifts the exit eight units sideways, checks locked/old-location rejection, submits the code through an actual owner request and walks survivors onto the moved landing. The server uses its exact boundary; client replicas must settle within 1 cm of the server's recorded winning positions. A rendered interpolated position can approach an exact edge without crossing it, so it is not used as gameplay authority.

It also verifies invalid binding blocks start, a normal round reset preserves the authored placement, warning lamps follow the exit, and restore/rehost returns cleanly to the original test definition. The test placement is explicitly applied on each peer; it does not claim that an ordinary nonnetworked Transform edit replicates during play.

Detailed selected runs and limits are recorded in `Progress.md` and `Verification/ExitBindingEvidence.txt`. The existing deferred human gameplay checks stay pending; this binding has automated acceptance and adds no required manual packet/geometry checklist.

Official references checked 2026-10-26: [world-to-local point conversion](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Transform.InverseTransformPoint.html), including scale, and [local gizmo matrices](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Gizmos-matrix.html).

Electrical defense now has an explicit local foot-volume binding, preserving the supplied layout while proving translated use. See [DefenseZoneGuide.md](DefenseZoneGuide.md). Other room/acoustic/capture/CCTV/wall bindings remain separate work; this does not make the whole greybox relocatable.

## Fixed CCTV view poses

RoomLayout now binds three view anchors explicitly, preserving the default views. See [CctvAuthoringGuide.md](CctvAuthoringGuide.md) for optional authoring steps, whole-set validation, station/spectator failure boundaries and verified relocation. Other prototype map coordinates remain separate work.

## Capture foot positions

Three required RoomCaptureSet anchors now supply imprisonment/elimination destinations and holding-view positions. Survivor order and default feet are retained; malformed whole-set or unknown-player queries have no fallback. Reset/capture preflight prevents partial mutation. See [CaptureAnchorGuide.md](CaptureAnchorGuide.md) for the supplied references, optional numbered authoring steps and repeatable normal/simulated owner-input tests. Other room/acoustic/device bindings remain future work.

## Private-clue ownership

RoomTestRun.PrivateClues now points to the existing clue group. CCTV preparation gathers the same clue/terminal renderer descendants without a global name lookup, and releases their original layers/shadows at network teardown. Existing bound-root renames survive repeated Editor setup. See [PrivateClueBindingGuide.md](PrivateClueBindingGuide.md) for the reference contract and repeatable rendered checks. Other puzzle authoring checks retain their current label contracts.

## Communication footprint

RoomLayout.VoiceBounds now supplies the three-room communication bounds, transformed from local coordinates. Default edge ownership and room/area/radio semantics are preserved. The server assigns profiles from physical feet; camera location and client author data do not grant permissions. Invalid definitions deny spatial routing and block host/admission/reset. See [VoiceBoundsGuide.md](VoiceBoundsGuide.md). Physical RoomLayout.RoomAt validators remain tied to the original greybox; moving only communication bounds is not a coherent map relocation.

## Wall mesh/collider ownership

RoomTestRun.WallPrefab now points to a checked ShiftingWallPresentation prefab. Its original cube mesh/collider and panel-derived appearance are owned by one local run child and released together. Current dimensions and identity orientation remain required while wall pose/sweep/crossing data are fixed to the original doorway. Both passages are tested using the actual prefab. See [WallPresentationGuide.md](WallPresentationGuide.md); this does not complete spatial wall authoring.

## Saved communication data

RoomLayout.Communication now explicitly points to ThreeRoomCommunication.asset. Editor setup preserves valid saved data; runtime has no missing-asset default. The current spatial/wire capability guard requires the original topology, while generic alternative data can be authored/checked independently. No geometry moves. See [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md).
