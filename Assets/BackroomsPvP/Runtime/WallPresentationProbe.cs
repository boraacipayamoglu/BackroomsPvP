using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private ShiftingWallPresentation savedWallPrefab;
        private ShiftingWallState viewWallBefore;
        private bool StepWallPresentation()
        {
            if(!command.StartsWith("wv-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            Local.SubmitTestInput(Vector2.zero,90);
            if(!acted)
            {
                acted=true;
                if(command=="wv-invalidate"){savedWallPrefab=Run.WallPrefab;viewWallBefore=Run.Wall;Run.WallPrefab=null;}
                if(command=="wv-restore")Run.WallPrefab=savedWallPrefab;
                if(command=="wv-denied")Require(!Run.TryShiftWall(),"invalid wall view accepted shift");
                if(command=="wv-invalid-reset" && slot==0)
                {
                    var prefab=Run.WallPrefab;var lobby=Run.Lobby;uint stamp=Run.Stamp;int puzzle=Run.Terminal.PuzzleId;
                    var lives=new SurvivorState[4];var epochs=new uint[4];var positions=new Vector3[4];
                    for(int i=0;i<4;i++){lives[i]=Player(i).Life;epochs[i]=Player(i).RepositionEpoch;positions[i]=Player(i).transform.position;}
                    try
                    {
                        Run.WallPrefab=null;Require(!Run.StartTestPvpRound(0),"missing wall prefab started round");
                        Require(Run.Lobby.Equals(lobby) && Run.Stamp==stamp && Run.Terminal.PuzzleId==puzzle,"invalid wall reset changed round/puzzle");
                        for(int i=0;i<4;i++)Require(Player(i).Life.Equals(lives[i]) && Player(i).RepositionEpoch==epochs[i] &&
                            Player(i).transform.position==positions[i],"invalid wall reset mutated player");
                    }
                    finally{Run.WallPrefab=prefab;}
                }
            }
            if(Elapsed<0.8)return true;
            if(command=="wv-invalidate" || command=="wv-denied")
            { Require(!Run.HasWallPresentation && Run.Wall.Equals(viewWallBefore),"invalid view changed wall state");Ack();return true; }
            Require(Run.HasWallPresentation,"owned wall view unavailable");
            var views=Run.GetComponentsInChildren<ShiftingWallPresentation>();
            Require(views.Length==1 && views[0].IsBoundTo(Run),"duplicate or foreign wall presenter");
            var view=views[0];var colors=new MaterialPropertyBlock();view.Surface.GetPropertyBlock(colors);
            Require(view.Surface.sharedMaterial==Run.Panel.Indicator.sharedMaterial && colors.GetColor("_BaseColor")==new Color(0.85f,0.43f,0.12f),"current panel material/orange changed");
            Require(view.transform.position==ShiftingWallState.Position(Run.Wall.Layout) && view.transform.localScale==ShiftingWallState.Size &&
                view.Solid.enabled && !view.Solid.isTrigger,"wall pose/collision differs");
            if(command=="wv-pending")Require(Run.Wall.Pending && Run.Wall.Layout==0,"occupied queue changed pose");
            if(command=="wv-check-a" || command=="wv-check-b")
            {
                Require(Run.Wall.Layout==(command=="wv-check-a"?0:1),"expected layout");
                if(slot==0 && !sampled){sampled=true;RenderWallModel(view);}
            }
            Ack();return true;
        }
        private void RenderWallModel(ShiftingWallPresentation view)
        {
            var legacy=GameObject.CreatePrimitive(PrimitiveType.Cube);legacy.name="Temporary original wall render control";
            legacy.GetComponent<Collider>().enabled=false;
            legacy.transform.position=ShiftingWallState.Position(Run.Wall.Layout);legacy.transform.localScale=ShiftingWallState.Size;
            var original=legacy.GetComponent<Renderer>();original.sharedMaterial=Run.Panel.Indicator.sharedMaterial;
            var colors=new MaterialPropertyBlock();colors.SetColor("_BaseColor",new Color(0.85f,0.43f,0.12f));original.SetPropertyBlock(colors);
            original.enabled=false;
            var go=new GameObject("Temporary wall comparison camera");var camera=go.AddComponent<Camera>();camera.enabled=false;
            var target=new RenderTexture(128,128,24);var texture=new Texture2D(128,128,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;bool visible=view.Surface.enabled;
            try
            {
                camera.transform.SetPositionAndRotation(new Vector3(-8,1.25f,0),Quaternion.Euler(0,90,0));
                camera.orthographic=true;camera.orthographicSize=2;camera.nearClipPlane=0.1f;camera.farClipPlane=20;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=false;camera.targetTexture=target;
                // URP advances its blue-noise texture on every Camera.Render, even in one game frame.
                // Compare a complete cycle for each model, keeping the ordinary renderer/SSAO enabled.
                int cycle=WallRenderNoiseCycle(camera);
                int[] Capture(string suffix)
                {
                    var sum=new int[128*128*3];
                    for(int phase=0;phase<cycle;phase++)
                    {
                        camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,128,128),0,0);texture.Apply();
                        var pixels=texture.GetPixels32();
                        for(int i=0;i<pixels.Length;i++){sum[i*3]+=pixels[i].r;sum[i*3+1]+=pixels[i].g;sum[i*3+2]+=pixels[i].b;}
                    }
                    var averaged=new Color32[128*128];
                    for(int i=0;i<averaged.Length;i++)averaged[i]=new Color32((byte)Mathf.RoundToInt(sum[i*3]/(float)cycle),
                        (byte)Mathf.RoundToInt(sum[i*3+1]/(float)cycle),(byte)Mathf.RoundToInt(sum[i*3+2]/(float)cycle),255);
                    texture.SetPixels32(averaged);texture.Apply();
                    File.WriteAllBytes(Path.Combine(folder,sequence+"-wall-"+Run.Wall.Layout+"-"+suffix+".png"),texture.EncodeToPNG());
                    return sum;
                }
                var actual=Capture("prefab");view.Surface.enabled=false;original.enabled=true;var reference=Capture("original");
                original.enabled=false;var absent=Capture("without");int mismatch=0,positive=0;
                for(int i=0;i<actual.Length;i+=3)
                {
                    if(actual[i]!=reference[i] || actual[i+1]!=reference[i+1] || actual[i+2]!=reference[i+2])mismatch++;
                    if(actual[i]!=absent[i] || actual[i+1]!=absent[i+1] || actual[i+2]!=absent[i+2])positive++;
                }
                Require(mismatch==0 && positive>100,"wall render differs from original or invisible control");
                Debug.Log("[BPVP-WALL-VIEW-RENDER] PASS layout="+Run.Wall.Layout+" noiseCycle="+cycle+" originalMismatches="+mismatch+" visibleDifference="+positive);
            }
            finally
            {
                view.Surface.enabled=visible;legacy.SetActive(false);Destroy(legacy);camera.targetTexture=null;RenderTexture.active=previous;
                target.Release();Destroy(target);Destroy(texture);Destroy(go);
            }
        }
        private int WallRenderNoiseCycle(Camera camera)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            var renderer=camera.GetUniversalAdditionalCameraData().scriptableRenderer;
            var property=typeof(ScriptableRenderer).GetProperty("rendererFeatures",flags);
            Require(property!=null,"URP comparison fixture needs its checked renderer feature list");
            var features=(IEnumerable<ScriptableRendererFeature>)property.GetValue(renderer);
            foreach(var feature in features)
            {
                if(!(feature is ScreenSpaceAmbientOcclusion) || !feature.isActive)continue;
                var type=typeof(ScreenSpaceAmbientOcclusion);var settings=type.GetField("m_Settings",flags)?.GetValue(feature);
                Require(settings!=null,"URP comparison fixture needs checked SSAO settings");
                var method=settings.GetType().GetField("AOMethod",flags);
                Require(method!=null,"URP comparison fixture needs checked SSAO noise method");
                if(Convert.ToInt32(method.GetValue(settings))!=0)return 1;
                var textures=type.GetField("m_BlueNoise256Textures",flags)?.GetValue(feature) as Texture2D[];
                Require(textures!=null && textures.Length>0 && textures.Length<=16,"URP comparison fixture needs a finite blue-noise cycle");
                return textures.Length;
            }
            return 1;
        }
#endif
    }
}
