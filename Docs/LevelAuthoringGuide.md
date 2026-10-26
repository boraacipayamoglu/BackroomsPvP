# Authored level bindings

The first binding is the exit landing. Current room protocol: **EXIT-BINDING-v24**; original arena **LIGHT-v9**. The existing scene is already wired. No manual setup, download or Mac build is required to keep testing it.

## Exit landing

`Room 3 exit` now has an `ExitLandingVolume` component, referenced by `RoomExitDoor.Landing`. The component defines inclusive foot-position bounds in its own local space. The shipped values preserve the existing region exactly: x 16.5–19.3, y -0.15–0.5, z -1.5–1.5 at the current identity transform. These values are data on the scene object, no longer coordinates inside the team-outcome rule.

Both neutral completion and PvP arrival counts use the referenced volume. The unlocked-exit requirement, free-survivor rules, timeout priority and disconnected-roster behavior stay the same. Missing, disabled, malformed or degenerate bounds fail closed, and round start/restart is blocked when the required binding is invalid.

Moving/rotating/scaling the exit root moves its geometry, landing rule and escape warning lamps together. This is a content-authoring capability; it does not add an in-game moving-exit ability. Other map systems still have their own prototype coordinates. A moved exit needs a connected route and floor layout; this first binding is not a general map generator or proof that an arbitrary moved map is playable.

To inspect or edit a future layout:

1. Exit Play mode and open **BackroomsPvP > Open Room Greybox**.
2. Select **Room 3 exit** in the Hierarchy. Its `ExitLandingVolume` shows `Local Min` and `Local Max`; the exit's `Landing` reference points to it.
3. Enable Scene-view **Gizmos** to see the cyan wire volume when selected. Move the whole exit root to move the region and geometry together. Changing bounds alone changes only the finish region.
4. Run **BackroomsPvP > Run Exit Landing Checks**. The room build also checks wiring, blocking/open geometry and floor continuity. Check the full playable route when authoring an actual new layout; room/acoustic zones, spawns, cells and devices are separate future bindings.

The migration preserves existing geometry and placement. When the builder finds an already bound volume, it validates and preserves it. It only creates the legacy default automatically for recognized original landing geometry; a custom unbound exit must be authored explicitly rather than overwritten with guessed bounds.

## Automated verification

```powershell
.\Scripts\Test-ExitBinding.ps1
.\Scripts\Test-ExitBinding.ps1 -NetworkConditions -Port 8081
```

The four-process fixture applies the same test placement to every peer, shifts the exit eight units sideways, checks locked/old-location rejection, submits the code through an actual owner request and walks survivors onto the moved landing. The server uses its exact boundary; client replicas must settle within 1 cm of the server's recorded winning positions. A rendered interpolated position can approach an exact edge without crossing it, so it is not used as gameplay authority.

It also verifies invalid binding blocks start, a normal round reset preserves the authored placement, warning lamps follow the exit, and restore/rehost returns cleanly to the original test definition. The test placement is explicitly applied on each peer; it does not claim that an ordinary nonnetworked Transform edit replicates during play.

Detailed selected runs and limits are recorded in `Progress.md` and `Verification/ExitBindingEvidence.txt`. The existing deferred human gameplay checks stay pending; this binding has automated acceptance and adds no required manual packet/geometry checklist.

Official references checked 2026-10-26: [world-to-local point conversion](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Transform.InverseTransformPoint.html), including scale, and [local gizmo matrices](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Gizmos-matrix.html).
