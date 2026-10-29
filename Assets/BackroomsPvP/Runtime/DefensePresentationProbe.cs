using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool StepDefensePresentation()
        {
            if (command == null || !command.StartsWith("defview-",StringComparison.Ordinal)) return false;
            if (Local == null || Run == null || !Run.IsSpawned) return true;
            Local.SubmitTestInput(Vector2.zero,90);
            if (!acted)
            {
                acted=true;
                if (slot==0)
                {
                    if(command=="defview-invalid")
                    {
                        var prefab=Run.DefensePrefab;uint stamp=Run.Stamp,round=Run.Lobby.Round;
                        var epochs=new uint[4];for(int i=0;i<4;i++)epochs[i]=Player(i).RepositionEpoch;
                        try{Run.DefensePrefab=null;Require(!Run.TryStartPvpRound() && Run.Stamp==stamp && Run.Lobby.Round==round,"invalid view started round");}
                        finally{Run.DefensePrefab=prefab;}
                        for(int i=0;i<4;i++)Require(Player(i).RepositionEpoch==epochs[i],"invalid view partly reset players");
                    }
                    if (command=="defview-active") Require(Run.ActivateDefenseOnServer(),"activate view fixture");
                    if (command=="defview-broken") Require(Run.BreakDefenseOnServer(),"break view fixture");
                    if (command=="defview-repaired") Require(Run.RepairDefenseOnServer(Run.Defense.Epoch),"repair view fixture");
                }
            }
            if (Elapsed<1.2) return true;
            var root=GameObject.Find("Prototype electrical defense");
            Require(root!=null && root.transform.parent==Run.transform,"owned defense root missing");
            var targets=root.GetComponentsInChildren<DefenseTarget>(true);
            Require(targets.Length==2,"defense target count");
            foreach(var target in targets) Require(target.Run==Run,"defense target lost run binding");
            if(command=="defview-active" && !Run.Defense.Active(manager.ServerTime.Time)) return true;
            if(command=="defview-broken" && !Run.Defense.Broken) return true;
            if(command=="defview-repaired" && Run.Defense.Broken) return true;
            var lines=new List<string>();
            string V(Vector3 v)=>v.x.ToString("R",CultureInfo.InvariantCulture)+","+v.y.ToString("R",CultureInfo.InvariantCulture)+","+v.z.ToString("R",CultureInfo.InvariantCulture);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                string name=t==root.transform?"root":t.name;
                lines.Add(name+" pose="+V(t.localPosition)+" rot="+V(t.localEulerAngles)+" scale="+V(t.localScale)+" layer="+t.gameObject.layer);
                var box=t.GetComponent<BoxCollider>();
                if(box!=null) lines.Add(name+" box="+box.enabled+" trigger="+box.isTrigger+" center="+V(box.center)+" size="+V(box.size));
                var label=t.GetComponent<TextMesh>();
                if(label!=null) lines.Add(name+" text="+Regex.Replace(label.text,@"\d+","#").Replace("\n","|")+" font="+label.font.name+" char="+label.characterSize.ToString("R",CultureInfo.InvariantCulture)+" size="+label.fontSize+" anchor="+label.anchor+" align="+label.alignment+" color="+label.color);
                var renderer=t.GetComponent<Renderer>();
                if(renderer!=null)
                {
                    var colors=new MaterialPropertyBlock();renderer.GetPropertyBlock(colors);
                    Color color=colors.isEmpty?renderer.sharedMaterial.GetColor(renderer.sharedMaterial.HasProperty("_BaseColor")?"_BaseColor":"_Color"):colors.GetColor("_BaseColor");
                    lines.Add(name+" render="+renderer.enabled+" shader="+renderer.sharedMaterial.shader.name+" material="+renderer.sharedMaterial.name+" base="+color);
                }
            }
            lines.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(folder,command+"-"+slot+".snapshot"),lines);
            if(slot==0)
            {
                RenderDefense(root,command+"-switch",Run.Devices.DefenseSwitch.position+Vector3.forward*2,Quaternion.Euler(0,180,0));
                RenderDefense(root,command+"-fuse",Run.Devices.DefenseFuse.position+Vector3.forward*2,Quaternion.Euler(0,180,0));
                RenderDefense(root,command+"-zone",new Vector3(10,6,-2.5f),Quaternion.Euler(90,0,0));
            }
            Ack();return true;
        }
        private void RenderDefense(GameObject root,string name,Vector3 position,Quaternion rotation)
        {
            // Compare actual body geometry/color independently of ticking countdown glyphs.
            var text=FindObjectsByType<TextMesh>();var enabled=new bool[text.Length];
            var go=new GameObject("Temporary defense render camera");var camera=go.AddComponent<Camera>();camera.enabled=false;
            var target=new RenderTexture(128,128,24);var texture=new Texture2D(128,128,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                for(int i=0;i<text.Length;i++){var r=text[i].GetComponent<Renderer>();enabled[i]=r.enabled;r.enabled=false;}
                camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=45;
                camera.nearClipPlane=0.05f;camera.farClipPlane=50;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(0.08f,0.1f,0.13f);camera.targetTexture=target;
                camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,128,128),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),texture.EncodeToPNG());
            }
            finally
            {
                for(int i=0;i<text.Length;i++)if(text[i]!=null)text[i].GetComponent<Renderer>().enabled=enabled[i];
                camera.targetTexture=null;RenderTexture.active=previous;target.Release();Destroy(target);Destroy(texture);Destroy(go);
            }
        }
#endif
    }
}
