using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using Debug = UnityEngine.Debug;

namespace BackroomsPvP.Editor
{
    // Runs a four-process CctvLifecycleProbe fixture from the Editor, on the Mac or on Windows. It does what
    // Scripts/Test-CctvLifecycle.ps1 does: starts four hidden room players, publishes one command at a time through
    // command.txt, waits for every peer's <step>-<slot>.ok, and requires a PASS line and exit 0 from all four.
    public static class LocalFixtureRunner
    {
        private static readonly Regex Failure = new Regex(@"\[BPVP-(?:CCTV-LIFECYCLE|NET-CONDITIONS)\] FAIL[^\n]*|\w+Exception:[^\n]*");
        private const int StepSeconds = 60;

        // Returns the run folder under TestResults/<kind>/<guid>. Throws on the first failure. Extra flags go to every peer.
        public static string Run(string kind, IReadOnlyList<string> commands, ushort port, params string[] extra)
        {
            if (commands == null || commands.Count == 0 || commands[commands.Count - 1] != "finish")
                throw new ArgumentException("A fixture command list must end with finish.");
            string player = LocalPvpClients.PlayerPath;
            string problem = LocalPvpClients.BuildProblem(player);
            if (problem != null) throw new InvalidOperationException(problem);
            string folder = Path.Combine(LocalPvpClients.Root, "TestResults", kind, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var peers = new Process[4];
            var logs = new string[4];
            try
            {
                for (int slot = 0; slot < 4; slot++)
                {
                    var args = new List<string> { "-batchmode", "-cctvLifecycleSlot", slot.ToString(), "-cctvLifecycleFolder", folder, "-lanPort", port.ToString() };
                    args.AddRange(extra);
                    args.AddRange(slot == 0 ? new[] { "-lanHost", "-pvpLobby" } : new[] { "-lanJoin", "127.0.0.1" });
                    logs[slot] = Path.Combine(folder, "peer-" + slot + ".log");
                    peers[slot] = LocalPvpClients.StartProcessAt(player, logs[slot], true, args.ToArray());
                    Thread.Sleep(1000);
                }
                for (int step = 0; step < commands.Count; step++)
                {
                    Publish(folder, step + "|" + commands[step]);
                    var deadline = DateTime.UtcNow.AddSeconds(StepSeconds);
                    while (true)
                    {
                        CheckPeers(peers, logs, commands[step] == "finish", step, commands[step]);
                        bool all = true;
                        for (int slot = 0; slot < 4; slot++) all &= File.Exists(Path.Combine(folder, step + "-" + slot + ".ok"));
                        if (all) break;
                        if (DateTime.UtcNow > deadline)
                            throw new TimeoutException("Fixture step " + step + " (" + commands[step] + ") timed out. See " + folder);
                        Thread.Sleep(100);
                    }
                    Debug.Log("[BPVP-FIXTURE] " + kind + " step=" + step + " " + commands[step] + " passed");
                }
                for (int slot = 0; slot < 4; slot++)
                {
                    if (!peers[slot].WaitForExit(10000)) throw new InvalidOperationException("Slot " + slot + " did not exit. See " + logs[slot]);
                    if (peers[slot].ExitCode != 0 || !Read(logs[slot]).Contains("[BPVP-CCTV-LIFECYCLE] PASS"))
                        throw new InvalidOperationException("Slot " + slot + " failed with exit " + peers[slot].ExitCode + ". See " + logs[slot]);
                }
                return folder;
            }
            finally
            {
                foreach (var peer in peers)
                {
                    if (peer == null) continue;
                    try { if (!peer.HasExited) { peer.Kill(); peer.WaitForExit(5000); } }
                    catch (InvalidOperationException) { }
                    peer.Dispose();
                }
            }
        }

        // Atomic replacement, so a peer never reads half a command. A reader can hold the tiny file for a moment.
        private static void Publish(string folder, string text)
        {
            string temporary = Path.Combine(folder, "command.tmp"), path = Path.Combine(folder, "command.txt");
            File.WriteAllText(temporary, text);
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (true)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(temporary, path, null);
                    else File.Move(temporary, path);
                    return;
                }
                catch (IOException) when (DateTime.UtcNow < deadline) { Thread.Sleep(20); }
            }
        }

        private static void CheckPeers(Process[] peers, string[] logs, bool finishing, int step, string command)
        {
            for (int slot = 0; slot < 4; slot++)
            {
                var failure = Failure.Match(Read(logs[slot]));
                if (failure.Success)
                    throw new InvalidOperationException("Slot " + slot + " failed at step " + step + " (" + command + "): " + failure.Value.Trim() + " See " + logs[slot]);
                if (peers[slot].HasExited && !finishing)
                    throw new InvalidOperationException("Slot " + slot + " exited before step " + step + " (" + command + ") finished. See " + logs[slot]);
            }
        }

        private static string Read(string path)
        {
            if (!File.Exists(path)) return "";
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
