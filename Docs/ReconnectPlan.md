# Future journey departures and spectator rejoining

2026-11-01, base `6d7849b`. **Design selected; data-only policy compiled and automatically verified.** This is the earlier policy checkpoint. The subsequent [LAN identity foundation](LanIdentityGuide.md) introduced **IDENTITY-v51**. The subsequent [journey roster foundation](JourneyRosterGuide.md) uses **JOURNEY-ROSTER-v52**, arena **LIGHT-v12**. There is still no live mid-round spectator admission.

## Selected rules

| Event | Selected future behavior |
| --- | --- |
| A survivor disconnects | Remove them from the active/free survivor count immediately. Their absence does not block the remaining free survivors' escape. Preserve shared floor/puzzle progress. |
| That friend reconnects during the same ongoing journey | Spectator access only; the former playable role is not restored. This supersedes the earlier role-restoration proposal. |
| No free survivors remain after removal | Apply the existing survivor-defeat rule. Prisoners and spectators do not keep a floor active by themselves. |
| The monster disconnects | End the journey as **interrupted, with no winner**. No replacement monster is selected. |
| Everyone disconnects | End the journey. Returning later cannot resume that ended journey. |

Current hosting limitation: the server runs inside the host's game. If that process is lost, authoritative play stops for everyone. Continuing after a host crash would need separately designed server hosting or host/state migration; neither is implemented or selected by these reconnect rules.

## Current prototype versus future behavior

The current one-floor prototype still ends its PvP round on **any** disconnect and rejects late joins while a round is running. A later lobby rejoin is a new connection. The LAN identity foundation now maps its saved profile to a remembered server-session participant number, but does not recover a role or admit a returning spectator mid-round. These runtime rules remain unchanged here.

Returning as a spectator is not a new capture/elimination transition. Bora subsequently selected eligibility for future special rescue opportunities: an explicit later rescue may restore play, but reconnection alone does not. Rescue placement/cost/timing/reset details, unrelated late guests, spectator details beyond the view-only baseline, rewards and host recovery still need separate rules. The four-total-participant scope remains.

## Data-only foundation

`FutureJourneyDisconnectPolicy` evaluates trusted server facts after departure: authority availability, monster presence, remaining connections and remaining free survivors. It returns continue, interrupted or monster-win outcomes, rejecting impossible counts. Missing authority or monster ends without a winner; the normal no-free-survivor condition applies while authority and monster remain.

The spectator-eligibility calculation requires an ongoing journey, a verified original participant, no duplicate connection and a free connection seat. It never returns or grants a playable role. An empty, ended or full session cannot be resumed through it. The function performs no authentication, admission, reconnect, avatar, roster, timer, puzzle or network-state mutation.

These functions are in the engine-independent Rules assembly, with no Unity/NGO dependencies. They are **not called by the current runtime**. They capture selected policy for a later integration; they do not change live disconnect handling.

## Implementation order before live rejoining

1. Separate a journey participant's stable identity from the current connection ID. Keep the original roster/role facts separate from active participation and the connected roster. The selected first implementation uses anonymous persisted LAN profile claims and a bounded server-owned session registry. The LAN identity layer and server-owned original roster/connection-mode model are implemented. The current coordinator records accepted original members separately from live lobby connections, but gameplay permissions, outcome integration and live spectator admission are next. These claims are not account verification. Steam identity/admission integration remains unimplemented.
2. On survivor departure, cancel old input, rescue holds, station leases and voice contexts; remove active participation; then evaluate the remaining roster, no-free defeat and exit eligibility without resetting floor progress. Apply an accepted outcome once.
3. Admit a verified returning participant in spectator mode only. Keep gameplay input, puzzle interaction, rescue, attack and station access disabled. Reuse the existing view-only spectator controls as the starting proposal; do not restore an active avatar through reconnection.
4. Exercise survivor/monster/host loss, last-free and already-at-exit departures, duplicate/unverified returns, old requests, full/ended sessions and repeated reconnects. Investigate the known intermittent simulated join stall before claiming reliable recovery. Pure policy checks do not prove a network connection can recover.

## Historical policy verification and Editor use

**38 policy checks**, development/release **86 flavor checks** and **nine Rules assembly checks** pass. Compiled comparisons preserve **132 existing types and 1,120 existing method bodies**; only the two future policy types are added, and the current runtime does not call them. The existing neutral host/client solve/finish/restart/rejoin test passes **12 phases**, with both processes exiting 0. This is not a live spectator reconnect test. Evidence is saved in [Verification/JourneyDisconnectPolicyEvidence.txt](Verification/JourneyDisconnectPolicyEvidence.txt). No Inspector setup, scene change, additional puzzle, floor or manual acceptance gate is required for this data-only step.

After compilation, **BackroomsPvP > Run Future Journey Disconnect Policy Checks** exercises the selected outcomes and spectator eligibility. These are policy checks, not a live spectator reconnect test. A live test guide will follow when identity and admission integration exist.

The validation copy matches **598 source/script files**. Both refreshed Windows handoffs match **378 schema-3 input hashes and both gameplay DLL hashes**. The current runtime source, whole scene, packages, project settings, materials, map and prefabs remain unchanged.


Decision 079 selects LAN prototype identities before Steam and special-rescue eligibility for returning spectators. The historical verification below applies to the earlier data-only policy checkpoint; consult the identity guide and current checkpoint for the newer runtime change.

The roster model now separates original roles from connection mode and life. It is captured atomically at the current one-floor round boundary and closed on result/despawn. A future persistent journey coordinator must retain it across floors rather than reaccepting/rerolling membership on floor changes. No floor loader or mid-round admission is added in decision 080.
