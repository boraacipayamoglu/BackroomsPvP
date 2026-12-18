# Walk through the new Floor 1

This is a test floor for one person. It shows the new Floor 1 with the real body size, camera and speeds. It is not part of the game, and it has no sound.

## Start

1. Open the project in Unity.
2. Choose **BackroomsPvP > Level > Open New Floor 1 Test**. Unity asks first if another scene has unsaved work.
3. Press **Play** and click into the Game view.
4. When you leave the test floor, Unity may ask to save "Untitled". Choose **Don't Save**. The menu item builds the floor again.

| Key | Effect |
| --- | --- |
| **W A S D**, mouse | Walk and look |
| **Shift** | Sprint forward (survivor) |
| **Space** | Jump, about 1 m high |
| **Left Ctrl** or **C**, hold | Crouch: 1.1 m high, slower, no sprint |
| **E**, hold | Lift a gate, pull an open gate down, or as the monster break a locked gate |
| **F** | Flashlight (survivor) |
| **M**, hold | The map with your place on it |
| **1** / **2** | Start again as a survivor / as the monster |
| **N** | Dark sight on or off (monster) |
| **H** | Hide or show the text |
| **Esc**, then click | Free the mouse, then catch it again |

Walk onto a thing to take it. Orange is an item, white is the stun gun, yellow is the security card and a flat turquoise piece is a key. The stun gun and the card are in a random one of their places each time. Things have no effect yet, except the card: walk up to a yellow door with it and the door opens.

A blue strip under the ceiling marks the shifting wall. Pink strips mark the places for later gates. Both are open for now.

## What to look at

| Try | Look at | Your answer |
| --- | --- | --- |
| Walk station 1, 2, 3 and the exit without the map | Too long or too short? Where do you get lost, and is it the good kind? | |
| Walk it again as the monster | Do the areas feel different? Which one is boring? | |
| Enter the ring, the ward and the laundry, first without the flashlight | Dark enough to scare, light enough to play? | |
| Walk the roads between the areas | Long enough now, or too long? Which stretch is boring? | |
| Stand in the ring | Is the flickering tube alone enough to find your way? | |
| Pass the pipes, the rubble and the warning lamps on the roads | Do they help you remember a road? Is the rubble too small? | |
| Find the red lamp, the hanging cables and the dripping water | Do they fit the laundry, the dark ward and the pump hall? | |
| Press **N** as the monster in a dark area | Should the monster see in the dark? Today it has no flashlight. | |
| Look for things for five minutes | Fun or a chore? Which places are unfair? | |
| Walk through Cell Row, then around it | Does the short way feel risky? | |
| Lift gates on your way, as a survivor and as the monster | Are 1 second and half a second right? Are 81 gates too many? | |
| Pull a gate down behind you | Is half a second right? Should it stay possible for the monster? | |
| Find a key and open a locked gate. Break one as the monster | Are 6 locked gates and 4 keys right? Is 4 seconds right for breaking? | |
| Jump onto a desk, a bed and a wash trough. Crouch behind them | Is 1 m too high? Is crouching slow enough? | |
| Stand in the Boiler Plant, the Pump Hall and the Shelves | Do the higher halls feel different from the roads? | |

The areas have the colours and names of the [map picture](FloorOneMap.png). Name the area when something is wrong. The change goes into the drawing, and the same menu item builds the new version.

## Gates and keys

Every doorway between a road and a room has a gate of iron bars, and so do the doors of the stations and Holding. All gates start closed. You see and shine through the bars.

- Stand within 1.5 m, look at the gate and hold **E**. A survivor lifts it in 1 second, the monster in half a second. It stays open until someone pulls it down, which takes half a second.
- Six gates are locked and show a lock box. Three close nooks whose item you see through the bars. Three close shortcuts into the Pump Hall, the Boiler Plant and the Dark Ward.
- Four keys lie on the floor: in a corner of the Lockers, the crate bay, the broken niche and the guard post. A key opens one locked gate and is used up. The screen shows how many keys you carry.
- The monster cannot take keys. It holds **E** for 4 seconds to break a locked gate. A broken gate stays open. In the game everyone within 25 m hears this; the test floor shows a line of text.

These numbers are first numbers. No station, card place, key or the exit is behind a locked gate.

## What it cannot show

A real chase, voice, and whether the monster is too strong. Four friends test that on the finished floor.

## Automated checks

Close Unity and run one at a time from the project folder.

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneMapChecks.Run -logFile TestResults/floor1-map.log
"$UNITY" -batchmode -quit -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Scene -logFile TestResults/floor1-scene.log
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftViews.Capture -logFile TestResults/floor1-views.log
"$UNITY" -batchmode -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Walk -logFile TestResults/floor1-walk.log
```

Each log ends with `[BPVP-FLOOR1-…] PASS`.

[Map plan](FloorOneMapPlan.md) · [Build plan](FloorOneBuildPlan.md) · [Verification](Verification/FloorOneDraftEvidence.txt)
