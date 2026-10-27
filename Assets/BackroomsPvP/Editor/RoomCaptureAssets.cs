using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class RoomCaptureAssets
    {
        public static void Migrate()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);Ensure();CheckWiring();CaptureBindingChecks.Run();
        }
        public static Vector3 LegacyFeet(int index)=>index>=0 && index<3?new Vector3(-13+index*3,0.1f,3.7f):
            throw new ArgumentOutOfRangeException(nameof(index));
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding capture positions.");
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(rooms==null)throw new InvalidOperationException("Room layout missing.");
            if(rooms.Captures!=null)
            {
                if(!rooms.TryGetHoldingPosition(0,out _))throw new InvalidOperationException("Repair existing capture anchors; they will not be overwritten.");
                return;
            }
            if(rooms.GetComponentInChildren<RoomCaptureSet>(true)!=null)
                throw new InvalidOperationException("Bind the existing capture set explicitly; do not create a duplicate.");
            var floor=GameObject.Find("Room 1 floor");
            if(floor==null || Vector3.Distance(floor.transform.position,new Vector3(-10,-0.25f,0))>0.001f ||
                Vector3.Distance(floor.transform.lossyScale,new Vector3(10,0.5f,10))>0.001f ||
                Quaternion.Angle(floor.transform.rotation,Quaternion.identity)>0.01f)
                throw new InvalidOperationException("Custom room geometry: author and bind three capture foot anchors explicitly.");
            var root=new GameObject("Capture foot anchors");root.transform.SetParent(rooms.transform,false);
            var set=root.AddComponent<RoomCaptureSet>();var anchors=new Transform[3];
            for(int i=0;i<3;i++)
            {
                anchors[i]=new GameObject("Survivor "+(i+1)).transform;anchors[i].SetParent(root.transform,false);
                anchors[i].position=LegacyFeet(i);
            }
            set.First=anchors[0];set.Second=anchors[1];set.Third=anchors[2];rooms.Captures=set;
            EditorUtility.SetDirty(rooms);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CAPTURE-BINDING] Bound three foot anchors; original feet and fixed heading preserved.");
        }
        public static void CheckWiring()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(rooms==null || !rooms.TryGetHoldingPosition(0,out _))throw new InvalidOperationException("Capture binding missing/invalid.");
            Physics.SyncTransforms();
            for(int i=0;i<3;i++)
            {
                rooms.TryGetHoldingPosition(i,out var feet);
                if(Physics.CheckCapsule(feet+Vector3.up*0.35f,feet+Vector3.up*1.65f,0.35f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))throw new InvalidOperationException("Capture capsule blocked: "+i);
                if(!Physics.Raycast(feet+Vector3.up*0.1f,Vector3.down,out var hit,0.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                    hit.normal.y<0.95f)throw new InvalidOperationException("Capture foot support missing: "+i);
            }
            Debug.Log("[BPVP-CAPTURE-BINDING] Three capture capsules/supports valid.");
        }
    }
}
