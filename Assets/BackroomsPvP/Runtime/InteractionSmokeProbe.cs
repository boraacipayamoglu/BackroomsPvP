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
    // Opt-in integration fixture; ordinary play never sends these synthetic requests.
    public sealed class InteractionSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private RoomSwitch panel;
        private bool host, prepared, initialToggle, acted, checkedPhase, rejoining, stopped, restarted, done;
        private bool renderedOff, renderedOn;
        private int phase = -1, checks;
        private ulong firstClient;
        private double restartTime;
        private string renderDirectory;
        private static readonly bool[] Expected = { true, false, false, false, false, false, true, true, false, true };
        private static readonly string[] Names = { "late join gets ON", "client switches OFF", "distance rejected",
            "looking away rejected", "wall blocks request", "non-owner and invalid requests rejected",
            "burst accepts only one", "rejoin keeps ON", "host switches OFF", "client restores ON" };

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-interactionSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            int index = Array.IndexOf(args, "-interactionRenderOutput");
            if (index >= 0 && index + 1 < args.Length) renderDirectory = args[index + 1];
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 65) { Fail("timeout"); return; }
            if (checks == Expected.Length)
            {
                if (host && !stopped && manager.ServerTime.Time >= 41)
                { stopped = true; manager.Shutdown(); }
                if (!manager.IsListening && !manager.ShutdownInProgress)
                {
                    if (!host) { Pass("client: state replication and host shutdown"); return; }
                    if (!restarted)
                    {
                        restarted = true; restartTime = Time.realtimeSinceStartupAsDouble;
                        if (!manager.StartHost()) Fail("rehost failed");
                    }
                }
                if (host && restarted && Time.realtimeSinceStartupAsDouble > restartTime + 1)
                {
                    panel = FindAnyObjectByType<RoomSwitch>();
                    if (panel == null || !panel.IsSpawned || panel.IsOn || panel.Label.text != "TEST PANEL\nOFF")
                    { Fail("rehost did not reset panel and its label"); return; }
                    Pass("host: validation, replication and OFF after rehost");
                }
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            panel = FindAnyObjectByType<RoomSwitch>();
            if (panel == null || !panel.IsSpawned) return;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            local.SubmitTestInput(Vector2.zero, 90);
            double time = manager.ServerTime.Time;
            if (host && !prepared && time >= 1)
            { Place(local.NetworkObject, new Vector3(-7, 0.1f, 3)); prepared = true; }
            if (host && prepared && !renderedOff && time >= 1.7)
            { RenderPanel(local.LocalCamera, "panel-off.png"); renderedOff = true; }
            if (host && !initialToggle && time >= 2)
            {
                if (panel.IsOn || !local.SendTestInteraction(panel.NetworkObject, 90)) { Fail("initial OFF or host request"); return; }
                initialToggle = true;
            }
            if (host && initialToggle && !renderedOn && time >= 3)
            {
                if (!panel.IsOn) { Fail("host initial interaction rejected"); return; }
                RenderPanel(local.LocalCamera, "panel-on.png"); renderedOn = true;
            }
            if (time < 10) return;
            int nextPhase = (int)((time - 10) / 3);
            if (nextPhase >= Expected.Length) { Fail("incomplete phases"); return; }
            if (phase != nextPhase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; acted = checkedPhase = false;
                if (host) Configure();
            }
            double within = time - 10 - phase * 3;
            if (!acted && within >= 0.6)
            {
                acted = true;
                if (!host)
                {
                    if (phase == 1 || phase == 2 || phase == 9) local.SendTestInteraction(panel.NetworkObject, 90);
                    if (phase == 3 || phase == 4) local.SendTestInteraction(panel.NetworkObject, 270);
                    if (phase == 5)
                    {
                        foreach (var other in FindObjectsByType<LanPlayer>())
                            if (!other.IsOwner && other.SendTestInteraction(panel.NetworkObject, 90))
                            { Fail("non-owner local request guard failed"); return; }
                        local.SendTestInteraction(local.NetworkObject, 90); // Wrong target type.
                        local.SendTestInteraction(panel.NetworkObject, float.NaN);
                        local.SendTestInteraction(panel.NetworkObject, 90, float.PositiveInfinity);
                    }
                    if (phase == 6)
                        for (int i = 0; i < 4; i++) local.SendTestInteraction(panel.NetworkObject, 90);
                    if (phase == 7 && !rejoining) StartCoroutine(Rejoin());
                }
                else if (phase == 8) local.SendTestInteraction(panel.NetworkObject, 90);
            }
            if (!checkedPhase && within >= 2.7)
            {
                if (panel.IsOn != Expected[phase] || panel.Label.text != "TEST PANEL\n" + (Expected[phase] ? "ON" : "OFF"))
                { Fail("state/label phase=" + phase + " actual=" + panel.IsOn); return; }
                if (host)
                {
                    if (manager.ConnectedClients.Count != 2) { Fail("expected two connected players"); return; }
                    ulong client = ClientId();
                    if (phase == 0) firstClient = client;
                    if (phase == 7 && client == firstClient) { Fail("client did not reconnect"); return; }
                }
                checkedPhase = true; checks++;
                Debug.Log("[BPVP-INTERACTION-SMOKE] phase=" + phase + " " + Names[phase] + " state=" + panel.IsOn);
            }
        }

        private void Configure()
        {
            if (!manager.ConnectedClients.TryGetValue(ClientId(), out var client) || client.PlayerObject == null)
            { Fail("missing client"); return; }
            Vector3 near = new Vector3(-7, 0.1f, 3), away = new Vector3(-12, 0.1f, -2);
            Place(manager.LocalClient.PlayerObject, phase == 8 ? near : away);
            Place(client.PlayerObject, phase == 8 ? away : phase == 2 ? new Vector3(-10, 0.1f, 3) :
                phase == 4 ? new Vector3(-4.2f, 0.1f, 3) : near);
        }

        private ulong ClientId()
        { foreach (ulong id in manager.ConnectedClientsIds) if (id != 0) return id; return ulong.MaxValue; }

        private IEnumerator Rejoin()
        {
            rejoining = true; manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!manager.StartClient()) Fail("client restart failed");
        }

        private static void Place(NetworkObject player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false; player.transform.position = position;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, 90, 0), player.transform.localScale);
            controller.enabled = true; Physics.SyncTransforms();
        }

        private void RenderPanel(Camera camera, string name)
        {
            if (string.IsNullOrEmpty(renderDirectory)) return;
            Directory.CreateDirectory(renderDirectory);
            var target = new RenderTexture(960, 540, 24);
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new InvalidOperationException("URP render unsupported");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(renderDirectory, name), image.EncodeToPNG());
            }
            catch (Exception error) { Fail("panel render: " + error.Message); }
            finally { RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(image); }
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-INTERACTION-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }
        private void Pass(string result)
        { done = true; Debug.Log("[BPVP-INTERACTION-SMOKE] PASS phases=10; " + result); Application.Quit(0); }
#endif
    }
}
