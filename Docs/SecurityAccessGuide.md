# Test the security card and CCTV

Use Room Greybox and matching room clients. The card starts on a stand in the far northwest of Sector A. A free survivor can pick it up with **E**. The carrier can unlock any of the three numbered security doors. Each opens a shortcut and stays open for that floor. Take the card aboard the elevator to keep it on Floor 2. If nobody carries it, or the carrier disconnects during descent, it is lost for the rest of the journey. Starting a new journey restores it to the Floor 1 stand.

1. In Unity, open **Room Greybox**, enter Play mode and click **Host PvP**. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. At **4/4**, choose **Start PvP test**. [Local client setup](LocalPvpTestGuide.md)
2. Try a security door before collecting the card. The door should stay closed and say a security card is required. Find the card in Sector A, pick it up with **E**, and try the doors again. Other players can use a shortcut once it opens.
3. Enter the CCTV station with **E**. Use **1–9** or **0** to choose a feed. Hold the right mouse button and move the mouse to adjust the view within five degrees. Switching feeds returns the view to its authored angle. The selected physical camera still blinks.
4. With the card and your microphone enabled, hold **T** to speak from the active camera. Put one player near the camera and another near the console to compare. Nearby survivors and the monster can hear the camera in its acoustic area. The voice comes from the camera and gets quieter with the distance (decision 135). **V** uses the operator's physical location and **B** uses same-sector radio.
5. Capture or disconnect the carrier and check that the card is at their last position. A free survivor can pick it up again. Starting a new floor or round returns the card to its stand and closes the three doors.
6. As the monster, press **F** and confirm the monster has no flashlight. At the fuse, check that the sign explains which power the monster can cut and how a survivor restores it.

The multiplayer fixture uses actual player interaction and capture requests with synthetic voice. Run `Scripts/Test-CctvLifecycle.ps1 -SecurityAccess` to repeat it. Physical listening and the feel of right-drag aiming are separate play checks.

## Check the elevator

Run `Scripts/Test-CctvLifecycle.ps1 -JourneyCard` with matching Windows development clients. The four-player run passed 34 steps on the shared layout. It covers unlocking a shortcut on each floor, rejecting a teammate without the card, losing an uncarried card, finishing the journey without it, restoring it on a new journey, and losing it when the carrier disconnects during descent. Evidence folder: `JourneyCard/71421eede32e402dbbe0dbeac5567ef1`. The first test used a Floor 1 standing position for a rotated Floor 2 door and timed out. The passing run approached each door along its own forward axis.
