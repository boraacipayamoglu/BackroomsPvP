using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in integration check in development builds only. Normal play never drives synthetic input.
    public sealed class LanSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanPlayer hostPlayer;
        private LanPlayer clientPlayer;
        private Vector3 hostStart, clientStart, hostAfter, clientAfter;
        private bool isHost, baseline, hostChecked, clientChecked, teleportAttempted, completed;
        private double finishTime = -1;
        private double simulatedLossWait;

        private void Start()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-lanSmoke") < 0)
            {
                enabled = false;
                return;
            }
            manager = GetComponent<NetworkManager>();
            isHost = Array.IndexOf(Environment.GetCommandLineArgs(), "-lanHost") >= 0;
            Application.targetFrameRate = 60;
            simulatedLossWait = GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>().DisconnectTimeoutMS / 1000.0 + 10;
        }

        private void Update()
        {
            if (completed) return;
            double limit = LanNetworkConditions.Enabled && finishTime >= 0 ? finishTime + simulatedLossWait : 50;
            if (Time.realtimeSinceStartupAsDouble > limit) { Fail("Timed out"); return; }
            if (finishTime >= 0)
            {
                double elapsed = Time.realtimeSinceStartupAsDouble - finishTime;
                if (isHost && elapsed > 2 && manager.IsListening) manager.Shutdown();
                if (isHost && elapsed > 4) Pass("movement, ownership guards, cameras, transform request rejection; host stopped");
                if (!isHost && elapsed > 5 && !manager.IsListening)
                    Pass("replicated host/client movement, ownership guards, cameras, transform request rejection, host disconnect");
                return;
            }
            if (!manager.IsConnectedClient) return;
            double time = manager.ServerTime.Time;
            var players = FindObjectsByType<LanPlayer>();
            foreach (var player in players)
            {
                if (player.OwnerClientId == NetworkManager.ServerClientId) hostPlayer = player;
                else clientPlayer = player;
                // The remote input method must reject this; a moving idle avatar will fail below.
                if (!player.IsOwner) player.SubmitTestInput(Vector2.right, 90f);
                else
                {
                    bool move = isHost ? time >= 10 && time < 12 : time >= 16 && time < 18;
                    // Deliberately oversized input must be clamped by the server.
                    player.SubmitTestInput(move ? new Vector2(0, 10) : Vector2.zero, 0);
                }
            }
            if (!baseline && time >= 8)
            {
                if (players.Length != 2 || hostPlayer == null || clientPlayer == null)
                { Fail("Expected host and client to join before server time 8 seconds"); return; }
                int cameras = 0, listeners = 0;
                foreach (var player in players)
                {
                    if (player.LocalCamera.enabled) cameras++;
                    if (player.LocalCamera.GetComponent<AudioListener>().enabled) listeners++;
                    if (player.LocalCamera.enabled != player.IsOwner ||
                        player.GetComponent<CharacterController>().enabled != isHost)
                    { Fail("Camera ownership or server controller gate failed"); return; }
                }
                if (cameras != 1 || listeners != 1) { Fail("Expected one local player camera and listener"); return; }
                int allListeners = 0;
                foreach (var listener in FindObjectsByType<AudioListener>())
                    if (listener.isActiveAndEnabled) allListeners++;
                if (Camera.allCamerasCount != 1 || allListeners != 1)
                { Fail("Overview or remote camera/listener still active"); return; }
                hostStart = hostPlayer.transform.position;
                clientStart = clientPlayer.transform.position;
                baseline = true;
                Debug.Log("[BPVP-SMOKE] Two players spawned; owner cameras and server controller gates OK.");
            }
            if (!hostChecked && baseline && time >= 14)
            {
                hostAfter = hostPlayer.transform.position;
                float moved = HorizontalDistance(hostAfter, hostStart);
                float idle = HorizontalDistance(clientPlayer.transform.position, clientStart);
                if (moved < 6 || moved > 8.8f || idle > 0.3f)
                { Fail("Host phase: movement=" + moved + " idle client=" + idle); return; }
                hostChecked = true;
                Debug.Log("[BPVP-SMOKE] Host movement=" + moved + "; idle client=" + idle);
            }
            if (!clientChecked && hostChecked && time >= 20)
            {
                clientAfter = clientPlayer.transform.position;
                float moved = HorizontalDistance(clientAfter, clientStart);
                float idle = HorizontalDistance(hostPlayer.transform.position, hostAfter);
                if (moved < 6 || moved > 8.8f || idle > 0.3f)
                { Fail("Client phase: movement=" + moved + " idle host=" + idle); return; }
                clientChecked = true;
                Debug.Log("[BPVP-SMOKE] Client movement=" + moved + "; idle host=" + idle);
            }
            if (!isHost && !teleportAttempted && clientChecked && time >= 22)
            {
                clientPlayer.GetComponent<NetworkTransform>().SetState(new Vector3(99, 99, 99));
                teleportAttempted = true;
            }
            if (clientChecked && time >= 25)
            {
                if (HorizontalDistance(clientPlayer.transform.position, clientAfter) > 0.3f ||
                    Mathf.Abs(clientPlayer.transform.position.y - clientAfter.y) > 0.3f)
                { Fail("Direct client transform request was accepted"); return; }
                Debug.Log("[BPVP-SMOKE] Direct client transform request rejected.");
                finishTime = Time.realtimeSinceStartupAsDouble;
            }
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        { a.y = b.y = 0; return Vector3.Distance(a, b); }

        private void Fail(string reason)
        {
            completed = true;
            Debug.LogError("[BPVP-SMOKE] FAIL " + reason);
            manager.Shutdown();
            Application.Quit(2);
        }

        private void Pass(string checks)
        {
            completed = true;
            Debug.Log("[BPVP-SMOKE] PASS " + (isHost ? "host: " : "client: ") + checks);
            Application.Quit(0);
        }
#else
        private void Awake() { enabled = false; }
#endif
    }
}
