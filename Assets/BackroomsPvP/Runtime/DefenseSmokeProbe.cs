using System;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Four actual peers; synthetic owner inputs, no microphones or AI.
    public sealed class DefenseSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private const int Phases = 26;
        private const double Length = 3.5;
        private NetworkManager manager;
        private int slot, phase = -1, checks;
        private bool done, acted, sampled, checkedPhase, secondAction;
        private string completionFolder;
        private bool completionReady;
        private uint oldStamp, oldEpoch;
        private Vector3 monsterBefore, survivorBefore;
        private static Vector3 Feet(Vector3 p)=>new Vector3(p.x,0.1f,p.z);
        private Vector3 SwitchNear=>Feet(Run.Devices.DefenseSwitch.position)+Vector3.forward*1.65f;
        private Vector3 FuseNear=>Feet(Run.Devices.DefenseFuse.position)+Vector3.forward*1.65f;
        private readonly ulong[] ids = new ulong[4];
        private RoomTestRun Run => RoomTestRun.Active;
        private int MonsterSlot => phase >= 21 ? 1 : 0;
        private LanPlayer Player(int i)
        {
            foreach (var p in FindObjectsByType<LanPlayer>()) if (p.OwnerClientId == ids[i]) return p;
            return null;
        }
        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-defenseSlot");
            if (!Debug.isDebugBuild || i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out slot))
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); Application.targetFrameRate = 30;
            int completion=Array.IndexOf(args,"-defenseCompletionFolder");
            if(completion>=0 && completion+1<args.Length) completionFolder=args[completion+1];
        }
        private void Update()
        {
            if (done) return;
            if (checks==Phases || completionReady) { Pass(); return; }
            if (phase == 25 && slot == 3 && acted && !manager.IsListening) { checks++; Pass(); return; }
            if (Time.realtimeSinceStartupAsDouble > 125) { Fail("timeout"); return; }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null || Run == null || !Run.IsSpawned) return;
            double elapsed = manager.ServerTime.Time - 12;
            if (elapsed < 0) return;
            if (checks == Phases) { Pass(); return; }
            int next = (int)(elapsed / Length);
            if (next >= Phases) { Fail("missed completion"); return; }
            if (next != phase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase"); return; }
                phase = next; acted = sampled = checkedPhase = secondAction = false;
                if (phase == 0) for (int i = 0; i < 4; i++) ids[i] = Run.Lobby.PlayerAt(i);
                if (slot == 0) Configure();
            }
            if (done) return;
            double within = elapsed - phase * Length;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            bool motion = phase == 2 || phase == 8 || phase == 9 || phase == 10;
            bool walking = motion && (slot == MonsterSlot || (phase == 2 || phase == 8) && slot == 2) && within >= 0.65 && within < 1.65;
            float yaw = motion ? 90 : (phase == 12 && slot == 2 || phase == 23 && slot == 0) ? 0 : 180;
            local.SubmitTestInput(walking ? Vector2.up : Vector2.zero, yaw);
            if (!sampled && within >= 0.4)
            {
                sampled = true; monsterBefore = Player(MonsterSlot).transform.position; survivorBefore = Player(2).transform.position;
                if (phase == 20) { oldStamp = Run.Stamp; oldEpoch = Run.Defense.Epoch; }
                if (phase == 9 && !Run.DefenseActive) { Fail("outside movement must begin while active"); return; }
                if (phase == 3 && !Run.DefenseActive) { Fail("fuse break must begin while active"); return; }
                if (phase == 6 && Run.Defense.Ready(manager.ServerTime.Time)) { Fail("cooldown attempt missed twenty-second window"); return; }
            }
            bool held = (phase == 5 || phase == 14) && slot == 2 || phase == 19 && slot == 3 || phase == 24 && slot == 0;
            held |= phase == 12 && (slot == 0 || slot == 2 || slot == 3) || phase == 23 && slot == 0;
            held |= (phase == 4 || phase == 13) && slot == 2 && within < 1.5;
            held |= (phase == 17 || phase == 18) && slot == 2;
            if (held && within >= 0.65 && within < 3.2) local.HoldTestDefenseRepair();
            if (phase == 23 && slot == 2 && within > 0.65) local.SendTestDefenseHold(Run.Stamp, oldEpoch);
            if (!acted && within >= 0.7)
            {
                acted = true;
                if ((phase == 1 || phase == 4 || phase == 6 || phase == 7 || phase == 15 || phase == 20) && slot == 1)
                    local.SendTestInteraction(Run.NetworkObject, 180);
                if ((phase == 3 || phase == 11 || phase == 16 || phase == 22) && slot == MonsterSlot)
                    local.SendTestRawAttack(180, 0, Run.Stamp);
                if (phase == 0 && slot == 0) local.SendTestStaleInteraction(Run.Stamp, Run.NetworkObject, 180);
                if (phase == 0 && slot == 3) local.SendTestRawAttack(180, 0, Run.Stamp);
                if (phase == 21) { local.SendTestStaleInteraction(oldStamp, Run.NetworkObject, 180); local.SendTestDefenseHold(oldStamp, oldEpoch); }
                if (phase == 25 && slot == 3) { manager.Shutdown(); return; }
            }
            if (!secondAction && within >= 1.4 && phase == 17 && slot == 0)
            { secondAction = true; local.SendTestRawAttack(180, 0, Run.Stamp); }
            if (!secondAction && within >= 2.5 && phase == 20 && slot == 0)
            { secondAction = true; Run.TryEndPvpRound(); }
            if (!secondAction && within >= 3 && phase == 24 && slot == 3)
            { secondAction = true; local.SendTestInteraction(Run.NetworkObject, 180); }
            if (!checkedPhase && within >= 3.3) Check();
        }
        private void Configure()
        {
            if (phase == 25) return;
            if (Run.Lobby.Count != 4) { Fail("four ready players required"); return; }
            if ((phase == 0 || phase == 21) && !Run.StartTestPvpRound(MonsterSlot)) { Fail("start"); return; }
            if (!Run.PvpRunning) { Fail("unexpected stopped round"); return; }
            // Exercise solved-state preservation during the final defense stages, within the real escape deadline.
            if (phase == 15) Run.Terminal.SubmitOnServer(new FixedString32Bytes(PuzzleMapping.Answer(Run.Terminal.PuzzleId)));
            for (int i = 0; i < 4; i++)
            {
                var p = Player(i);
                Vector3 position = p.Life.IsFree ? new Vector3(-9 + i, 0.1f, 2) : Run.HoldingPosition(ids[i]);
                if (i == MonsterSlot) position = new Vector3(-11, 0.1f, 0);
                if ((phase == 1 || phase == 4 || phase == 6 || phase == 7 || phase == 15 || phase == 20 || phase == 21) && i == 1 || phase == 0 && i == 0)
                    position = SwitchNear;
                if ((phase == 3 || phase == 11 || phase == 16 || phase == 22) && i == MonsterSlot || phase == 0 && i == 3)
                    position = FuseNear;
                if ((phase == 2 || phase == 8 || phase == 10) && i == MonsterSlot) position = new Vector3(8, 0.1f, -3.7f);
                if ((phase == 2 || phase == 8) && i == 2) position = new Vector3(8, 0.1f, -1.5f);
                if (phase == 9 && i == MonsterSlot) position = new Vector3(6, 0.1f, 2);
                if ((phase == 4 || phase == 5 || phase == 13 || phase == 14 || phase == 17) && i == 2 || phase == 19 && i == 3 || phase == 24 && i == 0)
                    position = FuseNear;
                if (phase == 12 && i == 2 || phase == 23 && i == 0) position = Feet(Run.Devices.DefenseFuse.position)+Vector3.back*0.85f; // South wall blocks sight.
                if (phase == 12 && i == 3) position = FuseNear+Vector3.forward*4.1f; // Outside reach.
                if (phase == 12 && i == 0) position = FuseNear; // Monster cannot repair.
                if (phase == 17 && i == 0) position = FuseNear+Vector3.forward*1.5f; // Capture repairer from behind.
                if (phase == 23 && i == 2) position = FuseNear;
                if (phase == 24 && i == 3) position = SwitchNear;
                p.ResetForRunOnServer(position);
            }
        }
        private void Check()
        {
            bool stopped = phase == 20;
            var reason = stopped ? PvpStopReason.HostEnded : PvpStopReason.None;
            if (Run.PvpRunning == stopped || Run.Lobby.Reason != reason) { Fail("round outcome"); return; }
            bool broken = phase == 3 || phase == 4 || phase >= 11 && phase <= 13 || phase >= 16 && phase <= 18 || phase == 22 || phase == 23;
            if (phase != 25 && Run.Defense.Broken != broken) { Fail("fuse state=" + Run.Defense.Broken); return; }
            if ((phase == 1 || phase == 2 || phase == 7 || phase == 8 || phase == 15 || phase == 24 || phase == 25) && !Run.DefenseActive) { Fail("activation missing"); return; }
            if ((phase == 0 || phase == 5 || phase == 6 || phase == 10 || phase == 14 || phase == 19 || phase == 20 || phase == 21) && Run.DefenseActive)
            { Fail("unexpected active effect"); return; }
            if ((phase == 0 || phase == 21) && (Run.Defense.ReadyAt != 0 || Run.Defense.ActiveUntil != 0)) { Fail("reset/role/stale activation"); return; }
            if (phase == 2 || phase == 8 || phase == 9 || phase == 10)
            {
                float moved = Vector3.Distance(monsterBefore, Player(MonsterSlot).transform.position);
                bool slow = phase == 2 || phase == 8;
                float monsterScale = Run.Chase.Tuning.MonsterWalk / Run.Chase.Tuning.SurvivorWalk; // The monster is faster (decision 097).
                if (moved < (slow ? 1.6f : 3.3f) * monsterScale || moved > (slow ? 2.4f : 4.6f) * monsterScale) { Fail("monster movement=" + moved); return; }
                if (slow)
                {
                    float survivor = Vector3.Distance(survivorBefore, Player(2).transform.position);
                    if (survivor < 3.3f || survivor > 4.6f) { Fail("survivor incorrectly slowed=" + survivor); return; }
                }
            }
            if ((phase == 17 || phase == 18) && (Player(2).Life.Condition != SurvivorCondition.Imprisoned || Player(2).RescueProgress > 0))
            { Fail("capture failed to interrupt fuse repair"); return; }
            if (Run.Terminal.IsSolved != (phase >= 15 && phase < 21)) { Fail("puzzle preservation/reset"); return; }
            if (phase == 25 && (Run.Lobby.Count != 4 || Run.Lobby.Departed != ulong.MaxValue ||
                Run.AssignedRole(ids[3]) != (manager.IsServer ? VoiceRole.Unknown : VoiceRole.Survivor)))
            { Fail("departure rewrote original roster or retained server permissions"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-DEFENSE-SMOKE] phase=" + phase + " slot=" + slot + " broken=" + Run.Defense.Broken + " active=" + Run.DefenseActive + " epoch=" + Run.Defense.Epoch);
        }
        private void Pass()
        {
            if(!string.IsNullOrEmpty(completionFolder))
            {
                if(!completionReady){File.WriteAllText(Path.Combine(completionFolder,slot+".ready"),"complete");completionReady=true;}
                for(int i=0;i<4;i++)if(!File.Exists(Path.Combine(completionFolder,i+".ready")))return;
            }
            done=true;Debug.Log("[BPVP-DEFENSE-SMOKE] PASS slot="+slot+" phases="+checks);Application.Quit(0);
        }
        private void Fail(string message) { done = true; Debug.LogError("[BPVP-DEFENSE-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + message); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
