using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BackroomsPvP.Editor
{
    public static class LocalPvpClientChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Local Client Build Checks")]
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
            var noAssemblies=JsonUtility.FromJson<LocalPvpClients.Receipt>(original);noAssemblies.assemblies=null;
            Check(LocalPvpClients.BuildProblem(player,JsonUtility.ToJson(noAssemblies))!=null,"reject missing assembly manifest");
            foreach(var invalid in new[]{new[]{"Assembly-CSharp.dll|bad"},new[]{"Assembly-CSharp.dll|bad","../../outside.dll|bad"},
                new[]{"Assembly-CSharp.dll|bad","Assembly-CSharp.dll|bad"}})
            {
                var changed=JsonUtility.FromJson<LocalPvpClients.Receipt>(original);changed.assemblies=invalid;
                Check(LocalPvpClients.BuildProblem(player,JsonUtility.ToJson(changed))!=null,"reject incomplete/changed/foreign assembly manifest");
            }
            // Mutate a receipt-only copy, never an installed/running client binary.
            string scratch=Path.Combine(LocalPvpClients.Root,"TestResults/ReceiptCopies",Guid.NewGuid().ToString("N"));
            string fake=Path.Combine(scratch,"ReceiptOnly.exe"),managed=Path.Combine(scratch,"ReceiptOnly_Data/Managed");Directory.CreateDirectory(managed);
            File.WriteAllBytes(fake,Array.Empty<byte>());
            string sourceManaged=LocalPvpClients.ManagedFolder(player);
            foreach(string name in new[]{"Assembly-CSharp.dll",RulesAssemblyChecks.FileName})File.Copy(Path.Combine(sourceManaged,name),Path.Combine(managed,name));
            Check(LocalPvpClients.BuildProblem(fake,original)==null,"copied receipt-only libraries validate");
            string rules=Path.Combine(managed,RulesAssemblyChecks.FileName);byte[] bytes=File.ReadAllBytes(rules);
            File.WriteAllBytes(rules,bytes.Concat(new byte[]{0}).ToArray());
            Check(LocalPvpClients.BuildProblem(fake,original)!=null,"actual rules DLL corruption rejected");
            File.Delete(rules);Check(LocalPvpClients.BuildProblem(fake,original)!=null,"actual rules DLL removal rejected");
            File.WriteAllBytes(rules,bytes);Check(LocalPvpClients.BuildProblem(fake,original)==null,"restored rules DLL validates again");
            const string filled="  m_RuntimeSettings:\n      m_List:\n      - rid: 1\n      - rid: -2\n  m_AssetVersion: 8\n";
            const string emptied="  m_RuntimeSettings:\n      m_List: []\n  m_AssetVersion: 8\n";
            Check(LocalPvpClients.WithoutRuntimeList(filled)==LocalPvpClients.WithoutRuntimeList(emptied),"Unity's generated render list does not make a client stale");
            Check(LocalPvpClients.WithoutRuntimeList(filled)!=LocalPvpClients.WithoutRuntimeList(filled.Replace("8","9")),"authored render settings still make a client stale");
            string render=File.ReadAllText(Path.Combine(LocalPvpClients.Root,LocalPvpClients.RenderSettingsPath));
            Check(LocalPvpClients.WithoutRuntimeList(render)!=render,"generated render list is found in the saved settings");
            string[] unstable=UnstableMaterials();
            Check(unstable.Length==0,"Unity would save these materials again on this computer: "+string.Join(", ",unstable));
            Debug.Log("[BPVP-LOCAL-CLIENT-CHECKS] PASS checks=" + checks + "; current binary/source receipt and stale/malformed rejection.");
        }

        // URP copies _BaseColor to the hidden _Color in the Editor, for example when a Play session starts to host.
        // The last digit can differ between Windows and a Mac. Unity then saves the material again when it closes,
        // and the local clients become stale without an edit.
        private static string[] UnstableMaterials() => AssetDatabase.FindAssets("t:Material",new[]{"Assets"})
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(path=>path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase) && !KeepsSavedColor(path))
            .OrderBy(path=>path,StringComparer.Ordinal).ToArray();
        private static bool KeepsSavedColor(string path)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            var saved=Regex.Match(File.ReadAllText(Path.Combine(LocalPvpClients.Root,path)),@"- _Color: \{r: (\S+), g: (\S+), b: (\S+), a: (\S+)\}");
            if(material==null || !saved.Success || !material.HasProperty("_Color") || !material.HasProperty("_BaseColor"))return true;
            var copy=new Material(material);
            try
            {
                copy.SetColor("_Color",copy.GetColor("_BaseColor"));
                using var data=new SerializedObject(copy);
                var colors=data.FindProperty("m_SavedProperties.m_Colors");
                for(int i=0;i<colors.arraySize;i++)
                {
                    var entry=colors.GetArrayElementAtIndex(i);
                    if(entry.FindPropertyRelative("first").stringValue!="_Color")continue;
                    Color value=entry.FindPropertyRelative("second").colorValue;
                    return Enumerable.Range(0,4).All(c=>float.Parse(saved.Groups[c+1].Value,CultureInfo.InvariantCulture).Equals(value[c]));
                }
                return false;
            }
            finally{UnityEngine.Object.DestroyImmediate(copy);}
        }

        // Checks the Mac client's files and receipt from either computer. It does not start the client.
        public static void RunMacFiles() => RunForPlayer(LocalPvpClients.PlayerPathFor(true));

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
