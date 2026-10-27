# Local microphone setup

Use matching CAPTURE-BINDING-v33 clients. [LobbyVoiceGuide.md](LobbyVoiceGuide.md) covers shared lobby/results speech; [VoiceContinuityGuide.md](VoiceContinuityGuide.md) covers retained round routing. Fresh physical listening acceptance remains pending.

Bora reported this functional test working on 2026-10-24. New station microphone behavior and group balance are separate checks.
1. Open Room Greybox in the Editor, enter Play mode and select **Host PvP**. One instance is enough for this setup check; you can stay at 1/4 in the lobby.
2. In the right-hand **VOICE SETUP** panel, click **Refresh microphone inputs**. Click the input name to cycle devices, then click **Enable microphone**. Device changes/refresh stop capture, so enable it again afterwards.
3. Speak normally without holding V or B. **Local input level** should react. This is only a device signal check; it does not play your voice back or send voice while no push-to-talk key is held. A nonzero meter does not prove another player can hear you.
4. Click **Disable microphone**: the meter should return to zero. Enable it and switch to another application: capture should stop. Return and explicitly enable it again. Check the permission/no-device message if your mic is unavailable.
5. During a PvP round, free and imprisoned survivors use **V** for nearby voice and **B** for adjacent-room radio while the pointer is captured. The panel shows the active push-to-talk channel. Monsters listen only; eliminated players cannot use normal voice. In the lobby/results, every joined player can explicitly enable the mic and hold V to talk to everyone, even with the menu open. B does not send party voice. Capture does not automatically restart after focus loss or a forbidden round state.

No Inspector changes or second computer are needed for steps 1–4. Use the existing current local room build only when checking actual recipients; no Mac build is needed. Input level is a normalized sample peak, not a calibrated sound-pressure measurement. Mic setup is optional in the prototype and does not gate the four-player start button.

The automated lobby and capture fixtures feed synthetic input into the same frame-processing path to check the local meter and no-send behavior for idle keys and forbidden round channels/states. Test-PartyVoice.ps1 separately verifies shared party delivery and transition fences with four real players. They do not open a microphone, establish OS permissions or verify the physical device picker. Current results are recorded in `Progress.md` and `Verification/MicrophoneSetupEvidence.txt`.
