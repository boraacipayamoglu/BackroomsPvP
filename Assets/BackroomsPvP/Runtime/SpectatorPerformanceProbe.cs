using System;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Records real render-frame camera deltas; does not open a microphone or write player state.
    [DefaultExecutionOrder(10000)]
    public sealed class SpectatorPerformanceProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private CctvLifecycleProbe driver;
        private string folder, command;
        private int slot, count, zero, renderedBefore;
        private double frameSum, largestFrame, largestStep;
        private long allocationSum;
        private double cameraMaxMicroseconds;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private bool ready;
        public string CompletedCommand { get; private set; }
        private struct Sample { public double Time, Dt, Step; public Vector3 Position, Euler; }
        private Sample[] samples;
        private void Start()
        {
            var args = Environment.GetCommandLineArgs(); int flag = Array.IndexOf(args, "-spectatorPerformance");
            int path = Array.IndexOf(args, "-cctvLifecycleFolder"), id = Array.IndexOf(args, "-cctvLifecycleSlot");
            if (!Debug.isDebugBuild || flag < 0 || path < 0 || id < 0) { enabled = false; return; }
            folder = args[path + 1]; slot = int.Parse(args[id + 1]); manager = GetComponent<NetworkManager>();
            samples = new Sample[2048];
            driver = GetComponent<CctvLifecycleProbe>(); QualitySettings.vSyncCount = 0;
        }
        private void LateUpdate()
        {
            var local = manager.IsConnectedClient && manager.LocalClient.PlayerObject != null
                ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
            Application.targetFrameRate = local != null && local.SpectatingAllowed ? 144 : 30;
            string current = driver.TestCommand;
            if (current == null || !current.StartsWith("perf-", StringComparison.Ordinal) || driver.PerformanceStart == 0) return;
            if (current != command)
            {
                command = current; CompletedCommand = null; count = zero = 0; frameSum = largestFrame = largestStep = 0;
                allocationSum = 0; cameraMaxMicroseconds = 0;
                ready = false; renderedBefore = Time.renderedFrameCount;
            }
            if (CompletedCommand == command) return;
            double time = manager.ServerTime.Time - driver.PerformanceStart;
            if (local != null && local.SpectatingAllowed && time >= 0.8 && time <= 5.5)
            {
                var camera = local.LocalCamera; Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation;
                // atan2 preserves small rotations that Quaternion.Angle rounds to zero.
                Quaternion delta = rotation * Quaternion.Inverse(previousRotation);
                double angularStep = 2 * Math.Atan2(Math.Sqrt((double)delta.x * delta.x + (double)delta.y * delta.y + (double)delta.z * delta.z), Math.Abs(delta.w)) * Mathf.Rad2Deg;
                double step = command.EndsWith("walk", StringComparison.Ordinal) ? Vector3.Distance(position, previousPosition) : angularStep;
                // Exclude known direction-change boundaries for the back-and-forth walk.
                bool usable = !command.EndsWith("walk", StringComparison.Ordinal) || time % 1 > 0.18 && time % 1 < 0.85;
                if (ready && usable)
                {
                    double dt = Time.unscaledDeltaTime; frameSum += dt; largestFrame = Math.Max(largestFrame, dt); largestStep = Math.Max(largestStep, step);
                    if (step < 0.00001) zero++;
                    allocationSum += local.SpectatorLastAllocatedBytes;
                    cameraMaxMicroseconds = Math.Max(cameraMaxMicroseconds, local.SpectatorLastMicroseconds);
                    if (count < samples.Length) samples[count] = new Sample { Time = manager.ServerTime.Time, Dt = dt, Step = step, Position = position, Euler = rotation.eulerAngles };
                    count++;
                }
                previousPosition = position; previousRotation = rotation; ready = true;
            }
            if (time < 5.6) return;
            if (local != null && local.SpectatingAllowed)
            {
                if (count < 30 || Time.renderedFrameCount - renderedBefore < 50)
                { Debug.LogError("[BPVP-SPECTATOR-PERF] FAIL insufficient rendered samples"); Application.Quit(2); return; }
                var rows = new StringBuilder(120000); rows.AppendLine("serverTime,dt,delta,px,py,pz,rx,ry,rz");
                for (int i = 0; i < Math.Min(count, samples.Length); i++)
                {
                    var s = samples[i]; rows.AppendFormat(CultureInfo.InvariantCulture,
                        "{0:F6},{1:F6},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6}\n",
                        s.Time, s.Dt, s.Step, s.Position.x, s.Position.y, s.Position.z, s.Euler.x, s.Euler.y, s.Euler.z);
                }
                File.WriteAllText(Path.Combine(folder, command + "-" + slot + ".csv"), rows.ToString());
                string line = string.Format(CultureInfo.InvariantCulture,
                    "[BPVP-SPECTATOR-PERF] PASS slot={0} phase={1} samples={2} fps={3:F2} zeroRatio={4:F4} worstFrameMs={5:F2} largestStep={6:F6} rendered={7} cameraAllocMean={8:F2} cameraMaxUs={9:F2}",
                    slot, command, count, count / frameSum, (double)zero / count, largestFrame * 1000, largestStep, Time.renderedFrameCount - renderedBefore,
                    (double)allocationSum / count, cameraMaxMicroseconds);
                Debug.Log(line); File.WriteAllText(Path.Combine(folder, command + "-" + slot + ".txt"), line);
            }
            CompletedCommand = command;
        }
#endif
    }
}
