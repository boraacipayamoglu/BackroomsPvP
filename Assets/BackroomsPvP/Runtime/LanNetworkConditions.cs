using System;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in development transport preset. Normal players use UnityTransport's default constructor.
    public static class LanNetworkConditions
    {
        public const uint DelayMs = 100, JitterMs = 20;
        public const float LossPercent = 1;
        public const string Description = "NET SIM: 100 +/-20 ms send | 1% loss";
#if UNITY_EDITOR || DEBUG
        private sealed class Constructor : INetworkStreamDriverConstructor
        {
            public void CreateDriver(UnityTransport transport, out NetworkDriver driver,
                out NetworkPipeline unreliable, out NetworkPipeline sequenced, out NetworkPipeline reliable)
            {
                if (transport.UseWebSockets || transport.Protocol != UnityTransport.ProtocolType.UnityTransport)
                    throw new InvalidOperationException("This network test preset supports direct UDP only.");
                var settings = transport.GetDefaultNetworkSettings();
                try
                {
                    settings.WithNetworkSimulatorParameters(sendPacketLossPercent: LossPercent, sendDelayMS: DelayMs, sendJitterMS: JitterMs);
                    if (!settings.TryGet<NetworkSimulatorParameter>(out var applied) || applied.SendDelayMS != DelayMs ||
                        applied.SendJitterMS != JitterMs || applied.SendPacketLossPercent != LossPercent)
                        throw new InvalidOperationException("Network condition settings were not applied.");
                    driver = NetworkDriver.Create(new UDPNetworkInterface(), settings);
                    transport.GetDefaultPipelineConfigurations(ref driver, out var a, out var b, out var c);
                    unreliable = driver.CreatePipeline(a); sequenced = driver.CreatePipeline(b); reliable = driver.CreatePipeline(c);
                    DriversCreated++;
                    Debug.Log("[BPVP-NET-CONDITIONS] DRIVER configured delay=100 jitter=20 sendLoss=1 driver=" + DriversCreated);
                }
                finally { settings.Dispose(); }
            }
        }
        private static readonly Constructor simulated = new Constructor();
        public static bool Enabled => UnityTransport.s_DriverConstructor == simulated;
        public static int DriversCreated { get; private set; }
        public static void SetEnabled(bool enabled)
        {
            if (!Debug.isDebugBuild) return;
            if (enabled)
            {
                if (UnityTransport.s_DriverConstructor != null && !Enabled)
                    throw new InvalidOperationException("Another custom transport constructor is active. Disable it before this network test.");
                UnityTransport.s_DriverConstructor = simulated;
            }
            else if (Enabled) UnityTransport.s_DriverConstructor = null;
        }
        public static void ConfigureFromCommandLine()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lanSim") >= 0) SetEnabled(true);
        }
#else
        public static bool Enabled => false;
        public static int DriversCreated => 0;
        public static void SetEnabled(bool enabled) { }
        public static void ConfigureFromCommandLine() { }
#endif
    }
}
