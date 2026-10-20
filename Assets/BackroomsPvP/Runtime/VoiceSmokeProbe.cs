using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Synthetic PCM only; never accesses the microphone. Enabled explicitly in development builds.
    public sealed class VoiceSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanVoice voice;
        private int phase = -1;
        private bool baseline, checkedPhase, done;
        private bool burstSent;
        private long received, playback, dropped;
        private double nextSend;
        private readonly byte[] tone = new byte[VoiceAudioBuffer.FrameBytes];
        private static readonly string[] Names = { "proximity", "adjacent radio", "blocked 1-3 radio", "acoustic separation",
            "monster listens", "monster radio blocked", "prisoner radio", "eliminated client", "eliminated host",
            "listener mute", "out of range", "restored proximity" };

        private void Start()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-voiceSmoke") < 0)
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>();
            Application.targetFrameRate = 60;
            var samples = new float[VoiceAudioBuffer.FrameSamples];
            for (int i = 0; i < samples.Length; i++) samples[i] = 0.1f * Mathf.Sin(i * 2 * Mathf.PI * 400 / VoiceAudioBuffer.SampleRate);
            VoiceAudioBuffer.Encode(samples, tone);
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 60) { Fail("timeout"); return; }
            if (!manager.IsConnectedClient) return;
            double t = manager.ServerTime.Time - 8;
            if (t < 0) return;
            int nextPhase = (int)(t / 3);
            if (nextPhase >= Names.Length)
            {
                if (manager.IsServer && t < Names.Length * 3 + 1.5) return;
                if (phase != Names.Length - 1 || !checkedPhase) { Fail("incomplete phases"); return; }
                Debug.Log("[BPVP-VOICE-SMOKE] PASS phases=12. Synthetic PCM transport and routing; physical hearing/microphones not tested.");
                done = true; manager.Shutdown(); Application.Quit(0); return;
            }
            if (nextPhase != phase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; baseline = checkedPhase = burstSent = false;
                if (voice.Profiles.Count != 2) { Fail("expected two participants"); return; }
                if (manager.IsServer) Configure(phase);
                voice.SetListeningMuted(phase == 9 && !manager.IsServer);
            }
            double within = t - phase * 3;
            if (!baseline && within >= 0.5)
            { received = voice.ReceivedPackets; playback = voice.PlaybackPackets; dropped = voice.DroppedPackets; baseline = true; }
            if (within >= 0.75 && within < 2.0 && Time.realtimeSinceStartupAsDouble >= nextSend)
            {
                nextSend = Time.realtimeSinceStartupAsDouble + 0.04;
                bool radio = phase == 1 || phase == 2 || phase == 5 || phase == 6 || phase == 8;
                voice.SendTestFrame(radio ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
                if (!manager.IsServer)
                {
                    voice.SendMalformedTestFrame();
                    voice.SendReplayAndForgedTestFrames(radio ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
                    if (phase == 11 && !burstSent)
                    {
                        for (int i = 0; i < 100; i++) voice.SendTestFrame(VoiceChannel.Proximity, tone);
                        burstSent = true;
                    }
                }
            }
            if (baseline && !checkedPhase && within >= 2.5)
            {
                if (manager.IsServer && (phase == 10 || phase == 11))
                {
                    float distance = ParticipantDistance();
                    if ((phase == 10 && distance <= VoiceRoutingPolicy.DefaultProximityRange) ||
                        (phase == 11 && distance > VoiceRoutingPolicy.DefaultProximityRange))
                    { Fail("distance fixture invalid: " + distance); return; }
                    Debug.Log("[BPVP-VOICE-SMOKE] server distance=" + distance);
                }
                bool allowed = phase == 0 || phase == 1 || phase == 6 || phase == 9 || phase == 11 ||
                               (phase == 4 && !manager.IsServer);
                long delta = voice.ReceivedPackets - received, play = voice.PlaybackPackets - playback;
                bool shouldPlay = allowed && !(phase == 9 && !manager.IsServer);
                if ((allowed ? delta < 10 : delta != 0) || (shouldPlay ? play < 10 : play != 0))
                { Fail(Names[phase] + " received=" + delta + " playback=" + play + " allowed=" + allowed); return; }
                if (manager.IsServer && voice.DroppedPackets <= dropped) { Fail("malformed packet was not rejected"); return; }
                if (phase == 11 && manager.IsServer && delta > 72) { Fail("packet burst exceeded rate bound: " + delta); return; }
                Debug.Log("[BPVP-VOICE-SMOKE] phase=" + phase + " " + Names[phase] + " received=" + delta +
                    " playback=" + play + " consumed=" + voice.ConsumedTestSamples());
                checkedPhase = true;
            }
        }

        private void Configure(int step)
        {
            ulong peer = ulong.MaxValue;
            foreach (ulong id in voice.Profiles.Keys) if (id != NetworkManager.ServerClientId) peer = id;
            if (peer == ulong.MaxValue) { Fail("missing client"); return; }
            var client = manager.ConnectedClients[peer].PlayerObject;
            PlacePlayer(manager.ConnectedClients[NetworkManager.ServerClientId].PlayerObject, new Vector3(-2, 0.1f, -2));
            PlacePlayer(client, new Vector3(step == 10 ? 8 : 2, 0.1f, -2));
            voice.SetTestProfile(0, VoiceRole.Survivor, step == 8 ? VoiceLifeState.Eliminated : VoiceLifeState.Free, 1, 0);
            var role = step == 4 || step == 5 ? VoiceRole.Monster : VoiceRole.Survivor;
            var life = step == 6 ? VoiceLifeState.Imprisoned : step == 7 ? VoiceLifeState.Eliminated : VoiceLifeState.Free;
            voice.SetTestProfile(peer, role, life, step == 2 ? 3 : 2, step == 3 ? 1 : 0);
        }

        private static void PlacePlayer(NetworkObject player, Vector3 position)
        {
            // Resync the physics controller as well as the authoritative network transform.
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, Vector3.one);
            Physics.SyncTransforms();
            controller.enabled = true;
        }

        private float ParticipantDistance()
        {
            Vector3 host = manager.ConnectedClients[NetworkManager.ServerClientId].PlayerObject.transform.position;
            foreach (var client in manager.ConnectedClients.Values)
                if (client.ClientId != NetworkManager.ServerClientId)
                    return Vector3.Distance(host, client.PlayerObject.transform.position);
            return float.NaN;
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-VOICE-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
