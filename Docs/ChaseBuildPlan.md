# Chase Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the chase that Bora chose in decision 097: a 4.8 m/s monster, a survivor sprint, a monster lunge and footsteps, in four slices that Bora can try one at a time on the Mac.

**Architecture:** The rules are engine-free types in the `BackroomsPvP.Rules` assembly, tuned by one `ChaseSettings` asset that `RoomTestRun` references. The host applies them in `LanPlayer.FixedUpdate` and in the attack code. Clients send only that **Shift** is held and that a lunge was requested. A new Editor coordinator runs the four-process chase test from the Editor, so it runs on the Mac and on Windows.

**Tech Stack:** Unity 6000.6.6f1, C#, Netcode for GameObjects 2.13.3, Input System, IMGUI for the HUD, procedural `AudioClip`s.

**Spec:** [Chase plan](ChasePlan.md) · [Decision 097](Decisions.md)

## Global Constraints

- Every number below comes from `ChaseTuning`. Defaults: survivor walk 4, monster walk 4.8, backward factor 0.6, sprint 5.5 m/s, stamina 3 s, refill 12 s, refill delay 1 s, restart after empty 1 s, injury stop 2 s, lunge warning 0.3 s, dash 0.4 s at 9 m/s, miss stop 1.5 s, lunge cooldown 8 s, footsteps 12 m, sprint footsteps 18 m, stride 1.6 m.
- The host decides speed, stamina, the dash and every hit. Clients never send a speed, a stamina value or a position.
- Injury still does not slow a survivor and does not change stamina (decision 018).
- The electrical defense halves every monster speed, including the dash. Survivors are never slowed by it.
- Continuous input stays sequenced through `InputSequenceGate`. Every new RPC follows the owner pattern: `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]`, re-check `rpcParams.Receive.SenderClientId == OwnerClientId`, then `AcceptPlayerInput(stamp, epoch)`.
- A round does not start when the chase settings are missing or invalid (the same fail-closed rule as the map sheets).
- Bump `LanSession.RoomProtocol` once per slice: `BackroomsPvP-LAN-CHASE-SPEED-v68`, `-SPRINT-v69`, `-LUNGE-v70`, `-FOOTSTEPS-v71`. Update every doc that names the current build.
- No new packages. No sound files: clips are generated in code, so they don't change the build receipt.
- Commit or push only when Bora asks. Each task ends with a checkpoint where Claude shows the result and asks.
- On the Mac, close Unity before each batch command. `UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`. Every `Scripts/*.ps1` run is recorded as *pending on Windows*.
- Docs follow the style in `CLAUDE.md`: short present-tense sentences, bold UI labels and keys, evidence in `Docs/Verification/ChaseEvidence.txt`.

## Review Focus

1. **Stamina runs out while Shift is held.** The survivor drops to walking and cannot sprint again until 1 s of stamina has returned, even if Shift stays held. Pinned in Task 1 (`exhausted-latch`) and Task 4 (`chase-sprint`).
2. **A client stops sending input mid-sprint** (alt-tab, freeze). After the 0.25 s input timeout the server stops the sprint too, and stamina refills. Pinned in Task 4 (`chase-sprint-timeout`).
3. **A lunge into a wall, a door or the slowing zone.** Walls stop the dash and count as a miss. Inside an active zone the dash is half as fast. Pinned in Task 5 (`chase-lunge-wall`, `chase-defense`).
4. **A round ends or the next floor starts mid-lunge or mid-stop.** The new round starts with a ready lunge, no stop and full stamina. Pinned in Task 1 (`reset`) and Task 5 (`chase-lunge-reset`).
5. **A survivor uses the CCTV station or is imprisoned while holding Shift.** Stamina does not drain while the survivor cannot move. Pinned in Task 1 (`no-drain-when-still`) and Task 4 (`chase-sprint`).

---

### Task 1: Chase rules, settings asset and rule checks

No gameplay change yet. This task adds the rules, the saved numbers and the checks that the room build runs.

