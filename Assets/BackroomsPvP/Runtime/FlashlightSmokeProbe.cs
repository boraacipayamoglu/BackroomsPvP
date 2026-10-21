using System;
using System.Collections;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    // Opt-in development integration test. No synthetic actions occur during normal play.
    public sealed class FlashlightSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private bool host, initialized, checkedPhase, acted, rejoining, rejoined, finished;
        private int phase = -1, checks;
        private int stoppedFrame = -1;
        private ulong originalClient;
        private string renderDirectory;
        private static readonly string[] Names = { "late join", "independent lights and aim", "host off",
            "client off and rendered beam", "reconnect state", "independent toggles after reconnect" };

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-flashlightSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            int index = Array.IndexOf(args, "-flashlightRenderOutput");
            if (index >= 0 && index + 1 < args.Length) renderDirectory = args[index + 1];
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (finished) return;
            if (Time.realtimeSinceStartupAsDouble > 55) { Fail("timeout"); return; }
            if (checks == Names.Length)
            {
                if (host && manager.IsListening && manager.ServerTime.Time >= 29) manager.Shutdown();
                if (!manager.IsListening && !manager.ShutdownInProgress)
                {
                    // NGO uses Object.Destroy for despawned players. Their lights must
                    // be disabled now, but object removal completes at the end of this frame.
                    if (stoppedFrame < 0)
                    {
                        foreach (var light in FindObjectsByType<Light>())
                            if (light.name == "Flashlight" && light.enabled)
                            { Fail("light still enabled after disconnect"); return; }
                        stoppedFrame = Time.frameCount;
                        return;
                    }
                    if (Time.frameCount <= stoppedFrame) return;
                    foreach (var light in FindObjectsByType<Light>())
                        if (light.name == "Flashlight") { Fail("orphan light after disconnect"); return; }
                    finished = true;
                    Debug.Log("[BPVP-LIGHT-SMOKE] PASS phases=6; late join, ownership, aim, reconnect and cleanup.");
                    Application.Quit(0);
                }
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            double time = manager.ServerTime.Time;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            if (host && !initialized && time >= 2)
            {
                if (local.FlashlightIsOn || local.TestFlashlight.enabled) { Fail("new host light must start off"); return; }
                local.TryToggleFlashlight(); initialized = true;
                Debug.Log("[BPVP-LIGHT-SMOKE] Host light on before client joins.");
            }
            if (time < 10) return;
            int nextPhase = (int)((time - 10) / 3);
            if (nextPhase >= Names.Length) { Fail("incomplete phases"); return; }
            if (nextPhase != phase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; checkedPhase = acted = false;
            }
            double within = time - 10 - phase * 3;
            LanPlayer hostPlayer = null, clientPlayer = null;
            foreach (var player in FindObjectsByType<LanPlayer>())
            {
                if (player.OwnerClientId == NetworkManager.ServerClientId) hostPlayer = player;
                else clientPlayer = player;
                if (!player.IsOwner && player.TryToggleFlashlight()) { Fail("remote object accepted local toggle"); return; }
            }
            if (phase == 0 && clientPlayer != null) originalClient = clientPlayer.OwnerClientId;
            float yaw = phase == 1 || phase == 2 ? (host ? 35 : -45) : 0;
            float pitch = phase == 1 || phase == 2 ? (host ? 25 : -30) : host ? 18 : 0;
            if (phase == 0) pitch = 0;
            local.SubmitTestInput(Vector2.zero, yaw, pitch);
            if (!acted && within >= 0.3)
            {
                if ((phase == 1 && !host) || (phase == 2 && host) || phase == 3 || phase == 5)
                    local.TryToggleFlashlight();
                acted = true;
            }
            // Invalid network aim requests must not poison replicated state.
            if (phase == 2) local.SendTestPitch(float.NaN);
            if (!checkedPhase && within >= 2)
            {
                if (hostPlayer == null || clientPlayer == null) { Fail("expected two players"); return; }
                bool expectedHost = phase != 2 && phase != 5;
                bool expectedClient = phase == 1 || phase == 2 || phase == 5;
                if (!CheckLight(hostPlayer, expectedHost, phase == 1 || phase == 2 ? 35 : 0,
                    phase == 1 || phase == 2 ? 25 : phase == 0 ? 0 : 18) ||
                    !CheckLight(clientPlayer, expectedClient, phase == 1 || phase == 2 ? -45 : 0,
                    phase == 1 || phase == 2 ? -30 : 0)) return;
                if (phase == 4 && (clientPlayer.OwnerClientId == originalClient || (!host && !rejoined)))
                { Fail("client did not reconnect with a new player"); return; }
                if (phase == 3 && host && !string.IsNullOrEmpty(renderDirectory))
                {
                    try { CheckRenderedBeam(hostPlayer); }
                    catch (Exception error) { Fail("render check: " + error.Message); return; }
                }
                checkedPhase = true; checks++;
                Debug.Log("[BPVP-LIGHT-SMOKE] phase=" + phase + " " + Names[phase] +
                    " host=" + hostPlayer.FlashlightIsOn + " client=" + clientPlayer.FlashlightIsOn +
                    " clientId=" + clientPlayer.OwnerClientId);
            }
            if (phase == 3 && !host && checkedPhase && within >= 2.3 && !rejoining)
                StartCoroutine(Rejoin());
        }

        private bool CheckLight(LanPlayer player, bool expected, float yaw, float pitch)
        {
            var light = player.TestFlashlight;
            if (player.FlashlightIsOn != expected || light == null || light.enabled != expected ||
                float.IsNaN(player.FlashlightAimPitch) || Math.Abs(player.FlashlightAimPitch - pitch) > 0.1f ||
                Vector3.Angle(light.transform.forward, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward) > 2)
            { Fail("light state/aim mismatch for player " + player.OwnerClientId); return false; }
            return true;
        }

        private IEnumerator Rejoin()
        {
            rejoining = true;
            manager.Shutdown();
            while (manager.ShutdownInProgress || manager.IsListening) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (!manager.StartClient()) { Fail("could not restart client"); yield break; }
            rejoined = true;
        }

        private void CheckRenderedBeam(LanPlayer player)
        {
            Directory.CreateDirectory(renderDirectory);
            var light = player.TestFlashlight;
            var target = new RenderTexture(640, 360, 24);
            var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(player.LocalCamera, request))
                    throw new InvalidOperationException("URP camera render request unavailable");
                Color32[] off = null;
                int litPixels = 0;
                for (int sample = 0; sample < 2; sample++)
                {
                    light.enabled = sample == 1;
                    RenderPipeline.SubmitRenderRequest(player.LocalCamera, request);
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); image.Apply();
                    File.WriteAllBytes(Path.Combine(renderDirectory, sample == 0 ? "flashlight-off.png" : "flashlight-on.png"),
                        image.EncodeToPNG());
                    var pixels = image.GetPixels32();
                    if (sample == 0) off = pixels;
                    else for (int i = 0; i < pixels.Length; i++)
                        if ((pixels[i].r + pixels[i].g + pixels[i].b) - (off[i].r + off[i].g + off[i].b) > 30) litPixels++;
                }
                if (litPixels < 100) throw new InvalidOperationException("beam did not illuminate enough pixels: " + litPixels);
                Debug.Log("[BPVP-LIGHT-SMOKE] Rendered spotlight brightened pixels=" + litPixels);
            }
            finally
            {
                light.enabled = player.FlashlightIsOn;
                RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(image);
            }
        }

        private void Fail(string reason)
        {
            finished = true;
            Debug.LogError("[BPVP-LIGHT-SMOKE] FAIL " + reason);
            manager.Shutdown(); Application.Quit(2);
        }
#endif
    }
}
