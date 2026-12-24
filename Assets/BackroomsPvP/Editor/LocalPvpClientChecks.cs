using System;
using System.Collections.Generic;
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
            Check(unstable.Length==0,"Unity would save these materials again, on this computer or on the other one: "+string.Join(", ",unstable));
            Debug.Log("[BPVP-LOCAL-CLIENT-CHECKS] PASS checks=" + checks + "; current binary/source receipt and stale/malformed rejection.");
        }

        // URP copies _BaseColor to the hidden _Color in the Editor, for example when a Play session starts to host.
        // The last digit can differ between Windows and a Mac. Unity then saves the material again when it closes or builds,
        // and the local clients become stale without an edit. The new floor keeps its materials in one file with its meshes.
        private static string[] UnstableMaterials() => AssetDatabase.FindAssets("t:Material",new[]{"Assets"})
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(path=>path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase) || path.EndsWith(".asset",StringComparison.OrdinalIgnoreCase))
            .SelectMany(Unstable).OrderBy(name=>name,StringComparer.Ordinal).ToArray();
        private static IEnumerable<string> Unstable(string path)
        {
            var parts=Regex.Split(File.ReadAllText(Path.Combine(LocalPvpClients.Root,path)),@"(?m)^--- !u!21 &(-?\d+).*$");   // before the first, then number and text
            var saved=new Dictionary<long,string>();
            for(int i=1;i+1<parts.Length;i+=2)saved[long.Parse(parts[i],CultureInfo.InvariantCulture)]=Regex.Split(parts[i+1],@"(?m)^--- ")[0];
            foreach(var material in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                if(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(material,out string _,out long id) && saved.TryGetValue(id,out string text) && !KeepsSavedColor(material,text))
                    yield return path+(path.EndsWith(".mat",StringComparison.OrdinalIgnoreCase)?"":" ("+material.name+")");
        }
        private static bool KeepsSavedColor(Material material,string text)
        {
            var saved=Regex.Match(text,@"- _Color: \{r: (\S+), g: (\S+), b: (\S+), a: (\S+)\}");
            if(!saved.Success || !material.HasProperty("_Color") || !material.HasProperty("_BaseColor"))return true;
            float Saved(int channel)=>float.Parse(saved.Groups[channel+1].Value,CultureInfo.InvariantCulture);
            var based=Regex.Match(text,@"- _BaseColor: \{r: (\S+), g: (\S+), b: (\S+), a: (\S+)\}");
            for(int c=0;c<3;c++)
                if(based.Success && !Rounded(float.Parse(based.Groups[c+1].Value,CultureInfo.InvariantCulture)).Equals(Saved(c)))return false;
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
                    return Enumerable.Range(0,4).All(c=>Saved(c).Equals(value[c]));
                }
                return false;
            }
            finally{UnityEngine.Object.DestroyImmediate(copy);}
        }
        // What URP's copy makes of one channel: to linear light and back, each step rounded as Windows rounds it. All 66 channels
        // that a Windows PC had saved before commit 7fd24bf come out right. The Mac's own power function is one digit off now and then.
        private static float Rounded(float value)
        {
            float based=(float)((float)(value+0.055f)/1.055f);
            float linear=value<=0.04045f?(float)(value/12.92f):value<1?(float)Math.Pow(based,2.4f):value;
            if(linear<=0)return 0;
            if(linear<=0.0031308f)return (float)(12.92f*linear);
            return linear<1?(float)((float)(1.055f*(float)Math.Pow(linear,0.4166667f))-0.055f):linear;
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
