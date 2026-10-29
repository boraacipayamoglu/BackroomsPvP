using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in input fixture for four real processes. Uses silent PCM, never microphones or AI.
    public sealed class CaptureSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private const double Length = 3.5;
        private const int Phases = 24;
        private NetworkManager manager;
        private LanVoice voice;
        private int slot, phase = -1, checks, puzzle;
        private bool done, acted, sampled, checkedPhase;
        private long received;
        private Vector3 baselinePosition;
        private double nextVoice;
        private uint oldEpoch, oldStamp;
        private readonly ulong[] ids = new ulong[4];
        private readonly byte[] silence = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly float[] inputCheck = new float[VoiceAudioBuffer.FrameSamples];
        private RoomTestRun Run => RoomTestRun.Active;
        public int TestPhase => phase;
        private int MonsterSlot => phase < 14 || phase >= 20 ? 0 : 1;
        private int TargetSlot => MonsterSlot == 0 ? 1 : 0;
        private LanPlayer Player(int index)
        {
            foreach (var player in FindObjectsByType<LanPlayer>()) if (player.OwnerClientId == ids[index]) return player;
            return null;
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-captureSlot");
            if (!Debug.isDebugBuild || i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out slot))
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>();
            Array.Fill(inputCheck, 0.25f);
            Application.targetFrameRate = 30;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 120) { Fail("timeout"); return; }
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
                for (int i = 0; i < 4; i++) ids[i] = Run.Lobby.PlayerAt(i);
                if (slot == 0) Configure();
            }
            if (done) return;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            var target = Player(TargetSlot);
            double within = elapsed - phase * Length;
            float yaw = slot == TargetSlot && (phase == 1 || phase == 3) ? 270 : 90;
            bool holdingPhase = phase == 4 || phase == 5 || phase == 6 || phase == 7 || phase == 8 || phase == 16 || phase == 22;
            if (holdingPhase && (slot == 2 || (phase == 4 && slot == 0))) yaw = phase == 6 ? 90 : 0;
            if (phase == 22 && slot == 0) yaw = 270;
            Vector2 axes = (phase == 4 || phase == 11) && slot == TargetSlot ? Vector2.up : Vector2.zero;
            local.SubmitTestInput(axes, yaw);
            if (!sampled && within >= 0.4)
            {
                sampled = true; received = voice.ReceivedPackets; baselinePosition = local.transform.position;
                if (phase == 0) puzzle = Run.Terminal.PuzzleId;
                if (phase == 15) { oldEpoch = local.Life.Epoch; oldStamp = Run.Stamp; }
            }
            if (holdingPhase && within >= 0.65 && within < 3.15)
            {
                bool hold = phase != 7 || within < 1.35 || within > 2.0;
                if (hold && (slot == 2 || (phase == 4 && slot == 0))) local.HoldTestRescue(target);
                if (phase == 7 && slot == 3)
                    local.SendTestLifeInput(Run.Stamp, local.Life.Epoch, Vector2.zero, 270, target, target.Life.Epoch - 1);
            }
            if (phase == 17 && slot == 0 && within > 0.7)
                local.SendTestLifeInput(Run.Stamp, oldEpoch, Vector2.one, 180, null, 0);
            if (phase == 20 && within > 0.7)
                local.SendTestLifeInput(oldStamp, local.Life.Epoch, Vector2.one, 180, null, 0);
            if (!acted && within >= (phase == 22 ? 1.4 : 0.7))
            {
                acted = true;
                if ((phase == 1 || phase == 3 || phase == 9 || phase == 10 || phase == 12 || phase == 13 ||
                    phase == 15 || phase == 18 || phase == 21 || phase == 22) && slot == MonsterSlot)
                    local.SendTestRawAttack(yaw, 0, Run.Stamp);
                if ((phase == 4 || phase == 11) && slot == TargetSlot)
                {
                    if (local.SendTestInteraction(Run.Panel.NetworkObject, 90) ||
                        local.SendTestCode(Run.Terminal.NetworkObject, "0000", 90)) { Fail("unavailable player interaction"); return; }
                    local.SendTestStaleInteraction(Run.Stamp, Run.Panel.NetworkObject, 90);
                }
            }
            bool speaking = (phase == 4 || phase == 10) && slot == 1 || phase == 11 && slot == 2;
            if (speaking && within >= 1.2 && within < 2.8 && Time.realtimeSinceStartupAsDouble >= nextVoice)
            { nextVoice = Time.realtimeSinceStartupAsDouble + 0.15; voice.SendTestFrame(VoiceChannel.Proximity, silence); }
            if (!checkedPhase && within >= 3.3) Check(local);
        }

        private void Configure()
        {
            if (Run.Lobby.Count != 4) { Fail("four ready players required"); return; }
            if (phase == 0 || phase == 14 || phase == 20)
            {
                if (!Run.StartTestPvpRound(MonsterSlot)) { Fail("start"); return; }
                if (phase == 0)
                {
                    Run.Terminal.SubmitOnServer(new FixedString32Bytes(PuzzleMapping.Answer(Run.Terminal.PuzzleId)));
                    Run.Panel.ToggleOnServer();
                }
            }
            if (phase == 19 || phase == 23)
            { if (!Run.TryEndPvpRound()) Fail("host end"); return; }
            if (!Run.PvpRunning) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 position = new Vector3(-9 + i, 0.1f, -3);
                if (i == MonsterSlot) position = new Vector3(-11, 0.1f, 0);
                if (i == TargetSlot) position = new Vector3(-9.5f, 0.1f, 0);
                if (phase >= 4 && phase <= 8 || phase == 16 || phase == 22)
                {
                    if (i == TargetSlot) position = Run.HoldingPosition(ids[TargetSlot]);
                    if (i == 2 || phase == 4 && i == 0) position = Run.HoldingPosition(ids[TargetSlot]) + Vector3.back * 1.5f;
                    if (i == 3) position = Run.HoldingPosition(ids[TargetSlot])+Vector3.right*1.5f;
                    if (phase == 4 && i == 2) position += Vector3.right * 2;
                    if (phase == 5 && i == 2) position += Vector3.back * 1.5f;
                    if (phase == 6 && i == TargetSlot) position = new Vector3(-4.25f, 0.1f, 3);
                    if (phase == 6 && i == 2) position = new Vector3(-5.75f, 0.1f, 3);
                    if (phase == 22 && i == 0) position = Run.HoldingPosition(ids[TargetSlot]) + new Vector3(1.5f, 0, -1.5f);
                }
                if (phase == 12 || phase == 13)
                {
                    if (i == 1) position = Run.HoldingPosition(ids[1]);
                    if (i == (phase == 12 ? 2 : 3)) position = new Vector3(-9.5f, 0.1f, 0);
                }
                Player(i).ResetForRunOnServer(position); // Fixture placement never resets life or captures.
            }
        }

        private void Check(LanPlayer local)
        {
            var target = Player(TargetSlot);
            var expected = phase == 1 || phase == 2 ? SurvivorCondition.Injured :
                phase >= 3 && phase <= 7 || phase == 15 || phase == 21 || phase == 22 ? SurvivorCondition.Imprisoned :
                phase >= 10 && phase <= 13 || phase == 18 || phase == 19 ? SurvivorCondition.Eliminated : SurvivorCondition.Healthy;
            if (phase != 23 && target.Life.Condition != expected) { Fail("target=" + target.Life.Condition + " expected=" + expected); return; }
            if (phase == 3 || phase == 10)
            {
                bool canSetup = Run.AssignedRole(manager.LocalClientId) == VoiceRole.Survivor &&
                    local.Life.Condition != SurvivorCondition.Eliminated;
                long sent = voice.SentPackets;
                voice.ProcessTestMicrophoneFrame(inputCheck, VoiceChannel.Unknown);
                if (voice.TestCanSetupMicrophone() != canSetup || voice.SentPackets != sent ||
                    Mathf.Abs(voice.TestMicrophoneLevel - (canSetup ? 0.25f : 0)) > 0.001f)
                { Fail("life-state microphone setup permission/meter"); return; }
                Debug.Log("[BPVP-MIC-SETUP] PASS capturePhase=" + phase + " slot=" + slot + " life=" + local.Life.Condition + " canSetup=" + canSetup);
            }
            if (phase >= 1 && phase <= 13 && (!Run.Terminal.IsSolved || Run.Terminal.PuzzleId != puzzle || !Run.Panel.IsOn))
            { Fail("puzzle progress lost"); return; }
            if ((phase == 0 || phase == 14 || phase == 20) && (local.Life.Captures != 0 || !local.Life.IsFree || local.IsProtected))
            { Fail("new-round life reset"); return; }
            if (phase == 14 && (Run.Terminal.IsSolved || Run.Terminal.PuzzleId == puzzle || Run.Panel.IsOn)) { Fail("new-round world reset"); return; }
            if (phase == 3 && Vector3.Distance(target.transform.position, Run.HoldingPosition(ids[1])) > 0.15f) { Fail("capture teleport"); return; }
            if (phase == 8 && (target.Life.Captures != 1 || !target.IsProtected)) { Fail("rescue health/count/protection"); return; }
            if (phase == 9 && slot == 0 && local.LastAttackResult != AttackTestResult.Protected) { Fail("protected attack"); return; }
            if ((phase == 10 || phase == 18) && target.Life.Captures != 2) { Fail("second capture count"); return; }
            if ((phase == 4 || phase == 11) && slot == TargetSlot && Vector3.Distance(baselinePosition, local.transform.position) > 0.05f)
            { Fail("unavailable player moved"); return; }
            if ((phase == 17 && slot == 0 || phase == 20) && Vector3.Distance(baselinePosition, local.transform.position) > 0.05f)
            { Fail("stale movement accepted"); return; }
            if (phase == 7 && Player(2).RescueProgress >= 0.8f) { Fail("release did not reset hold"); return; }
            if (phase == 22 && Player(2).Life.Condition != SurvivorCondition.Imprisoned) { Fail("captured rescuer"); return; }
            if (phase == 13 && (Run.PvpRunning || Run.Lobby.Reason != PvpStopReason.MonsterWon)) { Fail("no-free survivor result"); return; }
            if ((phase == 19 || phase == 23) && (Run.PvpRunning || Run.Lobby.Reason != PvpStopReason.HostEnded)) { Fail("host end reason"); return; }
            if ((phase == 13 || phase == 19 || phase == 23) && (!Run.LastResult.HasResult || Run.LastResult.Reason != Run.Lobby.Reason ||
                Run.LastResult.Round != Run.Lobby.Round || Run.LastResult.Monster != ids[MonsterSlot] || Run.LastResult.Count != 4))
            { Fail("capture/end result lost original roster/monster"); return; }
            foreach (var profile in voice.Profiles.Values)
            {
                foreach (var player in FindObjectsByType<LanPlayer>())
                    if (player.OwnerClientId == profile.Id && profile.Life != player.Life.VoiceLife) { Fail("voice life snapshot"); return; }
            }
            long heard = voice.ReceivedPackets - received;
            if (phase == 4 && slot != 1 && heard == 0) { Fail("prison voice delivery"); return; }
            if (phase == 10 && heard != 0) { Fail("eliminated player transmitted"); return; }
            if (phase == 11 && (slot == 0 || slot == 3) && heard == 0) { Fail("free voice missing"); return; }
            if (phase == 11 && slot == 1 && (heard != 0 || local.BodyRenderer.enabled || local.TryToggleFlashlight()))
            { Fail("eliminated presentation/voice/flashlight"); return; }
            if (phase == 8 && slot == 2)
            {
                // Remote client aiming must hit the same capsule used by the E prompt.
                Vector3 origin = local.transform.position + Vector3.up * 1.65f;
                if (!Physics.Raycast(origin, Vector3.forward, out var hit, LanPlayer.InteractionReach) ||
                    hit.collider.GetComponentInParent<LanPlayer>() != target) { Fail("client rescue aim collider"); return; }
            }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-CAPTURE-SMOKE] phase=" + phase + " slot=" + slot + " target=" + target.Life.Condition + " captures=" + target.Life.Captures + " heard=" + heard);
        }

        private void Pass() { done = true; Debug.Log("[BPVP-CAPTURE-SMOKE] PASS slot=" + slot + " phases=" + checks); Application.Quit(0); }
        private void Fail(string message) { done = true; Debug.LogError("[BPVP-CAPTURE-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + message); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
