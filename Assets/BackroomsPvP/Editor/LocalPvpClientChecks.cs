using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BackroomsPvP.Editor
{
    public static class LocalPvpClientChecks
    {
        [MenuItem("BackroomsPvP/Run Local Client Build Checks")]
        public static void Run()
        {
            RunForPlayer(LocalPvpClients.PlayerPath);
        }
        public static void RunForPlayer(string player)
        {
            int checks = 0;
            void Check(bool condition, string label) { if (!condition) throw new InvalidOperationException("Local clients: " + label); checks++; }
            string problem = LocalPvpClients.BuildProblem(player);
            Check(problem == null, "current receipt and actual runtime: " + problem);
            string original = File.ReadAllText(LocalPvpClients.ReceiptPath(player));
            foreach (string field in new[] { "schema", "protocol", "unity", "sources", "runtime" })
            {
                var receipt = JsonUtility.FromJson<LocalPvpClients.Receipt>(original);
                if (field == "schema") receipt.schema = 99;
                if (field == "protocol") receipt.protocol = "old";
                if (field == "unity") receipt.unity = "old";
                if (field == "sources") receipt.sources = "changed";
                if (field == "runtime") receipt.runtime = "changed";
                Check(LocalPvpClients.BuildProblem(player, JsonUtility.ToJson(receipt)) != null, "reject " + field);
            }
            Check(LocalPvpClients.BuildProblem(player, "invalid json") != null, "reject damaged receipt");
            Check(LocalPvpClients.BuildProblem(player + ".missing") != null, "reject missing executable");
            string probe = Path.Combine(Application.dataPath, "BackroomsPvP/Runtime/.local-client-check-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(probe, "A saved runtime input changed.");
                Check(LocalPvpClients.BuildProblem(player) != null, "actual filesystem change is detected");
            }
            finally { if (File.Exists(probe)) File.Delete(probe); }
            Check(LocalPvpClients.BuildProblem(player) == null, "temporary input removed restores matching state");
            Debug.Log("[BPVP-LOCAL-CLIENT-CHECKS] PASS checks=" + checks + "; current binary/source receipt and stale/malformed rejection.");
        }

        // Batch validation uses the same process/argument launcher and the real lobby fixture.
        public static void RunSmoke()
        {
            string player = LocalPvpClients.PlayerPath;
            RunForPlayer(player);
            const ushort port = 7950;
            Process host = null;
            var peers = new Process[3];
            string folder = Path.Combine(LocalPvpClients.Root, "TestResults/EditorClients");
            try
            {
                host = LocalPvpClients.StartProcess(player, "Launcher-0", true, "-batchmode", "-lanHost", "-pvpLobby", "-lanPort", port.ToString(), "-lobbySlot", "0");
                Thread.Sleep(2000);
                for (int i = 1; i <= 3; i++)
                {
                    peers[i - 1] = LocalPvpClients.StartClient(player, port, "Launcher-" + i, "-batchmode", "-lobbySlot", i.ToString());
                    Thread.Sleep(1000);
                }
                if (!host.WaitForExit(70000) || host.ExitCode != 0) throw new InvalidOperationException("Launcher host failed/timed out.");
                for (int i = 0; i < 3; i++)
                    if (!peers[i].WaitForExit(10000) || peers[i].ExitCode != 0) throw new InvalidOperationException("Launcher client failed/timed out: " + (i + 1));
                for (int i = 0; i < 4; i++)
                {
                    string log = File.ReadAllText(Path.Combine(folder, "Launcher-" + i + ".log"));
                    if (!log.Contains("[BPVP-LOBBY-SMOKE] PASS") || log.Contains("[BPVP-LOBBY-SMOKE] FAIL"))
                        throw new InvalidOperationException("Launcher peer lacks PASS: " + i);
                    Debug.Log("[BPVP-LOCAL-CLIENT-SMOKE] PASS slot=" + i + " exit=0; real lobby/roles/restart/reconnect.");
                }
                LocalPvpClients.StopClients();
                CheckScopedCleanup(player);
            }
            finally
            {
                LocalPvpClients.StopClients();
                if (host != null) { if (!host.HasExited) host.Kill(); host.Dispose(); }
            }
        }

        private static void CheckScopedCleanup(string player)
        {
            Process sentinel = null;
            try
            {
                sentinel = LocalPvpClients.StartProcess(player, "Cleanup-Sentinel", true, "-batchmode");
                var managed = LocalPvpClients.StartClient(player, 7951, "Cleanup-Managed", "-batchmode");
                int id = managed.Id;
                Thread.Sleep(1000);
                LocalPvpClients.StopClients();
                bool remains = false;
                try { using var check = Process.GetProcessById(id); remains = !check.HasExited; }
                catch (ArgumentException) { }
                if (remains || sentinel.HasExited) throw new InvalidOperationException("Cleanup closed the wrong process or left a managed client running.");
                Debug.Log("[BPVP-LOCAL-CLIENT-CLEANUP] PASS managed client stopped; untracked sentinel remains alive. Two fixture-owned cleanup probes only.");
            }
            finally
            {
                LocalPvpClients.StopClients();
                if (sentinel != null) { if (!sentinel.HasExited) { sentinel.Kill(); sentinel.WaitForExit(2000); } sentinel.Dispose(); }
            }
        }
    }
}
