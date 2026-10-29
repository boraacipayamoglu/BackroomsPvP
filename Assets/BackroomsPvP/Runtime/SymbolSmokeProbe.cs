using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Local two-player routing fixture; no microphone or real user messages.
    public sealed class SymbolSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private static readonly string[] Names = { "nearby", "room boundary", "same-sector 1 radio", "radio 1-3 blocked",
            "same-sector 3 radio", "nearby distance", "monster hears nearby", "monster radio blocked", "prisoner radio",
            "eliminated blocked", "mute all", "bounded validated traffic", "outside map", "rejoin and individual mute",
            "completion clears messages", "restart rejects old run and accepts fresh messages" };
        private NetworkManager manager;
        private LanVoice voice;
        private bool host, done, sampled, acted, staleChecked, secondAct, checkedPhase, rejoining;
        private int phase = -1, checks;
        private long received, displayed, echoes, dropped;
        private ulong originalPeer;

        private void Start()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-symbolSmoke") < 0)
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>(); host = manager.IsServer;
            // LanSession.Start may run after this Start; use the explicit fixture launch role.
            host = Array.IndexOf(Environment.GetCommandLineArgs(), "-lanHost") >= 0;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 65) { Fail("timeout"); return; }
            if (checks == Names.Length)
            {
                if (manager.ServerTime.Time >= (host ? 57.5 : 56.5))
                { done = true; Debug.Log("[BPVP-SYMBOL-SMOKE] PASS phases=16; routing, profiles, mutes, validation, reconnect and restart. No microphone."); Application.Quit(0); }
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null || RoomTestRun.Active == null) return;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            local.SubmitTestInput(Vector2.zero, 90);
            double elapsed = manager.ServerTime.Time - 8;
            if (elapsed < 0) return;
            int next = (int)(elapsed / 3);
            if (next >= Names.Length) { Fail("incomplete phases"); return; }
            if (phase != next)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = next; sampled = acted = staleChecked = secondAct = checkedPhase = false;
                if (host) Configure();
                if (done) return;
                voice.SetListeningMuted(phase == 10 && !host);
                if (!host) voice.SetTestSymbolMute(NetworkManager.ServerClientId, phase == 13);
            }
            double within = elapsed - phase * 3;
            if (!sampled && within >= 0.6)
            {
                sampled = true; received = voice.SymbolsReceived; displayed = voice.SymbolsDisplayed;
                echoes = voice.SymbolEchoes; dropped = voice.SymbolsDropped;
                if ((phase == 13 || phase == 14 || phase == 15) && voice.SymbolHistoryCount != 0)
                { Fail("old history survived rejoin/completion/restart"); return; }
            }
            if (!acted && within >= 0.9)
            {
                acted = true;
                uint stamp = RoomTestRun.Active.Stamp;
                var channel = RadioPhase() ? VoiceChannel.Radio : VoiceChannel.Proximity;
                if (phase == 15) voice.SendTestSymbols("+X=+", channel, 2, voice.Revision);
                else
                {
                    // Raw path deliberately reaches server validation for forbidden senders/completed runs.
                    voice.SendTestSymbols("+X=+", channel, stamp, voice.Revision);
                    if (!host && phase == 11)
                    {
                        voice.SendTestSymbols("+X=+", channel, stamp, voice.Revision, replay: true);
                        voice.SendTestSymbols("<bad", channel, stamp, voice.Revision);
                        voice.SendTestSymbols("12345", channel, stamp, voice.Revision);
                        voice.SendTestSymbols("1", VoiceChannel.Unknown, stamp, voice.Revision);
                        voice.SendTestSymbols("1", channel, stamp, voice.Revision - 1);
                        voice.SendTestSymbols("1", channel, stamp, voice.Revision, forge: true);
                        for (int i = 0; i < 8; i++) voice.SendTestSymbols("1", channel, stamp, voice.Revision);
                    }
                }
            }
            if (!staleChecked && phase == 15 && within >= 1.4)
            {
                staleChecked = true;
                if (voice.SymbolEchoes != echoes || voice.SymbolsReceived != received || voice.SymbolHistoryCount != 0)
                { Fail("old-run message reached the restarted test"); return; }
            }
            // Allow both peers to observe rejection before either sends a valid new-run message.
            if (!secondAct && phase == 15 && within >= 1.9)
            {
                secondAct = true;
                if (!voice.TrySendSymbols("0120", VoiceChannel.Proximity)) { Fail("fresh message not sent"); return; }
            }
            if (!checkedPhase && within >= 2.6) Check();
            if (!host && phase == 12 && checkedPhase && within >= 2.7 && !rejoining) StartCoroutine(Rejoin());
        }

        private bool RadioPhase() => phase == 2 || phase == 3 || phase == 4 || phase == 7 || phase == 8 || phase == 12;

        private void Configure()
        {
            if (phase == 15)
            {
                if (!RoomTestRun.Active.TryRestart()) Fail("host restart failed");
                return;
            }
            if (phase == 13)
            {
                // Reconnection can finish just after this phase boundary; the client spawns in Room 1.
                Place(manager.LocalClient.PlayerObject, new Vector3(-12, 0.1f, -2));
                return;
            }
            ulong peer = Peer();
            if (peer == ulong.MaxValue || !manager.ConnectedClients.TryGetValue(peer, out var client) || client.PlayerObject == null)
            { Fail("missing client"); return; }
            if (phase == 0) originalPeer = peer;
            Vector3 a = new Vector3(-12, 0.1f, -2), b = new Vector3(-9, 0.1f, -2);
            if (phase == 1 || phase == 7) { a.x = -6; b.x = -4; }
            if (phase == 3) b.x = 10;
            if (phase == 4) { a.x = 6; b.x = 10; }
            if (phase == 5) { a = new Vector3(-14, 0.1f, -4); b = new Vector3(-6, 0.1f, 4); }
            if (phase == 12)
            {
                var bounds=RoomTestRun.Active.Session.Rooms.VoiceBounds;
                b=bounds.transform.TransformPoint(new Vector3(10,0.1f,bounds.LocalMax.z+1));
            }
            if (phase == 14)
            {
                var terminal = FindAnyObjectByType<RoomCodeTerminal>();
                if (terminal.SubmitOnServer(new FixedString32Bytes(CodeSmokeProbe.ReadClueAnswer(terminal))) != CodeSubmitResult.Accepted)
                { Fail("completion setup could not solve terminal"); return; }
                a = new Vector3(17, 0.1f, 0);
            }
            Place(manager.LocalClient.PlayerObject, a); Place(client.PlayerObject, b);
            voice.SetTestProfile(0, VoiceRole.Survivor, VoiceLifeState.Free, 1, 1);
            voice.SetTestProfile(peer, phase == 6 || phase == 7 ? VoiceRole.Monster : VoiceRole.Survivor,
                phase == 8 ? VoiceLifeState.Imprisoned : phase == 9 ? VoiceLifeState.Eliminated : VoiceLifeState.Free, 1, 1);
        }

        private void Check()
        {
            bool receives = phase == 0 || phase == 2 || phase == 4 || phase == 8 || phase == 10 || phase == 11 || phase == 13 || phase == 15 ||
                (phase == 6 && !host);
            bool shows = receives && !(!host && (phase == 10 || phase == 13));
            bool acceptsOwn = phase != 14 && (host || (phase != 6 && phase != 7 && phase != 9 && phase != 12));
            long got = voice.SymbolsReceived - received, shown = voice.SymbolsDisplayed - displayed, own = voice.SymbolEchoes - echoes;
            if (got != (receives ? 1 : 0) || shown != (shows ? 1 : 0) || own != (acceptsOwn ? 1 : 0))
            { Fail("counts got=" + got + " shown=" + shown + " echo=" + own); return; }
            if (phase == 11 && host && voice.SymbolsDropped - dropped < 13) { Fail("invalid/burst messages were not rejected"); return; }
            if (phase == 13 && host && (Peer() == ulong.MaxValue || Peer() == originalPeer)) { Fail("client did not reconnect"); return; }
            if (phase == 14 && (!RoomTestRun.Active.IsComplete || voice.SymbolHistoryCount != 0)) { Fail("completion did not clear messages"); return; }
            if (phase == 15 && (RoomTestRun.Active.IsComplete || voice.LastSymbolText != "0120")) { Fail("new-run text/leading zero mismatch"); return; }
            if (voice.SymbolHistoryCount > 4) { Fail("history is unbounded"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-SYMBOL-SMOKE] phase=" + phase + " " + Names[phase] + " received=" + got + " shown=" + shown + " echo=" + own);
        }

        private ulong Peer()
        { foreach (ulong id in manager.ConnectedClientsIds) if (id != 0) return id; return ulong.MaxValue; }

        private static void Place(NetworkObject player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, 90, 0), Vector3.one);
            controller.enabled = true; Physics.SyncTransforms();
        }

        private IEnumerator Rejoin()
        {
            rejoining = true; manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);
            if (!manager.StartClient()) Fail("rejoin failed");
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-SYMBOL-SMOKE] FAIL phase=" + phase + " " + reason); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
