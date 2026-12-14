# Wall, flashlight, and handheld map plan

Status as of 2026-12-14 — Steps 1 and 2 are implemented and automatically verified (WALL-FIX-v66). Bora accepted step 2 hands-on. The step 1 walkthrough is pending. Step 3 is planned. Do the steps in the order shown.

## 1. Correct the walls on both floors

Details and results: [wall fix plan](WallFixPlan.md).

1. Find the walls in the four playtest screenshots. Check both floors for the same problems. Look for steps in straight wall faces, wall ends that extend into corridors, and gaps that look like passages but are too narrow to use.
2. Align wall sections that must form a straight face. Clean up the wall ends and close false openings. Keep the deliberate turns, dead ends, and alternate routes.
3. Make the collision geometry agree with the visible wall. Walk the repaired routes at eye level. Check the clearance at doors and inspect nearby lights, signs, and cameras. Save views from the same positions before and after the repair.

## 2. Correct the cyan screen when the flashlight starts

1. Start a fresh PvP round. Record the first press of **F** on the host and on a local client. The reported screen turns cyan, and the flashlight starts to work after several toggles. Check the camera view, the player model, and the light position when the screen changes.
2. Correct the cause. Check the first toggle after round start, after rescue, and after the elevator ride. Make sure the beam works on the first press and the screen stays clear. Check that the monster cannot use a flashlight.

Result: the cyan screen was the Editor's shader-compilation placeholder. The first soft-shadowed light switches on a new shader keyword for every lit surface. Each player's view now prepares those shaders when it spawns. The camera, player model and light pose were correct. [Guide](FlashlightTestGuide.md) · [Verification](Verification/FlashlightFirstPressEvidence.txt)

## 3. Improve the handheld map

1. Use the corrected wall geometry to make one paper map for each floor. Draw fixed walls in dark ink. Leave open space for corridors and doorways.
2. Keep the sector letters, north mark, and live dot for the carrier. Use the same scale for the walls and the dot. Check the dot at known positions in corridors and at junctions.
3. Use a small symbol at the shifting wall as a provisional design. Check both maps at normal first-person size. Make sure the wall lines, letters, and dot are easy to read while standing and walking.

Record the checks and the results for each step in the [project checklist](Checklist.md).