**Files:**
- Create: `Assets/BackroomsPvP/Rules/ChaseTuning.cs`, `ChaseRules.cs`, `ChaseStamina.cs`, `ChaseLunge.cs`
- Create: `Assets/BackroomsPvP/Runtime/ChaseSettings.cs`
- Create: `Assets/BackroomsPvP/Editor/ChaseAssets.cs`, `ChaseChecks.cs`, `ChaseSimulation.cs`
- Modify: `Assets/BackroomsPvP/Runtime/RoomTestRun.cs` (field), `RoomRoundLifecycle.cs` (reset guard), `Assets/BackroomsPvP/Editor/RoomPrototypeBuilder.cs` (run the checks)
- Generated: `Assets/BackroomsPvP/Settings/ChaseSettings.asset`, the scene reference

**Interfaces:**
- Produces:
  - `[Serializable] public sealed class ChaseTuning` with public float fields named as in Global Constraints (`SurvivorWalk`, `MonsterWalk`, `BackwardFactor`, `SprintSpeed`, `StaminaSeconds`, `StaminaRefillSeconds`, `StaminaRefillDelay`, `StaminaRestartSeconds`, `InjuryStopSeconds`, `LungeWarningSeconds`, `LungeDashSeconds`, `LungeDashSpeed`, `LungeMissStopSeconds`, `LungeCooldownSeconds`, `FootstepRange`, `SprintFootstepRange`, `FootstepStride`), `public static ChaseTuning Default()`, `public bool IsValid(out string problem)`.
  - `public static class ChaseRules { public static float MoveSpeed(ChaseTuning t, bool monster, float forwardAxis, bool sprinting); }`. Returns the speed before the defense multiplier. `forwardAxis < 0` multiplies by `BackwardFactor`. `sprinting` only counts for survivors.
  - `public struct ChaseStamina { public float Seconds; public float SinceSprint; public bool Exhausted; public static ChaseStamina Full(ChaseTuning t); public bool Step(ChaseTuning t, bool wantsSprint, float dt); public float Fraction(ChaseTuning t); }`. `Step` returns whether the survivor sprints this step. The caller passes `wantsSprint` only when Shift is held, the survivor is free, can move and moves forward.
  - `public enum LungePhase : byte { Ready, Warning, Dash, Recover }` and `public struct ChaseLunge { public LungePhase Phase; public double PhaseEndsAt, ReadyAt; public bool TryStart(ChaseTuning t, double now); public void Advance(ChaseTuning t, double now); public void EndWithHit(ChaseTuning t, double now); public void EndWithMiss(ChaseTuning t, double now); public bool Moving { get; } public bool Stopped(double now); public static ChaseLunge Fresh(); }`. `Advance` moves Warning to Dash and Dash to a miss when their time ends, and Recover to Ready. Cooldown counts from the end of the lunge. A warning of 0 goes straight to Dash.
  - `public sealed class ChaseSettings : ScriptableObject { public ChaseTuning Tuning; public bool IsValid { get; } }`
  - `public static class ChaseAssets { public static void Apply(); public static void Ensure(); public static void CheckWiring(); }`. `Apply` opens Room Greybox outside Play mode, runs `Ensure`, then `CheckWiring`.
  - On `RoomTestRun`: `public ChaseSettings Chase;` and `public bool HasChaseSettings`.
  - `public static class ChaseSimulation { public static (double seconds, double metres)? Chase(ChaseTuning t, double lead, bool sprint, bool lunge, double startStamina, double initialStop); }`

- [ ] **Step 1: Write the failing checks** in `ChaseChecks.Run()`, menu **BackroomsPvP > Checks > Run Chase Checks**, logging `[BPVP-CHASE-CHECKS] PASS checks=N` with the simulated numbers. Follow `DefenseChecks`:

