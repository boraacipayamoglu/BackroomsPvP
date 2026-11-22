# Electrical defense presentation boundary

**Current FACILITY-v42 layout:** The prefab keeps its original default geometry, while live switch/fuse colliders and labels are placed from the saved RoomDeviceLayout anchors at spawn. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Current room protocol: **FACILITY-v42**; original arena **LIGHT-v11**. The supplied scene already references `Assets/BackroomsPvP/Prefabs/DefensePresentation.prefab`. No new Inspector setup or manual gameplay test is required for this extraction. The separate live microphone check remains pending; this slice changes no audio/routing code.

`RoomDefense` retains the server-written DefenseState, activation/break/repair validation and speed policy. Its local `DefensePresentation` instance owns the two target meshes/colliders, zone marker, text, property-block colors and refresh throttle. The view receives a snapshot and time; it cannot change server state. Targets are bound explicitly to the owning run. End/despawn releases their owner links and deactivates the instance before destroying it.

The prefab is a local view, with no NetworkObject or independent RPCs. One serialized scene reference replaces runtime geometry construction. Missing/invalid presentation blocks a round reset before player mutation and disables invisible defense effects. Existing valid prefab data is preserved; an unrelated/malformed asset is not overwritten. Each network peer builds its local instance from the same required content.

Switch/fuse centers, collision dimensions, marker, fonts, materials, layers, text, colors and the 0.1-second refresh cadence preserve the accepted prototype. The eight-second effect, twenty-second cooldown, two-second repair, speed/role rules, holding input and reset semantics are unchanged. The subsequent zone-binding extraction moves foot bounds into the prefab's explicit `Area` component. Its marker footprint must agree with those local bounds, and root placement carries both the rules and visuals. The supplied prefab retains its default transform; see [DefenseZoneGuide.md](DefenseZoneGuide.md) for the verified scope and reuse limits.

To inspect the supplied content (optional):

1. Exit Play mode and choose **BackroomsPvP > Open Room Greybox**.
2. Select the room's test-completion object to inspect its **Defense Prefab** reference.
3. Open **Assets > BackroomsPvP > Prefabs > DefensePresentation** to inspect the switch, fuse, marker and explicit view references. The supplied asset is the regression reference; use a variant/copy for another authored placement.
4. Run **BackroomsPvP > Checks > Run Defense Presentation Checks** or build the room to validate the binding and labels/colors.

```powershell
.\Scripts\Test-DefensePresentation.ps1
.\Scripts\Test-DefensePresentation.ps1 -NetworkConditions -Port 8121
.\Scripts\Test-Defense.ps1
```

The before/after fixture records geometry/collider/style data and normalized countdown text on four real peers. Separate images compare actual switch/fuse/zone geometry and colors with text hidden; exact labels/countdowns are checked independently. Repeat captures of the old procedural renderer establish small pixel variance, so images are assessed within that measured noise rather than declared byte-identical. The legacy defense fixture exercises actual owner actions and now uses a unique completion barrier so the host cannot quit before other peers finish the disconnect check. The first extraction's runs/failures remain in [presentation verification](Verification/DefensePresentationEvidence.txt); current authored-zone verification is in [zone evidence](Verification/DefenseZoneEvidence.txt).
