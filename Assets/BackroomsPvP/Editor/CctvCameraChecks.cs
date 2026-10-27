using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvCameraChecks
    {
        // Independent pre-extraction expectation, never a runtime fallback.
        public static void LegacyPose(int index,out Vector3 position,out Quaternion rotation)
        {
            position=new Vector3(index==0?-9:index==1?0:9,2.6f,4.2f);
            rotation=Quaternion.LookRotation(new Vector3(index==0?-5:5,1.3f,0)-position,Vector3.up);
        }
        [MenuItem("BackroomsPvP/Run CCTV Pose Binding Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("CCTV pose: "+label);}
            var root=new GameObject("Temporary CCTV pose checks");var outside=new GameObject("Temporary foreign pose");
            try
            {
                var rooms=root.AddComponent<RoomLayout>();var child=new GameObject("Views");child.transform.SetParent(root.transform,false);
                var set=child.AddComponent<CctvCameraSet>();rooms.CctvCameras=set;var anchors=new Transform[3];
                for(int i=0;i<3;i++)
                {
                    anchors[i]=new GameObject("Pose "+i).transform;anchors[i].SetParent(child.transform,false);
                    LegacyPose(i,out var p,out var q);anchors[i].SetPositionAndRotation(p,q);
                }
                set.Room1=anchors[0];set.Room2=anchors[1];set.Room3=anchors[2];
                for(int i=0;i<3;i++)
                {
                    LegacyPose(i,out var expected,out var orientation);
                    Check(rooms.TryGetCctvPose(i,out var p,out var q) && p==expected && Quaternion.Angle(q,orientation)<0.01f,"legacy view "+i);
                }
                foreach(int invalid in new[]{-1,3,int.MinValue,int.MaxValue})Check(!rooms.TryGetCctvPose(invalid,out _,out _),"index bounds");
                set.Room3=null;
                for(int i=0;i<3;i++)Check(!rooms.TryGetCctvPose(i,out var p,out var q) && p==Vector3.zero && q==Quaternion.identity,"missing member fails whole set with cleared output");
                set.Room3=anchors[2];set.Room2=anchors[0];Check(!set.IsValid,"duplicate anchor");set.Room2=anchors[1];
                set.Room3=set.transform;Check(!set.IsValid,"set cannot be its own anchor");set.Room3=anchors[2];
                outside.transform.SetPositionAndRotation(anchors[2].position,anchors[2].rotation);
                set.Room3=outside.transform;Check(!set.IsValid,"foreign anchor");set.Room3=anchors[2];
                var position=anchors[2].position;var rotation=anchors[2].rotation;
                anchors[2].position=new Vector3(0,2.6f,4.2f);Check(!set.IsValid,"wrong room");
                anchors[2].position=new Vector3(9,3,4.2f);Check(!set.IsValid,"above wall envelope");
                anchors[2].position=new Vector3(9,0.1f,4.2f);Check(!set.IsValid,"lens in floor envelope");
                anchors[2].position=position;anchors[2].rotation=Quaternion.identity;Check(!set.IsValid,"horizontal view");
                anchors[2].rotation=Quaternion.Euler(-20,0,0);Check(!set.IsValid,"upward view");anchors[2].rotation=rotation;
                anchors[2].gameObject.SetActive(false);Check(!set.IsValid,"inactive anchor");anchors[2].gameObject.SetActive(true);
                set.enabled=false;Check(!set.IsValid,"disabled set");set.enabled=true;
                child.SetActive(false);Check(!rooms.TryGetCctvPose(0,out _,out _),"inactive hierarchy");child.SetActive(true);
                rooms.enabled=false;Check(!rooms.TryGetCctvPose(0,out _,out _),"disabled layout");rooms.enabled=true;
                rooms.CctvCameras=null;Check(!rooms.TryGetCctvPose(0,out _,out _),"missing explicit binding");rooms.CctvCameras=set;
                child.transform.SetParent(outside.transform,true);Check(!rooms.TryGetCctvPose(0,out _,out _),"foreign set");child.transform.SetParent(root.transform,true);
                child.transform.localScale=Vector3.zero;Check(!set.IsValid,"singular parent frame");child.transform.localScale=Vector3.one;
                anchors[2].localScale=new Vector3(1,0,1);Check(!set.IsValid,"singular anchor frame");anchors[2].localScale=Vector3.one;
                foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})
                {
                    Check(!CctvCameraSet.ValidPose(0,new Vector3(invalid,2.6f,4.2f),anchors[0].rotation),"nonfinite x");
                    Check(!CctvCameraSet.ValidPose(0,new Vector3(-9,invalid,4.2f),anchors[0].rotation),"nonfinite y");
                    Check(!CctvCameraSet.ValidPose(0,new Vector3(-9,2.6f,invalid),anchors[0].rotation),"nonfinite z");
                    for(int j=0;j<4;j++)
                    {
                        var q=anchors[0].rotation;q[j]=invalid;
                        Check(!CctvCameraSet.ValidPose(0,anchors[0].position,q),"nonfinite rotation component");
                    }
                }
                Check(!CctvCameraSet.ValidPose(0,anchors[0].position,new Quaternion(0,0,0,0)),"degenerate rotation");
                child.name="Renamed authored views";child.transform.SetPositionAndRotation(new Vector3(0,0,-0.75f),Quaternion.Euler(0,5,0));
                for(int i=0;i<3;i++)
                {
                    anchors[i].name="Renamed pose "+i;LegacyPose(i,out var original,out var orientation);
                    Check(rooms.TryGetCctvPose(i,out var p,out var q) && Vector3.Distance(p,Quaternion.Euler(0,5,0)*original+new Vector3(0,0,-0.75f))<0.001f &&
                        Quaternion.Angle(q,Quaternion.Euler(0,5,0)*orientation)<0.01f,"translated/rotated/renamed view "+i);
                }
                UnityEngine.Object.DestroyImmediate(anchors[2].gameObject);Check(!rooms.TryGetCctvPose(0,out _,out _),"destroyed anchor");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(outside);}
            Debug.Log("[BPVP-CCTV-POSE-CHECKS] PASS checks="+checks+"; legacy poses, explicit whole-set binding, malformed data, translated/rotated/renamed views.");
        }
    }
}
