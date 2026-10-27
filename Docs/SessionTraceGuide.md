# Opt-in connection-stage trace

Room **COMM-DEFINITION-v37** and original arena **LIGHT-v11** are unchanged. This adds development diagnostics to the existing session path. It does not change approval rules, retries, timeout settings, transport settings or gameplay. No new Unity Inspector setup or manual acceptance check is required.

## Repeat a traced rehost check

1. Use the matching Windows room development build and open PowerShell at the project root. The usual Editor/local-client workflow remains available for gameplay.
2. Run:

   ```powershell
   .\Scripts\Test-Rehost.ps1 -Cycles 5 -NetworkConditions -SessionTrace
   ```

   Leave out `-NetworkConditions` for the normal LAN repeat. `-SessionTrace` is optional and defaults to off. The common lifecycle runner and `Test-Lobby.ps1` accept the same switch.
3. Open the printed **join-evidence.json**. Each peer has a `sessionEvents` array with source log line numbers and parsed event/state fields. The original `peer-*.log` remains the source. [JoinDiagnosticsGuide.md](JoinDiagnosticsGuide.md) explains offline inspection and result boundaries.

The flag adds `-lanTrace` to these test processes. Ordinary play does not enable it. Nondevelopment builds compile out the fields, methods and call sites; supplying the flag to a release player has no effect. The trace is not a new player-facing network menu.

## What it records

- Start attempt, skipped validation/start result, approval request/accept/reject, connected/disconnected and transport failure notifications.
- Scene-manager binding/release and NGO scene synchronization events, including the client ID and event type.
- Snapshots of pending connection/approval state, connected IDs, spawned player-object IDs, admission/ready counts and room-run/lobby readiness. Snapshots are sampled every half-second when changed, with a five-second heartbeat when stable.
- A per-instance event sequence, local start-attempt counter and process uptime. These are local diagnostic ordering fields, not shared session identity or synchronized clocks.

IDs remain exact strings. Start/observer events use the maximum ulong value as an absent participant ID. Disconnect details are bounded and escaped onto one log line; the report decodes them. The trace does not read/record transport payloads or microphone samples, invoke scene loads, mutate approval responses or grant permissions.

A server can have a player object before that peer finishes scene synchronization and enters the ready roster. Treat those as distinct observed stages. Pending states are read from the installed NGO API; a sampled state alone does not identify why progress stopped. Failed observation disables further trace output rather than throwing into connection callbacks. Scene subscriptions are removed when replaced or the session component is destroyed.

The trace adds logging overhead. Use ordinary runs for performance measurements. A successful trace run is evidence of that run, not a fix for the preserved intermittent rejoin timeout. Compilation, normal/simulated repeats, release exclusion, parser checks and Editor cleanup are recorded in [SessionTraceEvidence.txt](Verification/SessionTraceEvidence.txt). Physical voice listening and the 1440p/120 FPS target remain separate.
