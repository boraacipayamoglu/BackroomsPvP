# First shifting-wall test

Current room protocol: **COMM-DEFINITION-v37**. Matching local Windows clients are supplied for the Editor launcher. No Inspector setup, scene regeneration, download or Mac build is needed. Use the Editor alone for steps 1–4; extra players are needed only for the networking check.

1. Open **BackroomsPvP > Open Room Greybox**, enter Play mode and choose ordinary **Host**. Walk to the Room 1–2 doorway. The orange wall starts in **A**: the open half is toward the **ROOM 1 sign** (north), away from the symbols. Walk through the gap.
2. Step at least one metre clear of the doorway into either room. Press **Esc** and click **Shift wall** at the bottom of the upper-left connection panel. **B** opens the half toward the **symbol board** (south). Click the world, then walk through that gap. The solid half should block you in both layouts. Each open passage is 1.5 m wide.
3. Stand in the currently open half of the doorway. Press Esc and choose **Shift wall** again. Status should show **WAIT** and the wall should stay put. Click the world and step away into either room. Once your whole body clears the moving area, the queued change applies once. Walking through the current passage remains possible while it waits.
4. Choose **Disconnect / Stop host**, then Host again. The wall returns to A. A neutral completed-test restart also resets A after returning players to Room 1. Changes switch instantly. Automatic crossing triggers are now implemented; see `AutomaticWallTestGuide.md`. Animated movement remains later.
5. Optional multiplayer check: stop the neutral host, choose **Host PvP**, use **Local PvP > Launch 3 Local Clients**, then start at 4/4. Only the host can press Shift wall; everyone should see the same layout/collision. Free survivors also trigger automatic changes by crossing; use a monster as the walker when isolating this manual-button diagnostic. A survivor or monster standing in the sweep must delay it. End the round while a change is waiting: it cancels. Starting the next round resets A. No second physical computer is needed.

The host control is a temporary testing tool, independent of their character's role/life. It does not assign a wall ability to the monster or add survivor switches. Both layouts preserve the existing route to clues, the fuse, holding spots and exit; puzzle progress does not change when the wall switches. Current room/voice-area boundaries are unchanged.

## Automated checks

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-ShiftingWall.ps1
.\Scripts\Test-Prototype.ps1 -Suite Rooms
.\Scripts\Test-Prototype.ps1 -Suite Run
.\Scripts\Test-Escape.ps1
.\Scripts\Test-CctvStation.ps1
```

Batch builds use a closed project or an isolated validation copy. **Run Shifting Wall Checks** covers 57 state, snapshot, occupancy and full-capsule geometry checks against the real fixed door frame. The four-process wall fixture exercises actual player movement through both gaps, collision with both solid halves, client/lobby denial, occupied client and host queues, cancellation, new round, lobby rejoin and rehost cleanup. The two-process Rooms suite also operates the wall in ordinary neutral Host and uses its current open passage. Silent synthetic audio in regression fixtures does not open a microphone. Filtered results and the local build receipt/hashes are in `Verification/ShiftingWallEvidence.txt`.

Bora reported all supplied tests passed on 2026-10-25, explicitly accepting walls and spectator smoothness. The steps above remain available for repetition. Four-human camping/balance and quantitative hardware/audio quality remain separate from this general functional acceptance.
