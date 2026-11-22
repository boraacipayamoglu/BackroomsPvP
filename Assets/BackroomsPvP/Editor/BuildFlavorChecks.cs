using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Read built metadata without loading a second Assembly-CSharp into the Editor domain.
    public static class BuildFlavorChecks
    {
        [MenuItem("BackroomsPvP/Checks/Validate Windows Build Flavors")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play mode before validating build flavors.");
            RoomPrototypeBuilder.BuildWindows();
            string root=LocalPvpClients.Root;
            string output=Path.Combine(root,"Builds/BuildFlavorValidation/Rooms/BackroomsPvP.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{RoomPrototypeBuilder.ScenePath},
                locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded || (report.summary.options & BuildOptions.Development)!=0)
                throw new InvalidOperationException("Expected a successful nondevelopment room build.");
            Inspect(Path.Combine(root,"Builds/Rooms/BackroomsPvP.exe"),output);
            Debug.Log("[BPVP-BUILD-FLAVOR] RELEASE BUILD SUCCEEDED: "+output);
        }
        private static string Runtime(string player)=>Path.Combine(Path.GetDirectoryName(player),
            Path.GetFileNameWithoutExtension(player)+"_Data/Managed/Assembly-CSharp.dll");
        private static string Hash(string path)
        {
            using var hash=SHA256.Create();using var file=File.OpenRead(path);
            return BitConverter.ToString(hash.ComputeHash(file)).Replace("-","");
        }
        private static IEnumerable<TypeDefinition> Types(ModuleDefinition module)
        {
            IEnumerable<TypeDefinition> All(TypeDefinition type)=>new[]{type}.Concat(type.NestedTypes.SelectMany(All));
            return module.Types.SelectMany(All);
        }
        private static bool IsProbe(TypeDefinition type)=>type.Namespace=="BackroomsPvP" &&
            (type.Name.EndsWith("Probe",StringComparison.Ordinal) || type.Name=="SpectatorPerformanceDriver");
        private static bool IsDisableOnlyStub(TypeDefinition type,MethodDefinition method)
        {
            if(type.FullName!="BackroomsPvP.LanSmokeProbe" || method.Name!="Awake" || !method.HasBody)return false;
            var body=method.Body.Instructions.Where(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Nop).ToArray();
            return body.Length==4 && body[0].OpCode.Code==Mono.Cecil.Cil.Code.Ldarg_0 &&
                body[1].OpCode.Code==Mono.Cecil.Cil.Code.Ldc_I4_0 && body[2].OpCode.Code==Mono.Cecil.Cil.Code.Call &&
                body[2].Operand is MethodReference call && call.FullName=="System.Void UnityEngine.Behaviour::set_enabled(System.Boolean)" &&
                body[3].OpCode.Code==Mono.Cecil.Cil.Code.Ret;
        }
        private static bool HasFunctionalProbe(TypeDefinition type)=>type.Fields.Count!=0 ||
            type.Methods.Any(m=>!m.IsConstructor && !IsDisableOnlyStub(type,m));
        private static bool IsHook(TypeDefinition type,MethodDefinition method) =>
            (type.Name=="LanPlayer" && method.Name.Contains("Test")) ||
            (type.Name=="LanVoice" && method.Name.Contains("Test") && method.Name!="SetTestProfile") ||
            (type.Name=="RoomTestRun" && (method.Name=="StartTestPvpRound" || method.Name=="StartTestJourney" ||
                method.Name=="HoldingPosition" || method.Name.StartsWith("Test",StringComparison.Ordinal))) ||
            (type.Name=="LanSession" && (method.Name=="StartTestSession" || method.Name.StartsWith("Trace",StringComparison.Ordinal) ||
                method.Name=="get_TraceEnabled"));
        private static string[] NetworkFields(IEnumerable<TypeDefinition> types)=>types.SelectMany(t=>t.Fields
            .Where(f=>f.FieldType.FullName.StartsWith("Unity.Netcode.NetworkVariable`",StringComparison.Ordinal) ||
                f.FieldType.FullName.StartsWith("Unity.Netcode.NetworkList`",StringComparison.Ordinal))
            .Select(f=>t.FullName+"."+f.Name+":"+f.FieldType.FullName)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        private static string[] Rpcs(IEnumerable<TypeDefinition> types)=>types.SelectMany(t=>t.Methods
            .Where(m=>m.CustomAttributes.Any(a=>a.AttributeType.FullName=="Unity.Netcode.RpcAttribute" ||
                a.AttributeType.FullName=="Unity.Netcode.ServerRpcAttribute" || a.AttributeType.FullName=="Unity.Netcode.ClientRpcAttribute"))
            .Select(m=>m.FullName)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        private static void RequireRelease(ModuleDefinition module)
        {
            foreach(var type in Types(module))
            {
                if(IsProbe(type) && HasFunctionalProbe(type))
                    throw new InvalidOperationException("Functional development probe leaked into nondevelopment build: "+type.FullName);
                if(type.Methods.Any(m=>IsHook(type,m)))throw new InvalidOperationException("Development input/voice/start hook leaked: "+type.FullName);
                if(type.FullName=="BackroomsPvP.LanNetworkConditions/Constructor")throw new InvalidOperationException("Simulated transport constructor leaked.");
            }
        }
        private static void Inspect(string development,string release)
        {
            int checks=0;var lines=new List<string>();
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Build flavors: "+label);lines.Add("PASS "+label);}
            string dev=Runtime(development),rel=Runtime(release);
            using var d=ModuleDefinition.ReadModule(dev);using var r=ModuleDefinition.ReadModule(rel);
            var dt=Types(d).ToArray();var rt=Types(r).ToArray();
            var probes=dt.Where(IsProbe).ToArray();
            Check(probes.Length>=18 && probes.All(t=>t.Methods.Any(m=>!m.IsConstructor)),"positive control: development probes have executable bodies");
            bool rejected=false;try{RequireRelease(d);}catch(InvalidOperationException){rejected=true;}
            Check(rejected,"negative control: development binary rejected as release");
            RequireRelease(r);Check(true,"release has no functional probes, synthetic hooks or simulated constructor");
            Check(dt.Single(t=>t.Name=="LanSession").Fields.Any(f=>f.Name=="traceEnabled") &&
                !rt.Single(t=>t.Name=="LanSession").Fields.Any(f=>f.Name.StartsWith("trace",StringComparison.Ordinal)),"development-only session trace fields");
            foreach(var type in probes)
                Check(!rt.Any(t=>t.FullName==type.FullName && HasFunctionalProbe(t)),"absent/inert release probe "+type.Name);
            foreach(var type in dt)
                foreach(var method in type.Methods.Where(m=>IsHook(type,m)))
                    Check(!rt.Any(t=>t.FullName==type.FullName && t.Methods.Any(m=>m.Name==method.Name)),"excluded hook "+type.Name+"."+method.Name);
            Check(!r.AssemblyReferences.Any(a=>a.Name.StartsWith("UnityEditor",StringComparison.Ordinal) || a.Name=="Mono.Cecil"),"player has no Editor/metadata-reader reference");
            var fields=NetworkFields(dt);var rpcs=Rpcs(dt);
            Check(fields.Length>0 && fields.SequenceEqual(NetworkFields(rt)),"same declared network fields across flavors");
            Check(rpcs.Length>0 && rpcs.SequenceEqual(Rpcs(rt)),"same declared gameplay RPC signatures across flavors");
            var awake=rt.Single(t=>t.FullName=="BackroomsPvP.LanSession").Methods.Single(m=>m.Name=="Awake");
            Check(!awake.Body.Instructions.Any(i=>i.Operand is GenericInstanceMethod generic &&
                generic.GenericArguments.Any(a=>a.Name.EndsWith("Probe",StringComparison.Ordinal))),"release session does not add runtime probes");
            var enabled=rt.Single(t=>t.FullName=="BackroomsPvP.LanNetworkConditions").Methods.Single(m=>m.Name=="get_Enabled");
            var ops=enabled.Body.Instructions.Where(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Nop).Select(i=>i.OpCode.Code).ToArray();
            Check(ops.SequenceEqual(new[]{Mono.Cecil.Cil.Code.Ldc_I4_0,Mono.Cecil.Cil.Code.Ret}),"release network simulation is constant false");
            RulesAssemblyChecks.CheckBuilt(development);Check(true,"development rules DLL is engine independent");
            RulesAssemblyChecks.CheckBuilt(release);Check(true,"release rules DLL is engine independent");
            string folder=Path.Combine(LocalPvpClients.Root,"TestResults/BuildFlavors");Directory.CreateDirectory(folder);
            lines.Insert(0,"Build flavors metadata validation; room "+LanSession.RoomProtocol+"; Unity "+Application.unityVersion);
            lines.Add("Development runtime SHA256 "+Hash(dev));lines.Add("Release runtime SHA256 "+Hash(rel));
            lines.Add("Development rules SHA256 "+Hash(Path.Combine(Path.GetDirectoryName(dev),RulesAssemblyChecks.FileName)));
            lines.Add("Release rules SHA256 "+Hash(Path.Combine(Path.GetDirectoryName(rel),RulesAssemblyChecks.FileName)));
            lines.Add("Declared network fields="+fields.Length+" RPCs="+rpcs.Length+"; signatures only, not a full mixed-flavor round test.");
            lines.Add("Legacy TestProfile/SetTestProfile remains the ordinary Host profile feature; PvP role restrictions remain. Serialized empty probe shells are retained for scene compatibility.");
            lines.Add("No runtime/UI/audio/performance acceptance inferred from metadata/build success.");
            lines.Add("PASS checks="+checks);File.WriteAllLines(Path.Combine(folder,"metadata.txt"),lines);
            Debug.Log("[BPVP-BUILD-FLAVOR-CHECKS] PASS checks="+checks+"; development positive/negative controls, nondevelopment exclusion and network signatures.");
        }
    }
}
