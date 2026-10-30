using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class PvpEntryAssets
    {
        public static void Ensure()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath || rooms==null)
                throw new InvalidOperationException("Open the saved room scene outside Play before binding PvP entries.");
            if(rooms.PvpEntries!=null)
            {if(!rooms.PvpEntries.IsValid)throw new InvalidOperationException("Repair the authored PvP entry set; it will not be replaced.");return;}
            if(rooms.GetComponentInChildren<PvpEntrySet>(true)!=null)
                throw new InvalidOperationException("Bind the existing PvP entry set explicitly; do not create a duplicate.");
            if(rooms.Level==null || rooms.Level.Facility==null || !rooms.Level.Facility.HasBindings ||
                rooms.VoiceBounds.transform.localToWorldMatrix!=Matrix4x4.identity ||
                rooms.VoiceBounds.LocalMin!=new Vector3(-45,-1,-5) || rooms.VoiceBounds.LocalMax!=new Vector3(45,4,85))
                throw new InvalidOperationException("Custom facility: author PvP entry feet explicitly.");
            var root=new GameObject("PvP role entry feet");root.transform.SetParent(rooms.transform,false);
            var set=root.AddComponent<PvpEntrySet>();set.Owner=rooms;rooms.PvpEntries=set;
            Transform Foot(string name,Vector3 point)
            {var t=new GameObject(name).transform;t.SetParent(root.transform,false);t.position=point;return t;}
            set.Survivor0=Foot("Survivor entrance 0",new Vector3(-12,0.1f,-2));
            set.Survivor1=Foot("Survivor entrance 1",new Vector3(-9,0.1f,-2));
            set.Survivor2=Foot("Survivor entrance 2",new Vector3(-12,0.1f,2));
            set.Monster=Foot("Monster Loading entry",new Vector3(40,0.1f,20));
            if(!set.IsValid)throw new InvalidOperationException("New PvP entry data is invalid.");
            EditorUtility.SetDirty(rooms);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-PVP-ENTRY] Authored entrance survivor cluster and separate Loading monster point; admission slots unchanged.");
        }
    }
}
