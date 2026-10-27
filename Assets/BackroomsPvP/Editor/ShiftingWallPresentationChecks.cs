using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class ShiftingWallPresentationChecks
    {
        [MenuItem("BackroomsPvP/Run Wall Presentation Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Wall view: "+label);}
            var prefab=AssetDatabase.LoadAssetAtPath<ShiftingWallPresentation>(ShiftingWallAssets.PrefabPath);
            Check(prefab!=null && prefab.HasBindings,"persistent prefab definition");
            Check(prefab.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length==0,"no independent network object");
            var owner=new GameObject("Wall view owner").AddComponent<RoomTestRun>();var other=new GameObject("Other wall owner").AddComponent<RoomTestRun>();
            var legacy=GameObject.CreatePrimitive(PrimitiveType.Cube);ShiftingWallPresentation view=null;
            try
            {
                view=UnityEngine.Object.Instantiate(prefab,owner.transform,false);
                Check(!view.Apply(0) && !view.Bind(null,null),"unbound/null owner denied");
                Check(view.Shape.sharedMesh==legacy.GetComponent<MeshFilter>().sharedMesh,"same original cube mesh");
                Check(view.Bind(owner,prefab.Surface.sharedMaterial) && view.IsBoundTo(owner),"explicit owner binding");
                Check(!view.Bind(other,null) && view.IsBoundTo(owner),"cannot steal another owner's view");
                var colors=new MaterialPropertyBlock();view.Surface.GetPropertyBlock(colors);
                Check(colors.GetColor("_BaseColor")==new Color(0.85f,0.43f,0.12f),"original per-instance orange");
                for(byte layout=0;layout<2;layout++)
                {
                    legacy.transform.position=ShiftingWallState.Position(layout);legacy.transform.localScale=ShiftingWallState.Size;
                    Check(view.Apply(layout),"valid layout applied");Physics.SyncTransforms();
                    Check(view.transform.position==legacy.transform.position && view.transform.rotation==legacy.transform.rotation &&
                        view.transform.localScale==legacy.transform.localScale,"exact original pose/scale");
                    Check(view.Solid.bounds==legacy.GetComponent<BoxCollider>().bounds,"exact original physical bounds");
                    var a=view.Surface;var b=legacy.GetComponent<Renderer>();
                    Check(a.shadowCastingMode==b.shadowCastingMode && a.receiveShadows==b.receiveShadows && a.lightProbeUsage==b.lightProbeUsage &&
                        a.reflectionProbeUsage==b.reflectionProbeUsage && a.renderingLayerMask==b.renderingLayerMask,"original rendering flags");
                }
                var before=view.transform.position;Check(!view.Apply(2) && view.transform.position==before,"invalid layout leaves pose");
                var solid=view.Solid;view.Solid=null;Check(!view.HasBindings && !view.Apply(0),"missing collision reference denied");view.Solid=solid;
                solid.isTrigger=true;Check(!view.HasBindings,"trigger rejected");solid.isTrigger=false;
                solid.size=Vector3.one*0.5f;Check(!view.HasBindings,"mismatched collision size rejected");solid.size=Vector3.one;
                solid.enabled=false;Check(!view.HasBindings,"disabled collider rejected");solid.enabled=true;
                var surface=view.Surface;view.Surface=legacy.GetComponent<Renderer>();Check(!view.HasBindings,"foreign surface rejected");view.Surface=surface;
                var shape=view.Shape;view.Shape=null;Check(!view.HasBindings,"missing mesh rejected");view.Shape=shape;
                view.transform.localScale=Vector3.one;Check(!view.HasBindings,"changed wall dimensions rejected");view.transform.localScale=ShiftingWallState.Size;
                owner.transform.localScale=new Vector3(2,1,1);Check(!view.IsBoundTo(owner),"scaled owner cannot disagree with fixed sweep");owner.transform.localScale=Vector3.one;
                view.enabled=false;Check(!view.HasBindings,"disabled presenter rejected");view.enabled=true;
                Check(view.Apply(0) && view.IsBoundTo(owner),"restored bindings");
                view.Release();view.Release();Physics.SyncTransforms();
                Check(!view.gameObject.activeSelf && !view.IsBoundTo(owner) && view.Solid.bounds.size==Vector3.zero,"release deactivates collision and owner");
            }
            finally
            {
                if(view!=null)UnityEngine.Object.DestroyImmediate(view.gameObject);
                UnityEngine.Object.DestroyImmediate(owner.gameObject);UnityEngine.Object.DestroyImmediate(other.gameObject);UnityEngine.Object.DestroyImmediate(legacy);
            }
            var boundRun=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            Check(boundRun!=null && boundRun.WallPrefab==prefab,"saved run prefab wiring");
            ShiftingWallAssets.Ensure();Check(boundRun.WallPrefab==prefab,"repeated setup preserves existing prefab");
            Debug.Log("[BPVP-WALL-VIEW-CHECKS] PASS checks="+checks+"; exact legacy mesh/collision/render model, owner, invalid definitions and release.");
        }
    }
}
