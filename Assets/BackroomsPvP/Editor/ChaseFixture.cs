using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The four-player chase test (decision 097). The command list lives in Scripts/ChaseFixtureCommands.txt, so this
    // Editor runner and Scripts/Test-CctvLifecycle.ps1 -Chase always run the same steps.
    public static class ChaseFixture
    {
        public const ushort Port = 7990;
        public static string CommandsPath => Path.Combine(LocalPvpClients.Root, "Scripts/ChaseFixtureCommands.txt");

        public static string[] Commands()
        {
            var commands = Array.FindAll(File.ReadAllLines(CommandsPath), line => line.Trim().Length > 0);
            return Array.ConvertAll(commands, line => line.Trim());
        }

        // The Editor waits until the test ends, about one to three minutes.
        [MenuItem("BackroomsPvP/Local PvP/Run Chase Test")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before the chase test.");
            var commands = Commands();
            string folder = LocalFixtureRunner.Run("Chase", commands, Port);
            Debug.Log("[BPVP-CHASE-FIXTURE] PASS commands=" + commands.Length + " folder=" + Path.GetFileName(folder));
        }
    }
}
