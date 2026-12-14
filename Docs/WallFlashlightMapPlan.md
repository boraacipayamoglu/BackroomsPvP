# Wall, flashlight, and handheld map plan

Status as of 2026-12-14 — All three steps are implemented and automatically verified. Steps 1 and 2 are build WALL-FIX-v66, and step 3 is build **PAPER-MAP-v67**. Bora accepted step 2 hands-on. The step 1 walkthrough and the step 3 readability check are pending.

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

Result: each floor has a printed sheet that Editor code (`HandheldMapAssets`) draws from the floor's wall collision. Fixed walls are dark ink. Floor you can walk on is blank paper, and solid ground is shaded. Doors are drawn as openings. The carrier's red dot is placed with the frame that the walls were drawn in, so both use one scale. The sector letters sit on solid ground, where the dot never goes. A blue ring with a dashed line marks the shifting wall, and a short legend names the dot and the ring.

Each sheet saves four check points, two in corridors and two at junctions. The four-player test stands the carrier on each one and measures the carrier's own 1920 × 1080 frame. The dot is on the saved point, and the distances from the dot to the printed walls match the collision around the carrier within 0.2 m. The room build compares each picture with the wall collision at about 56,000 places per floor.

The checks also show that they catch a mistake. A sheet printed half a metre out of place, or two percent too large, disagrees with the walls at more than 2,000 places. A carrier placed one metre off the dot is refused in 31 of 32 cases. A wall that grows by ten centimetres makes the saved sheet stale, and the room build then stops.

Bora's readability check while standing and walking is pending. After a wall change, run **BackroomsPvP > Level > Redraw Handheld Maps**. The Floor 1 wall builder runs it too. [Guide](JourneyTestGuide.md#use-the-handheld-map) · [Floor 1 view](Verification/HandheldPaperMap-floor-1.jpg) · [Floor 2 view](Verification/HandheldPaperMap-floor-2.jpg) · [Verification](Verification/HandheldPaperMapEvidence.txt)

Record the checks and the results for each step in the [project checklist](Checklist.md).
