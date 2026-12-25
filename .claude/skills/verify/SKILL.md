---
name: verify
description: How to start and drive the built BackroomsPvP room client by hand on the Mac, to see a change working in the real game.
---

# Verify BackroomsPvP on the Mac

Play the built app. Unity stays closed. The four-player fixtures are tests, not this.

## Build

`BackroomsPvP.Editor.RoomPrototypeBuilder.BuildMac` (the command is in `CLAUDE.md`, "Working on Mac") writes
`Builds/RoomsMac/BackroomsPvP.app`.

## Start four windows

Write every argument out. zsh does not split an unquoted `$VAR`, and the host then listens on the wrong port.

```bash
APP="$PWD/Builds/RoomsMac/BackroomsPvP.app/Contents/MacOS/BackroomsPvP"
V=<scratch folder>; mkdir -p "$V/profiles"
"$APP" -lanHost -pvpLobby -lanProfile 0 -screen-fullscreen 0 -screen-width 960 -screen-height 600 -lanPort 7811 -lanProfileDirectory "$V/profiles" -logFile "$V/host.log" &
# wait about 8 s, then for i in 1 2 3:
"$APP" -lanJoin 127.0.0.1 -lanProfile $i -screen-fullscreen 0 -screen-width 960 -screen-height 600 -lanPort 7811 -lanProfileDirectory "$V/profiles" -logFile "$V/client$i.log" &
```

Keep the four process ids and a time-limited kill beside them. Stop them by id when done; `pgrep -f BackroomsPvP.app` must show 0.

## Drive it (computer use, bundle `com.Unity-Technologies.com.unity.template.urp-blank`)

- The four windows open on top of each other, and the background tools reach only one. Start them in different sizes, for
  example 700x900 for the host and 1400x700, 1900x560 and 1000x780 for the clients, so that a part of each one sticks out.
  Take full-screen control and click that part to bring a window to the front. Leave the windows where they open.
- The Mac's display has to be on when the windows open. A window that opens on a dark display stays on the Unity splash.
- The game takes no click while its window is in the background, not even on a lobby button. If a click "would land on the desktop
  shell" and the windows look small and spread out, the Mac shows its window overview: **Esc** closes it.
- The host's lobby buttons start a round: **Start new Floor 1 test**. Press **Esc** before clicking a button.
- **E**, **G** and mouse look work only in the focused window with the mouse captured (click the world; **Esc** lets go).
  The host's jump keys (**1** to **9**, **0**, **P**, **L**) need only focus.
- On the new Floor 1 each press of **9** goes one place further: the fire, the glasses, the symbols, the rolled sheet, the
  stone wall. The jump already aims at the place, so taking, searching and laying down need no mouse look. Hold **E** with
  `hold_key` (search 3.5 s, lay down 2.6 s, cut 3.6 s, hang up 3.5 s, pull 2 s, exit 1.4 s).
- **L** puts the host and a friend at the two ends of a voice pipe; each press goes on to the next end. Both look at the
  metal, so **E** knocks at once, and the round's panel says who heard the knock. The line at the pipe shows only in the
  focused window with the mouse captured. A real voice needs **Enable microphone** and the answer to the macOS question
  for the microphone; both are Bora's, so listening stays a check by hand.
- Mouse look with synthetic moves: after a capture, start a new call with `cursor_position` before `mouse_move`; the first
  move is dropped and both axes are turned around. Step with **S**, **A**, **D** for 0.05 to 0.3 s to bring a floor target
  under the crosshair, because the view does not tilt further down.
- **K** goes to the next gate key, and with a key at the belt (or as the monster) to the next locked gate. The jump aims at it:
  **E** takes the key; hold **E** for 3 s to turn it and lift the gate, or 4.5 s as the monster to break it.
- **J** goes to the next thing to find, and the jump looks at it: **E** takes it. With a wedge in the hand **K** goes to a gate that
  takes it, and with the stun gun in the hand **J** goes 3 m in front of the monster. The left mouse button uses the thing: hold it with
  `left_mouse_down` and `left_mouse_up` (drink 1.5 s, bandage 5 s, wedge 1.5 s; the gun comes up while it is held and fires when it
  goes up). The first click into the world only captures the mouse. A find deals anew each round: end the round and start again when
  the wanted one is far down the list.
- A survivor carries two finds and one thing of the puzzle. The scroll wheel (one notch a call) or **Q** brings the next one into the
  hand, the bar at the bottom shows it with a bright frame, and **G** lays down only what is in the hand.
- `left_mouse_down` is refused after the game has captured the pointer. Take a `cursor_position` and a `screenshot` first.
- To see a bandage at work a survivor has to be hurt, and the hit has to be seen: take the stun gun, let the monster's window walk back
  with **S** from its wall, press **J** as the host (it lands in front of the monster and looks at it), step up with **W** and **A** to
  under 2 m, and click in the monster's window. Lay the gun down with **G**, then **J** goes to the finds again.
- The host's lobby has the button **Monster speed** under the start buttons.
- Crouch is **Ctrl** or **C** held, jump is **Space**. Both need the focused window with the mouse captured, and a survivor.
  **0** as a survivor lands in the Start room, beside a block of 1.0 m to jump on.
- The **7** jump lands in reach of the exit door on the new Floor 1; the door's line shows at once.
- The tools hold one key with its modifiers, not two letters. To duck under a gate, hold `ctrl+e` for 1.6 s and then at once
  `ctrl+w` for 1.5 s, with no picture between them. This fails now and then: the gate falls under crouch height in 0.3 s. To climb, press `space` and then at once hold `w` for 0.4 s: **7** and then
  **0** put the host in front of the start room's block, looking at it.
- A result line in the lobby moves the start buttons down by one row after a round. Take a picture before the click.

## Look at the clients too

- A client that logs an error shows a red **Development Console** in its window. Look at every client window after the
  host has acted, and count error lines in each `client<i>.log`.
- Only the host has jump keys. A client's own acts need a walk to the place.