```csharp
var t = ChaseTuning.Default();
Check(t.IsValid(out _), "default tuning valid");
Check(ChaseRules.MoveSpeed(t,false,1,false)==4f && ChaseRules.MoveSpeed(t,true,1,false)==4.8f, "walk speeds");
Check(Mathf.Approximately(ChaseRules.MoveSpeed(t,false,-1,false),2.4f) && Mathf.Approximately(ChaseRules.MoveSpeed(t,true,-0.5f,false),2.88f), "backward 60% incl. diagonal");
Check(ChaseRules.MoveSpeed(t,false,1,true)==5.5f && ChaseRules.MoveSpeed(t,true,1,true)==4.8f, "only survivors sprint");
Check(ChaseRules.MoveSpeed(t,false,0,false)==4f, "pure strafe is full speed");
// stamina: 3 s of sprint at 50 Hz, then exhausted-latch
var s=ChaseStamina.Full(t); int steps=0; while(s.Step(t,true,0.02f)) steps++;
Check(steps==150, "three seconds of sprint");
Check(!s.Step(t,true,0.02f) && s.Exhausted, "exhausted-latch: empty bar refuses Shift");
// refill: nothing for 1 s, then full in 12 s; sprint allowed again only after 1 s of stamina
// no-drain-when-still: Step(t,false,…) never lowers Seconds
// reset: Full() and ChaseLunge.Fresh() are ready at time 0
// lunge: TryStart at 10 -> Warning until 10.3 -> Dash until 10.7 -> miss: Recover until 12.2, ReadyAt 18.7; hit at 10.5: Ready, ReadyAt 18.5; TryStart refused before ReadyAt and while not Ready
// invalid tuning: NaN, negative, zero dash, BackwardFactor > 1 and SprintSpeed <= SurvivorWalk are refused
// simulation with defaults: lead 5 caught in 6–9 s; lead 10 in 15–20 s; lead 20 in 33–39 s; after an injury (lead 1.5, 2 s stop) 11–15 s with an empty bar and 17–21 s with a full bar
// simulation controls: today's rules (monster 4, no sprint, no lunge) never catch within 120 s; MonsterWalk 4.6 takes longer than 22 s for a 10 m lead
// the saved asset equals ChaseTuning.Default() field by field until Bora tunes it; after that, only the ranges above are required
```

- [ ] **Step 2: Run the checks and see them fail**

Run: `"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.ChaseChecks.Run -logFile TestResults/chase-checks.log`
Expected: exit 1, `error CS0246` for `ChaseTuning`.

- [ ] **Step 3: Implement the four Rules types, `ChaseSettings` and `ChaseSimulation`.** The simulation steps at 50 Hz along a straight line, as in the spec: the survivor sprints whenever `ChaseStamina` allows; the monster starts a lunge (with a copy of the tuning where `LungeWarningSeconds = 0`) as soon as the gap is within `2 + (LungeDashSpeed − SurvivorWalk) × LungeDashSeconds` and the lunge is ready; a strike lands when the gap is 2 m or less and the monster is not stopped; a dash that ends without a strike is a miss.

- [ ] **Step 4: Implement `ChaseAssets.Ensure()` and `CheckWiring()`** following `FloorCommunicationAssets`: create `Assets/BackroomsPvP/Settings/ChaseSettings.asset` from `ChaseTuning.Default()` only if the path is free, assign it to the scene's `RoomTestRun.Chase`, save the scene, never overwrite an existing asset. `CheckWiring` requires one saved, valid, persistent asset and that a repeated `Ensure()` changes nothing, then logs `[BPVP-CHASE-ASSET] PASS`. Add `HasChaseSettings` to the `ResetTestWorld` guard next to `HasMapSheets`, with `[BPVP-CHASE] Missing or invalid chase settings; round start is blocked.` logged once.

- [ ] **Step 5: Run the builder, then the checks**

Run: `"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.ChaseAssets.Apply -logFile TestResults/chase-assets.log`, then the Step 2 command.
Expected: `[BPVP-CHASE-CHECKS] PASS` with the simulated times in the line. Compare scene changes by `&fileID`: only `RoomTestRun.Chase` is new.

- [ ] **Step 6: Add `ChaseChecks.Run(); ChaseAssets.CheckWiring();` to `RoomPrototypeBuilder`** and run the Mac room build.

Run: `"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget OSXUniversal -executeMethod BackroomsPvP.Editor.RoomPrototypeBuilder.BuildMac -logFile TestResults/build-mac-Rooms.log`
Expected: exit 0, 63 PASS lines, 0 FAIL.

- [ ] **Step 7: Checkpoint.** Show Bora the simulated numbers and ask whether to commit.

### Task 2: Run four-player fixtures from the Editor

The chase test needs four real players. Today only the Windows PowerShell script coordinates them. This task moves that coordinator into Editor code for the chase fixture, and keeps the PowerShell switch for Windows.

