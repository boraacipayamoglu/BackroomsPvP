# Future journey departures and spectator rejoining

Live spectator rejoining first shipped in **SPECTATOR-REJOIN-v53**. Original survivors keep their participant identity when returning and immediately follow a living teammate during active play. Survivor departure updates the outcome counts. Monster departure interrupts the round or journey. [Spectator rejoin guide](SpectatorRejoinGuide.md)

The 2026-11-01 policy checkpoint compiled and checked the selected data rules. The [LAN identity foundation](LanIdentityGuide.md) introduced **IDENTITY-v51**. The [journey roster foundation](JourneyRosterGuide.md) followed in **JOURNEY-ROSTER-v52**.

## Selected rules

| Event | Selected future behavior |
| --- | --- |
| A survivor disconnects | Remove them from the active/free survivor count immediately. Their absence does not block the remaining free survivors' escape. Preserve shared floor/puzzle progress. |
| That friend reconnects during the same ongoing journey | Spectator access only; the former playable role is not restored. This supersedes the earlier role-restoration proposal. |
| No free survivors remain after removal | Apply the existing survivor-defeat rule. Prisoners and spectators do not keep a floor active by themselves. |
| The monster disconnects | End the journey as **interrupted, with no winner**. No replacement monster is selected. |
| Everyone disconnects | End the journey. Returning later cannot resume that ended journey. |

Current hosting limitation: the server runs inside the host's game. If that process is lost, authoritative play stops for everyone. Continuing after a host crash would need separately designed server hosting or host/state migration; neither is implemented or selected by these reconnect rules.

## Live round and future rescue

The host admits an original disconnected survivor in spectator mode during an ongoing round. The participant record keeps the original role and the current connection mode separately. The camera follows living survivors, and the host uses active players for gameplay and escape eligibility.

Returning as a spectator is not a new capture/elimination transition. Bora subsequently selected eligibility for future special rescue opportunities: an explicit later rescue may restore play, but reconnection alone does not. Rescue placement/cost/timing/reset details, unrelated late guests, spectator details beyond the view-only baseline, rewards and host recovery still need separate rules. The four-total-participant scope remains.

## Data-only foundation

`FutureJourneyDisconnectPolicy` evaluates trusted server facts after departure: authority availability, monster presence, remaining connections and remaining free survivors. It returns continue, interrupted or monster-win outcomes, rejecting impossible counts. Missing authority or monster ends without a winner; the normal no-free-survivor condition applies while authority and monster remain.

The spectator-eligibility calculation requires an ongoing journey, a verified original participant, no duplicate connection and a free connection seat. It never returns or grants a playable role. An empty, ended or full session cannot be resumed through it. The function performs no authentication, admission, reconnect, avatar, roster, timer, puzzle or network-state mutation.

These functions live in the engine-independent Rules assembly. The host uses the spectator eligibility rule during admission. The one-floor round applies departure through its existing escape and result logic.

## Foundation and integration order

1. The LAN registry maps a saved profile to a participant ID for the host session. The journey roster keeps original roles and current connections separate. Steam account identity remains a future integration.
2. When a survivor leaves, the host drops their active binding and station lease. Existing input, rescue and voice checks release the old connection context. The host evaluates the exit using the reduced survivor count and the existing deadline.
3. When the saved profile returns, the host assigns a spectator seat and blocks round actions. The view opens on a living teammate.
4. The live test guide covers repeated returns, rejected profiles, remaining-survivor outcomes and fresh rounds. The earlier simulated stall before the approval callback remains open. [Spectator rejoin guide](SpectatorRejoinGuide.md)

## Historical policy verification and Editor use

The original policy checkpoint passed 38 policy checks, 86 build flavor checks, nine Rules assembly checks and a 12-phase neutral host/client test. [Policy checkpoint evidence](Verification/JourneyDisconnectPolicyEvidence.txt)

**BackroomsPvP > Checks > Run Future Journey Disconnect Policy Checks** exercises the policy. `Scripts/Test-SpectatorRejoin.ps1` exercises the live feature.

Decision 079 selects LAN prototype identities before Steam and special-rescue eligibility for returning spectators. Decision 081 selects immediate follow of living teammates.

The v52 roster model separated original roles from connection mode and life. The v53 host uses it for live departure and spectator admission. A future journey coordinator must retain the roster across floor transitions and keep its original role assignment.
