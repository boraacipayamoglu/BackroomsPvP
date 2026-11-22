# Shifting wall mesh and collider ownership

Current room content is **WALL-ANCHOR-v57**. Room Greybox already has the wall prefab and doorway anchor. The arena uses **LIGHT-v13**.

RoomTestRun.WallPrefab owns the local cube mesh, renderer and solid box collider. Each network-spawned run creates one ShiftingWallPresentation child and releases/deactivates it on despawn. The run still owns the network snapshot, host override, survivor crossing history, occupancy sweep, cooldown, pending queue, cancellation and reset. The presenter receives layout snapshots and cannot queue a change or decide whether the passage is clear.

The saved south doorway uses the original orange cube and both 1.5 m passages. Invalid references block round reset and start before player mutation and deny shifts. The run clears crossing history while the view is invalid. A pending wall waits until its binding is valid and the ordinary occupied-area check permits movement.

The doorway anchor defines the origin, facing and floor height for both layouts, the crossing trigger and the safety sweep. The moving wall binds to the saved pose when the session starts. Move the anchor outside Play mode so peers can load the same saved pose. The geometry uses a 3 m aperture with the two halves along the anchor's local Z axis.

## Optional Unity inspection steps

1. Stop Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Select **Room test completion** and inspect **Room Test Run > Wall Frame**. It points to **Shifting wall doorway anchor**. Use an upright, unit-scale anchor and rotate only about Y.
3. To author a new doorway, move the static opening and its anchor together. Keep the prefab's dimensions and solid BoxCollider. Run **BackroomsPvP > Checks > Run Shifting Wall Checks** to check capsule clearance at the saved anchor in both layouts.
4. Save the scene and build matching room clients. The normal Editor Play and host controls use the saved anchor automatically.

## Repeatable engineering checks

```powershell
.\Scripts\Test-WallPresentation.ps1 -SessionTrace
.\Scripts\Test-WallPresentation.ps1 -NetworkConditions -SessionTrace -Port 8231
.\Scripts\Test-AutomaticWall.ps1
```

The wall fixture uses four actual local players. It checks both clear routes and blocked surfaces, occupied queues, invalid required data, cancellation/reset, reconnect/rehost and root cleanup. Its GPU control recreates the original cube construction and compares complete URP ambient-occlusion noise cycles, with an absent-wall positive control. The normal game pipeline stays enabled and its assets stay unchanged. This avoids comparing two different SSAO noise phases as though they were a geometry change.

See [Wall anchor evidence](Verification/WallAnchorEvidence.txt) for the relocated doorway run and [earlier wall presentation evidence](Verification/WallPresentationEvidence.txt) for the original comparator results.
