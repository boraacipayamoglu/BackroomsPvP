using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class RulesAssemblyChecks
    {
        public const string Name="BackroomsPvP.Rules";
        public const string FileName=Name+".dll";
        private static readonly string[] TypeNames={"BackroomsPvP.InputSequenceGate","BackroomsPvP.VoiceRevisionPolicy",
            "BackroomsPvP.FloorAcousticRegion","BackroomsPvP.FloorRadioLink","BackroomsPvP.FloorCommunicationDefinition","BackroomsPvP.FloorContentIdentity","BackroomsPvP.FloorPuzzleProgress",
            "BackroomsPvP.FutureJourneyDisconnectPolicy","BackroomsPvP.JourneyDepartureOutcome",
            "BackroomsPvP.LanJoinPayload","BackroomsPvP.LanParticipantRegistry",
            "BackroomsPvP.JourneyRoster","BackroomsPvP.JourneyRosterMember","BackroomsPvP.JourneyRosterRole","BackroomsPvP.JourneyConnectionMode",
            "BackroomsPvP.ChaseTuning","BackroomsPvP.ChaseRules","BackroomsPvP.ChaseStamina","BackroomsPvP.ChaseLunge","BackroomsPvP.LungePhase",
            "BackroomsPvP.StonePuzzleDeal","BackroomsPvP.SeedDice","BackroomsPvP.GateKeyDeal","BackroomsPvP.FindKind","BackroomsPvP.FindRules","BackroomsPvP.FindDeal","BackroomsPvP.UsePress","BackroomsPvP.GunPress","BackroomsPvP.HandRules","BackroomsPvP.WheelTurn","BackroomsPvP.HandPick","BackroomsPvP.HandMotion","BackroomsPvP.HandPress","BackroomsPvP.SymbolColour","BackroomsPvP.StoneWallRules","BackroomsPvP.StoneRules","BackroomsPvP.StoneAct","BackroomsPvP.StoneThing","BackroomsPvP.GateRules","BackroomsPvP.GateRules+Shape","BackroomsPvP.BodyRules","BackroomsPvP.Posture","BackroomsPvP.GateAction","BackroomsPvP.GateMotion","BackroomsPvP.SheetState","BackroomsPvP.PullResult","BackroomsPvP.HandCurse","BackroomsPvP.StoneSymbols","BackroomsPvP.FireRules","BackroomsPvP.PaperState","BackroomsPvP.HandHeat"};
        [Serializable] private sealed class Definition
        {
            public string name="";public string[] references=Array.Empty<string>(),precompiledReferences=Array.Empty<string>();
            public bool noEngineReferences=false,overrideReferences=false,autoReferenced=false;
        }
        private static bool Standard(string name)=>name=="mscorlib" || name=="netstandard" || name=="System" || name.StartsWith("System.",StringComparison.Ordinal);
        private static bool Generated(Type type)=>type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute),false) ||
            type.DeclaringType!=null && Generated(type.DeclaringType);
        private static bool Generated(TypeDefinition type)=>type.CustomAttributes.Any(a=>a.AttributeType.FullName=="System.Runtime.CompilerServices.CompilerGeneratedAttribute") ||
            type.DeclaringType!=null && Generated(type.DeclaringType);
        [MenuItem("BackroomsPvP/Checks/Run Rules Assembly Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Rules assembly: "+label);}
            var definition=JsonUtility.FromJson<Definition>(File.ReadAllText("Assets/BackroomsPvP/Rules/BackroomsPvP.Rules.asmdef"));
            Check(definition.name==Name && definition.noEngineReferences && definition.overrideReferences && definition.autoReferenced,"explicit engine-independent definition");
            Check(definition.references.Length==0 && definition.precompiledReferences.Length==0,"no project/plugin dependencies allowed");
            var assembly=typeof(InputSequenceGate).Assembly;
            Check(assembly.GetName().Name==Name && typeof(VoiceRevisionPolicy).Assembly==assembly &&
                typeof(FutureJourneyDisconnectPolicy).Assembly==assembly && typeof(JourneyDepartureOutcome).Assembly==assembly &&
                typeof(LanJoinPayload).Assembly==assembly && typeof(LanParticipantRegistry).Assembly==assembly &&
                typeof(JourneyRoster).Assembly==assembly && typeof(JourneyRosterMember).Assembly==assembly &&
                typeof(JourneyRosterRole).Assembly==assembly && typeof(JourneyConnectionMode).Assembly==assembly &&
                typeof(FloorPuzzleProgress).Assembly==assembly && typeof(FloorContentIdentity).Assembly==assembly && typeof(FloorCommunicationDefinition).Assembly==assembly && typeof(FloorAcousticRegion).Assembly==assembly && typeof(FloorRadioLink).Assembly==assembly &&
                typeof(ChaseTuning).Assembly==assembly && typeof(ChaseRules).Assembly==assembly && typeof(ChaseStamina).Assembly==assembly && typeof(ChaseLunge).Assembly==assembly && typeof(LungePhase).Assembly==assembly &&
                typeof(StonePuzzleDeal).Assembly==assembly && typeof(StoneWallRules).Assembly==assembly && typeof(StoneSymbols).Assembly==assembly,
                "selected policies, communication, identity, roster, chase and stone puzzle models owned by rules assembly");
            Check(assembly.GetReferencedAssemblies().All(a=>Standard(a.Name)),"compiled rules depend only on standard library");
            Check(assembly.GetTypes().Where(t=>!Generated(t)).Select(t=>t.FullName).OrderBy(x=>x).SequenceEqual(TypeNames.OrderBy(x=>x)),"only selected policy/communication/identity/roster types");
            var runtime=typeof(LanPlayer).Assembly;
            Check(runtime.GetName().Name=="Assembly-CSharp" && typeof(RoomTestRun).Assembly==runtime,"network behaviors retain their original assembly");
            Check(TypeNames.All(name=>runtime.GetType(name)==null),"no duplicate fallback policy/definition types");
            Check(runtime.GetReferencedAssemblies().Any(a=>a.Name==Name),"game explicitly consumes rules DLL");
            Check(!typeof(InputSequenceGate).IsSerializable && !typeof(VoiceRevisionPolicy).IsSerializable,"no serialized asset/network snapshots moved");
            Debug.Log("[BPVP-RULES-ASSEMBLY-CHECKS] PASS checks="+checks+"; dependency boundary, selected types and unchanged network assembly identities.");
        }
        public static void CheckBuilt(string player)
        {
            string path=Path.Combine(LocalPvpClients.ManagedFolder(player),FileName);
            using var module=ModuleDefinition.ReadModule(path);
            if(module.Assembly.Name.Name!=Name || module.AssemblyReferences.Any(a=>!Standard(a.Name)) ||
                // With the types inside other types, which the metadata reader names with a slash.
                !module.GetTypes().Where(t=>t.Name!="<Module>" && !Generated(t)).Select(t=>t.FullName.Replace('/','+')).OrderBy(x=>x).SequenceEqual(TypeNames.OrderBy(x=>x)))
                throw new InvalidOperationException("Built rules DLL violates the standard-library-only boundary.");
        }
    }
}
