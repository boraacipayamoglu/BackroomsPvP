using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BackroomsPvP.Editor
{
    [InitializeOnLoad]
    public static class LocalPvpClients
    {
        [Serializable]
        internal sealed class Receipt
        {
            public int schema = 3;
            public string protocol, unity, sources, runtime;
            public string[] inputs,assemblies;
        }
        private static readonly List<Process> clients = new List<Process>();
        private const string RebuildAfterPlay = "BackroomsPvP.LocalClients.RebuildAfterPlay";
        internal static int TrackedClientCount => clients.Count;
        internal static Process[] TrackedClients => clients.ToArray();
        internal static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        private static bool OnMac => Application.platform == RuntimePlatform.OSXEditor;
        internal static string PlayerPath => PlayerPathFor(OnMac);
        internal static string PlayerPathFor(bool mac) => Path.Combine(Root, mac ? "Builds/RoomsMac/BackroomsPvP.app" : "Builds/Rooms/BackroomsPvP.exe");
        private static bool IsMacPlayer(string player) => player.EndsWith(".app", StringComparison.OrdinalIgnoreCase);
        private static string BuildMenuName(string player) => IsMacPlayer(player) ? "Build Mac Room Test" : "Build Windows Room Test";
        // A Mac player is an app folder. The program and the gameplay libraries are inside it.
        internal static string ExecutablePath(string player) => IsMacPlayer(player)
            ? Path.Combine(player, "Contents/MacOS", Path.GetFileNameWithoutExtension(player)) : player;
        internal static string ManagedFolder(string player) => IsMacPlayer(player)
            ? Path.Combine(player, "Contents/Resources/Data/Managed")
            : Path.Combine(Path.GetDirectoryName(player), Path.GetFileNameWithoutExtension(player) + "_Data/Managed");
        internal static string ReceiptPath(string player) => Path.ChangeExtension(player, ".build.json");
        private static string RuntimePath(string player) => Path.Combine(ManagedFolder(player), "Assembly-CSharp.dll");
        internal static string[] AssemblyInputs(string player)
        {
            string managed=ManagedFolder(player);
            return new[]{"Assembly-CSharp.dll",RulesAssemblyChecks.FileName}.Select(name=>name+"|"+HashFile(Path.Combine(managed,name))).ToArray();
        }

        static LocalPvpClients()
        {
            AssemblyReloadEvents.beforeAssemblyReload += StopClients;
            EditorApplication.quitting += StopClients;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) StopClients();
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(RebuildAfterPlay, false))
                {
                    SessionState.EraseBool(RebuildAfterPlay);
                    EditorApplication.delayCall += OnMac ? RoomPrototypeBuilder.BuildMac : RoomPrototypeBuilder.BuildWindows;
                }
            };
        }
        private static string HashFile(string path)
        {
            using var sha = SHA256.Create();
            using var file = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
        }
        internal const string RenderSettingsPath = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
        // Unity fills this list for a player build and can empty it again in the Editor. It is not authored data.
        internal static string WithoutRuntimeList(string yaml) =>
            Regex.Replace(yaml, @"(m_RuntimeSettings:\r?\n\s*m_List:)(?: \[\]|(?:\r?\n\s*- rid: -?\d+)+)", "$1");
        private static string HashInput(string path)
        {
            string full = Path.Combine(Root, path);
            if (path != RenderSettingsPath) return HashFile(full);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(WithoutRuntimeList(File.ReadAllText(full))))).Replace("-", "");
        }
        internal static string[] SourceInputs()
        {
            var files = Directory.GetFiles(Path.Combine(Root, "Assets"), "*", SearchOption.AllDirectories)
                .Select(path => path.Substring(Root.Length + 1).Replace('\\', '/'))
                .Where(path => !path.Contains("/Editor/") && !path.EndsWith("/Editor.meta", StringComparison.Ordinal) &&
                    !path.EndsWith("/.DS_Store", StringComparison.Ordinal)) // Finder writes these on a Mac.
                .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt",
                    "ProjectSettings/ProjectSettings.asset", "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset",
                    "ProjectSettings/DynamicsManager.asset", "ProjectSettings/TimeManager.asset", "ProjectSettings/InputManager.asset", "ProjectSettings/TagManager.asset" })
                .Where(path => File.Exists(Path.Combine(Root, path))).OrderBy(path => path, StringComparer.Ordinal);
            string[] inputs = files.Select(path => path + "|" + HashInput(path)).ToArray();
            if (!inputs.Any(input => input.StartsWith("Assets/BackroomsPvP/Runtime/LanSession.cs|", StringComparison.Ordinal)))
                throw new InvalidOperationException("Runtime source is missing from the build fingerprint.");
            return inputs;
        }
        private static string SourceFingerprint(string[] inputs)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", inputs)))).Replace("-", "");
        }
        internal static void WriteReceipt(string player, string[] inputs)
        {
            var receipt = new Receipt { protocol = LanSession.RoomProtocol, unity = Application.unityVersion,
                sources = SourceFingerprint(inputs), inputs = inputs, runtime = HashFile(RuntimePath(player)),assemblies=AssemblyInputs(player) };
            File.WriteAllText(ReceiptPath(player), JsonUtility.ToJson(receipt, true));
        }
        internal static string BuildProblem(string player, string json = null)
        {
            if (!File.Exists(ExecutablePath(player)) || !File.Exists(RuntimePath(player))) return BuildMenuName(player) + " first.";
            try
            {
                if (json == null)
                {
                    if (!File.Exists(ReceiptPath(player))) return "This client has no build receipt. " + BuildMenuName(player) + " once.";
                    json = File.ReadAllText(ReceiptPath(player));
                }
                var receipt = JsonUtility.FromJson<Receipt>(json);
                if (receipt == null || receipt.schema != 3 || receipt.inputs == null || receipt.assemblies==null || receipt.protocol != LanSession.RoomProtocol || receipt.unity != Application.unityVersion)
                    return "The room client version differs from this Editor. Rebuild it outside Play mode.";
                string[] current = SourceInputs();
                if (receipt.sources != SourceFingerprint(current))
                {
                    string changed = current.FirstOrDefault(input => !receipt.inputs.Contains(input));
                    return "Saved runtime/assets changed since this client was built (" + (changed?.Split('|')[0] ?? "removed asset") + "). Rebuild outside Play mode.";
                }
                if (receipt.runtime != HashFile(RuntimePath(player))) return "Client files differ from their build receipt. Rebuild the room client.";
                if(!receipt.assemblies.SequenceEqual(AssemblyInputs(player)))return "Client gameplay/rules libraries differ from their build receipt. Rebuild the room client.";
                return null;
            }
            catch (Exception e) { return "Cannot validate this client: " + e.Message; }
        }

        [MenuItem("BackroomsPvP/Local PvP/Launch 3 Local Clients")]
        public static void Launch()
        {
            if (TryLaunch(Application.isBatchMode, out string reason, out bool needsBuild)) return;
            Debug.LogWarning(reason);
            if (Application.isBatchMode) return;
            if (needsBuild)
            {
                if (EditorUtility.DisplayDialog("Update local PvP clients",
                    reason + "\n\nStop this Play session and build the client for the saved project? After the build, start Host PvP again.",
                    "Stop Play and build", "Stay in Play"))
                {
                    SessionState.SetBool(RebuildAfterPlay, true);
                    EditorApplication.ExitPlaymode();
                }
            }
            else EditorUtility.DisplayDialog("Launch local PvP clients", reason, "OK");
        }
        internal static bool TryLaunch(bool hidden, out string reason) => TryLaunch(hidden, out reason, out _);

        private static bool TryLaunch(bool hidden, out string reason, out bool needsBuild)
        {
            reason=null;
            needsBuild = false;
            if (!OnMac && Application.platform != RuntimePlatform.WindowsEditor) { reason="The local launcher works in the Windows and Mac Editor."; return false; }
            var run = RoomTestRun.Active;
            var manager = run != null ? run.GetComponent<NetworkManager>() : null;
            // The scene run and NetworkManager can live on different objects.
            if (manager == null && run != null && run.Session != null) manager = run.Session.GetComponent<NetworkManager>();
            if (!EditorApplication.isPlaying || run == null || !run.PvpEnabled || run.PvpRunning || manager == null || !manager.IsHost || run.Lobby.Count != 1)
            { reason="Enter Play mode, click Host PvP and wait for the lobby to show 1/4. Then launch the three local clients."; return false; }
            if (clients.Any(p => !p.HasExited)) { reason="This launcher already has clients open. Use Stop Launched Clients before repeating."; return false; }
            string problem = BuildProblem(PlayerPath);
            if (problem != null) { reason=problem; needsBuild=true; return false; }
            ushort port = manager.GetComponent<UnityTransport>().ConnectionData.Port;
            try
            {
                StopClients();
                var extra=new List<string>();
                if(LanNetworkConditions.Enabled)extra.Add("-lanSim");
                if(Environment.GetCommandLineArgs().Contains("-lanTrace"))extra.Add("-lanTrace");
                if(hidden)extra.Add("-batchmode");
                for (int i = 1; i <= 3; i++) StartClient(PlayerPath, port, "EditorClient-" + i,
                    extra.Concat(new[]{"-lanProfile",i.ToString(),"-lanProfileDirectory",run.Session.LanProfileDirectory}).ToArray());
                Debug.Log("[BPVP-LOCAL-PVP] Opened three clients for 127.0.0.1:" + port + ". Start the round in the Editor at 4/4.");
                return true;
            }
            catch (Exception e) { StopClients();reason="Could not launch clients: "+e;return false; }
        }
        internal static Process StartClient(string player, ushort port, string logName, params string[] extra)
        {
            var args = new List<string> { "-lanJoin", "127.0.0.1", "-lanPort", port.ToString() };
            args.AddRange(extra);
            Process process = StartProcess(player, logName, extra.Contains("-batchmode"), args.ToArray());
            clients.Add(process); return process;
        }
        internal static Process StartProcess(string player, string logName, bool hidden, params string[] args)
        {
            string folder = Path.Combine(Root, "TestResults/EditorClients"); Directory.CreateDirectory(folder);
            return StartProcessAt(player, Path.Combine(folder, logName + ".log"), hidden, args);
        }
        // The same launch with the log written to a chosen file, for fixtures that keep each run in its own folder.
        internal static Process StartProcessAt(string player, string logPath, bool hidden, params string[] args)
        {
            var all = args.Concat(new[] { "-screen-fullscreen", "0", "-screen-width", "960", "-screen-height", "600", "-logFile", logPath });
            // Native executable arguments; no command shell or string evaluation is involved.
            var start = new ProcessStartInfo(ExecutablePath(player)) { WorkingDirectory = Path.GetDirectoryName(player), UseShellExecute = false,
                CreateNoWindow = hidden, WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
                Arguments = string.Join(" ", all.Select(arg => "\"" + arg.Replace("\"", "\\\"") + "\"")) };
            return Process.Start(start);
        }
        [MenuItem("BackroomsPvP/Local PvP/Stop Launched Clients")]
        public static void StopClients()
        {
            foreach (var process in clients)
            {
                try
                {
                    if (!process.HasExited && (OnMac || !process.CloseMainWindow() || !process.WaitForExit(500)))
                    { process.Kill(); process.WaitForExit(2000); }
                    process.Dispose();
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception e) { Debug.LogWarning("Could not close a launched client: " + e.Message); }
            }
            clients.Clear();
        }
    }
}
