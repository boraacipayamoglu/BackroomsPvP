using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class PvpEntryChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run PvP Entry Checks")]
        public static void Run()
        {
            int checks=0;void Check(bool ok,string reason){checks++;if(!ok)throw new InvalidOperationException("PvP entry: "+reason);}
            var root=new GameObject("Temporary PvP entry checks");var foreign=new GameObject("Foreign entry");
            try
            {
                var owner=root.AddComponent<RoomLayout>();
                var bounds=new GameObject("Voice footprint");bounds.transform.SetParent(root.transform,false);
                var footprint=bounds.AddComponent<RoomVoiceBounds>();owner.VoiceBounds=footprint;
                footprint.LocalMin=new Vector3(-45,-1,-5);footprint.LocalMax=new Vector3(45,4,85);
                footprint.FirstBoundary=-5;footprint.SecondBoundary=5;
                var child=new GameObject("Role entry set");child.transform.SetParent(root.transform,false);
                var set=child.AddComponent<PvpEntrySet>();set.Owner=owner;owner.PvpEntries=set;
                Transform Foot(string name,Vector3 feet)
                {var p=new GameObject(name).transform;p.SetParent(child.transform,false);p.position=feet;return p;}
                set.Survivor0=Foot("First survivor",new Vector3(-12,0.1f,-2));
                set.Survivor1=Foot("Second survivor",new Vector3(-9,0.1f,-2));
                set.Survivor2=Foot("Third survivor",new Vector3(-12,0.1f,2));
                set.Monster=Foot("Monster",new Vector3(40,0.1f,20));
                Check(set.IsValid,"valid owned cluster/separate monster");
                var lobby=PvpLobbyState.Empty;lobby.Player0=12;lobby.Player1=25;lobby.Player2=42;lobby.Player3=100;
                for(int monster=0;monster<4;monster++)
                {
                    Check(lobby.TryStart(monster,out var started),"accepted roster "+monster);
                    int survivor=0;
                    for(int participant=0;participant<4;participant++)
                    {
                        var expected=participant==monster?set.Monster:set.Anchor(survivor++);
                        Check(set.TryGetPosition(started,started.PlayerAt(participant),out var feet) && feet==expected.position,
                            "role allocation monster="+monster+" participant="+participant);
                    }
                    Check(!set.TryGetPosition(started,999,out var missing) && missing==default,"unknown participant no fallback");
                    var invalid=started;invalid.Monster=999;
                    Check(!set.TryGetPosition(invalid,12,out _),"invalid monster identity");
                    invalid=started;invalid.Player3=invalid.Player0;
                    Check(!set.TryGetPosition(invalid,12,out _),"duplicate roster");
                    for(int anchor=0;anchor<4;anchor++)
                    {
                        var point=set.Anchor(anchor);point.gameObject.SetActive(false);
                        for(int participant=0;participant<4;participant++)
                            Check(!set.TryGetPosition(started,started.PlayerAt(participant),out var denied) && denied==default,
                                "whole-set denial "+anchor+" participant="+participant);
                        point.gameObject.SetActive(true);
                    }
                }
                Check(!set.TryGetPosition(lobby,12,out _),"lobby has no accepted roles");
                var saved=set.Monster;set.Monster=null;Check(!set.IsValid,"missing monster");set.Monster=saved;
                set.Monster=set.Survivor0;Check(!set.IsValid,"duplicate anchor");set.Monster=saved;
                foreign.transform.position=saved.position;set.Monster=foreign.transform;Check(!set.IsValid,"foreign anchor");set.Monster=saved;
                var position=saved.position;
                foreach(var bad in new[]{new Vector3(float.NaN,0.1f,20),new Vector3(40,float.PositiveInfinity,20),
                    new Vector3(40,0.1f,float.NegativeInfinity)})
                    Check(!PvpEntrySet.ValidPosition(owner,bad),"nonfinite feet rejected");
                foreach(var bad in new[]{new Vector3(46,0.1f,20),new Vector3(40,1,20),new Vector3(-12,0.1f,4)})
                {saved.position=bad;Check(!set.IsValid,"invalid/outside/near monster position");}
                saved.position=position;
                var first=set.Survivor0.position;set.Survivor0.position+=Vector3.forward*20;
                Check(!set.IsValid,"survivors must form a cluster");set.Survivor0.position=first;
                owner.PvpEntries=null;Check(!set.IsValid,"missing owner backlink");owner.PvpEntries=set;
                set.Owner=null;Check(!set.IsValid,"missing owner");set.Owner=owner;
                child.transform.SetParent(foreign.transform,true);Check(!set.IsValid,"foreign set");child.transform.SetParent(root.transform,true);
                set.enabled=false;Check(!set.IsValid,"disabled set");set.enabled=true;
                owner.enabled=false;Check(!set.IsValid,"disabled owner");owner.enabled=true;
                Check(set.IsValid,"restoration");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(foreign);}

            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            Check(rooms!=null && rooms.PvpEntries!=null && rooms.PvpEntries.IsValid,"saved scene role entries");
            Physics.SyncTransforms();var entries=rooms.PvpEntries;
            for(int i=0;i<4;i++)
            {
                var feet=entries.Anchor(i).position;
                Check(!Physics.CheckCapsule(feet+Vector3.up*0.35f,feet+Vector3.up*1.65f,0.35f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"saved capsule clearance "+i);
                Check(Physics.Raycast(feet+Vector3.up*0.1f,Vector3.down,out var floor,0.5f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && floor.normal.y>0.95f,"saved supporting floor "+i);
                if(i<3)
                {
                    Check(Vector3.Distance(feet,entries.Monster.position)>50,"actual initial separation "+i);
                    foreach(float height in new[]{0.4f,1,1.65f})
                        Check(Physics.Linecast(feet+Vector3.up*height,entries.Monster.position+Vector3.up*height,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"blocked direct sightline "+i+" height="+height);
                }
            }
            Debug.Log("[BPVP-PVP-ENTRY-CHECKS] PASS checks="+checks+"; accepted-roster allocation, whole-set guards, saved clearance/support/separation and blocked sightlines.");
        }
    }
}
