using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool cluesRenamed;
        // The other clue steps are the stone puzzle's (NewFloorCluesProbe.cs).
        private bool ClueBindingStep => command is "clue-default" or "clue-rename" or "clue-retained" ||
            command.StartsWith("clue-camera",StringComparison.Ordinal) || command.StartsWith("clue-spectate",StringComparison.Ordinal);
        private bool StepClueBinding()
        {
            if(!ClueBindingStep)return false;
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            Local.SubmitTestInput(Vector2.zero,Run.CctvStationFacingYaw);
            if(!acted)
            {
                acted=true;
                if(command=="clue-rename")
                {
                    Run.PrivateClues.name="Authored private display group";
                    new GameObject("Puzzle clue prototype"); // Old-name decoy must not influence discovery.
                    cluesRenamed=true;
                }
                if(command.StartsWith("clue-camera",StringComparison.Ordinal))
                {
                    expectedCamera=int.Parse(command.Substring(command.Length-1))-1;
                    if(slot==stationOwner)Require(Local.SelectCctvCamera(expectedCamera),"clue camera selection");
                }
                if(command.StartsWith("clue-spectate",StringComparison.Ordinal) && slot==targetSlot)
                    Require(Local.SelectSpectatorTarget(ids[command=="clue-spectate-monster"?monsterSlot:2]),"renamed clue spectator target");
            }
            if(Elapsed<0.9)return true;
            Require(Run.PrivateClues!=null && Run.RemoteViewPrivacyReady && Run.CctvReady &&
                CctvPrivacy.Gather(Run,out var found) && found.Count==7 && found.SequenceEqual(Run.CctvPrivateRenderers),"bound private surface identity/readiness");
            foreach(var renderer in Run.CctvPrivateRenderers)Require(renderer.gameObject.layer==CctvRules.HiddenLayer &&
                renderer.shadowCastingMode==ShadowCastingMode.Off,"private layer/shadow state");
            if(command=="clue-default")Require(!cluesRenamed,"default clue fixture state");
            if(command=="clue-retained")Require(cluesRenamed && Run.PrivateClues.name=="Authored private display group","renamed binding lost across lifecycle");
            if(command.StartsWith("clue-camera",StringComparison.Ordinal))
            {
                View(slot==stationOwner);
                if(slot==stationOwner && !sampled)
                {
                    sampled=true;
                    GetComponent<CctvSmokeProbe>().CaptureStationEvidence(Local,expectedCamera,
                        Path.Combine(folder,cluesRenamed?"Clue-Renamed":"Clue-Default"));
                }
            }
            else View(false);
            Ack();return true;
        }
#endif
    }
}
