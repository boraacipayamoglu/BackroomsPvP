# Local mouse controls

Sensitivity and vertical inversion are local preferences. The range is **0.25x to 3.00x**, default **1.00x**, relative to the existing player prefab sensitivity. Vertical inversion defaults off. Camera FOV, the fixed attack visibility cone, movement speed and server authority are unchanged. No Inspector setup or package installation is required.

## Single-Editor check

1. Open **Room Greybox**, enter Play mode and expand **Mouse controls** at the top of the right-hand panel. This is available before hosting, in the lobby and during play.
2. Move the sensitivity slider and choose **Apply mouse settings**. Until you apply, the panel marks changes as unsaved. Closing the section discards an unapplied draft.
3. Choose ordinary **Host** for a solo check. Click the world and move the mouse. Press **Esc** to release it, try a lower/higher multiplier or **Invert vertical mouse look**, apply, and click the world again to compare. Opening these controls does not pause a multiplayer round.
4. Stop Play mode, then enter it again and expand the section. Applied settings should remain. **Reset mouse defaults** immediately saves 1.00x with inversion off; it does not reset microphone/mute preferences or game state.

No second computer or Mac build is needed for this local setting. Use the existing local-client launcher only if checking multiplayer behavior.

Unity stores these values using local PlayerPrefs. Editor and standalone players have separate preference stores. Each running window caches its own choice; Apply in one window does not remotely change another player's look. Newly opened standalone windows on this PC load the shared standalone defaults. Settings are not synchronized to another computer, and microphone activation is not saved by this feature.

## Verification boundary

See `Verification/MouseControlsEvidence.txt` and `Progress.md` for the actual compilation, UI and regression results. Human comfort/DPI preference remains personal. Earlier timed-escape and network-menu manual checks retain their existing status.