**Files:**
- Create: `Assets/BackroomsPvP/Editor/LocalFixtureRunner.cs`, `Assets/BackroomsPvP/Editor/ChaseFixture.cs`
- Create: `Assets/BackroomsPvP/Runtime/ChaseProbe.cs` (partial of `CctvLifecycleProbe`, `#if UNITY_EDITOR || DEBUG`)
- Modify: `Assets/BackroomsPvP/Runtime/CctvLifecycleProbe.cs` (call `StepChase()` first in `Step()`), `Scripts/Test-CctvLifecycle.ps1` (`-Chase` switch with the same command list)

**Interfaces:**
- Consumes: the probe protocol in `CctvLifecycleProbe`: `command.txt` holds `step|command`, each peer writes `<step>-<slot>.ok`, `[BPVP-CCTV-LIFECYCLE] PASS|FAIL`.
- Produces:
  - `public static class LocalFixtureRunner { public static string Run(string kind, IReadOnlyList<string> commands, ushort port); }`. Starts four players of `LocalPvpClients.PlayerPath` with the same arguments as `Test-CctvLifecycle.ps1` (slot 0 `-lanHost -pvpLobby`, others `-lanJoin 127.0.0.1`, `-batchmode`, `-cctvLifecycleSlot`, `-cctvLifecycleFolder`, `-lanPort`, `-logFile peer-<slot>.log`) into `TestResults/<kind>/<guid>/`, publishes each command atomically, waits up to 60 s per step, fails on a `FAIL` line or `Exception:` in any log or an early exit, requires exit 0 and a PASS line from all four, kills only its own processes in `finally`, and returns the folder.
  - `public static class ChaseFixture { public static readonly string[] Commands; [MenuItem("BackroomsPvP/Local PvP/Run Chase Test")] public static void Run(); }`. Refuses a stale client through `LocalPvpClients.BuildProblem` and logs `[BPVP-CHASE-FIXTURE] PASS commands=N folder=<guid>`.
  - In `ChaseProbe`: `private bool StepChase()` that handles every command starting with `chase-` and the helper `private void PlaceForChase(Vector3 monster, float monsterYaw, Vector3 target, float targetYaw)` (host only, through `ResetForRunOnServer`, others parked at `(-9 + i, 0.1, -3)` as `place-attack` does).

- [ ] **Step 1: Write `ChaseFixture.Commands` as the baseline list** `ready, start-client, chase-baseline, end-round, stop-host, finish`. `chase-baseline`: every peer sees four players, the round running and `Run.HasChaseSettings`.
- [ ] **Step 2: Build the Mac room client and run the fixture before `StepChase` exists.**
Run: the Task 1 build command, then `"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.ChaseFixture.Run -logFile TestResults/chase-fixture.log`
Expected: fails at `chase-baseline` with a command timeout, which proves the runner reports a stuck step.
- [ ] **Step 3: Implement `LocalFixtureRunner`, `ChaseProbe.StepChase()` for `chase-baseline`, and the `-Chase` switch.**
- [ ] **Step 4: Rebuild and run the fixture.** Expected: `[BPVP-CHASE-FIXTURE] PASS commands=6`, no player process left (`pgrep -fl RoomsMac/BackroomsPvP.app` prints nothing).
- [ ] **Step 5: Checkpoint.** Ask Bora whether to commit. Record `-Chase` on Windows as pending.

