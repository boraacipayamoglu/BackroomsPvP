# Shared lobby and results voice

Use matching room clients. [LocalPvpTestGuide.md](LocalPvpTestGuide.md) explains the receipt and Editor workflow.

In **Host PvP**, everyone who has joined can talk together in the lobby and after a round ends, regardless of room, role or life state. Hold **V** while the application is focused, including with Esc/menu open. **B** remains the radio key of a round. The new Floor 1 has no radio (decision 135). Group voice has no distance attenuation or microphone loopback. Normal player rows retain identity/mute controls without revealing other players' diagnostic details.

During a round, the round's rules apply: survivors use nearby **V** or same-sector **B**; on the new Floor 1 they use **V** nearby and through two pipes. Nearby voice is full up to 2 m, then quieter, silent at 8 m, and comes from a direction. Prisoners can talk; the monster only hears nearby survivors and the pipes; eliminated players have no normal voice. Station hearing follows the operator's body. See the [game plan](GamePlan.md#voice).

## Editor listening check — pending human acceptance

1. Open **Room Greybox**, enter Play mode and choose **Host PvP**. Use **BackroomsPvP > Local PvP > Launch 3 Local Clients** when checking a full round. A second joined local client is enough for lobby-only listening; a second computer or Mac build is unnecessary for that check.
2. On the speaking instance, refresh/select the microphone and click **Enable microphone**. Leave the other local instances' microphones disabled. Speak without V: the local meter should react, but joined listeners should hear nothing.
3. Keep the speaking window focused, press Esc and hold **V**. Joined listeners should hear it even from another room. Release V: transmission stops. Holding **B** alone in the lobby should send nothing. There is no self-monitoring on the speaker instance.
4. On a listening instance, mute that speaker, then unmute; also try mute-all. Muting should silence its playback and unmuting should allow new speech. Switch back to the speaker and explicitly enable the microphone again if focus loss stopped capture.
5. With four players, start a round. Check that the round's nearby voice, radio, monster and elimination rules apply. Speech queued before start must not continue as group speech in the round.
6. Finish or interrupt the round. Everyone remaining in the lobby, including the former monster and an eliminated participant, can explicitly enable their microphone and use V again. Starting a new round and stopping/rehosting should preserve the same boundaries.

Microphone capture remains opt-in. Focus loss, a forbidden active-round role/life state, changing devices or disconnecting can stop it; returning to a lobby does not automatically enable it. It also stops when the computer gets another sound device, such as a headset; the voice panel then says **The sound device changed. Click Enable microphone again.** A meter or synthetic packet test does not establish physical listening quality. These manual checks remain pending.

## Repeatable automated coverage

Run these sequentially against a matching Windows room development build, with the project closed in the Editor:

```powershell
.\Scripts\Test-CctvLifecycle.ps1 -PartyVoice
.\Scripts\Test-CctvLifecycle.ps1 -PartyVoice -NetworkConditions
```

Each uses four real local players and 51 commands, including all-member group audio, mute, room movement, capture/rescue/elimination, results, retained round permissions, malformed state, old/future round packets, leave/rejoin and stale-session rejection after rehost. Frames are synthetic; no microphone is opened. The optional preset configures 100 ms send delay, +/-20 ms jitter and 1% send loss.

**BackroomsPvP > Checks > Run Voice Scope Checks** covers context, routing, key/focus rules and actual wire/parser boundaries. See [the recorded evidence](Verification/PartyVoiceEvidence.txt) for compilation, regressions, known limitations and exact counts.
