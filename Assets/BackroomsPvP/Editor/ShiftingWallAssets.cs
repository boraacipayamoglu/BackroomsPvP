using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class ShiftingWallAssets
    {
        public const string PrefabPath="Assets/BackroomsPvP/Prefabs/ShiftingWallPresentation.prefab";
        public static void Migrate()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);Ensure();ShiftingWallPresentationChecks.Run();ShiftingWallChecks.Run();
        }
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding the wall prefab.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(run==null || run.gameObject.scene!=SceneManager.GetActiveScene() || run.Panel==null || run.Panel.Indicator==null)
                throw new InvalidOperationException("Wall presentation requires the active room run/panel style.");
            if(run.WallPrefab!=null)
            {
                if(!EditorUtility.IsPersistent(run.WallPrefab) || !run.WallPrefab.HasBindings)
                    throw new InvalidOperationException("Repair the existing wall prefab; authored data will not be overwritten.");
                return;
            }
            var prefab=AssetDatabase.LoadAssetAtPath<ShiftingWallPresentation>(PrefabPath);
            if(prefab==null && AssetDatabase.LoadMainAssetAtPath(PrefabPath)!=null)
                throw new InvalidOperationException("Existing wall asset has no presenter; repair it explicitly.");
            if(prefab==null)
            {
                var root=GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    root.name="Shifting wall Room 1-2";root.transform.position=ShiftingWallState.Position(0);root.transform.localScale=ShiftingWallState.Size;
                    var view=root.AddComponent<ShiftingWallPresentation>();view.Surface=root.GetComponent<Renderer>();
                    view.Shape=root.GetComponent<MeshFilter>();view.Solid=root.GetComponent<BoxCollider>();view.Surface.sharedMaterial=run.Panel.Indicator.sharedMaterial;
                    prefab=PrefabUtility.SaveAsPrefabAsset(root,PrefabPath).GetComponent<ShiftingWallPresentation>();
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            if(!prefab.HasBindings)throw new InvalidOperationException("Wall prefab geometry/bindings invalid.");
            run.WallPrefab=prefab;EditorUtility.SetDirty(run);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-WALL-VIEW] Saved current cube mesh/collider as a bound prefab; pose and occupancy rules preserved.");
        }
    }
}
