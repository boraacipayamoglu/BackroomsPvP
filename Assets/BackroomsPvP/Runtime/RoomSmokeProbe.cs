using System;
using System.Collections;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    // Development-only two-process check. Uses synthetic PCM, never microphone capture.
    public sealed class RoomSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanVoice voice;
        private bool host, baseline, checkedPhase, done, rejoining;
        private int phase = -1, checks;
        private long received;
        private double nextSend;
        private ulong originalPeer;
        private string renderDirectory;
        private readonly byte[] tone = new byte[VoiceAudioBuffer.FrameBytes];
        private static readonly string[] Names = { "same room proximity", "door boundary blocks proximity",
            "room 1-2 radio", "room 1-3 radio blocked", "room 2-3 radio", "walk through doorway",
            "wall collision and ignored room override", "outside map fails closed", "rejoin gets current rooms", "restored proximity" };
        private static readonly int[] HostRooms = { 1, 1, 1, 1, 2, 1, 1, 1, 3, 2 };
        private static readonly int[] ClientRooms = { 1, 2, 2, 3, 3, 2, 1, 0, 1, 2 };

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-roomSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            int outputIndex = Array.IndexOf(args, "-roomsRenderOutput");
            if (outputIndex >= 0 && outputIndex + 1 < args.Length) renderDirectory = args[outputIndex + 1];
            Application.targetFrameRate = 60;
            var samples = new float[VoiceAudioBuffer.FrameSamples];
            for (int i = 0; i < samples.Length; i++) samples[i] = 0.1f * Mathf.Sin(i * 2 * Mathf.PI * 400 / VoiceAudioBuffer.SampleRate);
            VoiceAudioBuffer.Encode(samples, tone);
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 60) { Fail("timeout"); return; }
            if (checks == Names.Length)
            {
                if (host && manager.IsListening && manager.ServerTime.Time >= 39) manager.Shutdown();
                if (!manager.IsListening && !manager.ShutdownInProgress)
                {
                    if (voice.Profiles.Count != 0) { Fail("profiles remained after shutdown"); return; }
                    Debug.Log("[BPVP-ROOM-SMOKE] PASS phases=10; rooms, movement, collision, voice routing, reconnect and cleanup. No microphones.");
                    done = true; Application.Quit(0);
                }
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            double t = manager.ServerTime.Time - 8;
            if (t < 0) return;
            int nextPhase = (int)(t / 3);
            if (nextPhase >= Names.Length) { Fail("incomplete phases"); return; }
            if (nextPhase != phase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; baseline = checkedPhase = false;
                if (host) Configure();
            }
            double within = t - phase * 3;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            bool walk = !host && within >= 0.2 && within < 1.8 &&
                (phase == 6 || (phase == 5 && local.transform.position.x < -3.2f));
            local.SubmitTestInput(walk ? Vector2.up : Vector2.zero, 90);
            // Clients cannot use the host-only diagnostic setter to claim another room or role.
            if (!host) voice.SetTestProfile(manager.LocalClientId, VoiceRole.Monster, VoiceLifeState.Free, 3, 1);
            if (!baseline && within >= 1.2) { received = voice.ReceivedPackets; baseline = true; }
            bool radio = phase == 2 || phase == 3 || phase == 4 || phase == 5 || phase == 7 || phase == 8;
            if (within >= 1.4 && within < 2.4 && Time.realtimeSinceStartupAsDouble >= nextSend)
            {
                nextSend = Time.realtimeSinceStartupAsDouble + 0.04;
                voice.SendTestFrame(radio ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
            }
            if (!checkedPhase && within >= 2.7)
            {
                if (voice.Profiles.Count != 2) { Fail("expected two profiles"); return; }
                ulong peer = Peer();
                if (phase == 0) originalPeer = peer;
                if (!CheckProfile(0, HostRooms[phase]) || !CheckProfile(peer, ClientRooms[phase])) return;
                bool allowed = phase == 0 || phase == 2 || phase == 4 || phase == 5 || phase == 6 || phase == 9;
                long delta = voice.ReceivedPackets - received;
                if (allowed ? delta < 8 : delta != 0) { Fail("route phase=" + phase + " received=" + delta); return; }
                if (phase == 8 && peer == originalPeer) { Fail("client did not rejoin with a new player"); return; }
                if (host && phase == 6 && manager.ConnectedClients[peer].PlayerObject.transform.position.x > -5.3f)
                { Fail("player passed through partition wall"); return; }
                if (host && phase == 0 && !string.IsNullOrEmpty(renderDirectory))
                {
                    try
                    {
                        RenderPreview(GetComponent<LanSession>().OverviewCamera, "rooms-overview.png");
                        RenderPreview(local.LocalCamera, "rooms-player.png");
                    }
                    catch (Exception error) { Fail("preview: " + error.Message); return; }
                }
                checkedPhase = true; checks++;
                Debug.Log("[BPVP-ROOM-SMOKE] phase=" + phase + " " + Names[phase] + " hostRoom=" + HostRooms[phase] +
                    " clientRoom=" + ClientRooms[phase] + " clientId=" + peer + " received=" + delta);
            }
            if (phase == 7 && !host && checkedPhase && within >= 2.8 && !rejoining) StartCoroutine(Rejoin());
        }

        private void Configure()
        {
            var hostPlayer = manager.ConnectedClients[0].PlayerObject;
            if (phase == 8) { Place(hostPlayer, new Vector3(10, 0.1f, 0)); return; }
            ulong peer = Peer();
            if (peer == ulong.MaxValue || !manager.ConnectedClients.TryGetValue(peer, out var client))
            { Fail("missing client"); return; }
            Vector3 a = new Vector3(-10, 0.1f, 0), b = new Vector3(-7, 0.1f, 0);
            if (phase == 1 || phase == 2) { a.x = -6; b.x = -4; }
            if (phase == 3) b.x = 10;
            if (phase == 4) { a.x = 4; b.x = 6; }
            if (phase == 0 && !RoomTestRun.Active.TryShiftWall()) { Fail("neutral Host wall shift rejected"); return; }
            if (phase == 5) { a.x = -12; b.z = ShiftingWallState.PassageCenter(RoomTestRun.Active.Wall.Layout); }
            if (phase == 6) { a.z = b.z = 3; }
            if (phase == 7)
            {
                var bounds=GetComponent<LanSession>().Rooms.VoiceBounds;
                b=bounds.transform.TransformPoint(new Vector3(10,0.1f,bounds.LocalMax.z+1));
            }
            if (phase == 9) { a.x = -2; b.x = 2; }
            Place(hostPlayer, a); Place(client.PlayerObject, b);
            if (phase == 6) voice.SetTestProfile(peer, VoiceRole.Survivor, VoiceLifeState.Free, 3, 1);
        }

        private bool CheckProfile(ulong id, int room)
        {
            if (!voice.Profiles.TryGetValue(id, out var p) || p.Room != room || p.Area != RoomLayout.AreaForRoom(room) || p.Role != VoiceRole.Survivor)
            { Fail("profile mismatch player=" + id + " expected room=" + room); return false; }
            return true;
        }

        private ulong Peer()
        { foreach (ulong id in voice.Profiles.Keys) if (id != 0) return id; return ulong.MaxValue; }

        private static void Place(NetworkObject player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, 90, 0), Vector3.one);
            Physics.SyncTransforms(); controller.enabled = true;
        }

        private IEnumerator Rejoin()
        {
            rejoining = true; manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            if (!manager.StartClient()) Fail("could not rejoin");
        }

        private void RenderPreview(Camera camera, string fileName)
        {
            Directory.CreateDirectory(renderDirectory);
            var target = new RenderTexture(960, 540, 24);
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new InvalidOperationException("URP render request unavailable");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(renderDirectory, fileName), image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(image); }
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-ROOM-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
