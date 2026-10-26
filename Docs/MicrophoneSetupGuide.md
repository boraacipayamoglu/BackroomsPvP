# Local microphone setup

The updated VOICE-CONTEXT-v27 recipient/listening check is in [VoiceContinuityGuide.md](VoiceContinuityGuide.md); its fresh physical acceptance is pending.

Bora reported this functional test working on 2026-10-24. New station microphone behavior and group balance are separate checks.
1. Open Room Greybox in the Editor, enter Play mode and select **Host PvP**. One instance is enough for this setup check; you can stay at 1/4 in the lobby.
2. In the right-hand **VOICE SETUP** panel, click **Refresh microphone inputs**. Click the input name to cycle devices, then click **Enable microphone**. Device changes/refresh stop capture, so enable it again afterwards.
3. Speak normally without holding V or B. **Local input level** should react. This is only a device signal check; it does not play your voice back or send voice in the lobby. A nonzero meter does not prove another player can hear you.
4. Click **Disable microphone**: the meter should return to zero. Enable it and switch to another application: capture should stop. Return and explicitly enable it again. Check the permission/no-device message if your mic is unavailable.
5. During a PvP round, free and imprisoned survivors use **V** for nearby voice and **B** for adjacent-room radio while the pointer is captured. The panel shows the active push-to-talk channel. Monsters listen only; eliminated players cannot use normal voice. The lobby pauses all network voice while allowing an explicit local mic check.

No Inspector changes or second computer are needed for steps 1–4. Use the existing current local room build only when checking actual recipients; no Mac build is needed. Input level is a normalized sample peak, not a calibrated sound-pressure measurement. Mic setup is optional in the prototype and does not gate the four-player start button.

The automated lobby and capture fixtures feed synthetic input into the same frame-processing path to check the local meter and no-send behavior in lobby/idle/forbidden states. They do not open a microphone, establish OS permissions or verify the physical device picker. Current results are recorded in `Progress.md` and `Verification/MicrophoneSetupEvidence.txt`.
