# Shifting wall mesh and collider ownership

Current room content: **COMM-DEFINITION-v37**. Original arena: **LIGHT-v11**. The supplied scene already points to the required wall prefab; no new manual setup is required.

RoomTestRun.WallPrefab owns the local cube mesh, renderer and solid box collider. Each network-spawned run creates one ShiftingWallPresentation child and releases/deactivates it on despawn. The run still owns the network snapshot, host override, survivor crossing history, occupancy sweep, cooldown, pending queue, cancellation and reset. The presenter receives layout snapshots and cannot queue a change or decide whether the passage is clear.

The cube's original mesh, dimensions, collider, panel material and orange property block are retained. Both existing poses and their 1.5 m passages remain. Invalid required references block round reset/start before player mutation and deny shifts. Crossing history is discarded while a view is invalid; a pending wall remains stationary until valid data is restored and the ordinary occupied-area check permits movement. Scene changes add one prefab reference and preserve existing geometry.

This is a presentation/collision ownership boundary. Pose coordinates, the swept region and doorway crossing coordinates still use the original ShiftingWallState/WallCrossingTracker contracts. Spatial authoring of a different doorway remains a separate foundation step.

## Optional Unity inspection steps

1. Stop Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Select **Room test completion** and inspect **Room Test Run > Wall Prefab**. It points to **Assets/BackroomsPvP/Prefabs/ShiftingWallPresentation.prefab**.
3. Open that prefab to inspect its renderer, mesh and enabled solid BoxCollider. Keep the current dimensions, unit collider and identity rotation while the fixed sweep/doorway contract remains. Existing malformed assets require explicit repair; Editor setup preserves an existing valid prefab.
4. Choose **BackroomsPvP > Run Wall Presentation Checks** for definition, ownership, original-model and teardown checks. **Run Shifting Wall Checks** exercises both actual prefab passages against the fixed frame. Normal Editor Play and the existing host/local-client controls continue to work; save changes before building a matching client.

## Repeatable engineering checks

```powershell
.\Scripts\Test-WallPresentation.ps1 -SessionTrace
.\Scripts\Test-WallPresentation.ps1 -NetworkConditions -SessionTrace -Port 8231
.\Scripts\Test-AutomaticWall.ps1
```

The wall fixture uses four actual local players. It checks both clear routes and blocked surfaces, occupied queues, invalid required data, cancellation/reset, reconnect/rehost and root cleanup. Its GPU control recreates the original cube construction and compares complete URP ambient-occlusion noise cycles, with an absent-wall positive control. The normal game pipeline stays enabled and its assets stay unchanged. This avoids comparing two different SSAO noise phases as though they were a geometry change.

See [WallPresentationEvidence.txt](Verification/WallPresentationEvidence.txt) for compilation, selected runs, rendered checks and the retained initial comparator failure. Physical voice, group balance, UI feel and 1440p/120 FPS remain separate acceptance work.
