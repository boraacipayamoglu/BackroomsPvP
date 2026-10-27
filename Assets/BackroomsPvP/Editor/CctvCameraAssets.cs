using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class CctvCameraAssets
    {
        public static void Ensure()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding CCTV poses.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var rooms=run!=null && run.Session!=null?run.Session.Rooms:null;
            if(rooms==null)throw new InvalidOperationException("Room/session binding is required for CCTV poses.");
            if(rooms.CctvCameras!=null)
            {
                if(!rooms.TryGetCctvPose(0,out _,out _))throw new InvalidOperationException("Repair the existing CCTV pose binding; it will not be overwritten.");
                return;
            }
            if(rooms.GetComponentInChildren<CctvCameraSet>(true)!=null)
                throw new InvalidOperationException("Bind the existing CCTV camera set explicitly; do not create a duplicate.");
            for(int i=0;i<3;i++)
            {
                var floor=GameObject.Find("Room "+(i+1)+" floor");
                if(floor==null || Vector3.Distance(floor.transform.position,new Vector3((i-1)*10,-0.25f,0))>0.001f ||
                    Vector3.Distance(floor.transform.lossyScale,new Vector3(10,0.5f,10))>0.001f ||
                    Quaternion.Angle(floor.transform.rotation,Quaternion.identity)>0.01f)
                    throw new InvalidOperationException("Custom geometry: author and bind three CCTV pose anchors explicitly.");
            }
            var root=new GameObject("CCTV view anchors");root.transform.SetParent(rooms.transform,false);
            var set=root.AddComponent<CctvCameraSet>();var anchors=new Transform[3];
            for(int i=0;i<3;i++)
            {
                anchors[i]=new GameObject("Room "+(i+1)+" view").transform;anchors[i].SetParent(root.transform,false);
                var eye=new Vector3(i==0?-9:i==1?0:9,2.6f,4.2f);
                var target=new Vector3(i==0?-5:5,1.3f,0);
                anchors[i].SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Vector3.up));
            }
            set.Room1=anchors[0];set.Room2=anchors[1];set.Room3=anchors[2];rooms.CctvCameras=set;
            EditorUtility.SetDirty(rooms);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CCTV-POSES] Bound three authored view anchors; legacy poses preserved.");
        }
        public static void CheckWiring()
        {
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            for(int i=0;i<CctvRules.CameraCount;i++)
            {
                if(run==null || !run.TryGetCctvPose(i,out var eye,out var rotation) ||
                    Physics.CheckSphere(eye,0.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("CCTV pose missing, invalid or lens obstructed: "+i);
                var relative=Quaternion.Inverse(rotation)*(CctvWarningState.LampPosition(i)-eye);
                float height=Mathf.Tan(CctvRules.FieldOfView*Mathf.Deg2Rad/2)*relative.z;
                if(relative.z<=CctvRules.NearClip || relative.z>=CctvRules.FarClip || Mathf.Abs(relative.y)>=height || Mathf.Abs(relative.x)>=height*1.6f)
                    throw new InvalidOperationException("Keep the room warning lamp in its authored feed: "+i);
            }
            Debug.Log("[BPVP-CCTV-POSE-WIRING] PASS three poses, clear lenses and matching warning lamps in view.");
        }
    }
}
