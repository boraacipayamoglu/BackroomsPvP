using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class FloorContentAssets
    {
        public const string AssetPath="Assets/BackroomsPvP/Settings/FacilityContent.asset";
        public const string DefaultJson="{\"floorId\":\"room-greybox\",\"layoutId\":\"base\"}";
        public static void Ensure()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath || rooms==null)
                throw new InvalidOperationException("Open the saved room scene outside Play before binding content identity.");
            if(rooms.Content!=null)
            {
                if(!EditorUtility.IsPersistent(rooms.Content) || !rooms.TryGetContentIdentity(out _))
                    throw new InvalidOperationException("Repair the saved floor/layout identity; existing authoring is preserved.");
                return;
            }
            var asset=AssetDatabase.LoadAssetAtPath<FloorContentAsset>(AssetPath);
            if(asset==null)
            {
                if(File.Exists(AssetPath) || File.Exists(AssetPath+".meta"))
                    throw new InvalidOperationException("Existing content identity asset needs explicit repair.");
                if(rooms.Level==null || rooms.Level.Facility==null || !rooms.Level.Facility.HasBindings || rooms.PvpEntries==null ||
                    !rooms.PvpEntries.IsValid || rooms.Level.Facility.SecurityMap==null || !rooms.Level.Facility.SecurityMap.HasBindings)
                    throw new InvalidOperationException("Custom/unprepared level: author its floor/layout identity explicitly.");
                asset=ScriptableObject.CreateInstance<FloorContentAsset>();JsonUtility.FromJsonOverwrite(DefaultJson,asset);asset.OnAfterDeserialize();
                AssetDatabase.CreateAsset(asset,AssetPath);
            }
            if(!asset.TryGetCurrentIdentity(out _))throw new InvalidOperationException("Saved content identity is malformed or unsupported; it will not be replaced.");
            rooms.Content=asset;EditorUtility.SetDirty(rooms);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-CONTENT] Bound current room-greybox/base identity; original result tag retained.");
        }
        public static void Migrate()
        {
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            FloorContentChecks.Run();
        }
    }
}
