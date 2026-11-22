using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CaptureBindingChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Capture Binding Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Capture binding: "+label);}
            var root=new GameObject("Capture check layout");var foreign=new GameObject("Foreign capture check");
            try
            {
                var rooms=root.AddComponent<RoomLayout>();var owner=new GameObject("Set");owner.transform.SetParent(root.transform,false);
                var set=owner.AddComponent<RoomCaptureSet>();rooms.Captures=set;var anchors=new Transform[3];
                for(int i=0;i<3;i++)
                {
                    anchors[i]=new GameObject("Anchor "+i).transform;anchors[i].SetParent(owner.transform,false);
                    anchors[i].position=RoomCaptureAssets.LegacyFeet(i);
                }
                set.First=anchors[0];set.Second=anchors[1];set.Third=anchors[2];
                for(int i=0;i<3;i++)
                {
                    Check(rooms.TryGetHoldingPosition(i,out var p) && p.Equals(RoomCaptureAssets.LegacyFeet(i)),"exact default feet");
                    Check((p+RoomCaptureSet.MarkerOffset).Equals(new Vector3(-13+i*3,0.015f,3.7f)) ||
                        Vector3.Distance(p+RoomCaptureSet.MarkerOffset,new Vector3(-13+i*3,0.015f,3.7f))<1e-7f,"original tile pose");
                    Check(Vector3.Distance(p+RoomCaptureSet.LabelOffset,new Vector3(-13+i*3,1,4.8f))<1e-6f,"original label pose");
                }
                Check(!rooms.TryGetHoldingPosition(-1,out _) && !rooms.TryGetHoldingPosition(3,out _),"bounded index");
                owner.transform.position=Vector3.back;
                for(int i=0;i<3;i++)Check(rooms.TryGetHoldingPosition(i,out var p) && p.Equals(RoomCaptureAssets.LegacyFeet(i)+Vector3.back),"whole-set relocation");
                owner.transform.position=Vector3.zero;
                set.Third=null;Check(!rooms.TryGetHoldingPosition(0,out _),"missing third rejects whole set");set.Third=anchors[2];
                set.Third=anchors[0];Check(!set.IsValid,"duplicate point rejected");set.Third=anchors[2];
                anchors[2].gameObject.SetActive(false);Check(!set.IsValid,"inactive point rejected");anchors[2].gameObject.SetActive(true);
                anchors[2].SetParent(foreign.transform,true);Check(!set.IsValid,"foreign point rejected");anchors[2].SetParent(owner.transform,true);
                set.enabled=false;Check(!rooms.TryGetHoldingPosition(0,out _),"disabled set rejected");set.enabled=true;
                rooms.enabled=false;Check(!rooms.TryGetHoldingPosition(0,out _),"disabled owner rejected");rooms.enabled=true;
                owner.transform.localScale=new Vector3(1,0,1);Check(!set.IsValid,"singular owner frame rejected");owner.transform.localScale=Vector3.one;
                anchors[2].localScale=Vector3.zero;Check(!set.IsValid,"singular point frame rejected");anchors[2].localScale=Vector3.one;
                anchors[2].position=anchors[1].position+Vector3.right;Check(!set.IsValid,"spacing rejected");anchors[2].position=RoomCaptureAssets.LegacyFeet(2);
                owner.transform.SetParent(foreign.transform,true);Check(!rooms.TryGetHoldingPosition(0,out _),"foreign set rejected");owner.transform.SetParent(root.transform,true);
                foreach(var invalid in new[]{new Vector3(float.NaN,0.1f,0),new Vector3(-10,float.PositiveInfinity,0),
                    new Vector3(-10,0.1f,float.NegativeInfinity),new Vector3(2049,0.1f,0),new Vector3(-10,-0.1f,0),new Vector3(-10,0.6f,0)})
                    Check(!RoomCaptureSet.ValidFeet(invalid),"invalid foot domain");
                Check(set.IsValid,"restored valid authoring");
                owner.transform.position=new Vector3(-20,0,50);
                Check(set.IsValid && rooms.TryGetHoldingPosition(0,out var moved) && moved.z>50,"holding area beyond legacy Room 1");
                anchors[2].position=new Vector3(-20,0.1f,50);Check(!set.IsValid,"outside authored local holding bounds rejected");
                anchors[2].localPosition=RoomCaptureAssets.LegacyFeet(2);owner.transform.position=Vector3.zero;
                set.LocalMax=set.LocalMin;Check(!set.IsValid,"empty holding volume rejected");set.LocalMax=new Vector3(-5,0.5f,5);
                Check(set.IsValid,"restored authored holding bounds");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(foreign);}
            for(int monster=0;monster<4;monster++)
            {
                var lobby=PvpLobbyState.Empty;lobby.Player0=0;lobby.Player1=9;lobby.Player2=42;lobby.Player3=ulong.MaxValue-1;
                Check(lobby.TryStart(monster,out var active),"valid roster start");
                int expected=0;
                for(int i=0;i<4;i++)
                {
                    ulong id=active.PlayerAt(i);bool ok=CaptureAssignment.TryIndex(active,id,out int index);
                    if(i==monster)Check(!ok && index==-1,"monster has no holding slot");
                    else{Check(ok && index==expected,"survivor order mapping");expected++;}
                }
                Check(!CaptureAssignment.TryIndex(active,ulong.MaxValue,out _) && !CaptureAssignment.TryIndex(active,999,out _),"unknown id has no fallback");
                var broken=active;broken.Player3=broken.Player0;Check(!CaptureAssignment.TryIndex(broken,active.PlayerAt((monster+1)%4),out _),"duplicate roster rejected");
                broken=active;broken.Monster=123;Check(!CaptureAssignment.TryIndex(broken,active.PlayerAt((monster+1)%4),out _),"unknown monster rejected");
                broken=active;broken.Phase=PvpPhase.Lobby;Check(!CaptureAssignment.TryIndex(broken,active.PlayerAt((monster+1)%4),out _),"inactive roster rejected");
            }
            Debug.Log("[BPVP-CAPTURE-BINDING-CHECKS] PASS checks="+checks+"; exact defaults, relocation, invalid whole set and assigned survivor mapping.");
        }
    }
}
