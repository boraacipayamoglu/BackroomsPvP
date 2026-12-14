# Networked flashlight test

Updated 2026-12-14. This step targets Windows. A Mac build is deferred until a Mac test is planned.

## First press in the room build (2026-12-14)

**Problem:** In the Editor, the first **F** press in a PvP round turned the whole view cyan for about two seconds, and the beam appeared only after several presses. All authored lights are unshadowed. The flashlight is the first soft-shadowed light, so its first frame switches on URP's soft-shadow shader keyword for every lit surface. With asynchronous shader compilation on, the Editor draws those surfaces in its cyan placeholder until the new variants compile. Built players have no placeholder and load the variants on first use.

**Decision:** When a player's own view spawns, it renders every scene material once, offscreen, under a soft-shadowed spot light that matches the flashlight. The Editor compiles those variants at that moment. The beam's look is unchanged, and the monster still has no flashlight.

**How to verify:**

1. In the Editor, open **Room Greybox**, enter Play mode, click **Host PvP**, launch three local clients and start a round. Joining may pause the Editor for a few seconds while shaders compile.
2. On the host and on one local client, press **F** once. The beam must appear on that press, and the screen must stay clear. Press **F** again to turn it off.
3. Repeat the first press after a rescue and after the elevator ride to Floor 2. On the monster, **F** does nothing.

Automated checks:

```powershell
.\Scripts\Test-FlashlightShaders.ps1 -Control
```

```powershell
.\Scripts\Test-CctvLifecycle.ps1 -JourneyProgression
```

The first opens a windowed Editor with a cold shader cache (Unity must be closed). It counts placeholder pixels in the first beam frame at 13 views on both floors, with and without the warm-up. The second checks the first press in the built client after round start, after a rescue and after the elevator ride (`flashlight-first`). [Verification](Verification/FlashlightFirstPressEvidence.txt)

## Original F toggle (2026-10-20)

Bora confirmed on 2026-10-20 that the **F** toggle works. Changes to how the light looks or behaves are deferred. The prototype beam reaches 18 units with intensity 60 and a 50-degree outer cone. The host owns each player's light state, and every player sees the others' beams and aim.

The original arena has its own two-process check. It uses the arena build from `.\Scripts\Build-Windows.ps1 -Scene Lan`.

```powershell
.\Scripts\Test-Prototype.ps1 -Suite Flashlight
```
