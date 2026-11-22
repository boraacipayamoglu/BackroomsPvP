using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class DefenseZoneChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Defense Zone Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Defense zone: "+label);}
            var root=new GameObject("Temporary defense zone checks");var area=root.AddComponent<DefenseZoneVolume>();
            try
            {
                Check(area.IsValid,"default definition");
                foreach(var point in new[]{new Vector3(7.5f,-0.15f,-4.5f),new Vector3(12.5f,0.5f,-0.5f),new Vector3(10,0.1f,-3)})
                    Check(area.ContainsFeet(point),"inclusive legacy edge/interior");
                foreach(var point in new[]{new Vector3(7.49f,0,-3),new Vector3(12.51f,0,-3),new Vector3(10,0,-4.51f),
                    new Vector3(10,0,-0.49f),new Vector3(10,-0.16f,-3),new Vector3(10,0.51f,-3),
                    new Vector3(float.NaN,0,-3),new Vector3(10,float.PositiveInfinity,-3)})Check(!area.ContainsFeet(point),"outside/nonfinite feet");
                // Characterize the original rule independently, including every exact face and just outside it.
                foreach(float x in new[]{7.49f,7.5f,10,12.5f,12.51f})
                    foreach(float y in new[]{-0.16f,-0.15f,0,0.5f,0.51f})
                        foreach(float z in new[]{-4.51f,-4.5f,-3,-0.5f,-0.49f})
                            Check(area.ContainsFeet(new Vector3(x,y,z))==(x>=7.5f && x<=12.5f && y>=-0.15f && y<=0.5f && z>=-4.5f && z<=-0.5f),"legacy grid equivalence");
                var min=area.LocalMin;var max=area.LocalMax;
                foreach(var invalid in new[]{new Vector3(float.NaN,0,0),new Vector3(0,float.PositiveInfinity,0),max,max+Vector3.one})
                {area.LocalMin=invalid;Check(!area.IsValid && !area.ContainsFeet(new Vector3(10,0,-3)),"malformed bounds rejected");}
                area.LocalMin=min;area.LocalMax=min;Check(!area.IsValid,"empty bounds");area.LocalMax=max;
                root.SetActive(false);Check(area.IsValid && area.ContainsFeet(new Vector3(10,0,-3)),"neutral hidden definition still valid");
                root.SetActive(true);area.enabled=false;Check(!area.IsValid,"disabled definition invalid");area.enabled=true;
                root.transform.position=Vector3.forward;
                Check(area.ContainsFeet(new Vector3(10,0,0)) && !area.ContainsFeet(new Vector3(10,0,-4)),"translated volume leaves old coordinates");
                root.transform.SetPositionAndRotation(new Vector3(4,2,8),Quaternion.Euler(0,90,0));root.transform.localScale=new Vector3(2,1,3);
                Check(area.ContainsFeet(root.transform.TransformPoint(new Vector3(10,0.1f,-3))),"rotated scaled interior");
                Check(!area.ContainsFeet(root.transform.TransformPoint(new Vector3(10,0.6f,-3))),"rotated scaled exterior");
                root.transform.localScale=new Vector3(-2,1,3);Check(area.ContainsFeet(root.transform.TransformPoint(new Vector3(10,0.1f,-3))),"mirrored interior");
                root.transform.localScale=new Vector3(0,1,1);Check(!area.IsValid,"singular frame rejected");root.transform.localScale=Vector3.one;
                root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var marker=new GameObject("Temporary marker");marker.transform.SetParent(root.transform,false);
                marker.transform.localPosition=new Vector3(10,0.015f,-2.5f);marker.transform.localScale=new Vector3(5,0.02f,4);
                Check(area.MatchesMarker(marker.transform),"marker footprint matches volume");
                marker.transform.localPosition+=Vector3.right;Check(!area.MatchesMarker(marker.transform),"detached footprint rejected");marker.transform.localPosition-=Vector3.right;
                marker.transform.localScale+=Vector3.forward;Check(!area.MatchesMarker(marker.transform),"wrong marker size rejected");marker.transform.localScale-=Vector3.forward;
                marker.transform.localRotation=Quaternion.Euler(0,10,0);Check(!area.MatchesMarker(marker.transform),"rotated local marker rejected");
                marker.transform.localRotation=Quaternion.identity;
                root.transform.position=Vector3.forward;Check(area.MatchesMarker(marker.transform),"whole-root placement preserves footprint");
                var prefab=AssetDatabase.LoadAssetAtPath<DefensePresentation>(DefensePresentationAssets.PrefabPath);
                var view=UnityEngine.Object.Instantiate(prefab);
                try
                {
                    var ownArea=view.Area;view.Area=area;Check(!view.HasBindings,"foreign volume rejected");view.Area=ownArea;
                    view.Area.enabled=false;Check(!view.HasBindings,"disabled bound volume invalidates view");view.Area.enabled=true;
                    view.Zone.transform.localPosition+=Vector3.right;Check(!view.HasBindings,"mismatched marker invalidates view");
                }
                finally{UnityEngine.Object.DestroyImmediate(view.gameObject);}
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("[BPVP-DEFENSE-ZONE-CHECKS] PASS checks="+checks+"; legacy boundary/grid, invalid/hidden data, translated/rotated/scaled frames, marker and owner binding.");
        }
    }
}
