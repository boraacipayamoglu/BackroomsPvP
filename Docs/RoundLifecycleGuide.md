# Round lifecycle foundation

Current room protocol: **COMM-DEFINITION-v37**; original arena: **LIGHT-v11**. Existing scene/prefab references and the player RPC payloads are preserved. This slice changes internal ownership and adds a result snapshot; the current one-floor gameplay rules stay the same. No Editor setup or new manual checklist is required.

| Boundary | Responsibility |
| --- | --- |
| `RoundLifecycleRules` | Pure start/stop/neutral transition decisions, roster validation, duplicate rejection and generation arithmetic |
| `RoomResetPlan` | Capture and validate all connected players and authored spawn positions before applying any player reset; apply the prepared plan once |
| `RoomRoundLifecycle` | Server commit, transition guard, result publication and ordered world reset through the existing feature adapters |
| `RoundResult` | Read-only value snapshot of the accepted result, separate from the mutable lobby roster |
| Existing `RoomTestRun` / feature partials | NGO adapter, scene composition, accepted outcome evaluation and existing local presentation |

## Reset and end contract

Reset validates the spawned terminal/panel, exit binding, session/manager, authored spawn set and every spawned player/owner before changing players. It captures positions once. It then resets life and moves players before closing the exit and restoring world devices/walls. The existing reset order and generation changes are retained. This is synchronous preflight and ordered application, not a rollback transaction or a floor-loading system.

During reset/result callbacks, a server-local guard closes gameplay and prevents a reentrant start/end. A stopped round cannot accept a second result. Neutral completion/restart still advances its stamp by one; PvP start/end advances it by two, with the existing uint wrap behavior. Complete original roster, server processing order and strict timeout/equality rules stay in the existing outcome evaluator.

`LastResult` stores the original four connection IDs and assigned monster, accepted reason/departure, round number, active run stamp, puzzle identity and prototype protocol/content identity. Assigned roles are derived from this frozen original roster. It is captured **before** returning to the lobby and removing a departed player. Later joins, lobby edits or a new running round cannot rewrite it. A new accepted result replaces it; a new hosted session clears it. An unavailable terminal at host-end is recorded explicitly as puzzle ID -1.

The API returns a value copy with no public setters. The NetworkVariable remains server-written. The snapshot is atomic within its own variable; it does not make the lobby, stamp and all feature variables atomic together. Consumers must match its round/stamp before using it. Current gameplay permissions and victory evaluation continue to use the existing authoritative state, not a possibly older result snapshot. No statistics persistence, Steam identity, journey/floor transition, recovery or reward is implemented.

## Repeatable checks

```powershell
.\Scripts\Test-RoundLifecycle.ps1
.\Scripts\Test-RoundLifecycle.ps1 -NetworkConditions -Port 8101
```

Before the extraction, a 30-command four-process baseline recorded fresh lobby, invalid-reset atomicity, repeated start/end rejection, client denial, disconnect/rejoin context and rehost. The final fixture also verifies the original result identity/roles survive rejoin, the last result persists through a new round, and a result callback cannot commit another end/start. Unit checks cover each reason/monster assignment, invalid contexts, generation wrap and serialization. Existing Run/Capture/Escape/Finale/Station/Wall/Input/Spawn regressions cover feature resets and stale actions. Actual selected results and limits are in [verification](Verification/RoundLifecycleEvidence.txt).

Official NGO 2.13 documentation: [custom and nested serialization](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/serialization/inetworkserializable.html). The result uses the same INetworkSerializable pattern as existing state snapshots.
