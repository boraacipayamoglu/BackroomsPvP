using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in scripted inputs to four real network players; no AI or microphone/audio output.
    public sealed class AttackSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private int slot, phase = -1, baseline, checks;
        private bool done, sampled, acted, secondAttack, checkedPhase, technical;
        private uint oldStamp;
        private RoomTestRun Run => RoomTestRun.Active;
        private const double PhaseLength = 2.5;
        private ulong Monster => Run.Lobby.PlayerAt(phase >= 13 ? 1 : 0);
        private ulong Target => Run.Lobby.PlayerAt(phase >= 13 ? 0 : 1);

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-attackSlot");
            if (!Debug.isDebugBuild || index < 0 || index + 1 >= args.Length || !int.TryParse(args[index + 1], out slot))
            { enabled = false; return; }
            technical = Array.IndexOf(args, "-attackTechnical") >= 0;
            manager = GetComponent<NetworkManager>(); Application.targetFrameRate = 30;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 85) { Fail("timeout"); return; }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null || Run == null || !Run.IsSpawned) return;
            LanPlayer local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            if (technical)
            {
                if (Run.PvpEnabled || !GetComponent<LanVoice>().SymbolUiAvailable || local.SendTestAttack(90))
                { Fail("technical mode permissions/UI"); return; }
                local.SendTestRawAttack(90, 0, Run.Stamp);
                if (Time.realtimeSinceStartupAsDouble > 3)
                { if (local.AttackFeedbackCount != 0) Fail("technical attack accepted"); else Pass("ordinary Host rejects attacks; symbol UI retained"); }
                return;
            }
            double elapsed = manager.ServerTime.Time - 12;
            if (elapsed < 0) return;
            if (checks == 19) { Pass("19 phases; host/client monsters, visibility, range, cooldown, permissions and stale requests"); return; }
            int next = (int)(elapsed / PhaseLength);
            if (next >= 19) { Fail("missed completion"); return; }
            if (phase != next)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase"); return; }
                phase = next; sampled = acted = secondAttack = checkedPhase = false;
                if (slot == 0) Configure();
            }
            if (done) return;
            double within = elapsed - phase * PhaseLength;
            float yaw = manager.LocalClientId == Target ? TargetYaw() : 90;
            float pitch = manager.LocalClientId == Target && phase == 6 ? 70 : 0;
            local.SubmitTestInput(Vector2.zero, yaw, pitch);
            if (local.LocalCamera != null) local.LocalCamera.fieldOfView = phase == 4 ? 20 : phase == 5 ? 140 : 60;
            if (!sampled && within >= 0.5)
            {
                sampled = true; baseline = local.AttackFeedbackCount; if (phase == 1) oldStamp = Run.Stamp;
                if (phase == 17 && manager.LocalClientId == Target) local.TryToggleFlashlight();
            }
            if (!acted && within >= 0.8)
            {
                acted = true;
                if (GetComponent<LanVoice>().SymbolUiAvailable) { Fail("symbol UI exposed in PvP"); return; }
                // Both local guard and server guard must deny a survivor, including one aiming at another player.
                if (manager.LocalClientId != Monster)
                {
                    if (local.SendTestAttack(90)) { Fail("survivor local attack guard"); return; }
                    local.SendTestRawAttack(90, 0, Run.Stamp);
                }
                else if (phase == 0 || phase == 12 || phase == 18)
                {
                    if (local.SendTestAttack(90)) { Fail("lobby local attack guard"); return; }
                    local.SendTestRawAttack(90, 0, Run.Stamp);
                }
                else if (phase == 10)
                {
                    local.SendTestRawAttack(float.NaN, 0, Run.Stamp);
                    local.SendTestRawAttack(float.PositiveInfinity, 0, Run.Stamp);
                    local.SendTestRawAttack(90, 86, Run.Stamp);
                }
                else if (phase == 13) local.SendTestRawAttack(90, 0, oldStamp);
                else
                {
                    // Phase 11 checks the cooldown with misses: a seen hit now stops the monster for 2 s (decision 097).
                    local.SendTestRawAttack(phase == 9 || phase == 11 ? -90 : 90, 0, Run.Stamp);
                    if (phase == 11) for (int i = 0; i < 12; i++) local.SendTestRawAttack(-90, 0, Run.Stamp);
                }
                if (slot == 0 && (phase == 12 || phase == 13 || phase == 18))
                    foreach (var player in FindObjectsByType<LanPlayer>()) player.SendTestAttackFeedback(oldStamp);
            }
            if (phase == 11 && within >= 1.95 && !secondAttack && manager.LocalClientId == Monster)
            { secondAttack = true; local.SendTestRawAttack(-90, 0, Run.Stamp); }
            if (!checkedPhase && within >= 2.3) Check(local);
        }

        private float TargetYaw() => phase == 3 || phase == 15 ? 90 : phase == 4 ? 319 : phase == 5 ? 321 : 270;

        private void Configure()
        {
            if (Run.Lobby.Count != 4) { Fail("four synchronized players required"); return; }
            if (phase == 1 || phase == 13)
            { if (!Run.StartTestPvpRound(phase == 1 ? 0 : 1)) { Fail("start role fixture"); return; } }
            if (phase == 12 || phase == 18)
            { if (!Run.TryEndPvpRound()) Fail("end role fixture"); return; }
            if (!Run.PvpRunning) return;
            foreach (var client in manager.ConnectedClients.Values)
            {
                Vector3 position = new Vector3(-13f + client.ClientId, 0.1f, 3);
                if (client.ClientId == Monster) position = new Vector3(-11, 0.1f, 0);
                if (client.ClientId == Target) position = new Vector3(phase == 7 ? -8.9f : phase == 16 ? -9.02f : -9.5f, 0.1f, 0);
                if (phase == 8 && (client.ClientId == Monster || client.ClientId == Target))
                    position = new Vector3(client.ClientId == Monster ? -5.75f : -4.25f, 0.1f, 3);
                // This fixture isolates hit geometry. Capture persistence has its own multi-process fixture.
                var player = client.PlayerObject.GetComponent<LanPlayer>();
                player.ResetLifeOnServer();
                player.ResetForRunOnServer(position);
            }
        }

        private void Check(LanPlayer local)
        {
            bool blocked = phase == 0 || phase == 10 || phase == 12 || phase == 13 || phase == 18;
            bool miss = phase == 7 || phase == 8 || phase == 9 || phase == 11;
            bool involved = manager.LocalClientId == Monster || (!miss && manager.LocalClientId == Target);
            int expected = blocked || !involved ? 0 : phase == 11 ? 2 : 1;
            if (local.AttackFeedbackCount - baseline != expected)
            { Fail("feedback count=" + (local.AttackFeedbackCount - baseline) + " expected=" + expected); return; }
            if (expected > 0)
            {
                var result = miss ? AttackTestResult.Miss : phase == 3 || phase == 5 || phase == 6 || phase == 15 ?
                    AttackTestResult.HitUnseen : AttackTestResult.HitSeen;
                if (local.LastAttackResult != result) { Fail("result=" + local.LastAttackResult + " expected=" + result); return; }
            }
            if ((phase == 12 || phase == 13 || phase == 18) && local.LastAttackResult != AttackTestResult.None)
            { Fail("old feedback retained"); return; }
            if (phase == 2 && local.FlashlightIsOn) { Fail("lights should start off"); return; }
            if (phase == 17 && manager.LocalClientId == Target && !local.FlashlightIsOn) { Fail("flashlight toggle missing"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-ATTACK-SMOKE] phase=" + phase + " slot=" + slot + " feedback=" + expected + " result=" + local.LastAttackResult);
        }

        private void Pass(string message) { done = true; Debug.Log("[BPVP-ATTACK-SMOKE] PASS slot=" + slot + " " + message); Application.Quit(0); }
        private void Fail(string message) { done = true; Debug.LogError("[BPVP-ATTACK-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + message); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