### Task 3: Slice 1, speeds

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/LanPlayerChase.cs` (partial of `LanPlayer`)
- Modify: `LanPlayer.cs` (`FixedUpdate`), `LanPlayerAttack.cs`, `LanSession.cs` (protocol v68), `EscapeFinaleProbe.cs` (monster distance from `MonsterWalk`), `ChaseProbe.cs`, `ChaseFixture.cs`
- Modify: any probe that asserts a walked distance. Find them with `grep -rnE "WalkSpeed|Vector2\.down|delta\.magnitude" Assets/BackroomsPvP/Runtime/*Probe.cs` and update each expected distance from the tuning.

**Interfaces:**
- Consumes: `ChaseRules.MoveSpeed`, `RoomTestRun.Chase`, `RoomTestRun.DefenseSpeed(LanPlayer)`.
- Produces on `LanPlayer`:
  - `private float ServerMoveSpeed(Vector2 axes)`. Uses `RoomTestRun.Active.Chase.Tuning` in a running PvP round and `WalkSpeed` everywhere else, so the original arena is unchanged.
  - `public bool MonsterStopped` (server time `< monsterStoppedUntil`), `internal void StopMonsterOnServer(double seconds)`, cleared in `ResetForRunOnServer` and on despawn.

- [ ] **Step 1: Add fixture commands** before `end-round`: `chase-speeds` (host places the monster and one survivor apart in the open strip used by `place-attack`. Each walks forward 1 s, then backwards 1 s, then diagonally backwards 1 s. Host requires forward 4.0 ± 0.4 m and 4.8 ± 0.4 m, backwards 2.4 ± 0.3 m and 2.88 ± 0.3 m, diagonal backwards 60% of forward ± 0.3 m) and `chase-injury-stop` (`place-attack` with the target facing the monster so the hit is seen. The target becomes Injured. For 1.8 s the monster's walk input moves it less than 0.1 m and a second attack is refused. After 2.2 s it moves again).
- [ ] **Step 2: Rebuild and run the fixture.** Expected: FAIL at `chase-speeds` (monster walked about 4.0 m).
- [ ] **Step 3: Implement `ServerMoveSpeed` and the injury stop.** `FixedUpdate` multiplies the unit input by `ServerMoveSpeed(serverAxes)` and still by `DefenseSpeed`. In `AttackRpc`, refuse while `MonsterStopped`, and call `StopMonsterOnServer(InjuryStopSeconds)` when the result is `HitSeen` and the target is now Injured. Movement is zero while stopped; look still works. Bump the protocol to `BackroomsPvP-LAN-CHASE-SPEED-v68`.
- [ ] **Step 4: Rebuild, run the fixture and the launcher check.**
Run: the Task 1 build, `ChaseFixture.Run`, then `LocalPvpClientChecks.RunSmoke` (log `TestResults/editor-clients.log`).
Expected: `[BPVP-CHASE-FIXTURE] PASS commands=8`, `[BPVP-LOCAL-CLIENT-CHECKS] PASS checks=22`, 4× SMOKE PASS.
- [ ] **Step 5: Docs.** Add the slice to `Docs/Verification/ChaseEvidence.txt` (new file, indexed in `Docs/Verification/README.md`), a Checklist row (Implemented and automatically verified, Bora's try pending) and the new build name wherever the docs name the current build.
- [ ] **Step 6: Checkpoint.** Bora tries it with **Launch 3 Local Clients**. Ask whether to commit.

### Task 4: Slice 2, sprint

**Files:**
- Modify: `LanPlayer.cs` (read Shift, input packet), `LanPlayerInputOrderTest.cs` (`SendTestSequencedInput` gains `bool sprint = false`), `LanPlayerChase.cs`, `LanPlayerInteraction.cs` (`OnGUI` draws the bar), `LanSession.cs` (v69), `ChaseProbe.cs`, `ChaseFixture.cs`, `InputOrderingProbe.cs` if its calls break

**Interfaces:**
- Consumes: `ChaseStamina`, `ServerMoveSpeed`.
- Produces on `LanPlayer`:
  - `SubmitInputRpc(Vector2 axes, bool sprint, float yaw, float pitch, uint stamp, uint epoch, uint sequence, ulong rescue = ulong.MaxValue, uint rescueEpoch = 0, RpcParams rpcParams = default)`. The flag rides the existing sequenced 30 Hz packet and is cleared with the axes by the 0.25 s input timeout.
  - `private readonly NetworkVariable<float> staminaFraction` (read: owner, write: server) and `public float StaminaFraction`.
  - `private readonly NetworkVariable<bool> sprinting` (read: everyone, used by footsteps) and `public bool Sprinting`.
  - `public void SubmitTestInput(Vector2 axes, float yaw, float pitch = 0, bool sprint = false)`.

- [ ] **Step 1: Add fixture commands:** `chase-sprint` (a survivor holds Shift and forward for 4.5 s: the first 3 s cover 16.5 ± 0.8 m, the next 1.5 s 6 ± 0.5 m. Its own `StaminaFraction` reads 0 at 3.2 s. Held Shift does not sprint again before stamina refills to 1 s. Standing still with Shift held for 2 s does not drain. A survivor at the CCTV station with Shift held does not drain. After 13 s at rest the bar is full), `chase-sprint-timeout` (sprinting, then `SuspendTestInputSending` for 1 s: the survivor stops within 0.3 s, and stamina refills after the delay), `chase-sprint-denied` (the monster sends sprint and still walks 4.8 ± 0.4 m in 1 s; a backward sprint moves at 2.4 m/s and does not drain).
- [ ] **Step 2: Rebuild and run the fixture.** Expected: compile error on the new `SubmitTestInput` argument, or FAIL at `chase-sprint`.
- [ ] **Step 3: Implement.** Shift is `keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed`, read only with the mouse captured, like WASD. The server steps `ChaseStamina` every `FixedUpdate` with `wantsSprint = sprintHeld && Life.IsFree && survivor && serverAxes.y > 0 && movement allowed`. It writes `staminaFraction` only when it changes by 0.01 or more, and `sprinting` when it changes. Stamina is full after `ResetForRunOnServer`. The bar is a 160 × 10 box above the life status box, for the owner only, hidden for the monster and at the station. Bump to `-SPRINT-v69`.
- [ ] **Step 4: Rebuild, run the fixture and the launcher check.** Expected: PASS with the new command count, 22 launcher checks, 4× SMOKE PASS.
- [ ] **Step 5: Docs and checkpoint** as in Task 3. Note that `Test-CctvLifecycle.ps1 -InputOrdering` is pending on Windows because its packet changed.

### Task 5: Slice 3, lunge

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/ChaseSounds.cs`
- Modify: `LanPlayerAttack.cs` (strike resolution shared with the lunge, HUD text), `LanPlayerChase.cs`, `LanPlayer.cs` (right mouse button, `FixedUpdate` dash), `LanSession.cs` (v70), `ChaseProbe.cs`, `ChaseFixture.cs`

**Interfaces:**
- Consumes: `ChaseLunge`, `StopMonsterOnServer`, `DefenseSpeed`.
- Produces:
  - In `LanPlayerAttack.cs`: `private AttackTestResult StrikeOnServer(Vector3 eye, Vector3 aim, bool allowFuse, out LanPlayer target)`. This is the body of today's `AttackRpc` after its guards, unchanged for the normal attack. The lunge passes `allowFuse: false`.
  - `private bool RequestLunge(float yaw)` (owner, monster, mouse captured, `wasPressedThisFrame` on the right button), `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)] private void LungeRpc(uint stamp, uint epoch, RpcParams rpcParams = default)`.
  - `[Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)] private void LungeWarningRpc(uint stamp)`. It plays the growl at the monster for listeners within `FootstepRange` who are not eliminated, and counts `public int GrowlsHeard`.
  - `private readonly NetworkVariable<double> lungeReadyAt` (read: owner) for the HUD line `RMB: lunge | ready` or `| 5.2 s`.
  - `public static class ChaseSounds { public static AudioClip Growl { get; } public static AudioClip Footstep { get; } }`. Deterministic generated clips, made once: the growl is 0.35 s of low filtered noise, the step is 60 ms of short filtered noise.

- [ ] **Step 1: Add fixture commands:** `chase-lunge-hit` (target 3.5 m ahead, facing away. The monster lunges. A growl is counted on the target and on a survivor 8 m away, not on one 20 m away. The target is Imprisoned within 0.9 s. A second lunge is refused for 8 s after the hit, and a normal attack still works after its 1 s cooldown), `chase-lunge-miss` (open strip, no target: the monster moves 3.6 ± 0.5 m during the dash, then less than 0.1 m for 1.4 s while its walk input is held, and an attack is refused then), `chase-lunge-wall` (facing a wall 1.5 m away: it stops at the wall, never passes it, and stands for 1.5 s), `chase-lunge-seen` (target facing the monster: Injured, then the 2 s stop), `chase-lunge-protected` (a just-rescued target: the result is Protected and counts as a miss), `chase-lunge-denied` (a survivor calls `LungeRpc` and nothing happens; a lunge with a stale stamp is refused), `chase-defense` (the host activates the defense and places the monster in the zone: it walks 2.4 ± 0.3 m in 1 s and dashes 1.8 ± 0.4 m), `chase-lunge-reset` (start a lunge, end the round, start a new one: the lunge is ready and nobody is stopped).
- [ ] **Step 2: Rebuild and run the fixture.** Expected: FAIL at `chase-lunge-hit`.
- [ ] **Step 3: Implement.** During Warning the monster walks normally. When the Dash starts, the server fixes the direction to its yaw at that moment, horizontal. Each physics step of the dash moves `LungeDashSpeed × DefenseSpeed` along it through the `CharacterController`, then strikes from the eye along the dash direction. A free survivor ends the lunge: `EndWithHit`, and a seen injury also stops the monster for 2 s. Protected counts as a miss. A blocked move (moved less than 25% of the step) ends it as a miss. A dash that runs out is a miss. Attacks are refused during Warning, Dash and Recover. `ResetForRunOnServer` sets `ChaseLunge.Fresh()`. Bump to `-LUNGE-v70`.
- [ ] **Step 4: Rebuild, run the fixture and the launcher check.** Expected: PASS, 22 launcher checks, 4× SMOKE PASS.
- [ ] **Step 5: Docs and checkpoint** as in Task 3. `Test-Attack.ps1`, `Test-Capture.ps1` and `Test-Defense.ps1` are pending on Windows because the strike code moved.

### Task 6: Slice 4, footsteps

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/LanPlayerFootsteps.cs` (partial of `LanPlayer`)
- Modify: `LanPlayer.cs` (`LateUpdate` calls it), `LanSession.cs` (v71), `ChaseProbe.cs`, `ChaseFixture.cs`

**Interfaces:**
- Consumes: `Sprinting`, `ChaseSounds.Footstep`, `RoomTestRun.Chase`.
- Produces: `private void UpdateFootsteps()` on every client for every spawned player, and `public int FootstepsHeard` per source player on this client.

- [ ] **Step 1: Add fixture commands:** `chase-footsteps` (survivor A walks 6 m. A listener 8 m away hears at least 3 of A's steps, a listener 15 m away hears none, the monster 8 m away hears them. A then sprints 6 m: the listener 15 m away hears at least 2. A standing still for 2 s is heard 0 times. The monster walking 6 m within 8 m of a survivor is heard), `chase-footsteps-eliminated` (an eliminated spectator hears no steps and no growl).
- [ ] **Step 2: Rebuild and run the fixture.** Expected: FAIL at `chase-footsteps`.
- [ ] **Step 3: Implement.** Each client follows each player's replicated position. Every `FootstepStride` of horizontal travel by a free survivor or the monster is one step. The local listener hears it when the round runs, the listener is not eliminated, and the step is within `FootstepRange`, or `SprintFootstepRange` while `Sprinting`. It plays `ChaseSounds.Footstep` from a 3D `AudioSource` on that player, with linear rolloff to that range, through walls, and counts it. The local player's own steps play at half volume and are not counted. Teleports (a jump over 3 m in one frame) are not steps. Bump to `-FOOTSTEPS-v71`.
- [ ] **Step 4: Rebuild, run the fixture and the launcher check.** Expected: PASS, 22 launcher checks, 4× SMOKE PASS.
- [ ] **Step 5: Docs and checkpoint** as in Task 3. Hearing the steps and the growl through speakers is Bora's hands-on check.

### Task 7: Guide, game plan and regression run

**Files:**
- Create: `Docs/ChaseTestGuide.md`
- Modify: `Docs/GamePlan.md` (move the chase from section 4 to the rules in section 3; the "Walking" and "Sound" rows), `Docs/ChasePlan.md` (status), `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/JourneyTestGuide.md` (the playtest table gains **Sprint used? | Lunge hit or miss?**), `CLAUDE.md` (current state, guide count, `-Chase`, the Mac chase command), `Docs/Verification/ChaseEvidence.txt`

- [ ] **Step 1: Write the guide:** how to try each slice with **Launch 3 Local Clients**, the keys (**Shift**, right mouse button), what to listen for, and the automated command on both computers. End with `[Chase plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt)`.
- [ ] **Step 2: Run the full Mac set**, one at a time: the Mac room build (expect 63 PASS lines), `ChaseFixture.Run`, `LocalPvpClientChecks.RunSmoke`. Record the step counts and the evidence folder GUID.
- [ ] **Step 3: Record what is pending on Windows:** the Windows room build, `Test-EditorClients.ps1`, `Test-CctvLifecycle.ps1 -Chase`, `-InputOrdering`, `-JourneyProgression`, `-NavigationTrials`, `-Finale`, the seven single-feature scripts, and the arena Flashlight and Movement suites.
- [ ] **Step 4: Checkpoint.** Show Bora the summary and ask whether to commit and push.
