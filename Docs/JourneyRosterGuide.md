# Journey roster foundation

This guide records the v52 roster checkpoint. The playable roster now spans two floors in the optional journey test. [Journey test guide](JourneyTestGuide.md)

2026-11-01. Room capability **JOURNEY-ROSTER-v52**, arena **LIGHT-v12**. Implemented, compiled and automatically verified. This checkpoint adds server-owned participant records, not live mid-round spectator admission.

## What is separated

`JourneyRoster` owns exactly four original participant IDs and one original monster assignment. Each member also has a current connection binding and a connection mode. Original IDs and roles stay fixed within that roster. Returned member values are immutable snapshots; callers cannot rewrite the model through an array or returned member.

| Fact | Meaning |
| --- | --- |
| Participant ID | Host-session identity assigned to the saved LAN profile; independent of NGO's connection ID |
| Original role | Survivor or monster when the journey was accepted |
| RoundPlayer mode | An original participant's connection; does not grant gameplay access or imply that they are free/alive |
| Disconnected mode | No current connection; original identity and role remain recorded |
| RejoinedSpectator mode | Future model transition for a returning original survivor; never automatically restores playable access |
| Life state | Existing healthy/injured/imprisoned/eliminated state, kept outside this connection model |

`BoundCount` counts connection bindings, including a bound prisoner or eliminated player. It must never be used as the free-survivor count. Future gameplay permissions must check participation mode **and** life state. Special rescue may promote a returning spectator only after its rules are designed; this model has no promotion/heal/rescue operation.

## Current runtime

Before starting PvP, the server prepares the original roster from the approved identity registry and chosen monster. A missing, invalid or duplicate identity mapping blocks start before any world reset. Only a successful reset commits the candidate roster. Injury, capture, rescue and elimination do not rewrite original membership or connection mode.

An accepted round result records the departed connection if applicable, then closes the roster. Its last bindings and original facts remain available as a frozen server snapshot. Lobby joins cannot resume or rewrite that closed roster. A new round accepts a new roster, while despawn/rehost closes and clears the previous one. No roster details are replicated to the normal PvP UI; existing lobby/result snapshots remain unchanged.

At the v52 checkpoint, every disconnect ended the round and the host admitted players through the lobby. The v52 verification exercised spectator rebinding through data checks. The model does not authenticate LAN accounts, compute free-survivor counts, decide wins, clean up input/voice/station leases, or load floors. Its owner must close it on journey termination before admitting any return.

In today's one-floor prototype, a new round is the fresh journey boundary. Later floor transitions must retain the journey roster and monster assignment in a persistent coordinator; they must not use this round-start factory to reroll roles. `RoomTestRun` remains the current adapter while that ownership is extracted. No multi-floor persistence/loader is implemented here.

## Unity Editor and repeatable checks

1. Let Unity compile. No Inspector or scene edits are required.
2. **BackroomsPvP > Checks > Run Journey Roster Checks** exercises construction, immutable original facts, independent connection IDs, future spectator-only binding, stale/duplicate rejection and closed snapshots.
3. Continue using **BackroomsPvP > Open Room Greybox** and the existing local-client launcher. Matching v52 Windows clients/receipts are required; the launcher identifies stale builds.
4. For the automated four-process check, run `Scripts/Test-JourneyRoster.ps1`; add `-NetworkConditions` for the existing verified simulation preset. Evidence stays in TestResults. It checks missing-mapping atomicity, actual capture/rescue/elimination, survivor/monster departures, lobby rejoin retention, new rounds and rehosting.

**138 roster checks**, **116 identity checks**, **nine Rules boundary checks** and **86 development/release checks** pass. Normal/simulated **47-command roster runs**, **28-command identity** and **30-command round lifecycle** regressions, neutral solve/exit/restart, old-v51 rejection/current-v52 admission, three release/development pairings, arena synthetic voice and **four Editor cycles / 108 assertions** pass. The selected game processes have **20 normal exits 0**, with the identity test's intentional offline process restart recorded separately. [Full evidence](Verification/JourneyRosterEvidence.txt). The earlier intermittent pre-approval simulated join stall remains unresolved; passing data checks or an unchanged repeat do not establish reliable crash recovery. Physical voice, visual/balance and standalone 1440p/120 FPS acceptance remain separate.

Both refreshed Windows handoffs match 620 source/script files, 394 schema-3 input hashes and both gameplay DLL hashes. Network declarations remain four NetworkBehaviours / 14 NetworkVariables / 10 RPCs. Compiled release has no call to spectator rebinding. No scene changes or Mac build.
