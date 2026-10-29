# Authored capture positions

**Current FACILITY-v42 layout:** Capture anchors now belong to the dedicated Holding room, with required local min/max foot bounds; validation no longer assumes the original Room 1 rectangle. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Current room content uses **SERVICE-LOOP-v41**; the original arena remains **LIGHT-v11**. Three explicit scene foot anchors replace the fixed capture coordinates. Default positions, orange markers, labels, heading and capture/rescue rules are preserved. The supplied scene needs no new Inspector setup or manual acceptance gate.

Survivor roster order assigns the three points, skipping the monster. Unknown players and invalid/incomplete rosters have no destination. Every point must be valid before any is returned. Reset checks the binding before mutating players/world; capture checks its destination before life, teleport or station release. Rejected captures report a miss. The normal missed-swing cooldown still applies. See [CurrentRules.md](CurrentRules.md) for unchanged injury, rescue, protection and outcome rules.

## Optional Unity authoring steps

1. Stop Play mode and choose **BackroomsPvP > Open Room Greybox**. Under Room Session, select **Capture foot anchors**. The RoomLayout.Captures reference and RoomCaptureSet's First/Second/Third references are already supplied.
2. Keep the points unique, active and beneath their set, with the set beneath RoomLayout. Object names are not used for lookup. Current bounds require Room 1, foot height 0–0.5 m, at least 1.2 m horizontal spacing and finite, nonsingular transform frames.
3. Move points when authoring a layout. Defaults are `(-13, 0.1, 3.7)`, `(-10, 0.1, 3.7)` and `(-7, 0.1, 3.7)`. Point rotation does not change the fixed player/marker heading. Selected-set gizmos indicate definition validity.
4. Save the scene. **Run Capture Binding Checks** runs isolated definition/mapping checks. **Build Windows Room Test** also validates actual scene references, capsule clearance and supporting floor. Existing authored references are preserved; repair invalid data instead of expecting default-coordinate fallback.
5. Use normal Editor Play mode for gameplay. Saved runtime/scene changes require matching local clients. You do not rebuild for every Play session. See [LocalPvpTestGuide.md](LocalPvpTestGuide.md).

Markers follow valid points, hide on invalid bindings and are released on despawn. They are not recreated while the run is unspawned. Editing points does not drag an already captured player. These are matching authored scene definitions, not replicated moving cells. Runtime validation checks references/bounded positions; capsule/floor clearance is a build check, not a new per-hit physics search.

## Repeatable engineering checks

```powershell
.\Scripts\Test-CaptureBinding.ps1 -SessionTrace
.\Scripts\Test-CaptureBinding.ps1 -NetworkConditions -SessionTrace -Port 8201
```

Run sequentially against a matching Windows room development build. Each uses four actual players and 51 commands: default and translated/renamed anchors, invalid reset, rejected capture with unchanged life/body/station lease, owner attacks/two-second rescue/elimination, host/client role swaps, marker model, disconnect/rejoin, rehost and restored defaults. The shared offline assertion checks holding-view cleanup. No microphone or second computer is required.

See [CaptureBindingEvidence.txt](Verification/CaptureBindingEvidence.txt) for compilation, final selected regressions and excluded early trials. These checks do not establish four-human balance, microphone quality, rendered readability or 1440p/120 FPS acceptance.
