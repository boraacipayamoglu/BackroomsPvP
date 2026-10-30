using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool StepPvpEntry()
        {
            if(command==null || !command.StartsWith("entry-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned || Run.Lobby.Count!=4)return true;
            Local.SubmitTestInput(Vector2.zero,90);
            if(command=="entry-map")
            {
                if(Elapsed<1)return true;
                var map=session.Rooms.Level.Facility.SecurityMap;Require(map!=null && map.HasBindings,"runtime static map binding");
                foreach(var label in map.GetComponentsInChildren<WorldLabel>())
                    Require(label.DepthShader!=null && label.GetComponent<Renderer>().sharedMaterial.shader==label.DepthShader,"runtime map text is not depth tested");
                var camera=Local.LocalCamera;var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;
                try
                {
                    camera.transform.position=new Vector3(-27.2f,1.6f,39.2f);camera.transform.LookAt(map.transform.position);camera.fieldOfView=45;
                    LevelCapture(camera,"security-map-slot"+slot);
                }
                finally{camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fov;}
                View(false);Ack();return true;
            }
            if(command=="entry-invalid")
            {
                if(!acted && slot==0)
                {
                    acted=true;var set=session.Rooms.PvpEntries;var anchor=set.Monster;
                    uint stamp=Run.Stamp,round=Run.Lobby.Round;int puzzle=Run.Terminal.PuzzleId;
                    var positions=new Vector3[4];var life=new uint[4];var teleports=new uint[4];
                    for(int i=0;i<4;i++){var player=Player(i);positions[i]=player.transform.position;life[i]=player.Life.Epoch;teleports[i]=player.RepositionEpoch;}
                    try
                    {
                        set.Monster=null;
                        Require(!Run.StartTestPvpRound(0) && Run.Stamp==stamp && Run.Lobby.Round==round &&
                            Run.Terminal.PuzzleId==puzzle && !Run.PvpRunning,"invalid entry partially started/reset round");
                        for(int i=0;i<4;i++)Require(Player(i).transform.position==positions[i] && Player(i).Life.Epoch==life[i] &&
                            Player(i).RepositionEpoch==teleports[i],"invalid entry mutated player "+i);
                    }
                    finally{set.Monster=anchor;}
                }
                if(Elapsed<0.8)return true;
                Require(!Run.PvpRunning,"invalid entry started on peer");Ack();return true;
            }
            if(command=="entry-start-monster2" || command=="entry-start-monster3")
            {
                monsterSlot=command=="entry-start-monster2"?2:3;targetSlot=0;
                if(!acted && slot==0)
                {
                    acted=true;int rosterIndex=-1;
                    for(int i=0;i<4;i++)if(Run.Lobby.PlayerAt(i)==ids[monsterSlot])rosterIndex=i;
                    Require(Run.StartTestPvpRound(rosterIndex),"additional monster round start");
                }
                if(!Run.PvpRunning || Elapsed<0.8)return true;
                Require(Run.Lobby.Monster==ids[monsterSlot],"wrong monster identity");Ack();return true;
            }
            if(command=="entry-check")
            {
                if(!Run.PvpRunning || Elapsed<1.2)return true;
                // Literal position/roster oracle; do not call PvpEntrySet.TryGetPosition.
                var survivors=new[]{new Vector3(-12,0.1f,-2),new Vector3(-9,0.1f,-2),new Vector3(-12,0.1f,2)};
                int survivor=0;
                for(int i=0;i<4;i++)
                {
                    ulong id=Run.Lobby.PlayerAt(i);int peer=-1;for(int p=0;p<4;p++)if(ids[p]==id)peer=p;
                    Require(peer>=0,"missing accepted participant");var player=Player(peer);bool monster=id==Run.Lobby.Monster;
                    var expected=monster?new Vector3(40,0.1f,20):survivors[survivor++];var delta=player.transform.position-expected;
                    Require(new Vector2(delta.x,delta.z).magnitude<0.03f && Mathf.Abs(delta.y)<0.25f,"role feet differ "+peer+" at "+player.transform.position);
                    Require(player.Life.IsFree && player.Life.Captures==0,"round life did not reset "+peer);
                    Require(voice.Profiles.TryGetValue(id,out var profile) && profile.Room==(monster?3:1) &&
                        profile.Role==(monster?VoiceRole.Monster:VoiceRole.Survivor),"role/body voice context differs "+peer);
                }
                Require(survivor==3,"survivor cluster size");View(false);
                Debug.Log("[BPVP-PVP-ENTRY] PASS slot="+slot+" monster="+Run.Lobby.Monster+" round="+Run.Lobby.Round);
                Ack();return true;
            }
            throw new InvalidOperationException("Unknown PvP entry command");
        }
#endif
    }
}
