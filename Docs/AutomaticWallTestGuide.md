# Automatic doorway wall

Current room protocol: **CAPTURE-BINDING-v33**. Use matching local clients through the usual Editor launcher. No Inspector setup, scene regeneration, download or Mac build is needed.

## Solo Editor check

1. Open **BackroomsPvP > Open Room Greybox**, enter Play mode and choose ordinary **Host**. The orange Room 1–2 wall starts in **A**, with the north half open (toward the ROOM signs).
2. Walk through that open half into Room 2 and step at least one metre clear. It automatically changes to **B**, opening the south half (toward the symbol boards). Both passages remain 1.5 m wide. The upper-left panel shows the layout and automatic cooldown seconds.
3. Wait at least five seconds after the change, then return through the newly open half. It changes back to A. Crossings during cooldown are ignored, not saved for later.
4. Optional solo safety check: stand inside the open half, press Esc and use the diagnostic **Shift wall** button. The status should show **WAIT** and the wall must stay put until your whole body clears the moving area. This uses the same clearance check as an automatic request. The five-second automatic cooldown begins when the wall actually changes; you do not need to stop on an exact crossing point.
5. Stop/rehost to reset A and clear the cooldown/history. The **Shift wall** button remains a host diagnostic override: it bypasses the automatic cooldown but still waits for body clearance. The multiplayer round keeps running while the mouse is released.

Ordinary Host allows any technical avatar to trigger the wall so this check needs only the Editor. In **Host PvP**, only healthy/injured survivors trigger it. Monsters, imprisoned/eliminated survivors and station/spectator camera motion do not. Start/restart/capture teleports are not walking crossings. A small dead band prevents plane jitter from repeatedly firing.

## Local multiplayer check

Use Host PvP and **Launch 3 Local Clients**, then start at 4/4. A free survivor crossing in either direction should produce the same layout, collision and cooldown on every window. A monster or any non-eliminated body in the moving area must postpone the change, even though a monster cannot trigger it. Crossings while a change waits are consumed without queuing another. End/disconnect cancels pending movement; new round resets A. No physical second computer is needed for this local check.

Puzzle information/progress, room voice boundaries and the existing escape rules stay as before. This wall switches instantly; animation, additional layouts and other automatic triggers remain later.

## Repeatable checks

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-AutomaticWall.ps1
.\Scripts\Test-AutomaticWall.ps1 -NetworkConditions -Port 8061
.\Scripts\Test-ShiftingWall.ps1
```

Use a closed project or isolated copy for batch builds. **Run Automatic Wall Checks** covers crossing continuity, both directions, deadband/aperture bounds, teleport/life fences, cooldown equality, pending state and synchronized cooldown serialization. The four-player fixture checks actual owner movement, host/client survivors, monster exclusion, occupancy waits, ignored cooldown crossings, no delayed replay, teleports, puzzle preservation, rejoin and rehost. See `Verification/AutomaticWallEvidence.txt` for actual results. Manual feel and group balance remain distinct from automated acceptance. Earlier mouse/escape/menu manual checks remain pending.
