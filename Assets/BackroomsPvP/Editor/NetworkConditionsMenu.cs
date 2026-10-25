using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    [InitializeOnLoad]
    public static class NetworkConditionsMenu
    {
        private const string Key = "BackroomsPvP.NetworkSimulation";
        private const string Path = "BackroomsPvP/Local PvP/Simulate Network (100 ms, 20 jitter, 1% loss)";
        static NetworkConditionsMenu()
        {
            if (SessionState.GetBool(Key, false)) LanNetworkConditions.SetEnabled(true);
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode)
                { SessionState.SetBool(Key, false); LanNetworkConditions.SetEnabled(false); }
            };
            EditorApplication.quitting += () => LanNetworkConditions.SetEnabled(false);
        }
        [MenuItem(Path)]
        public static void Toggle()
        {
            if (!CanToggle()) return;
            bool enabled = !LanNetworkConditions.Enabled;
            LanNetworkConditions.SetEnabled(enabled); SessionState.SetBool(Key, enabled);
            Debug.Log(enabled ? "[BPVP-NET-CONDITIONS] Simulation enabled for the next host and launched clients."
                : "[BPVP-NET-CONDITIONS] Simulation disabled; normal transport for the next session.");
        }
        [MenuItem(Path, true)]
        private static bool Validate()
        {
            Menu.SetChecked(Path, LanNetworkConditions.Enabled); return CanToggle();
        }
        private static bool CanToggle()
        {
            foreach (var manager in Object.FindObjectsByType<NetworkManager>())
                if (manager.IsListening || manager.ShutdownInProgress) return false;
            return true;
        }
    }
}
