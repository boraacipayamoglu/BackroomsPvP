# LAN participant identity foundation

The later [journey roster checkpoint](JourneyRosterGuide.md) uses **JOURNEY-ROSTER-v52**. The saved profile format and connection payload framing below are retained; the original IDENTITY-v51 verification describes its earlier checkpoint.

2026-11-01. Room capability **IDENTITY-v51**; technical arena **LIGHT-v12**. Implemented, compiled and automatically verified. This step does not activate mid-round spectator rejoining.

## Current behavior

Each local profile saves a random public prototype ID on disk. Room connection approval sends that claim together with the exact protocol capability. The host assigns its own participant number, separate from NGO's connection ID. Leaving releases the active connection while retaining its participant mapping until the host stops. Returning with the same profile during the same hosting session resolves to the same participant number. Starting a new host session clears the mapping.

These are anonymous LAN claims, not verified accounts. Copying someone's profile can impersonate their claim; do not use this as Steam authentication. No names, microphone data or credentials are stored in the ID file, and the raw ID is not printed in normal UI/logs. Steam identity remains a later task.

The host accepts at most four active profiles and remembers at most 64 distinct profiles in one hosting session. A duplicate active profile is rejected without taking a spawn slot or allocating another participant. An unknown profile beyond the history limit is rejected; known profiles can still return when a connection seat is free. Rehosting clears that history. Invalid/old payloads, active-round joins and full sessions remain rejected.

The room still ends its PvP round on any disconnect. Lobby rejoining does not restore a playable role, resume a journey or admit a spectator into an active round. The roster/results/gameplay still use their existing connection IDs; integrating participant identities into those systems is next.

## Unity Editor and local windows

1. Allow Unity to compile, then choose **BackroomsPvP > Open Room Greybox**.
2. Before hosting/joining, the connection panel offers **LAN profile**: Default or Local 1–3. Keep the same selection when reconnecting. One Editor host and one standalone client can both use Default; host/client files are separate for this LAN prototype.
3. Use the existing **three local clients** Editor launcher for four-player tests. It assigns Local 1, 2 and 3 automatically and shares the host's profile directory. Rebuild those local clients when Unity reports that their receipt is stale.
4. If opening several clients yourself on one PC, select different local profiles before joining. Two active clients with the same saved profile are rejected. Separate PCs normally each use Default.

Default files are in Unity's `Application.persistentDataPath/LanPrototypeProfiles`, named `host.id`, `client.id`, or `host-1.id` / `client-1.id` etc. IDs contain 32 hexadecimal characters. Host and client identities are intentionally separate local test profiles; these files are not journey saves. Corrupt nonempty files are not silently replaced. Close the affected game first; choose another profile or remove only the affected prototype `.id` file to create a new identity. A new identity cannot claim the previous one.

Explicit launch overrides: `-lanProfile 0..3` and `-lanProfileDirectory "absolute path"`. Development fixtures isolate their files under their result folder. Invalid configuration or inaccessible/corrupt files fail locally before starting a room connection. No Inspector or scene edits are required.

## Verification

**BackroomsPvP > Run LAN Identity Checks** checks payload parsing, registry limits/atomicity, stale disconnects, saved local profiles and invalid data. `Scripts/Test-ParticipantIdentity.ps1` coordinates four actual clients, duplicate denial, in-process reconnect, an offline client process termination/relaunch and host restart. Its network simulation switch uses the existing verified transport preset. Results and logs remain in TestResults.

This uses NGO's official [connection approval and ConnectionData payload API](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/basics/connection-approval.html), checked against the installed 2.13.3 documentation. Neither this API nor the anonymous claim authenticates a Steam account.

**116 identity checks**, **86 build-flavor checks**, **nine Rules boundary checks**, normal/simulated **28-command identity runs**, **30-command round lifecycle**, **63-command CCTV station**, two-peer solve/exit and arena voice, old-version rejection/current admission, three release/development pairings and **four Editor cycles / 108 assertions** pass. The final selected game processes have **20 normal exits 0**; two intentional offline client kills/relaunches are separately recorded. Both refreshed Windows handoffs match the source receipt and both gameplay DLL hashes. [Evidence](Verification/LanIdentityEvidence.txt). The earlier intermittent simulated join stall remains unresolved; a passing identity test alone does not establish reliable crash recovery. Physical voice, appearance/balance and standalone 1440p/120 FPS acceptance are separate.

Source validation matches 611 files and 388 schema-3 input hashes. Scene geometry and serialized bindings are unchanged. No Mac build or new manual gate.
