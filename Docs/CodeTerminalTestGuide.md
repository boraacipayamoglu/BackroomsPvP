# Code terminal window

In the current labyrinth, aim at the code terminal from within interaction range and press **E**. The window opens over the game with four digit slots and a keypad. Your character stays still and can still use push-to-talk.

1. In Unity, open **Room Greybox**, press **Play**, and choose ordinary **Host** for a solo check. The code terminal is in Sector C. Use the static map at Security to find it. [Labyrinth guide](LabyrinthTrialGuide.md)
2. Press **E** while aiming at the terminal. Use the number row, numpad, or on-screen keys. **Backspace** or **DEL** removes the last digit. **CLR** clears the entry.
3. Press **Enter** or click **Verify Code** after entering four digits. Try **0000** to check the retry message. Press **Esc** or **X** to close, then reopen to check the entry starts empty.
4. Use the world clues to find the current code. A correct answer shows **Access granted**, then returns control to you as the exit opens.

In PvP, normal role and life-state permissions apply while the window is open. Switching away from the game closes it and leaves the mouse released. [Puzzle and escape flow](PuzzleMappingTestGuide.md)

## Earlier code entry

In the FACILITY-v42 layout, the terminal was in Control, the symbol board was in Records, and the translation board was in northern Relay. [Facility layout](FacilityLevelGuide.md)

PUZZLE-v9 added changing keys and codes. The original code entry and exit/restart checks were accepted. The number 7427 below belongs to the earlier fixed-code fixture. [Puzzle mapping guide](PuzzleMappingTestGuide.md)

Code entry was accepted by the user on 2026-10-21, and the exit/result/restart check was accepted on 2026-10-22. A correct code opens the exit, and the first neutral player to reach the landing finishes the test for everyone. The host can restart without disconnecting, returning players to Room 1 and resetting the terminal, panel and gate. PUZZLE-v9 also changes the translation key at restart. Flashlight choices and voice diagnostic profiles/mutes are preserved.

## Historical CODE-v6 handoff

The instructions and no-exit statements below preserve the original terminal-only acceptance scope. **CODE-v6 is not the version expected in the current Editor**, and the current scene adds completion and in-session restart. Use `TestRunGuide.md` for today's check; no new download or second computer is needed.

Use the Unity Editor; no download is required. This adds a fixed-answer terminal, not an exit door or complete match. All neutral test avatars can use it; the diagnostic voice roles do not grant or deny terminal access.

### One-instance acceptance check

1. Open the project in Unity 6000.6.6f1 and wait for compilation. Exit Play mode, choose **BackroomsPvP > Open Room Greybox**, then press **Play** and **Host**. Accept **Yes** if Unity asks to register the scene. No Inspector wiring is needed. The controls should show **CODE-v6**.
2. Walk to Room 3. Its **CODE TERMINAL** is on the wall opposite the ROOM 3 sign, matching the side used by the two clue boards. Click in the world to capture the mouse, stand about two metres away and aim the crosshair at the terminal.
3. The prompt shows four empty positions. Type using the number row or numpad. Use **Backspace** to remove a digit. Holding a digit or E should not repeat the action. Letters and digits beyond four are ignored. E submits only when four digits have been entered.
4. Submit an incorrect code, such as **0000**. The prompt should briefly say **Incorrect code. Try again.**, and the terminal should remain **AWAITING CODE**. The entry clears after submission.
5. Translate Room 1's symbols using Room 2's key and submit the result. The terminal should turn green and say **SOLVED**. For checking the fixed development exercise, the answer is **7427**.
6. Walk away and return: SOLVED must remain. Stop the host and host again: it should return to AWAITING CODE. Before solving again, check that looking away, stepping out of reach, releasing the mouse with Esc or losing focus clears the unfinished entry and prevents typing into the terminal.

The entry is local to your character. Looking away clears only unfinished digits, never the shared solved state. The host validates each submission from its authoritative player position with 2.5-unit reach, first-hit visibility, ownership and a shared interaction cooldown of 0.35 seconds. Stay comfortably inside reach for this test. Incorrect guesses have no gameplay penalty in this slice.

Only the solved state and world indicator are shared. Reconnecting/late-joining players receive SOLVED if it was already solved; a new hosted session starts unsolved. A wrong or repeated submission cannot undo a solution. There is no exit unlocking, win condition or random code generation yet. The fixed answer is included in the prototype software, not a secret protected from modified clients.

### Automated local networking checks

Run from the repository root with Unity closed:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Code -BasePort 7820
./Scripts/Test-Prototype.ps1 -Suite Interaction -BasePort 7821
```

The Code fixture uses two local processes and synthetic submissions through the normal owner RPC path, with no microphone activation. It checks correct/incorrect and malformed codes, range, wall obstruction, aim, non-owner local guard, wrong target, rate limiting, private responses, reconnect state and reset/host submission after rehosting. These checks do not replace physical typing or prompt-readability acceptance.

CODE-v6 prevents older room builds from joining this scene. Use matching current builds if you later choose Editor plus standalone for a manual multiplayer check. No Mac or second physical computer is needed for the acceptance check above.
