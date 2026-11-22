# First enforced rules assembly

Current room **SERVICE-LOOP-v41**, original arena **LIGHT-v11**. The supplied Windows development builds and schema-3 receipt include the new rules DLL. No Inspector migration, new manual check or Mac build is required. Pending human checks are not continuation gates.

`Assets/BackroomsPvP/Rules/BackroomsPvP.Rules.asmdef` owns the unchanged InputSequenceGate and VoiceRevisionPolicy algorithms plus FloorAcousticRegion, FloorRadioLink and FloorCommunicationDefinition. The communication definition was added in a later checked slice; see [FloorCommunicationGuide.md](FloorCommunicationGuide.md). Their file GUIDs, namespaces and type names are preserved. No NetworkBehaviour, RPC, network snapshot or serialized scene/prefab component moves. Four network behavior identities, fourteen declared network fields and nine RPC signatures match the pre-move baseline.

The assembly enables **No Engine References** and **Override References**, with empty project/plugin dependency lists. **Auto Referenced** lets the existing predefined game/Editor assemblies consume it. These options follow [Unity's assembly-definition reference](https://docs.unity3d.com/6000.6/Documentation/Manual/class-AssemblyDefinitionImporter.html). Actual compiled rules assemblies reference only the standard library; Unity/compiler-generated metadata types are distinguished from the five authored types. This is one enforced boundary, not a completed project-wide assembly rewrite.

The launcher receipt now uses **schema 3** and hashes both `Assembly-CSharp.dll` and `BackroomsPvP.Rules.dll`. This prevents a stale/damaged rules dependency from passing a main-DLL-only check. Copy the entire game folder and its receipt. Old schema-2 clients need one rebuild; the supplied current handoff is already rebuilt. Normal Editor iteration still does not require rebuilding on every Play session.

Optional engineering checks:

1. Outside Play mode, choose **BackroomsPvP > Checks > Run Rules Assembly Checks**. Builds run those nine checks too.
2. Choose **Build Windows Room Test** if you need a fresh local client. **Run Local Client Build Checks** runs eighteen cases, including rules-library corruption/removal on a receipt-only copy.
3. For compiled flavor verification, use **Validate Windows Build Flavors** and `Scripts/Test-BuildFlavors.ps1`. It now checks both rules libraries and 84 metadata assertions in the current build gate.

Normal/simulated four-peer input ordering and voice continuity, original arena movement/ownership, connected room restart, release/mixed joins and real Editor reload/view cleanup were repeated. The original assembly-extraction verification below preserved both policy algorithms byte for byte; the current communication-definition slice adds three authored types without changing those two algorithms. Full results and test corrections are in [RulesAssemblyEvidence.txt](Verification/RulesAssemblyEvidence.txt). The known Unity Search indexing exceptions remain a separate Editor limitation; no new physical listening/FPS acceptance is implied.
