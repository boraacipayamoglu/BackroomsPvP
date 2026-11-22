using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class CluePrivacyChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Private Clue Binding Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Private clues: "+label);}
            var root=new GameObject("Private clue checks");var decoy=new GameObject("Puzzle clue prototype");
            var privacy=new CctvPrivacy();Scene foreign=default;
            try
            {
                var run=root.AddComponent<RoomTestRun>();var group=new GameObject("Bound group");group.transform.SetParent(root.transform,false);
                var terminalObject=new GameObject("Bound terminal");terminalObject.transform.SetParent(root.transform,false);
                var terminal=terminalObject.AddComponent<RoomCodeTerminal>();run.Terminal=terminal;run.PrivateClues=group.transform;
                GameObject Cube(Transform parent){var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.transform.SetParent(parent,false);return obj;}
                TextMesh Text(Transform parent){var label=new GameObject("Bound text").AddComponent<TextMesh>();label.transform.SetParent(parent,false);return label;}
                Cube(group.transform);var removable=Cube(group.transform);Text(group.transform);terminal.TranslationLabel=Text(group.transform);
                Cube(terminalObject.transform);terminal.Label=Text(terminalObject.transform);Text(terminalObject.transform);
                var expected=group.GetComponentsInChildren<Renderer>(true).Concat(terminal.GetComponentsInChildren<Renderer>(true)).ToArray();
                Check(expected.Length==7 && CctvPrivacy.Gather(run,out var found) && found.SequenceEqual(expected),"exact bound surfaces, no global-name discovery");
                group.name="Renamed authored clue group";
                foreach(var label in group.GetComponentsInChildren<TextMesh>())label.name="Renamed authored text";
                Check(CctvPrivacy.Gather(run,out found) && found.SequenceEqual(expected),"root/child rename and old-name decoy independence");
                for(int i=0;i<expected.Length;i++){expected[i].gameObject.layer=i%2;expected[i].shadowCastingMode=ShadowCastingMode.TwoSided;}
                Check(privacy.Prepare(run) && privacy.Renderers.SequenceEqual(expected),"bound privacy preparation");
                foreach(var renderer in expected)Check(renderer.gameObject.layer==CctvRules.HiddenLayer && renderer.shadowCastingMode==ShadowCastingMode.Off,"mask and character-shadow suppression");
                privacy.Release();
                for(int i=0;i<expected.Length;i++)Check(expected[i].gameObject.layer==i%2 && expected[i].shadowCastingMode==ShadowCastingMode.TwoSided,"release restores original layer/shadow");
                Check(privacy.Prepare(run),"repeat preparation");run.PrivateClues=null;
                Check(!privacy.Prepare(run) && privacy.Renderers.Count==0,"missing binding fails closed without old-name fallback");
                for(int i=0;i<expected.Length;i++)Check(expected[i].gameObject.layer==i%2 && expected[i].shadowCastingMode==ShadowCastingMode.TwoSided,"failed replacement releases former ownership");
                run.PrivateClues=group.transform;
                group.SetActive(false);Check(!CctvPrivacy.Gather(run,out _),"inactive root rejected");group.SetActive(true);
                var translation=terminal.TranslationLabel;terminal.TranslationLabel=terminal.Label;
                Check(!CctvPrivacy.Gather(run,out _),"uncovered translation label rejected");terminal.TranslationLabel=translation;
                var originalLabel=terminal.Label;terminal.Label=null;Check(!CctvPrivacy.Gather(run,out _),"missing terminal label rejected");terminal.Label=originalLabel;
                run.Terminal=null;Check(!CctvPrivacy.Gather(run,out _),"missing terminal rejected");run.Terminal=terminal;
                Check(!CctvPrivacy.Gather(null,out _),"missing owner rejected");
                var extra=Text(group.transform);Check(!CctvPrivacy.Gather(run,out _),"unexpected text definition rejected");UnityEngine.Object.DestroyImmediate(extra.gameObject);
                group.transform.SetParent(null,true);foreign=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(group,foreign);
                Check(!CctvPrivacy.Gather(run,out _),"complete but foreign-scene clue group rejected");
                SceneManager.MoveGameObjectToScene(group,root.scene);group.transform.SetParent(root.transform,true);
                SceneManager.SetActiveScene(root.scene);
                EditorSceneManager.CloseScene(foreign,true);foreign=default;
                Check(CctvPrivacy.Gather(run,out _),"restored binding valid");
                UnityEngine.Object.DestroyImmediate(removable);Check(!CctvPrivacy.Gather(run,out _),"incomplete renderer set rejected");
            }
            finally
            {
                privacy.Release();if(foreign.IsValid() && foreign.isLoaded)EditorSceneManager.CloseScene(foreign,true);
                UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(decoy);
            }
            Debug.Log("[BPVP-CLUE-BINDING-CHECKS] PASS checks="+checks+"; explicit/renamed/foreign definitions and owned privacy restoration.");
        }
        public static void CheckSetupIdempotence()
        {
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(run==null || !CctvPrivacy.Gather(run,out var before))throw new InvalidOperationException("Open valid bound Room Greybox.");
            var root=run.PrivateClues;string name=root.name;
            int count=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Count();
            try
            {
                root.name="Renamed authoring check";PuzzleClueAssets.EnsureClues();CluePrivacyAssets.Ensure();
                if(run.PrivateClues!=root || !CctvPrivacy.Gather(run,out var after) || !before.SequenceEqual(after) ||
                    SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Count()!=count)
                    throw new InvalidOperationException("Clue setup replaced/duplicated renamed authored data.");
            }
            finally{root.name=name;}
            Debug.Log("[BPVP-CLUE-BINDING] Renamed bound root preserved by repeated Editor setup.");
        }
    }
}
