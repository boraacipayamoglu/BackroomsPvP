using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Four real connections, owner movement/attacks and a held rescue. Silent; no AI or microphone input.
    public sealed class EscapeSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private const int Phases = 26;
        private const double Length = 3.5;
        private NetworkManager manager;
        private int slot, phase = -1, checks;
        private bool done, acted, sampled, checkedPhase;
        private uint oldStamp;
        private Vector3 baseline;
        private readonly ulong[] ids = new ulong[4];
        private RoomTestRun Run => RoomTestRun.Active;
        private int MonsterSlot => phase >= 5 && phase <= 7 ? 1 : 0;

        private LanPlayer Player(int index)
        {
            foreach (var player in FindObjectsByType<LanPlayer>()) if (player.OwnerClientId == ids[index]) return player;
            return null;
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-escapeSlot");
            if (!Debug.isDebugBuild || i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out slot))
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); Application.targetFrameRate = 30;
        }

        private void Update()
        {
            if (done) return;
            if (phase == 25 && slot == 3 && acted && !manager.IsListening)
            { checks++; Pass(); return; }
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
                phase = next; acted = sampled = checkedPhase = false;
                if (phase == 0) for (int i = 0; i < 4; i++) ids[i] = Run.Lobby.PlayerAt(i);
                if (slot == 0) Configure();
            }
            if (done) return;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            double within = elapsed - phase * Length;
            float yaw = phase == 12 && slot == 2 ? 0 : phase == 17 && slot == 1 ? 270 : 90;
            bool walking = (phase == 7 && slot == 3 || phase == 19 && slot == 1) && within > 0.65;
            local.SubmitTestInput(walking ? Vector2.up : Vector2.zero, yaw);
            if (!sampled && within >= 0.4)
            {
                sampled = true; baseline = local.transform.position;
                if (phase == 3) oldStamp = Run.Stamp;
            }
            if (phase == 12 && slot == 2 && within >= 0.65 && within < 3.15) local.HoldTestRescue(Player(1));
            if (phase == 5 && within > 0.65)
            {
                local.SendTestStaleMovement(oldStamp, Vector2.one, 180);
                local.SendTestStaleCode(oldStamp, Run.Terminal.NetworkObject, PuzzleMapping.Answer(Run.Terminal.PuzzleId), 180);
            }
            if (!acted && within >= 0.7)
            {
                acted = true;
                if (slot == MonsterSlot && (phase == 8 || phase == 11 || phase == 14 || phase == 15 ||
                    phase == 16 || phase == 17 || phase == 20 || phase == 21 || phase == 22))
                    local.SendTestRawAttack(90, 0, Run.Stamp);
                if (phase == 25 && slot == 3) { manager.Shutdown(); return; }
            }
            if (!checkedPhase && within >= 3.3) Check(local);
        }

        private static Vector3 Landing(int index) => new Vector3(17.3f, 0.1f, (Mathf.Clamp(index, 1, 3) - 2) * 0.8f);

        private void Configure()
        {
            if (phase == 25) return;
            if (Run.Lobby.Count != 4) { Fail("four ready players required"); return; }
            if (phase == 0 || phase == 5 || phase == 8 || phase == 11 || phase == 15 || phase == 17 || phase == 20 || phase == 23)
                if (!Run.StartTestPvpRound(MonsterSlot)) { Fail("start"); return; }
            if (!Run.PvpRunning) { Fail("unexpected stopped round before placement"); return; }
            if (phase == 1 || phase == 6 || phase == 9 || phase == 13 || phase == 15 || phase == 17 || phase == 20 || phase == 24)
                Run.Terminal.SubmitOnServer(new FixedString32Bytes(PuzzleMapping.Answer(Run.Terminal.PuzzleId)));

            for (int i = 0; i < 4; i++)
            {
                var player = Player(i);
                Vector3 position = new Vector3(-9 + i, 0.1f, -3);
                if (!player.Life.IsFree) position = Run.HoldingPosition(ids[i]);
                if (i == MonsterSlot) position = new Vector3(-11, 0.1f, 0);
                if (i == 1 && MonsterSlot == 0 && player.Life.IsFree) position = new Vector3(-9.5f, 0.1f, 0);
                if (phase == 0 && i != 0 || phase == 1 && i == 0 || phase == 2 && i == 1 ||
                    phase == 3 && i == 2 || phase == 4 && i != 0) position = Landing(i);
                if (phase == 6 || phase == 7)
                {
                    if (i == 0) position = Landing(1);
                    if (i == 2) position = Landing(3);
                    if (i == 3) position = new Vector3(16.2f, 0.1f, 0);
                }
                if ((phase == 9 || phase == 10) && (i == 2 || i == 3))
                    position = phase == 9 && i == 3 ? new Vector3(16.2f, 0.1f, 0.8f) : Landing(i);
                if (phase == 12 && i == 2) position = Run.HoldingPosition(ids[1]) + Vector3.back * 1.5f;
                if ((phase == 13 || phase == 14 || phase == 18 || phase == 19) && (i == 2 || i == 3)) position = Landing(i);
                if (phase == 19 && i == 1) position = new Vector3(16.2f, 0.1f, -0.8f);
                if ((phase == 15 || phase == 16) && i == 1) position = Landing(1);
                int target = phase == 15 || phase == 21 ? 2 : phase == 16 || phase == 22 ? 3 : -1;
                if (i == target) position = new Vector3(-9.5f, 0.1f, 0);
                if (phase == 24 && (i == 1 || i == 2)) position = Landing(i);
                player.ResetForRunOnServer(position); // State/capture counts survive fixture placement.
            }
        }

        private void Check(LanPlayer local)
        {
            bool won = phase == 4 || phase == 7 || phase == 10 || phase == 14 || phase == 16 || phase == 19;
            var reason = won ? PvpStopReason.SurvivorsWon : phase == 22 ? PvpStopReason.MonsterWon :
                phase == 25 ? PvpStopReason.PlayerLeft : PvpStopReason.None;
            if (Run.Lobby.Reason != reason || Run.PvpRunning != (reason == PvpStopReason.None))
            { Fail("outcome=" + Run.Lobby.Reason + " expected=" + reason); return; }
            if (reason != PvpStopReason.None && (!Run.LastResult.HasResult || Run.LastResult.Reason != reason ||
                Run.LastResult.Round != Run.Lobby.Round || Run.LastResult.RunStamp != unchecked(Run.Stamp-2) ||
                Run.LastResult.Monster != ids[MonsterSlot] || Run.LastResult.Count != 4))
            { Fail("immutable result differs from accepted escape outcome"); return; }
            if (phase == 25)
            {
                if (Run.Lobby.Departed != ids[3] || Run.Lobby.Count != 3) { Fail("disconnect shortcut"); return; }
            }
            else
            {
                if (phase == 1 && !Run.Exit.ContainsLanding(Player(0).transform.position)) { Fail("monster-only landing setup"); return; }
                if (phase == 8 || phase == 9 || phase == 10 || phase == 11)
                    if (Player(1).Life.Condition != SurvivorCondition.Imprisoned) { Fail("prisoner setup"); return; }
                if ((phase == 12 || phase == 13) && (Player(1).Life.Condition != SurvivorCondition.Healthy || Player(1).Life.Captures != 1))
                { Fail("real held rescue setup"); return; }
                if (phase == 14 && (Player(1).Life.Condition != SurvivorCondition.Eliminated || Player(1).Life.Captures != 2))
                { Fail("travelling survivor was not eliminated"); return; }
                if (phase >= 17 && phase <= 19 && Player(1).Life.Condition != SurvivorCondition.Injured) { Fail("injured survivor omitted"); return; }
                if (phase == 22)
                    for (int i = 1; i < 4; i++) if (Player(i).Life.IsFree) { Fail("no-free setup"); return; }
                if (phase == 0 && Run.Terminal.IsSolved || phase == 5 && Run.Terminal.IsSolved || phase == 23 && Run.Terminal.IsSolved)
                { Fail("locked/reset puzzle"); return; }
                if ((phase == 5 || phase == 23) && (local.Life.Condition != SurvivorCondition.Healthy || local.Life.Captures != 0 || local.IsProtected))
                { Fail("life reset"); return; }
                if (phase == 5 && Vector3.Distance(baseline, local.transform.position) > 0.05f) { Fail("stale input accepted"); return; }
                if (Run.Lobby.Count != 4 || Run.Stamp != local.InputStamp) { Fail("connected outcome/input generation"); return; }
                if (won && !Run.Terminal.IsSolved) { Fail("win without solved puzzle"); return; }
            }
            if (reason != PvpStopReason.None && (local.CanAttack || local.SendTestInteraction(Run.Panel.NetworkObject, 90)))
            { Fail("gameplay after finish"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-ESCAPE-SMOKE] phase=" + phase + " slot=" + slot + " result=" + Run.Lobby.Reason + " round=" + Run.Lobby.Round);
        }

        private void Pass() { done = true; Debug.Log("[BPVP-ESCAPE-SMOKE] PASS slot=" + slot + " phases=" + checks); Application.Quit(0); }
        private void Fail(string message) { done = true; Debug.LogError("[BPVP-ESCAPE-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + message); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
