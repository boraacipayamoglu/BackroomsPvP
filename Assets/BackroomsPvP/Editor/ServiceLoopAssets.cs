using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class ServiceLoopAssets
    {
        public static void Migrate()
        {
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            LevelBlockoutChecks.Run();
        }

        public static void Ensure()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play before authoring the service loop.");
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(rooms==null || rooms.Level==null || !rooms.Level.HasBaseBindings || run==null || run.Panel==null)
                throw new InvalidOperationException("Bind the existing level and devices first.");
            var level=rooms.Level;
            if(level.Service!=null)
            { if(!level.HasBindings)throw new InvalidOperationException("Repair authored service routes; they will not be replaced.");return; }
            if(level.transform.Find("Service loop - Archives Maintenance Generators")!=null)
                throw new InvalidOperationException("Bind the existing service loop explicitly; do not duplicate it.");
            var north=GameObject.Find("North wall");
            if(north==null || !north.GetComponent<Collider>().enabled || !north.GetComponent<Renderer>().enabled ||
                Vector3.Distance(north.transform.position,new Vector3(0,1.5f,5.15f))>0.001f ||
                Vector3.Distance(north.transform.localScale,new Vector3(30.6f,3,0.3f))>0.001f ||
                rooms.VoiceBounds==null || rooms.VoiceBounds.LocalMax!=new Vector3(15,4,5) ||
                rooms.VoiceBounds.transform.localToWorldMatrix!=Matrix4x4.identity)
                throw new InvalidOperationException("Custom north edge/voice frame: author the expansion explicitly; current data is preserved.");
            Material Mat(string name)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/"+name+".mat");
                if(material==null)throw new InvalidOperationException("Missing existing material: "+name);return material;
            }
            var wall=Mat("Walls");var partition=Mat("Level_Partitions");var metal=Mat("Level_ServiceMetal");
            var trim=Mat("Level_Trim");var ceiling=Mat("Level_Ceiling");var glow=Mat("Level_Fluorescent");
            var floors=new[]{Mat("Room1Floor"),Mat("Room2Floor"),Mat("Room3Floor")};
            var root=new GameObject("Service loop - Archives Maintenance Generators").transform;
            root.SetParent(level.transform,false);level.Service=root;
            GameObject Box(string name,Vector3 p,Vector3 size,Material material,bool collision=true,bool roof=false)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);
                go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
                go.GetComponent<Collider>().enabled=collision;
                if(roof){go.layer=PrototypeLevelLayout.RoofLayer;go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
                return go;
            }
            void XWall(string name,float min,float max,float z,Material material)
            { Box(name,new Vector3((min+max)*0.5f,1.5f,z),new Vector3(max-min,3,0.3f),material); }
            void ZWall(string name,float x,float min,float max)
            { Box(name,new Vector3(x,1.5f,(min+max)*0.5f),new Vector3(0.3f,3,max-min),wall); }
            north.GetComponent<Collider>().enabled=false;north.GetComponent<Renderer>().enabled=false;
            for(int room=0;room<3;room++)
            {
                float x=-10+room*10;float portal=new[]{-11.5f,0,11.5f}[room];
                XWall("Front service edge left "+room,x-5,portal-1.2f,5.15f,wall);
                XWall("Front service edge right "+room,portal+1.2f,x+5,5.15f,wall);
                Box("Front service lintel "+room,new Vector3(portal,2.75f,5.15f),new Vector3(2.4f,0.5f,0.3f),wall);
                Box("Annex floor "+room,new Vector3(x,-0.25f,15),new Vector3(10,0.5f,20),floors[room]);
                Box("Annex ceiling "+room,new Vector3(x,3.1f,15),new Vector3(10,0.2f,20),ceiling,true,true);
                for(int z=6;z<=24;z+=2)Box("Annex ceiling cross seam "+room+" "+z,new Vector3(x,2.995f,z),new Vector3(9.98f,0.006f,0.012f),trim,false,true);
                for(int dx=-4;dx<=4;dx+=2)Box("Annex ceiling long seam "+room+" "+dx,new Vector3(x+dx,2.995f,15),new Vector3(0.012f,0.006f,19.98f),trim,false,true);
                foreach(int z in new[]{10,20})
                {
                    foreach(float dx in new[]{-2.3f,2.3f})
                    {
                        Box("Annex fluorescent housing "+room+" "+z+" "+dx,new Vector3(x+dx,2.94f,z),new Vector3(0.42f,0.1f,2.2f),trim,false,true);
                        Box("Annex fluorescent diffuser "+room+" "+z+" "+dx,new Vector3(x+dx,2.875f,z),new Vector3(0.32f,0.03f,1.95f),glow,false,true);
                    }
                    var lightRoot=new GameObject("Annex ceiling light "+room+" "+z);lightRoot.transform.SetParent(root,false);
                    lightRoot.transform.position=new Vector3(x-2.3f,2.72f,z);var light=lightRoot.AddComponent<Light>();
                    light.type=LightType.Point;light.range=8;light.intensity=0.65f;light.color=new Color(1,0.96f,0.8f);light.shadows=LightShadows.None;
                }
                // Public room names move to the new rear wall; private puzzle boards stay at the front.
                var sign=GameObject.Find("Room "+(room+1)+" sign").transform;var position=sign.position;position.z=24.82f;sign.position=position;
            }
            ZWall("Archive exterior west",-15.15f,4.7f,25.3f);ZWall("Gallery exterior east",15.15f,4.7f,25.3f);
            XWall("Service exterior north",-15.3f,15.3f,25.15f,wall);
            foreach(float x in new[]{-5f,5f})
            {
                ZWall("Service boundary south "+x,x,5,18.5f);ZWall("Service boundary north "+x,x,21.5f,25.3f);
                Box("Rear crossing lintel "+x,new Vector3(x,2.75f,20),new Vector3(0.3f,0.5f,3),wall);
            }
            void InteriorWall(string name,float min,float max,float z,(float center,float width)[] doors)
            {
                float cursor=min;
                foreach(var door in doors.OrderBy(d=>d.center))
                {
                    float left=door.center-door.width*0.5f,right=door.center+door.width*0.5f;
                    if(left>cursor)XWall(name+" segment "+cursor,cursor,left,z,partition);
                    Box(name+" lintel "+door.center,new Vector3(door.center,2.75f,z),new Vector3(door.width,0.5f,0.3f),partition);
                    cursor=right;
                }
                if(cursor<max)XWall(name+" last segment",cursor,max,z,partition);
            }
            InteriorWall("Archive anteroom",-15,-5,8,new[]{(-14f,1.8f),(-10.5f,2.4f)});
            InteriorWall("Maintenance bay",-5,5,16,new[]{(-3f,2.4f),(3f,2.4f)});
            InteriorWall("Gallery service bay",5,15,14,new[]{(9.8f,2.4f),(14f,1.6f)});
            var archiveA=Box("Archive shelving west",new Vector3(-12,1.1f,12),new Vector3(0.8f,2.2f,7),metal);
            var archiveB=Box("Archive shelving east",new Vector3(-8,1.1f,18),new Vector3(0.8f,2.2f,7),metal);
            foreach(var shelf in new[]{archiveA,archiveB})
                foreach(float y in new[]{0.35f,0.8f,1.25f,1.7f,2.15f})
                    Box(shelf.name+" shelf trim "+y,new Vector3(shelf.transform.position.x,y,shelf.transform.position.z),new Vector3(0.84f,0.06f,7.02f),trim,false);
            Box("Maintenance utility core",new Vector3(0,1.1f,13),new Vector3(3,2.2f,5),metal);
            Box("Maintenance rear baffle",new Vector3(1,1.1f,20),new Vector3(0.35f,2.2f,4.5f),partition);
            foreach(var center in new[]{new Vector3(8,1.1f,10),new Vector3(12,1.1f,18)})
            {
                Box("Generator housing "+center.z,center,new Vector3(1.8f,2.2f,5),metal);
                foreach(float dz in new[]{-1.5f,0,1.5f})foreach(float dx in new[]{-0.92f,0.92f})
                    Box("Generator rib "+center.z+" "+dx+" "+dz,center+new Vector3(dx,0,dz),new Vector3(0.06f,1.9f,0.1f),trim,false);
            }
            void Sign(string name,string text,Vector3 p,float yaw)
            {
                var label=UnityEngine.Object.Instantiate(run.Panel.Label,root);label.name=name;label.text=text;
                label.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));label.characterSize=0.045f;label.anchor=TextAnchor.MiddleCenter;
            }
            Sign("Archive landmark","ARCHIVES\nRECORDS / ZONE 1",new Vector3(-14.78f,2.3f,15),270);
            Sign("Maintenance landmark","MAINTENANCE\nRELAY / ZONE 2",new Vector3(0.805f,1.65f,20),90);
            Sign("Generator landmark","GENERATOR GALLERY\nPOWER / ZONE 3",new Vector3(14.78f,2.3f,15),90);
            Sign("Archive entry","ARCHIVES",new Vector3(-11.5f,2.72f,4.97f),0);
            Sign("Maintenance entry","MAINTENANCE",new Vector3(0,2.72f,4.97f),0);
            Sign("Gallery entry","GENERATOR GALLERY",new Vector3(11.5f,2.72f,4.97f),0);
            Transform[] Route(string name,Vector3[] points)
            {
                var parent=new GameObject(name).transform;parent.SetParent(root,false);
                return points.Select((p,i)=>{var node=new GameObject(name+" "+i).transform;node.SetParent(parent,false);node.position=p;return node;}).ToArray();
            }
            Vector3 P(float x,float z)=>new Vector3(x,0.1f,z);
            level.ServiceRoute=Route("Service circuit",new[]{P(-11.5f,4),P(-11.5f,6.5f),P(-10.5f,7),P(-10.5f,16.7f),P(-10.5f,23.5f),P(-6.3f,23.5f),P(-6.3f,20),P(-3.7f,20),P(-2.7f,16.7f),P(3,16.7f),P(3.7f,20),P(6.3f,20),P(9.8f,20),P(9.8f,13),P(11.5f,13),P(11.5f,6.5f),P(11.5f,4)});
            level.ArchiveRoute=Route("Archive outer aisle",new[]{P(-11.5f,6.5f),P(-14,7),P(-14,17),P(-10.5f,17),P(-10.5f,23.5f),P(-6.3f,23.5f),P(-6.3f,20)});
            level.UtilityRoute=Route("Maintenance north detour",new[]{P(-3.7f,20),P(-2.7f,23.5f),P(3,23.5f),P(3.7f,20)});
            level.GeneratorRoute=Route("Gallery outer aisle",new[]{P(6.3f,20),P(6.3f,23.5f),P(14,23.5f),P(14,13),P(11.5f,13),P(11.5f,6.5f),P(11.5f,4)});
            level.ObjectiveVisits=level.ObjectiveVisits.Concat(Route("Annex inspection feet",new[]{P(-10.5f,17),P(-3,20),P(9.8f,20)})).ToArray();
            rooms.VoiceBounds.LocalMax=new Vector3(15,4,25);EditorUtility.SetDirty(rooms.VoiceBounds);
            var overview=run.Session.OverviewCamera;overview.transform.position=new Vector3(0,34,-19);
            overview.transform.LookAt(new Vector3(0,0,10));overview.orthographic=true;overview.orthographicSize=17;
            EditorUtility.SetDirty(level);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            if(!level.HasBindings)throw new InvalidOperationException("Service loop bindings incomplete.");
            Debug.Log("[BPVP-SERVICE-LOOP] Authored 30x30m map, three distinct rear spaces and a longer wall bypass; existing devices retained.");
        }
    }
}
