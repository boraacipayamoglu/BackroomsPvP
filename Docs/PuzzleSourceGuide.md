# Read-only puzzle progress source

2026-11-01, base `218ec3c`. **Implemented, compiled and automatically verified.** Room **PUZZLE-SOURCE-v50**, technical arena **LIGHT-v12**. The current floor still has one code puzzle and one exit.

## Selected completion rule

Bora selected permanent completion for the future three-puzzle floor: completed puzzles and their gates stay completed for the rest of that floor, including capture/elimination of teammates. Unfinished simultaneous actions may reset when interrupted. This does not preserve solved state across a new floor or an explicit new round. New puzzle mechanics and gates remain deferred. See decision 076.

The current code terminal already stores completion independently of player life. The source contract exposes a completion fact, not temporary switch power or a held action. A future producer must preserve accepted completion until the applicable explicit reset; the interface does not itself implement future latched completion, gate state or a multi-puzzle result.

## Current boundary

`IPuzzleProgressSource` exposes only `IsSolved` and the existing solved-state notification. The code terminal implements it using its existing replicated puzzle value and event. There is no new state owner, setter, completion RPC, generic event bus, adapter GameObject or Rules assembly dependency.

The authored slot's source reference is typed as `NetworkBehaviour`; its saved object reference remains the same terminal. The current capability still requires one `symbol-code` slot, a source implementing the contract, and the known code-terminal producer. Other network behaviours, additional entries and unapproved puzzle kinds cannot activate future content. Existing terminal fields remain validated compatibility aliases for current code entry/reset/result metadata.

The coordinator caches the accepted behaviour, progress publisher, inventory and ID. Network lifetime, manager, ownership and current bindings are validated before reading the interface. A notification's boolean is a reread hint; it cannot award or remove completion. Cleanup detaches the cached publisher even when the public slot points elsewhere. The exit, clock and outcome consumers retain their existing readiness path and same-event clock timing.

## Editor use

1. Exit Play, allow compilation and open **BackroomsPvP > Open Room Greybox**. Existing source references are already saved; no Inspector assignment or new GameObject is required.
2. **BackroomsPvP > Checks > Run Puzzle Slot Checks** validates the read-only contract and supported producer, including rejection of the unrelated test panel. Existing one-puzzle solo Host and four-player Host PvP controls are unchanged.
3. Optional automated repeat: build the current Windows room player, then run the commands below one at a time from the project root. They use local clients, clean up their own processes and do not enable a microphone.

```powershell
.\Scripts\Test-FloorProgress.ps1 -Port 8370
.\Scripts\Test-FloorProgress.ps1 -Port 8371 -NetworkConditions
```

## Verification status

Development/release builds compile with **23 slot checks**, **355 progress policy/binding checks** and **86 flavor checks**, plus the existing gates. The expanded four-peer source fixture has **44 commands**: seven atomic invalid-start guards, real host/client code solving, false/true notification hints, wrong-source closure/restoration, exactly one subscription, cached-publisher cleanup after a wrong public source, reset, rejoin and rehost.

Final normal and verified delayed/lossy source runs each pass **44 commands**, including cached-publisher cleanup and clean rehost. The 30-command delayed round suite, 35-command actual 120-second escape suite, 63-command CCTV station suite, neutral restart/rejoin, old49 rejection/current50 admission, three limited mixed-flavor joins and legacy arena voice pass. **24 selected successful normal game processes exit 0**; the initial failed run and deliberately terminated compatibility fixtures are excluded. The isolated Editor completes **four cycles / 108 assertions / exit 0**, retaining the same **three known Unity Search errors** separately. Final evidence is recorded in [Verification/PuzzleSourceEvidence.txt](Verification/PuzzleSourceEvidence.txt). Existing human appearance/navigation/chase/rescue balance, physical listening and 1440p/120 FPS checks remain pending independently. No new manual gate is introduced by this refactor.

An initial simulated source run timed out at `39|join-all` after the source assertions and all four cached-publisher cleanup checks passed. One peer remained before admission; the host had three ready players. The unchanged repeat and separate delayed round run passed. This remains an unresolved intermittent join issue, consistent with the earlier documented category; its cause is not established or fixed by this refactor. No retry/timeout/transport policy was changed. The failed logs and diagnostic snapshot are retained in the evidence.

The validation copy matches **594 source/script files**. Both refreshed Windows handoffs match **376 schema-3 input hashes and both gameplay DLL hashes**. Compiled declarations retain **4 NetworkBehaviours / 14 NetworkVariables / 10 RPCs**. The entire scene and all **2,115 blocks are byte-identical** to the previous checkpoint. Geometry, signs/cameras, source object references, materials, map, prefabs, Rules source, packages and project settings are unchanged.
