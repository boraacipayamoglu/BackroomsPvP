# Join and rehost evidence

Current room **SERVICE-LOOP-v41**, original arena **LIGHT-v11**. This is test tooling; no new Unity setup, build, player action, retry or timing change is needed.

`Test-CctvLifecycle.ps1` and its wrappers now save **join-evidence.json** beside their raw logs on success and failure, after the fixture's existing process cleanup. It contains the coordinator's original outcome/error, final command, acknowledged/missing process slots, selected connection/disconnection/driver/failure events with raw log line numbers, simulation summaries and log hashes. The evidence folder is printed on success; a failure also prints the diagnostic path. A report-writing failure warns without replacing the original test failure.

## Repeat or inspect

1. From the project root, run the existing development check when needed:

   ```powershell
   .\Scripts\Test-Rehost.ps1 -Cycles 5 -NetworkConditions
   ```

2. Open **join-evidence.json** in the printed `TestResults/RehostSoak...` folder. Keep the raw `peer-*.log`, barriers and results alongside it. These generated files remain ignored by Git.
3. To inspect an older saved run without starting Unity or changing its files:

   ```powershell
   $report = .\Scripts\Read-LifecycleEvidence.ps1 -EvidenceFolder 'C:\path\to\saved\run'
   $report | ConvertTo-Json -Depth 10
   ```

   Optional `-OutputPath 'C:\path\to\snapshot.json'` writes a report explicitly. Default inspection only reads. The tool expects a stopped/completed fixture; live logs can change during a snapshot.

Process slots 0–3 identify fixture windows; NGO client IDs change after rejoin. `lastConnection` is historical, not a claim that a player is currently admitted. An acknowledgement can require all four participants, so missing barriers alone cannot identify which connection failed. Later disconnects may be cleanup. `RunnerPassRecorded` preserves a recorded runner result; it does not independently certify gameplay acceptance. Failure evidence takes priority over a pass marker; incomplete evidence stays incomplete.

## Verification and remaining issue

35 parser/runner checks pass in both PowerShell 7 and Windows PowerShell 5.1. They include empty/missing/malformed evidence, exact 64-bit IDs, JSON arrays/hashes, preservation of coordinator errors, fixture cleanup and a deliberately unavailable report destination. Runner failure-path checks use mocked processes; they launch no executable. A separate real four-player simulated rehost passed nine commands with four exits 0 and produced the report automatically.

The preserved earlier CCTV simulated timeout remains **unconfirmed/unfixed**. Its report records `42|join-all`, four timeout observations, and host connection events for clients 5 and 7, followed by client 6 disconnecting without a host-side connected event in that attempt. This is an observation, not proof of an approval/transport/spawn cause. Passing repeats do not explain it. See [JoinDiagnosticsEvidence.txt](Verification/JoinDiagnosticsEvidence.txt).

No gameplay or compiled client change was made for this tool. No additional manual check is required; the fresh physical voice-listening check remains pending independently.

## Optional stage trace

Use `Test-Rehost.ps1 -SessionTrace` to add development-only start/approval/pending/scene/readiness records. The additive `sessionEvents` field in each peer report carries parsed fields and raw source lines; older/no-trace runs have an empty array. [SessionTraceGuide.md](SessionTraceGuide.md) explains local counters, opt-in flags, release exclusion and evidence limits. Current parser/runner coverage is 44 cases on both shells; the earlier 35-case result above remains dated evidence.


2026-11-01 observation: the source-contract simulator run also timed out at `39|join-all` after source cleanup passed. Host had three ready peers; peer 3 remained listening/not connected without a scene sync. The unchanged repeat and separate delayed round run passed. Root cause remains unconfirmed/unfixed; [current evidence](Verification/PuzzleSourceEvidence.txt) retains the failed runner, peer hashes and snapshot. No retry, timeout or transport policy was changed.
