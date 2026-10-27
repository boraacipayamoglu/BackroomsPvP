using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class CluePrivacyAssets
    {
        public static void Migrate()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);Ensure();CluePrivacyChecks.Run();CluePrivacyChecks.CheckSetupIdempotence();
        }
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding private clues.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(run==null)throw new InvalidOperationException("Room run missing.");
            if(run.PrivateClues!=null)
            {
                if(!CctvPrivacy.Gather(run,out _))throw new InvalidOperationException("Repair the authored private-clue binding; it will not be replaced.");
                return;
            }
            var legacy=GameObject.Find("Puzzle clue prototype");
            if(legacy==null || run.Terminal==null || run.Terminal.TranslationLabel==null ||
                !run.Terminal.TranslationLabel.transform.IsChildOf(legacy.transform))
                throw new InvalidOperationException("Bind the authored clue root explicitly; recognized legacy clues are unavailable.");
            run.PrivateClues=legacy.transform;
            if(!CctvPrivacy.Gather(run,out _)){run.PrivateClues=null;throw new InvalidOperationException("Legacy clue definition is incomplete; no binding saved.");}
            EditorUtility.SetDirty(run);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CLUE-BINDING] Bound existing private clues; no geometry or renderer changed.");
        }
    }
}
