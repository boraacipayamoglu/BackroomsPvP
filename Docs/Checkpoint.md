# Live spectator rejoin checkpoint

2026-11-07. Room **SPECTATOR-REJOIN-v53** and arena **LIGHT-v13**. A round can continue after a survivor leaves. The host admits their saved LAN profile as a spectator and the view immediately follows a living teammate, including a prisoner. The round retains its original roles, puzzle state and deadline. A monster departure interrupts the round.

The host counts only remaining free players toward escape. The tests cover a survivor leaving while the other free survivors stand at the exit, and the last free survivor leaving while spectators remain connected. They also cover repeated returns, rejected profiles, an occupied CCTV seat, action and voice restrictions, and the next fresh round.

Development and release builds passed. The 26-command rejoin suite passed on normal and simulated transport. Escape, defense, lobby, roster, build pairing, room and arena compatibility and synthetic arena voice checks passed. Four Editor Play cycles passed 108 assertions and recorded 3 Unity Search errors. The earlier pre-approval simulation stall remains unresolved. The initial v53 simulation fixture read the camera before it updated. The final fixture waits for the presentation frame. [Verification evidence](Verification/SpectatorRejoinEvidence.txt)

The server replicates one additional spectator flag. The compiled wire has four NetworkBehaviours, 15 NetworkVariables and ten RPCs. The validation copy matches 623 source files. Both refreshed Windows builds match 396 schema-3 inputs and both gameplay DLL hashes.

The existing Editor launcher opens the refreshed clients. Reconnect with the saved LAN profile after the host registers the departure. [Spectator rejoin guide](SpectatorRejoinGuide.md)
