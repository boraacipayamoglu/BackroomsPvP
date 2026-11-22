# Continuous input ordering

Current protocols: **SERVICE-LOOP-v41** for rooms and **LIGHT-v11** for the original arena. Use matching clients; earlier versions cannot join. The room launcher uses the existing build receipt. No Inspector setup or Mac build is needed.

## What changed

Each player numbers its continuous movement/aim/rescue/repair packets. The server validates sender ownership, current run/life state and finite input before considering that number. Only a newer valid number can update movement, aim, held interaction or the last-input time. Duplicate/older packets cannot restart a canceled rescue/repair or keep input alive. The 250 ms input timeout remains.

The number continues across round/life changes while the same network player object exists. A new spawn gets a new sequence stream. Comparison permits uint wraparound and rejects the ambiguous half-range jump. Existing run/life guards still reject actions from the wrong gameplay context.

This addresses order relative to already accepted input. It does not add a maximum packet age, acknowledgement-based prediction, attack rewind or guaranteed delivery. Loss of a stop packet still relies on subsequent fresh input or the existing timeout. The approved movement speed, attack, rescue and other gameplay settings are unchanged.

## Repeat automated verification

1. Choose **BackroomsPvP > Checks > Run Input Sequence Checks** in Unity to run deterministic serial/wrap checks.
2. For the network fixture, use the matching Windows room build. From the project directory, run the commands below sequentially. `-PlayerPath` can target a separate validated build.
3. Read the reported evidence folders under `TestResults/InputOrdering` and `TestResults/InputOrdering-NetworkConditions`. Each run uses four actual local processes and unique file barriers. The fixture never enables a microphone.

```powershell
.\Scripts\Test-InputOrdering.ps1
.\Scripts\Test-InputOrdering.ps1 -NetworkConditions -Port 8071
```

The 46-command fixture sends deliberately older/duplicate packets through the real owner RPC after a newer stop, then verifies unchanged authoritative movement, aim, held target and last-input time. Malformed higher-sequence packets and wrong run/life contexts must not prevent a valid lower-sequence packet from being accepted. Normal owned movement must resume afterward.

It also starts a real held rescue, sends a newer release and repeatedly replays the old hold for longer than the two-second rescue duration. The prisoner must stay imprisoned until a fresh ordinary rescue is performed. Capture/elimination, another round, client rejoin and full host stop/rehost follow. The ordering checks repeat after the lifecycle changes. Related regression suites cover repair and the original arena.

## Optional Editor check

The packet cases above are automated; no new manual acceptance checklist is required for this fix. To check normal controls while doing another playtest:

1. Open **BackroomsPvP > Open Room Greybox**, enter Play mode and click ordinary **Host**.
2. Click the world, walk/stop/turn and toggle the flashlight with F.
3. For a PvP check, use **Host PvP** and **Launch 3 Local Clients** as described in [LocalPvpTestGuide.md](LocalPvpTestGuide.md). Use normal held rescue/repair controls during the round.

Previous deferred human checks remain listed in [Checklist.md](Checklist.md). Implementation and actual selected-run evidence are recorded in [Progress.md](Progress.md) and [Verification/InputOrderingEvidence.txt](Verification/InputOrderingEvidence.txt).

References checked 2026-10-26: [NGO 2.13 reliability](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/message-system/reliability.html) and [serial-number arithmetic](https://www.rfc-editor.org/rfc/rfc1982.html). The half-range ambiguity is explicitly rejected by this implementation.
