using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class CctvCameraAssets
    {
        // Authoring defaults only. Feed order is independent of voice sectors.
        public static readonly string[] Names={"Exit approach","Receiving","Security west","Holding east","Records",
            "Auxiliary Power","Relay north","Maintenance","Control","Loading"};
        public static readonly int[] Sectors={3,1,1,1,1,1,2,2,3,3};
        private static readonly Vector3[] Eyes={new(12,2.6f,-3.5f),new(-43.8f,2.6f,23.8f),new(-33.8f,2.6f,43.8f),
            new(-20,2.6f,53.5f),new(-33.8f,2.6f,61.8f),new(-23.8f,2.6f,83.8f),new(3.8f,2.6f,83),
            new(-3.8f,2.6f,43.8f),new(33.8f,2.6f,63.8f),new(43.8f,2.6f,23.8f)};
        public static readonly Vector3[] Subjects={new(14,0.1f,0),new(-40,0.1f,20),new(-30,0.1f,40),new(-23,0.1f,50),
            new(-30,0.1f,60),new(-20,0.1f,80),new(0,0.1f,79),new(0,0.1f,40),new(30,0.1f,60),new(40,0.1f,20)};
        private static readonly Vector3[] Signals={new(14.5f,2.15f,-0.2f),new(-40,2.15f,17),new(-30,2.15f,37.5f),
            new(-23.5f,2.15f,50),new(-30,2.15f,57.5f),new(-20,2.15f,77.5f),new(0,2.15f,76.5f),
            new(0,2.15f,37.5f),new(30,2.15f,57.5f),new(40,2.15f,17.5f)};
        public static void DefaultPose(int index,out Vector3 eye,out Quaternion rotation)
        {eye=Eyes[index];rotation=Quaternion.LookRotation(Subjects[index]+Vector3.up*1.1f-eye,Vector3.up);}
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding CCTV coverage.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();var rooms=run!=null && run.Session!=null?run.Session.Rooms:null;
            if(rooms==null || rooms.Level==null || rooms.Level.Facility==null || !rooms.Level.Facility.HasBindings)
                throw new InvalidOperationException("Prepare the facility before binding its CCTV coverage.");
            var set=rooms.CctvCameras;
            if(set!=null && set.Feeds!=null && set.Feeds.Length!=0)
            {
                if(!rooms.TryGetCctvPose(0,out _,out _))throw new InvalidOperationException("Repair authored CCTV coverage; it will not be overwritten.");
                return;
            }
            // Only migrate the known three-view prototype; preserve unfamiliar authoring for repair.
            if(set!=null)
            {
                var legacy=new[]{set.LegacyRoom1,set.LegacyRoom2,set.LegacyRoom3};
                if(set.Owner!=null || set.transform.parent!=rooms.transform || set.transform.localToWorldMatrix!=Matrix4x4.identity ||
                    set.transform.childCount!=3)throw new InvalidOperationException("Custom legacy CCTV frame: author ten explicit feed/signal pairs.");
                for(int i=0;i<3;i++)
                {
                    CctvCameraChecks.LegacyPose(i,out var p,out var q);
                    if(legacy[i]==null || legacy[i].parent!=set.transform || Vector3.Distance(legacy[i].position,p)>0.001f ||
                        Quaternion.Angle(legacy[i].rotation,q)>0.01f)throw new InvalidOperationException("Custom legacy CCTV pose: preserve it and author coverage explicitly.");
                    for(int j=0;j<i;j++)if(legacy[i]==legacy[j])throw new InvalidOperationException("Duplicate legacy CCTV binding.");
                }
            }
            else if(rooms.GetComponentInChildren<CctvCameraSet>(true)!=null)
                throw new InvalidOperationException("Bind the existing CCTV set explicitly; do not create a duplicate.");
            if(rooms.VoiceBounds==null || rooms.VoiceBounds.LocalMin!=new Vector3(-45,-1,-5) ||
                rooms.VoiceBounds.LocalMax!=new Vector3(45,4,85) || rooms.VoiceBounds.transform.localToWorldMatrix!=Matrix4x4.identity)
                throw new InvalidOperationException("Custom facility footprint: author CCTV coverage explicitly.");
            if(set==null)
            {var root=new GameObject("CCTV view anchors");root.transform.SetParent(rooms.transform,false);set=root.AddComponent<CctvCameraSet>();rooms.CctvCameras=set;}
            var old=new[]{set.LegacyRoom1,set.LegacyRoom2,set.LegacyRoom3};
            set.Owner=rooms;set.Feeds=new CctvCameraSet.Feed[CctvRules.CameraCount];
            for(int i=0;i<CctvRules.CameraCount;i++)
            {
                var pose=i<3 && old[i]!=null?old[i]:new GameObject().transform;
                pose.name=(i+1)+" "+Names[i]+" view";pose.SetParent(set.transform,false);
                DefaultPose(i,out var eye,out var rotation);pose.SetPositionAndRotation(eye,rotation);
                var signal=new GameObject((i+1)+" "+Names[i]+" warning").transform;
                signal.SetParent(set.transform,false);signal.position=Signals[i];
                set.Feeds[i]=new CctvCameraSet.Feed{Name=Names[i],Sector=Sectors[i],Pose=pose,Signal=signal};
            }
            set.LegacyRoom1=set.LegacyRoom2=set.LegacyRoom3=null;
            EditorUtility.SetDirty(set);EditorUtility.SetDirty(rooms);
            CheckWiring();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CCTV-COVERAGE] Bound ten distributed feeds with paired local warning signals.");
        }
        private static void Visible(int index,Vector3 eye,Quaternion rotation,Vector3 point,string label)
        {
            var relative=Quaternion.Inverse(rotation)*(point-eye);
            float height=Mathf.Tan(CctvRules.FieldOfView*Mathf.Deg2Rad/2)*relative.z;
            if(relative.z<=CctvRules.NearClip || relative.z>=CctvRules.FarClip || Mathf.Abs(relative.y)>=height ||
                Mathf.Abs(relative.x)>=height*1.6f || Physics.Linecast(eye,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("CCTV "+label+" obstructed/outside view: "+(index+1)+" "+Names[index]);
        }
        public static void CheckWiring()
        {
            Physics.SyncTransforms();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            for(int i=0;i<CctvRules.CameraCount;i++)
            {
                if(run==null || !run.TryGetCctvPose(i,out var eye,out var rotation) || !run.TryGetCctvSignal(i,out var signal) ||
                    Physics.CheckSphere(eye,0.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                    Physics.CheckSphere(signal,0.21f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("CCTV lens/signal missing, invalid or obstructed: "+(i+1));
                Visible(i,eye,rotation,signal,"warning lamp");
                Visible(i,eye,rotation,Subjects[i]+Vector3.up,"subject");
                if(Physics.CheckCapsule(Subjects[i]+Vector3.up*0.2f,Subjects[i]+Vector3.up*1.6f,0.19f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("CCTV subject standing space obstructed: "+(i+1));
            }
            Debug.Log("[BPVP-CCTV-POSE-WIRING] PASS ten scene-owned feeds/signals, clear lenses, subject sightlines, standing space and warning visibility.");
        }
    }
}
