using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvCameraChecks
    {
        // Independent old-scene migration expectation, never a runtime fallback.
        public static void LegacyPose(int index,out Vector3 position,out Quaternion rotation)
        {
            position=new Vector3(index==0?-9:index==1?0:9,2.6f,4.2f);
            rotation=Quaternion.LookRotation(new Vector3(index==0?-5:5,1.3f,0)-position,Vector3.up);
        }
        [MenuItem("BackroomsPvP/Checks/Run CCTV Pose Binding Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("CCTV coverage: "+label);}
            var root=new GameObject("Temporary CCTV pose checks");var outside=new GameObject("Temporary foreign pose");
            try
            {
                var rooms=root.AddComponent<RoomLayout>();var bounds=new GameObject("Footprint");bounds.transform.SetParent(root.transform,false);
                rooms.VoiceBounds=bounds.AddComponent<RoomVoiceBounds>();rooms.VoiceBounds.LocalMin=new Vector3(-45,-1,-5);
                rooms.VoiceBounds.LocalMax=new Vector3(45,4,85);rooms.VoiceBounds.FirstBoundary=-5;rooms.VoiceBounds.SecondBoundary=5;
                var child=new GameObject("Views");child.transform.SetParent(root.transform,false);
                var set=child.AddComponent<CctvCameraSet>();rooms.CctvCameras=set;set.Owner=rooms;
                set.Feeds=new CctvCameraSet.Feed[10];
                for(int i=0;i<10;i++)
                {
                    var pose=new GameObject("Pose "+i).transform;pose.SetParent(child.transform,false);
                    var signal=new GameObject("Signal "+i).transform;signal.SetParent(child.transform,false);
                    CctvCameraAssets.DefaultPose(i,out var p,out var q);pose.SetPositionAndRotation(p,q);
                    signal.position=Vector3.Lerp(p,CctvCameraAssets.Subjects[i]+Vector3.up*2.05f,0.7f);
                    set.Feeds[i]=new CctvCameraSet.Feed{Name=CctvCameraAssets.Names[i],Sector=CctvCameraAssets.Sectors[i],Pose=pose,Signal=signal};
                    Check(rooms.TryGetCctvPose(i,out _,out _)==(i==9),"whole set unavailable until last member authored");
                }
                for(int i=0;i<10;i++)
                {
                    CctvCameraAssets.DefaultPose(i,out var p,out var q);
                    Check(rooms.TryGetCctvPose(i,out var eye,out var rot) && eye==p && Quaternion.Angle(rot,q)<0.01f &&
                        rooms.TryGetCctvSignal(i,out var signal) && signal==set.Signal(i).position,"ten explicit pairs "+i);
                }
                foreach(int i in new[]{-1,10,int.MinValue,int.MaxValue})Check(!rooms.TryGetCctvPose(i,out _,out _) && !rooms.TryGetCctvSignal(i,out _),"index bounds");
                var last=set.Feeds[9];var poseLast=last.Pose;var signalLast=last.Signal;
                void Denied(string label)
                {
                    for(int i=0;i<10;i++)Check(!rooms.TryGetCctvPose(i,out var p,out var q) && p==Vector3.zero && q==Quaternion.identity &&
                        !rooms.TryGetCctvSignal(i,out var s) && s==Vector3.zero,label+" clears all outputs "+i);
                }
                last.Pose=null;Denied("missing tenth pose");last.Pose=poseLast;
                last.Signal=null;Denied("missing tenth signal");last.Signal=signalLast;
                set.Feeds[9]=null;Check(!set.IsValid,"missing feed record");set.Feeds[9]=last;
                last.Pose=set.Anchor(0);Check(!set.IsValid,"duplicate pose");last.Pose=poseLast;
                last.Signal=poseLast;Check(!set.IsValid,"pose reused as signal");last.Signal=signalLast;
                last.Signal=set.Signal(8);Check(!set.IsValid,"duplicate signal");last.Signal=signalLast;
                last.Pose=set.transform;Check(!set.IsValid,"self anchor");last.Pose=poseLast;
                outside.transform.SetPositionAndRotation(poseLast.position,poseLast.rotation);
                last.Pose=outside.transform;Check(!set.IsValid,"foreign pose");last.Pose=poseLast;
                last.Signal=outside.transform;Check(!set.IsValid,"foreign signal");last.Signal=signalLast;
                string name=last.Name;last.Name=set.Feeds[0].Name;Check(!set.IsValid,"duplicate name");last.Name=" ";Check(!set.IsValid,"blank name");last.Name=name;
                last.Sector=1;Check(!set.IsValid,"wrong explicit sector");last.Sector=3;
                var position=poseLast.position;var rotation=poseLast.rotation;
                poseLast.position=new Vector3(0,2.6f,40);Check(!set.IsValid,"pose outside feed sector");
                poseLast.position=new Vector3(position.x,3,position.z);Check(!set.IsValid,"above envelope");
                poseLast.position=new Vector3(position.x,0.1f,position.z);Check(!set.IsValid,"floor envelope");
                poseLast.position=position;poseLast.rotation=Quaternion.identity;Check(!set.IsValid,"horizontal view");
                poseLast.rotation=Quaternion.Euler(-20,0,0);Check(!set.IsValid,"upward view");poseLast.rotation=rotation;
                var signalPosition=signalLast.position;signalLast.position=new Vector3(0,2.15f,40);Check(!set.IsValid,"signal outside sector");signalLast.position=signalPosition;
                signalLast.gameObject.SetActive(false);Check(!set.IsValid,"inactive signal");signalLast.gameObject.SetActive(true);
                set.enabled=false;Check(!set.IsValid,"disabled set");set.enabled=true;
                child.SetActive(false);Denied("inactive hierarchy");child.SetActive(true);
                rooms.enabled=false;Check(!rooms.TryGetCctvPose(0,out _,out _),"disabled layout");rooms.enabled=true;
                set.Owner=null;Check(!set.IsValid,"missing owner");set.Owner=rooms;
                rooms.CctvCameras=null;Check(!set.IsValid,"missing explicit reverse binding");rooms.CctvCameras=set;
                child.transform.SetParent(outside.transform,true);Check(!set.IsValid,"foreign set");child.transform.SetParent(root.transform,true);
                child.transform.localScale=Vector3.zero;Check(!set.IsValid,"singular parent");child.transform.localScale=Vector3.one;
                signalLast.localScale=new Vector3(1,0,1);Check(!set.IsValid,"singular signal");signalLast.localScale=Vector3.one;
                foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})
                {
                    Check(!CctvCameraSet.ValidPose(9,new Vector3(invalid,2.6f,20),rotation),"nonfinite x");
                    Check(!CctvCameraSet.ValidPose(9,new Vector3(40,invalid,20),rotation),"nonfinite y");
                    Check(!CctvCameraSet.ValidPose(9,new Vector3(40,2.6f,invalid),rotation),"nonfinite z");
                    for(int j=0;j<4;j++){var q=rotation;q[j]=invalid;Check(!CctvCameraSet.ValidPose(9,position,q),"nonfinite rotation");}
                }
                Check(!CctvCameraSet.ValidPose(9,position,new Quaternion(0,0,0,0)),"degenerate rotation");
                child.name="Renamed authored views";child.transform.SetPositionAndRotation(new Vector3(0,0,-0.1f),Quaternion.Euler(0,0.25f,0));
                for(int i=0;i<10;i++)
                {
                    set.Anchor(i).name="Renamed pose "+i;set.Signal(i).name="Renamed signal "+i;
                    CctvCameraAssets.DefaultPose(i,out var p,out var q);
                    Check(rooms.TryGetCctvPose(i,out var eye,out var rot) && Vector3.Distance(eye,child.transform.TransformPoint(p))<0.001f &&
                        Quaternion.Angle(rot,child.transform.rotation*q)<0.01f,"transformed/renamed feed "+i);
                }
                UnityEngine.Object.DestroyImmediate(signalLast.gameObject);Denied("destroyed last signal");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(outside);}
            Debug.Log("[BPVP-CCTV-POSE-CHECKS] PASS checks="+checks+"; ten explicit pairs, whole-set denial, ownership, malformed data and transformed/renamed frames.");
        }
    }
}
