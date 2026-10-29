using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Four real local processes, plus rejected connection probes. No bots or microphone capture.
    public sealed class LobbySmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanVoice voice;
        private int slot, phase = -1, checks;
        private bool done, acted, sampled, checkedPhase, readyLogged, reconnecting, stopping;
        private string rejection;
        private Vector3 baselinePosition;
        private long baselineSymbols, baselineEchoes, baselineAudio;
        private uint firstStamp;
        private ulong initialLocal = ulong.MaxValue;
        private int secondPuzzle;
        private double nextAudio;
        private readonly byte[] tone = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly float[] inputCheck = new float[VoiceAudioBuffer.FrameSamples];
        private RoomTestRun Run => RoomTestRun.Active;

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-lobbySlot");
            if (!Debug.isDebugBuild || index < 0 || index + 1 >= args.Length || !int.TryParse(args[index + 1], out slot))
            { enabled = false; return; }
            int reject = Array.IndexOf(args, "-expectReject");
            rejection = reject >= 0 && reject + 1 < args.Length ? args[reject + 1] : null;
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>();
            Array.Fill(inputCheck, 0.25f);
            Application.targetFrameRate = 30;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 75) { Fail("timeout"); return; }
            if (rejection != null)
            {
                if (manager.IsConnectedClient) { Fail("extra client was admitted"); return; }
                if (!string.IsNullOrEmpty(manager.DisconnectReason))
                {
                    if (!manager.DisconnectReason.Contains(rejection)) { Fail("wrong rejection: " + manager.DisconnectReason); return; }
                    Pass("rejected: " + manager.DisconnectReason);
                }
                return;
            }
            if (checks == 12)
            {
                if (slot == 0 && manager.IsListening && manager.ServerTime.Time >= 49 && !stopping)
                { stopping = true; manager.Shutdown(); }
                if (!manager.IsListening && !manager.ShutdownInProgress && voice.Profiles.Count == 0 && voice.SymbolHistoryCount == 0)
                    Pass("12 phases; roles, permissions, restart, reconnect and host-stop cleanup");
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null || Run == null || !Run.IsSpawned) return;
            if (initialLocal == ulong.MaxValue) initialLocal = manager.LocalClientId;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            double elapsed = manager.ServerTime.Time - 12;
            if (elapsed < 0)
            {
                if (slot == 0 && manager.ConnectedClients.Count < 4 && Run.TryStartPvpRound()) { Fail("started below four players"); return; }
                if (slot == 0 && Run.Lobby.Count == 4 && !readyLogged)
                { readyLogged = true; Debug.Log("[BPVP-LOBBY-SMOKE] READY four players in lobby"); }
                return;
            }
            int next = (int)(elapsed / 3);
            if (next >= 12) { Fail("missed phase completion"); return; }
            if (phase != next)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = next; acted = sampled = checkedPhase = false;
                if (slot == 0) Configure();
            }
            if (done) return;
            double within = elapsed - phase * 3;
            bool walking = (phase == 2 || phase == 11) && within >= 0.8 && within < 1.5;
            local.SubmitTestInput(walking ? Vector2.up : Vector2.zero, 90);
            if (!sampled && within >= 0.5)
            {
                sampled = true; baselinePosition = local.transform.position;
                baselineSymbols = voice.SymbolsReceived; baselineEchoes = voice.SymbolEchoes; baselineAudio = voice.ReceivedPackets;
                if (phase == 1) firstStamp = Run.Stamp;
                if (phase == 8) secondPuzzle = FindAnyObjectByType<RoomCodeTerminal>().PuzzleId;
            }
            if (!acted && within >= 0.9)
            {
                acted = true;
                if (slot != 0 && (Run.TryStartPvpRound() || Run.TryEndPvpRound())) { Fail("client controlled the round"); return; }
                if (phase == 0 || phase == 7 || phase == 8)
                {
                    uint stamp = phase == 8 ? firstStamp : Run.Stamp;
                    local.SendTestStaleMovement(stamp, Vector2.up, 90);
                    voice.SendTestSymbols("0120", VoiceChannel.Proximity, stamp, voice.Revision);
                }
                if (phase == 3 || phase == 4)
                    voice.SendTestSymbols("0120", phase == 3 ? VoiceChannel.Proximity : VoiceChannel.Radio, Run.Stamp, voice.Revision);
                if (phase == 5 && Run.AssignedRole(manager.LocalClientId) == VoiceRole.Monster)
                {
                    var terminal = FindAnyObjectByType<RoomCodeTerminal>();
                    string answer = CodeSmokeProbe.ReadClueAnswer(terminal);
                    if (local.SendTestCode(terminal.NetworkObject, answer, 180)) { Fail("monster local code guard"); return; }
                    local.SendTestStaleCode(Run.Stamp, terminal.NetworkObject, answer, 180);
                }
                if (phase == 6 && manager.LocalClientId == FirstSurvivor())
                {
                    var terminal = FindAnyObjectByType<RoomCodeTerminal>();
                    if (!local.SendTestCode(terminal.NetworkObject, CodeSmokeProbe.ReadClueAnswer(terminal), 180))
                    { Fail("survivor code guard"); return; }
                }
                if (phase == 9 && slot == 3 && !reconnecting) StartCoroutine(Rejoin());
            }
            if ((phase == 0 || phase == 3 || phase == 4 || phase == 7) && within >= 1 && within < 1.8 &&
                Time.realtimeSinceStartupAsDouble >= nextAudio)
            {
                nextAudio = Time.realtimeSinceStartupAsDouble + 0.06;
                voice.SendTestFrame(phase == 4 ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
            }
            if (!checkedPhase && within >= 2.65) Check(local);
        }

        private void Configure()
        {
            if (phase == 1 || phase == 8 || phase == 11)
            { if (!Run.TryStartPvpRound()) Fail("host could not start four players"); return; }
            if (phase == 7) { if (!Run.TryEndPvpRound()) Fail("host could not end"); return; }
            if (phase == 3 || phase == 4)
            {
                uint beforeRejectedDisconnect = voice.Revision;
                voice.SimulateTestRejectedDisconnect();
                if (voice.Revision != beforeRejectedDisconnect) { Fail("rejected connection invalidated voice state"); return; }
                int survivor = 0;
                for (int i = 0; i < 4; i++)
                {
                    ulong id = Run.Lobby.PlayerAt(i);
                    Vector3 position = LegacySpawnExpected(i);
                    if (phase == 4)
                    {
                        if (id == Run.Lobby.Monster) position = new Vector3(-12, 0.1f, 2);
                        else { position = new Vector3(survivor == 0 ? -7 : survivor == 1 ? -3 : 0, 0.1f, -2); survivor++; }
                    }
                    manager.ConnectedClients[id].PlayerObject.GetComponent<LanPlayer>().ResetForRunOnServer(position);
                    voice.SetTestProfile(id, VoiceRole.Survivor, VoiceLifeState.Eliminated, 3, 3); // Must be ignored.
                }
            }
            if (phase == 5 || phase == 6)
            {
                ulong id = phase == 5 ? Run.Lobby.Monster : FirstSurvivor();
                if (phase == 6) manager.ConnectedClients[Run.Lobby.Monster].PlayerObject.GetComponent<LanPlayer>()
                    .ResetForRunOnServer(new Vector3(-12, 0.1f, 2));
                manager.ConnectedClients[id].PlayerObject.GetComponent<LanPlayer>().ResetForRunOnServer(RoomTestRun.Active.Terminal.StandingFeet);
            }
        }

        private ulong FirstSurvivor()
        { for (int i = 0; i < 4; i++) if (Run.AssignedRole(Run.Lobby.PlayerAt(i)) == VoiceRole.Survivor) return Run.Lobby.PlayerAt(i); return ulong.MaxValue; }

        private void Check(LanPlayer local)
        {
            bool lobby = phase == 0 || phase == 7 || phase == 9 || phase == 10;
            if (phase == 0 || phase == 1 || phase == 7)
            {
                bool canSetup = lobby || Run.AssignedRole(manager.LocalClientId) == VoiceRole.Survivor;
                long sent = voice.SentPackets;
                if (voice.TestCanSetupMicrophone() != canSetup) { Fail("local microphone setup permission"); return; }
                voice.ProcessTestMicrophoneFrame(inputCheck, lobby ? VoiceChannel.Proximity : VoiceChannel.Unknown);
                if (voice.SentPackets != sent || Mathf.Abs(voice.TestMicrophoneLevel - (canSetup ? 0.25f : 0)) > 0.001f)
                { Fail("local input check transmitted or meter mismatch"); return; }
                Debug.Log("[BPVP-MIC-SETUP] PASS phase=" + phase + " slot=" + slot + " localOnly=True canSetup=" + canSetup);
            }
            if (Run.PvpRunning == lobby || !Run.PvpEnabled || Run.Lobby.Count != 4) { Fail("phase/roster mismatch"); return; }
            int monsters = 0, survivors = 0;
            for (int i = 0; i < 4; i++)
            {
                ulong id = Run.Lobby.PlayerAt(i); var role = Run.AssignedRole(id);
                if (role == VoiceRole.Monster) monsters++; if (role == VoiceRole.Survivor) survivors++;
                if (!voice.Profiles.TryGetValue(id, out var profile) || profile.Role != role || profile.Life != VoiceLifeState.Free)
                { Fail("voice role override/mismatch"); return; }
            }
            if (monsters != (lobby ? 0 : 1) || survivors != (lobby ? 0 : 3)) { Fail("role counts"); return; }
            if ((phase == 0 || phase == 7 || phase == 8) &&
                (Vector3.Distance(local.transform.position, baselinePosition) > 0.15f || voice.SymbolsReceived != baselineSymbols ||
                voice.SymbolEchoes != baselineEchoes || voice.ReceivedPackets != baselineAudio))
            { Fail("blocked input or communication escaped"); return; }
            if ((phase == 2 || phase == 11) && Vector3.Distance(local.transform.position, baselinePosition) < 0.5f)
            { Fail("fresh owned movement failed"); return; }
            if (phase == 3 || phase == 4)
            {
                bool monster = Run.AssignedRole(manager.LocalClientId) == VoiceRole.Monster;
                int expected = phase == 3 ? monster ? 3 : 2 : monster ? 0 : manager.LocalClientId == FirstSurvivor() ? 2 : 1;
                if (voice.SymbolsReceived - baselineSymbols != expected || voice.SymbolEchoes - baselineEchoes != (monster ? 0 : 1) ||
                    (expected == 0 ? voice.ReceivedPackets != baselineAudio : voice.ReceivedPackets - baselineAudio < expected * 5))
                { Fail("assigned-role delivery: symbols=" + (voice.SymbolsReceived - baselineSymbols) + " expected=" + expected +
                    " echoes=" + (voice.SymbolEchoes - baselineEchoes) + " audio=" + (voice.ReceivedPackets - baselineAudio)); return; }
            }
            var terminal = FindAnyObjectByType<RoomCodeTerminal>();
            if ((phase == 5 || phase == 8) && terminal.IsSolved) { Fail("monster solved or restart retained solution"); return; }
            if ((phase == 6 || phase == 7) && !terminal.IsSolved) { Fail("survivor solve / lobby preservation"); return; }
            if (phase == 9 || phase == 10)
            {
                if (Run.Lobby.Reason != PvpStopReason.PlayerLeft || terminal.PuzzleId != secondPuzzle ||
                    (slot == 3 && manager.LocalClientId == initialLocal)) { Fail("disconnect/rejoin outcome"); return; }
            }
            if (phase == 11 && Run.Lobby.Round != 3) { Fail("round generation"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-LOBBY-SMOKE] phase=" + phase + " slot=" + slot + " local=" + manager.LocalClientId +
                " round=" + Run.Lobby.Round + " state=" + Run.Lobby.Phase + " monster=" + Run.Lobby.Monster);
        }

        private IEnumerator Rejoin()
        {
            reconnecting = true; manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            if (!manager.StartClient()) Fail("rejoin failed");
        }
        private void Pass(string message) { done = true; Debug.Log("[BPVP-LOBBY-SMOKE] PASS slot=" + slot + " " + message); Application.Quit(0); }
        // Independent expected positions for the unchanged original greybox fixture.
        private static Vector3 LegacySpawnExpected(int slot) =>
            new Vector3(slot % 2 == 0 ? -12 : -9, 0.1f, slot < 2 ? -2 : 2);

        private void Fail(string message) { done = true; Debug.LogError("[BPVP-LOBBY-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + message); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
