using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class RoomDeviceAssets
    {
        public static void Ensure()
        {
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(EditorApplication.isPlaying || run==null || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play to bind devices.");
            if(run.Devices!=null)
            { if(!run.HasDeviceLayout)throw new InvalidOperationException("Repair authored device anchors; they will not be replaced.");return; }
            if(run.GetComponentInChildren<RoomDeviceLayout>(true)!=null)
                throw new InvalidOperationException("Bind the existing device layout explicitly.");
            var root=new GameObject("World device anchors");root.transform.SetParent(run.transform,false);
            var layout=root.AddComponent<RoomDeviceLayout>();
            Transform Anchor(string name,Vector3 p,float yaw=0)
            { var node=new GameObject(name).transform;node.SetParent(root.transform,false);node.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));return node; }
            layout.CctvPose=Anchor("CCTV screen",new Vector3(-14.7f,1.45f,-1.5f),90);
            layout.CctvUse=Anchor("CCTV standing feet",new Vector3(-12.5f,0.1f,-1.5f));
            layout.DefenseSwitch=Anchor("Defense switch",new Vector3(-13.7f,1.55f,-4.75f));
            layout.DefenseFuse=Anchor("Defense fuse",new Vector3(3,1.55f,-4.75f));
            if(!layout.IsValid)throw new InvalidOperationException("Invalid default device layout.");
            run.Devices=layout;EditorUtility.SetDirty(run);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
