using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class SecurityMapChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Security Map Checks")]
        public static void Run()
        {
            int count=0;void Check(bool ok,string label){count++;if(!ok)throw new InvalidOperationException("Security map: "+label);}
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var map=rooms!=null && rooms.Level!=null && rooms.Level.Facility!=null?rooms.Level.Facility.SecurityMap:null;
            Check(map!=null && map.HasBindings,"saved explicit ownership and all diagram/label bindings");
            Check(map.GeometryFingerprint==SecurityMapAssets.Fingerprint(run),"map corresponds to current saved fixed geometry");
            Check(map.GetComponentsInChildren<Collider>(true).Length==0,"board/signs do not obstruct players or interactions");
            Check(map.Face.sharedMaterial.shader.name=="Universal Render Pipeline/Unlit","readable unlit diagram");
            Check(Vector3.Distance(map.transform.position,new Vector3(-27.2f,1.5f,35.265f))<0.001f &&
                Quaternion.Angle(map.transform.rotation,Quaternion.Euler(0,180,0))<0.01f,"inside Security south wall");
            var stand=new Vector3(-27.2f,0.1f,39);
            Physics.SyncTransforms();
            Check(!Physics.CheckCapsule(stand+Vector3.up*0.35f,stand+Vector3.up*1.65f,0.35f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"map reading space clear");
            Check(!Physics.Linecast(stand+Vector3.up*1.55f,map.transform.position,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"unblocked reading sightline");
            Check(Vector3.Distance(stand,run.CctvStationUsePosition)>2,"separate from CCTV operator feet");
            var eye=new Vector3(-27.2f,1.6f,39.2f);var normal=-map.transform.forward;
            float eyeDepth=Vector3.Dot(eye-map.transform.position,normal);
            for(int i=0;i<CctvRules.CameraCount;i++)
            {
                bool valid=rooms.TryGetCctvSignal(i,out var signal),overlap=false;
                float depth=Vector3.Dot(signal-map.transform.position,normal);
                if(valid && depth>-0.21f && depth<eyeDepth+0.21f)
                {
                    var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=-min;
                    for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    {
                        var corner=signal+new Vector3(x,y,z)*0.21f;var ray=corner-eye;float denominator=Vector3.Dot(ray,normal);
                        if(denominator>=-0.0001f)continue;
                        var projected=map.transform.InverseTransformPoint(eye+ray*(-eyeDepth/denominator));
                        min=Vector2.Min(min,new Vector2(projected.x,projected.y));max=Vector2.Max(max,new Vector2(projected.x,projected.y));
                    }
                    overlap=max.x>=-1.875f && min.x<=1.875f && max.y>=-1.325f && min.y<=1.325f;
                }
                Check(valid && !overlap,"warning bulb clears the whole map reading view "+i);
            }
            for(int i=0;i<map.Markers.Length;i++)
            {
                Check(Vector3.Distance(map.Markers[i].transform.localPosition,SecurityMapAssets.OnBoard(SecurityMapAssets.Positions[i])+Vector3.back*0.015f)<0.001f,"static marker projection "+i);
                Check(map.Legend.text.Contains((map.Owner.IsLabyrinth?SecurityMapAssets.LabyrinthNames:SecurityMapAssets.Names)[i]),"named public destination "+i);
            }
            Check(map.Note.text.Contains("NO PLAYER TRACKING") && map.Note.text.Contains("CHANGEABLE PASSAGE"),"static/variable limitation visible");
            Check(map.Legend.text.Contains("YOU ARE HERE") && map.Markers[1].text=="2","fixed Security marker");
            void Framed(TextMesh label,Vector2 min,Vector2 max)
            {
                var bounds=label.GetComponent<Renderer>().bounds;bool fits=bounds.size.sqrMagnitude>0;
                var actualMin=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var actualMax=-actualMin;
                for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++)
                {
                    var corner=map.transform.InverseTransformPoint(new Vector3(x==0?bounds.min.x:bounds.max.x,
                        y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z));
                    fits &= corner.x>=min.x && corner.x<=max.x && corner.y>=min.y && corner.y<=max.y;
                    actualMin=Vector2.Min(actualMin,new Vector2(corner.x,corner.y));actualMax=Vector2.Max(actualMax,new Vector2(corner.x,corner.y));
                }
                Check(fits,"label stays in its board region: "+label.name+" actual="+actualMin+".."+actualMax+" expected="+min+".."+max);
            }
            Framed(map.Title,new Vector2(-1.83f,1.11f),new Vector2(1.83f,1.32f));
            Framed(map.Legend,new Vector2(0.51f,-1.1f),new Vector2(1.83f,1.1f));
            Framed(map.Note,new Vector2(-1.83f,-1.32f),new Vector2(1.83f,-1.11f));
            foreach(var label in map.Markers)Framed(label,new Vector2(-1.80f,-1.11f),new Vector2(0.48f,1.11f));
            var signOwner=map.Owner.IsLabyrinth ? map.Owner.transform.Find(LevelPresentationAssets.RootName) : null;
            if(signOwner==null)signOwner=map.Owner.transform; // Earlier authored layouts keep their direct sign ownership.
            foreach(string name in map.Owner.IsLabyrinth?new[]{"SECTOR A","SECTOR B","SECTOR C"}:new[]{"RECEIVING landmark","SECURITY / CCTV landmark","HOLDING landmark","RECORDS / SYMBOLS landmark",
                "RELAY / TRANSLATOR landmark","CONTROL / CODE landmark","LOADING landmark","West junction directions","East junction directions","Relay junction directions"})
                Check(map.Owner.GetComponentsInChildren<TextMesh>(true).Any(label=>label.transform.parent==signOwner && label.name==name),"retained world sign "+name);
            var original=map.Owner.SecurityMap;map.Owner.SecurityMap=null;Check(!map.HasBindings,"missing owner backlink");map.Owner.SecurityMap=original;
            var marker=map.Markers[10];map.Markers[10]=map.Markers[0];Check(!map.HasBindings,"duplicate marker rejected");map.Markers[10]=marker;
            Check(map.HasBindings,"restored map binding");
            Debug.Log("[BPVP-SECURITY-MAP-CHECKS] PASS checks="+count+"; fixed-geometry fingerprint, public legend/markers, clear reading space and retained signs. Human readability remains separate.");
        }
        public static void AuthorAndPreview()
        {
            RoomPrototypeBuilder.OpenScene();PvpEntryChecks.Run();
            var map=UnityEngine.Object.FindAnyObjectByType<RoomLayout>().Level.Facility.SecurityMap;
            var root=new GameObject("Temporary Security map preview");var camera=root.AddComponent<Camera>();
            var target=RenderTexture.GetTemporary(2000,1300,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;Texture2D image=null;
            try
            {
                camera.transform.position=new Vector3(-27.2f,1.6f,39.2f);camera.transform.LookAt(map.transform.position);
                camera.fieldOfView=45;camera.nearClipPlane=0.05f;camera.farClipPlane=12;camera.targetTexture=target;
                camera.cullingMask=~(1<<CctvRules.HiddenLayer);camera.Render();RenderTexture.active=target;
                image=new Texture2D(2000,1300,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2000,1300),0,0);image.Apply();
                string path=Path.Combine(LocalPvpClients.Root,"TestResults/EntryMap45/SecurityMap.png");Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path,image.EncodeToPNG());Debug.Log("[BPVP-SECURITY-MAP] Preview "+path);
            }
            finally{RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);if(image!=null)UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(root);}
            Run();
        }
    }
}
