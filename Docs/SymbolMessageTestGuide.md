# Symbol messages without a microphone

Current room scene: **CAPTURE-BINDING-v33**; symbol messages were introduced in SYMBOLS-v10. This guide uses the ordinary **Host** technical mode, which retains diagnostic profiles. The pad and feed are hidden in Host PvP: the user now intends normal gameplay for friends using microphones. The manual pad does not read a board, translate a clue, fill the code terminal or forward a message automatically. The user confirmed that symbols work on 2026-10-23. This guide remains available for the retained technical tool, not a required production communication alternative.

## One-instance Editor check

1. Open the project in Unity, wait for compilation, choose **BackroomsPvP > Open Room Greybox**, then **Play > Host**. Accept scene registration if prompted. No Inspector changes or download are needed.
2. Press **Esc**. In the right-hand panel, find **SYMBOL MESSAGES**. Leave the microphone disabled. Click **+**, **X**, **=**, **+**, select **Nearby**, then **Send symbols**.
3. The left-hand recent-message panel should show **You [Nearby]: +X=+**. This confirms the host accepted your message; it does not mean another player received it. With only one player, there is nobody else to receive it.
4. Enter **0120** and send it after at least one second. The leading zero should stay visible. Check **Erase** and **Clear** before another send. You can compose at most four characters from the displayed buttons. A fifth click adds nothing.
5. Stay still and wait about 12 seconds: messages should disappear. Send another message, then click the world and cross into Room 2: the feed and unfinished draft should clear. Moving within the same room does not clear them.
6. Complete the puzzle and walk onto the exit landing. Sending is unavailable after **TEST COMPLETE**. Click **Restart test**: no previous messages or draft should remain. Press Esc and send a fresh message in Room 1. Stopping and rehosting should also start with an empty feed.

The controls require the Game view to have focus. Click the world to resume movement after using the pad. The right panel scrolls if its controls do not fit. The feed holds at most four entries; messages are not saved to a conversation log.

The current prototype clears message history/drafts when any authoritative room/profile revision changes, including another player's room transition or reconnect. This is deliberately conservative; less disruptive per-listener clearing can be evaluated later. If a requested message has no **You** echo, the host did not accept it: wait, recompose and send again. Sending is limited to once per second on the host; a request during that limit is discarded.

## Routing rules and optional multiplayer check

The automated local two-process test covers these routes. A second physical computer or a Mac build is not needed for the one-instance control check above.

| Channel/profile | Delivery |
| --- | --- |
| Nearby | Same acoustic room and at most 8 units apart |
| Radio | Adjacent rooms only: 1â†”2 or 2â†”3; not within one room and not 1â†”3 |
| Free or imprisoned survivor | May send and receive through those routes |
| Monster | May receive nearby survivors' messages; cannot send or use radio |
| Eliminated survivor or player outside the map | No normal symbol-message access |
| Mute all / mute player | Suppresses received voice and symbols locally; your own acceptance echo remains visible |

Profiles are still host-only diagnostics, not actual monster assignment or imprisonment gameplay. A player in Room 2 must manually compose and send information onward; there is no automatic radio relay.

If you choose to inspect delivery yourself, use the Editor as Host and a matching **FINALE-v21** Windows room player as Client on **127.0.0.1**, with the same port. Put both players in Room 1 within 8 units and send Nearby; then put one in Room 2 and use Radio. The receiver should see **Player N**, not **You**. Moving that player to Room 3 should block Radio from Room 1. Older SYMBOLS-v10/PUZZLE-v9 builds cannot join this version.

## Reproduce automated checks

Close Unity before these batch commands. Run sequentially from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Symbols -BasePort 7870
./Scripts/Test-Prototype.ps1 -Suite Run -BasePort 7871
./Scripts/Test-Prototype.ps1 -Suite Rooms -BasePort 7872
```

The room build runs **Run Symbol Message Checks** as well as the existing puzzle/wiring/policy checks. Symbols uses two Windows processes and synthetic strings, with no microphone. It checks routing, life/profile restrictions, local mutes, replay/malformed/burst rejection, reconnect, completion and restart. Run covers the existing puzzle/completion flow; Rooms covers automatic areas and synthetic voice. Logs and local players go to ignored `TestResults` and `Builds` folders. Each suite overwrites `process-results.txt`; preserve it after a run if comparing suites.

See `Progress.md` and `Verification/SymbolMessageEvidence.txt` for actual results and remaining manual acceptance. This is a prototype communication path, not complete accessibility validation or a four-player PvP match.
