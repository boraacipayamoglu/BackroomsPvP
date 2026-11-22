# Authored electrical defense zone

Current room protocol: **FACILITY-v42**; original arena **LIGHT-v11**. The supplied scene/prefab is already bound. No new Editor setup or manual test is required for this foundation extraction. Older microphone/listening and gameplay-feel checks remain pending separately.

The defense prefab now contains an explicit `DefenseZoneVolume` on its root, referenced by the `DefensePresentation.Area` field. It stores inclusive local foot bounds: minimum `(7.5, -0.15, -4.5)`, maximum `(12.5, 0.5, -0.5)`. At the supplied identity transform those are the previous world bounds. Server movement queries the bound instance; DefenseState receives membership rather than owning world coordinates. Network fields/timers/role rules, eight-second half speed, twenty-second cooldown and two-second repair are unchanged.

The marker X/Z center/size must match the volume. Root placement moves the switch, fuse, marker and membership frame together. Missing/foreign/disabled bounds, reversed/nonfinite dimensions, a singular transform or mismatched marker blocks reset before player mutation and disables defense effects. The root's deliberate neutral-mode inactivity does not invalidate its saved definition. There is no fallback to the old coordinates.

For optional inspection outside Play mode:

1. Choose **BackroomsPvP > Open Room Greybox**.
2. Open **Assets > BackroomsPvP > Prefabs > DefensePresentation** and select its root. Inspect the **Area** reference and **Defense Zone Volume** bounds/gizmo.
3. Run **BackroomsPvP > Checks > Run Defense Zone Checks**. The normal room build runs these checks too.

For future authored reuse, keep this supplied asset as the default regression reference and use a prefab variant/copy assigned to the run's **Defense Prefab** field. Preserve its explicit references, marker footprint and valid floor/collider placement. Each peer needs the same authored content. This slice does not replicate arbitrary moving-root transforms or make voice/capture/CCTV/walls/the whole map relocatable; changing those systems needs their own bindings and checks. The old default geometry assertions intentionally protect the reference asset.

```powershell
.\Scripts\Test-DefenseBinding.ps1
.\Scripts\Test-DefenseBinding.ps1 -NetworkConditions -Port 8131
.\Scripts\Test-DefensePresentation.ps1
.\Scripts\Test-Defense.ps1
```

The four-peer relocation fixture applies the same +1 m Z placement on each process. Real owner actions activate the relocated switch, break the relocated fuse and hold repair. Actual movement proves monster-only slowing in the new region and normal speed in the former region; round reset retains the placement while rehost recreates default prefab content. Independent checks cover translation/rotation/scale, all legacy faces and invalid data. Render/data comparison verifies the unchanged supplied default. Details: [DefenseZoneEvidence.txt](Verification/DefenseZoneEvidence.txt).
