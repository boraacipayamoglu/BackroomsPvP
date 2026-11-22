using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class LevelBlockoutAssets
    {
        public static void Migrate()
        {
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            Ensure();
            LevelBlockoutChecks.Run();
        }

        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before authoring the level.");
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(rooms==null || run==null || run.Panel==null)throw new InvalidOperationException("Prepare existing game bindings first.");
            if(rooms.Level!=null)
            { if(!rooms.Level.HasBaseBindings)throw new InvalidOperationException("Repair authored level data; it will not be replaced.");return; }
            if(UnityEngine.Object.FindAnyObjectByType<PrototypeLevelLayout>()!=null)
                throw new InvalidOperationException("Bind the existing level root explicitly; do not duplicate it.");
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layer=tags.FindProperty("layers").GetArrayElementAtIndex(PrototypeLevelLayout.RoofLayer);
            if(!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue!="LevelCeiling")
                throw new InvalidOperationException("Ceiling layer is already assigned; preserve it and select another layer.");
            Material Mat(string name,Color color)=>LanPrototypeBuilder.MaterialAsset("Level_"+name,color);
            var partition=Mat("Partitions",new Color(0.57f,0.55f,0.35f));
            var trim=Mat("Trim",new Color(0.23f,0.25f,0.20f));
            var metal=Mat("ServiceMetal",new Color(0.28f,0.32f,0.29f));
            var ceiling=Mat("Ceiling",new Color(0.70f,0.69f,0.57f));
            var glow=Mat("Fluorescent",new Color(0.94f,0.94f,0.78f));
            var root=new GameObject("Prototype level - Records Relay Power");var level=root.AddComponent<PrototypeLevelLayout>();
            var geometry=new GameObject("Sightline and circulation geometry");geometry.transform.SetParent(root.transform,false);level.Geometry=geometry.transform;
            var roofs=new GameObject("Ceiling - overview cutaway");roofs.transform.SetParent(root.transform,false);level.Roof=roofs.transform;
            GameObject Box(string name,Vector3 p,Vector3 size,Material material,bool collision=true,Transform parent=null)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent!=null?parent:geometry.transform,false);
                go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
                go.GetComponent<Collider>().enabled=collision;return go;
            }
            // Both sides of the central service baffle remain usable; it breaks the old 30 m firing/sight axis.
            Box("Relay service baffle",new Vector3(1,1.1f,0),new Vector3(0.35f,2.2f,3.8f),partition);
            Box("Records filing island",new Vector3(-7.8f,1.1f,1.5f),new Vector3(0.6f,2.2f,2.2f),metal);
            Box("Power relay cabinets",new Vector3(13,1.1f,2.4f),new Vector3(0.8f,2.2f,1.6f),metal);
            for(int room=0;room<3;room++)
            {
                float x=-10+room*10;
                var roof=Box("Ceiling "+(room+1),new Vector3(x,3.1f,0),new Vector3(10,0.2f,10),ceiling,true,roofs.transform);
                roof.layer=PrototypeLevelLayout.RoofLayer;roof.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                for(int line=-4;line<=4;line+=2)
                {
                    foreach(bool alongX in new[]{true,false})
                    {
                        var seam=Box("Ceiling tile seam "+room+" "+line+" "+alongX,
                            new Vector3(alongX?x:x+line,2.995f,alongX?line:0),
                            alongX?new Vector3(9.98f,0.006f,0.012f):new Vector3(0.012f,0.006f,9.98f),trim,false,roofs.transform);
                        seam.layer=PrototypeLevelLayout.RoofLayer;seam.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
                foreach(float z in new[]{-4.93f,4.93f})Box("Skirting "+room+" "+z,new Vector3(x,0.09f,z),new Vector3(9.8f,0.18f,0.08f),trim,false);
                for(int lane=0;lane<2;lane++)
                {
                    float px=x+(lane==0?-2.3f:2.3f);
                    var housing=Box("Fluorescent housing "+room+" "+lane,new Vector3(px,2.94f,0),new Vector3(0.42f,0.1f,2.2f),trim,false);
                    housing.layer=PrototypeLevelLayout.RoofLayer;
                    var diffuser=Box("Fluorescent diffuser "+room+" "+lane,new Vector3(px,2.875f,0),new Vector3(0.32f,0.03f,1.95f),glow,false);
                    diffuser.layer=PrototypeLevelLayout.RoofLayer;
                    diffuser.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
                var lightRoot=new GameObject("Room "+(room+1)+" ceiling light");lightRoot.transform.SetParent(root.transform,false);
                lightRoot.transform.position=new Vector3(x-2.3f,2.72f,0);var light=lightRoot.AddComponent<Light>();
                light.type=LightType.Point;light.range=8;light.intensity=0.65f;light.color=new Color(1,0.96f,0.8f);light.shadows=LightShadows.None;
                var sign=GameObject.Find("Room "+(room+1)+" sign").GetComponent<TextMesh>();
                sign.text=new[]{"01  RECORDS","02  RELAY","03  POWER"}[room];sign.characterSize=0.13f;
            }
            // Public landmarks carry no puzzle answer or hidden player diagnostics.
            void Sign(string name,string text,Vector3 position,float yaw)
            {
                var label=UnityEngine.Object.Instantiate(run.Panel.Label,root.transform);label.name=name;label.text=text;
                label.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));label.characterSize=0.04f;label.anchor=TextAnchor.MiddleCenter;
            }
            Sign("Records world landmark","RECORDS\nCLUES / CCTV",new Vector3(-14.78f,2.55f,0),270);
            Sign("Relay baffle landmark","RELAY\nMAINTENANCE",new Vector3(0.805f,1.6f,0),90);
            Sign("Power world landmark","POWER\nCODE / DEFENSE / EXIT",new Vector3(14.95f,2.35f,3.3f),90);
            Transform[] Route(string name,Vector3[] positions)
            {
                var parent=new GameObject(name);parent.transform.SetParent(root.transform,false);
                return positions.Select((p,i)=>{var node=new GameObject(name+" "+i).transform;node.SetParent(parent.transform,false);node.position=p;return node;}).ToArray();
            }
            Vector3 P(float x,float z)=>new Vector3(x,0.1f,z);
            level.MainRoute=Route("Main south circulation",new[]{P(-12,-2),P(-10,-2.8f),P(-7,-2.8f),P(-6,0.75f),P(-4,0.75f),P(-2,-2.7f),P(3.6f,-2.7f),P(4,0),P(6,0),P(10,-2.7f),P(13.6f,-2.7f),P(13.6f,0),P(14,0)});
            level.NorthRoute=Route("Relay north detour",new[]{P(-4,0.75f),P(-2,2.8f),P(3.7f,2.8f),P(4,0),P(6,0)});
            level.ObjectiveVisits=Route("Objective inspection feet",new[]{P(-12.5f,-1.5f),P(-13.7f,-3),P(-10,-2.8f),P(-13,2.2f),P(-10,2.2f),P(-7,2.2f),P(-6.9f,3),P(0,-2.8f),P(3,-3),P(10,-2.7f),P(14,0),P(18,0)});
            rooms.Level=level;rooms.GetComponent<LanSession>().OverviewCamera.cullingMask &= ~(1<<PrototypeLevelLayout.RoofLayer);
            layer.stringValue="LevelCeiling";tags.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rooms);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-LEVEL] Authored three-zone blockout, loop routes, roof cutaway and three unshadowed environment lights.");
        }
    }
}
