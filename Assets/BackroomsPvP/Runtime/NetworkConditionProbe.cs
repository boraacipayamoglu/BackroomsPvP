using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed class NetworkConditionProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private UnityTransport transport;
        private string output;
        private double nextSample, sum;
        private ulong min = ulong.MaxValue, max;
        private int samples, slot;
        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int path = Array.IndexOf(args, "-cctvLifecycleFolder"), id = Array.IndexOf(args, "-cctvLifecycleSlot");
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-lanSimCheck") < 0 || path < 0 || id < 0)
            { enabled = false; return; }
            slot = int.Parse(args[id + 1]); output = Path.Combine(args[path + 1], "network-sim-" + slot + ".txt");
            manager = GetComponent<NetworkManager>(); transport = GetComponent<UnityTransport>();
        }
        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < nextSample || !manager.IsConnectedClient) return;
            nextSample = Time.realtimeSinceStartupAsDouble + 0.5;
            if (!LanNetworkConditions.Enabled || LanNetworkConditions.DriversCreated == 0)
            { Debug.LogError("[BPVP-NET-CONDITIONS] FAIL simulator constructor inactive"); return; }
            ulong rtt = manager.IsHost ? 0 : transport.GetCurrentRtt(NetworkManager.ServerClientId);
            if (!manager.IsHost && rtt > 0) { samples++; sum += rtt; min = Math.Min(min, rtt); max = Math.Max(max, rtt); }
            bool verified = manager.IsHost || samples >= 3 && sum / samples >= 120;
            string line = "[BPVP-NET-CONDITIONS] " + (verified ? "VERIFIED" : "MEASURING") +
                " slot=" + slot + " sendDelayMs=100 jitterMs=20 configuredSendLossPercent=1 drivers=" + LanNetworkConditions.DriversCreated +
                " rttSamples=" + samples + " rttMeanMs=" + (samples == 0 ? "host" : (sum / samples).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)) +
                " rttMinMs=" + (samples == 0 ? 0 : min) + " rttMaxMs=" + max;
            File.WriteAllText(output, line);
        }
#endif
    }
}
