# Return as a spectator

Use matching room builds and the same saved LAN profile. Start a four-player PvP round as usual. When a survivor leaves, the host removes that player from the free-survivor count and releases their CCTV seat. The remaining players keep their puzzle progress and escape deadline. During intermission, a returning survivor joins shared voice and begins spectating on arrival. [Journey test guide](JourneyTestGuide.md)

1. After the host registers the departure, the survivor selects **Join** with their original LAN profile.
2. The returning player immediately follows a living teammate in first person. Left/right switches between living survivors, including imprisoned teammates.
3. The camera provides the spectator's controls. The host blocks gameplay actions, CCTV and round voice for that player. The view masks puzzle displays and mutes game audio.
4. Once the round ends, the player can join the lobby conversation. A fresh four-player round assigns everyone a role again.

The host admits only a disconnected original survivor during an active round. A new profile can join through the lobby. Each accepted return binds the original participant ID to the new connection and uses an invisible, non-colliding spectator body. The server sets the spectator flag before player synchronization. [Unity connection approval](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/basics/connection-approval.html)

A monster departure interrupts the round without a winner. If every remaining free survivor is already on the unlocked landing, a teammate's departure can complete their escape. If the departure leaves zero free survivors, the monster wins under the existing escape deadline rules. Host loss closes the session. Future special rescue remains a separate mechanic.

Run `Scripts/Test-CctvLifecycle.ps1 -SpectatorRejoin` for the four-player check. Add `-NetworkConditions` for the project's simulated delay and packet loss. The fixture uses two client-driven shutdowns to verify repeated return. It uses host-driven disconnects for the final teammate and outcome checks within the actual 120-second escape deadline. Use `Scripts/Test-Escape.ps1` to exercise the already-at-exit case.

The simulated host can take about 30 seconds to register a client shutdown. Earlier logs also record an intermittent stall before the approval callback. Those traces locate the failure before game admission and leave its cause open.

The automated runs cover both transport settings and the exit outcome. [Verification evidence](Verification/SpectatorRejoinEvidence.txt)
