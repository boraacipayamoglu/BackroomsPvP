using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in single-process presentation check. Runs after player Update/LateUpdate.
    [DefaultExecutionOrder(1000)]
    public sealed class ViewSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanPlayer player;
        private Vector3 eyeOffset, lastBody, lastEye;
        private double start = -1;
        private bool done, teleported, stopping, restarted;
        private int teleportFrame;
        private readonly int[] samples = new int[2], betweenSteps = new int[2], movingViews = new int[2];
        private readonly double[] durations = new double[2];

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-viewSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            Application.targetFrameRate = 144;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 30) { Fail("timeout"); return; }
            if (stopping && !manager.IsListening && !manager.ShutdownInProgress && !restarted)
            {
                restarted = true;
                if (!manager.StartHost()) Fail("rehost failed");
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            player = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            if (!manager.IsHost || !player.IsOwner) { Fail("expected local host player"); return; }
            if (start < 0)
            {
                eyeOffset = player.LocalCamera.transform.position - player.transform.position;
                // Follow the north passage in the current wall-A layout during both motion windows.
                Place(new Vector3(-12, 0.1f, 0.75f));
                start = Time.realtimeSinceStartupAsDouble;
            }
            double time = Time.realtimeSinceStartupAsDouble - start;
            if (stopping) return;
            player.SetTestViewSmoothing(time >= 4.5);
            bool walk = (time >= 2 && time < 4) || (time >= 5 && time < 7);
            player.SubmitTestInput(walk ? Vector2.up : Vector2.zero, time >= 8 ? 135 : 90, time >= 8 ? -25 : 0);
            if (time >= 8.5 && !teleported)
            { Place(new Vector3(-12, 0.1f, 0)); teleported = true; teleportFrame = Time.frameCount; }
            if (time >= 9 && !stopping) { stopping = true; manager.Shutdown(); }
        }

        private void LateUpdate()
        {
            if (done || player == null || !player.IsSpawned || start < 0) return;
            double time = Time.realtimeSinceStartupAsDouble - start;
            Vector3 body = player.transform.position, eye = player.LocalCamera.transform.position - eyeOffset;
            int phase = time >= 2.3 && time < 3.8 ? 0 : time >= 5.3 && time < 6.8 ? 1 : -1;
            if (phase >= 0)
            {
                samples[phase]++; durations[phase] += Time.unscaledDeltaTime;
                if (Mathf.Abs(body.x - lastBody.x) < 0.00001f)
                {
                    betweenSteps[phase]++;
                    if (eye.x - lastEye.x > 0.00001f) movingViews[phase]++;
                }
                float lag = body.x - eye.x;
                if (lag < -0.001f || lag > 0.081f || (phase == 0 && Mathf.Abs(lag) > 0.001f))
                { Fail("view moved ahead of body or exceeded one-step lag: " + lag); return; }
            }
            lastBody = body; lastEye = eye;
            if (time >= 7.8 && time < 8.5)
            {
                if (Vector3.Distance(body, eye) > 0.002f) { Fail("camera did not settle after stopping"); return; }
            }
            if (time >= 8 && time < 8.5 && Quaternion.Angle(player.LocalCamera.transform.rotation, Quaternion.Euler(-25, 135, 0)) > 0.01f)
            { Fail("mouse-look equivalent input was delayed"); return; }
            // The teleport itself must snap. Subsequent falling from y=0.1 is ordinary smoothed motion.
            if (teleported && Time.frameCount == teleportFrame && Vector3.Distance(body, eye) > 0.002f)
            { Fail("camera swept after teleport"); return; }
            if (restarted)
            {
                if (!player.HostViewSmoothing || Vector3.Distance(body, eye) > 0.002f)
                { Fail("rehost camera history or default not reset"); return; }
                if (samples[0] < 30 || samples[1] < 30 || betweenSteps[0] < 10 || betweenSteps[1] < 10 ||
                    movingViews[0] != 0 || movingViews[1] < 10)
                { Fail("insufficient high-rate samples or no interpolation effect"); return; }
                for (int i = 0; i < 2; i++)
                    Debug.Log($"[BPVP-VIEW-SMOKE] smoothing={(i == 1)} samples={samples[i]} fps={samples[i] / durations[i]:F1} betweenPhysicsSteps={betweenSteps[i]} movingViewBetweenSteps={movingViews[i]}");
                Debug.Log("[BPVP-VIEW-SMOKE] PASS: camera advances between physics steps; body bounds, stop, immediate look, teleport and rehost. Not a performance benchmark.");
                done = true; Application.Quit(0);
            }
        }

        private void Place(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-VIEW-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
