using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class DefensePresentationAssets
    {
        public const string PrefabPath="Assets/BackroomsPvP/Prefabs/DefensePresentation.prefab";
        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode to bind defense presentation.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(run==null || run.Panel==null || run.Panel.Label==null || run.Panel.Indicator==null)
                throw new InvalidOperationException("Defense presentation requires the existing run/panel style.");
            if(run.DefensePrefab!=null)
            {
                if(!EditorUtility.IsPersistent(run.DefensePrefab))
                    throw new InvalidOperationException("Repair existing defense prefab data; it will not be overwritten.");
                EnsureArea(run.DefensePrefab);
                if(!run.DefensePrefab.HasBindings)throw new InvalidOperationException("Repair the existing defense binding/zone/marker; it will not be overwritten.");
                return;
            }
            var prefab=AssetDatabase.LoadAssetAtPath<DefensePresentation>(PrefabPath);
            if(prefab==null && AssetDatabase.LoadMainAssetAtPath(PrefabPath)!=null)
                throw new InvalidOperationException("Existing defense asset has no valid presentation component; preserve it and repair the binding.");
            if(prefab==null)
            {
                var root=new GameObject("Prototype electrical defense");
                try
                {
                    var view=root.AddComponent<DefensePresentation>();
                    view.Area=root.AddComponent<DefenseZoneVolume>();
                    Renderer Target(string name,Vector3 position,DefenseTargetKind kind,out DefenseTarget target,out TextMesh label)
                    {
                        var body=GameObject.CreatePrimitive(PrimitiveType.Cube);body.name=name;body.transform.SetParent(root.transform,false);
                        body.transform.position=position;body.transform.localScale=new Vector3(1.3f,1.1f,0.2f);
                        target=body.AddComponent<DefenseTarget>();target.Kind=kind;
                        var renderer=body.GetComponent<Renderer>();renderer.sharedMaterial=run.Panel.Indicator.sharedMaterial;
                        label=UnityEngine.Object.Instantiate(run.Panel.Label,root.transform);
                        label.name=name+" label";label.transform.position=position+Vector3.forward*0.13f;
                        label.transform.rotation=Quaternion.Euler(0,180,0);label.characterSize=0.025f;
                        return renderer;
                    }
                    view.SwitchBody=Target("Room 1 slow-zone switch",new Vector3(-13.7f,1.55f,-4.75f),DefenseTargetKind.Switch,out view.SwitchTarget,out view.SwitchText);
                    view.FuseBody=Target("Room 2 defense fuse",new Vector3(3,1.55f,-4.75f),DefenseTargetKind.Fuse,out view.FuseTarget,out view.FuseText);
                    var zone=GameObject.CreatePrimitive(PrimitiveType.Cube);zone.name="Room 3 slow zone (no collision)";
                    zone.transform.SetParent(root.transform,false);zone.transform.position=new Vector3(10,0.015f,-2.5f);
                    zone.transform.localScale=new Vector3(5,0.02f,4);zone.GetComponent<Collider>().enabled=false;
                    view.Zone=zone.GetComponent<Renderer>();view.Zone.sharedMaterial=run.Panel.Indicator.sharedMaterial;
                    var saved=PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
                    prefab=saved.GetComponent<DefensePresentation>();
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
            }
            EnsureArea(prefab);
            if(!prefab.HasBindings)throw new InvalidOperationException("Defense prefab binding/zone invalid.");
            run.DefensePrefab=prefab;EditorUtility.SetDirty(run);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-DEFENSE-VIEW] Bound authored prefab; legacy geometry/style preserved.");
        }
        private static void EnsureArea(DefensePresentation prefab)
        {
            if(prefab.Area!=null)return;
            // Only migrate the previously shipped fixed-frame asset; never infer bounds for unknown/custom content.
            if(!prefab.HasVisualBindings || prefab.GetComponentsInChildren<DefenseZoneVolume>(true).Length!=0 ||
                Vector3.Distance(prefab.transform.position,Vector3.zero)>0.0001f ||
                Quaternion.Angle(prefab.transform.rotation,Quaternion.identity)>0.001f ||
                Vector3.Distance(prefab.transform.lossyScale,Vector3.one)>0.0001f)
                throw new InvalidOperationException("Missing defense area on custom/invalid content; bind an authored volume explicitly.");
            string path=AssetDatabase.GetAssetPath(prefab);var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view=root.GetComponent<DefensePresentation>();view.Area=root.AddComponent<DefenseZoneVolume>();
                if(!view.HasBindings)throw new InvalidOperationException("Legacy marker does not match default defense bounds; preserve and repair it.");
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-DEFENSE-ZONE] Added authored bounds to existing prefab; geometry preserved.");
        }
    }
}
