using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class FloorCommunicationAssets
    {
        public const string AssetPath="Assets/BackroomsPvP/Settings/ThreeRoomCommunication.asset";
        internal const string DefaultJson="{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3}],\"radioLinks\":[{\"first\":1,\"second\":1},{\"first\":2,\"second\":2},{\"first\":3,\"second\":3}]}";
        internal static bool CanCreateAtPath(string path)
        {
            string full=Path.Combine(LocalPvpClients.Root,path);
            return !File.Exists(full) && !Directory.Exists(full) && AssetDatabase.LoadMainAssetAtPath(path)==null;
        }
        public static void Migrate()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);Ensure();FloorCommunicationAssetChecks.Run();CheckWiring();
        }
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding communication data.");
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(rooms==null)throw new InvalidOperationException("Room layout missing.");
            if(rooms.Communication!=null)
            {
                if(!EditorUtility.IsPersistent(rooms.Communication) || !rooms.HasValidCommunication)
                    throw new InvalidOperationException("Repair the saved communication asset. Existing authored data will not be replaced; current spatial/wire support requires the current three-sector, same-sector-only radio definition.");
                return;
            }
            var asset=AssetDatabase.LoadAssetAtPath<FloorCommunicationAsset>(AssetPath);
            if(asset==null)
            {
                if(!CanCreateAtPath(AssetPath))
                    throw new InvalidOperationException("Communication asset path is occupied or unreadable. Repair it explicitly; existing data will not be overwritten.");
                if(!AssetDatabase.IsValidFolder("Assets/BackroomsPvP/Settings"))
                    AssetDatabase.CreateFolder("Assets/BackroomsPvP","Settings");
                asset=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
                JsonUtility.FromJsonOverwrite(DefaultJson,asset);asset.OnAfterDeserialize();
                AssetDatabase.CreateAsset(asset,AssetPath);AssetDatabase.SaveAssets();
            }
            if(!asset.TryGetPrototypeDefinition(out _))
                throw new InvalidOperationException("Repair the existing prototype communication asset; it will not be overwritten.");
            rooms.Communication=asset;EditorUtility.SetDirty(rooms);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-COMM-ASSET] Saved explicit communication reference; no geometry changed.");
        }
        public static void CheckWiring()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(rooms==null || !rooms.HasValidCommunication || !EditorUtility.IsPersistent(rooms.Communication))
                throw new InvalidOperationException("Expected one saved explicitly bound communication asset.");
            var saved=rooms.Communication;var snapshot=saved.TryGetDefinition(out var definition,out _)?definition:null;
            Ensure();
            if(rooms.Communication!=saved || !saved.TryGetDefinition(out var after,out _) || !ReferenceEquals(snapshot,after))
                throw new InvalidOperationException("Repeated setup replaced the communication reference or immutable snapshot.");
            var invalid=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
            try
            {
                rooms.Communication=invalid;bool rejected=false;
                try { Ensure(); }catch(InvalidOperationException){rejected=true;}
                if(!rejected || rooms.Communication!=invalid)throw new InvalidOperationException("Setup replaced malformed authored data.");
            }
            finally { rooms.Communication=saved;UnityEngine.Object.DestroyImmediate(invalid); }
            Debug.Log("[BPVP-COMM-ASSET] Repeated setup preserved saved data and rejected invalid authoring without replacement.");
        }
    }
}
