using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class FacilityLevelAssets
    {
        public static void Migrate()
        {
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            LevelBlockoutChecks.Run();
        }
        public static void Ensure()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath || rooms==null || run==null || run.Devices==null)
                throw new InvalidOperationException("Prepare the saved room/device layout outside Play first.");
            if(rooms.Level.Facility!=null)
            { if(!rooms.Level.Facility.HasBindings)throw new InvalidOperationException("Repair authored facility data; it will not be regenerated.");return; }
            if(UnityEngine.Object.FindAnyObjectByType<FacilityLevelLayout>()!=null)
                throw new InvalidOperationException("Bind the existing facility explicitly.");
            if(rooms.VoiceBounds.LocalMin!=new Vector3(-15,-1,-5) || rooms.VoiceBounds.LocalMax!=new Vector3(15,4,25) ||
                rooms.VoiceBounds.transform.localToWorldMatrix!=Matrix4x4.identity || rooms.Captures.transform.position!=Vector3.zero)
                throw new InvalidOperationException("Custom footprint/capture frame: preserve it and author this expansion explicitly.");
            Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/"+name+".mat") ??
                throw new InvalidOperationException("Missing existing material "+name);
            var walls=Mat("Level_Partitions");var trim=Mat("Level_Trim");var ceiling=Mat("Level_Ceiling");var metal=Mat("Level_ServiceMetal");
            var floors=new[]{Mat("Room1Floor"),Mat("Room2Floor"),Mat("Room3Floor")};
            var root=new GameObject("Facility - 90m connected rooms and corridors");root.transform.SetParent(rooms.Level.transform,false);
            var layout=root.AddComponent<FacilityLevelLayout>();rooms.Level.Facility=layout;
            GameObject Box(string name,Vector3 p,Vector3 size,Material mat,bool roof=false)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root.transform,false);
                go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;
                if(roof){go.layer=PrototypeLevelLayout.RoofLayer;go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
                return go;
            }
            void WallX(string n,float left,float right,float z)
            {if(right-left>0.001f)Box(n,new Vector3((left+right)*0.5f,1.5f,z),new Vector3(right-left,3,0.2f),walls);}
            void WallZ(string n,float x,float bottom,float top)
            {if(top-bottom>0.001f)Box(n,new Vector3(x,1.5f,(bottom+top)*0.5f),new Vector3(0.2f,3,top-bottom),walls);}
            void GateX(string n,float left,float right,float z,float center)
            { WallX(n+" left",left,center-1.5f,z);WallX(n+" right",center+1.5f,right,z);
                Box(n+" lintel",new Vector3(center,2.75f,z),new Vector3(3,0.5f,0.2f),walls); }
            void GateZ(string n,float x,float bottom,float top,float center)
            { WallZ(n+" lower",x,bottom,center-1.5f);WallZ(n+" upper",x,center+1.5f,top);
                Box(n+" lintel",new Vector3(x,2.75f,center),new Vector3(0.2f,0.5f,3),walls); }
            foreach(string name in new[]{"Archive exterior west","Gallery exterior east","Service exterior north"})
            {
                var old=rooms.Level.Service.Find(name);
                if(old==null || !old.GetComponent<Collider>().enabled)throw new InvalidOperationException("Expected original service perimeter: "+name);
                old.GetComponent<Collider>().enabled=false;old.GetComponent<Renderer>().enabled=false;
            }
            GateZ("Records west connector",-15.15f,4.7f,25.3f,20);
            GateZ("Power east connector",15.15f,4.7f,25.3f,20);
            GateX("Relay north connector",-15.3f,15.3f,25.15f,0);
            var cells=new HashSet<Vector2Int>();
            for(int row=2;row<=8;row++)for(int col=0;col<9;col++)
                if(row%2==0 || col%2==0 || row==5 && col==1)
                    if(row!=2 || col!=3 && col!=5)cells.Add(new Vector2Int(col,row));
            var holding=new Vector2Int(1,5);var legacy=new Vector2Int(4,2);
            bool ClosedLink(Vector2Int a,Vector2Int b)
            {
                int left=Mathf.Min(a.x,b.x);
                return a.y==b.y && (a.y==4 && (left==2 || left==5) || a.y==8 && (left==1 || left==7));
            }
            bool Linked(Vector2Int a,Vector2Int b)=>cells.Contains(a) && cells.Contains(b) && !ClosedLink(a,b) &&
                (Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y)==1) &&
                (!(a==holding || b==holding) || a.y==b.y);
            Vector3 Center(Vector2Int c)=>new Vector3(-40+c.x*10,0.1f,c.y*10);
            float Offset(Vector2Int a,Vector2Int b)=>a.y==b.y ? ((Mathf.Min(a.x,b.x)+a.y)%2==0?2:-2):0;
            Vector3 Portal(Vector2Int a,Vector2Int b)
            {var p=(Center(a)+Center(b))*0.5f;if(a.y==b.y)p.z+=a==holding || b==holding?0:Offset(a,b);return p;}
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up};
            bool IsRoom(Vector2Int c)=>c==holding || c==new Vector2Int(4,3) || c.y%2==0 && (c.x%2==1 || c.x==0 || c.x==8 || c==new Vector2Int(4,4) || c==new Vector2Int(4,8) || c==new Vector2Int(2,8));
            foreach(var cell in cells.OrderBy(c=>c.y).ThenBy(c=>c.x))
            {
                if(cell==legacy)continue;
                var center=Center(cell);int zone=center.x<-5?0:center.x<5?1:2;string id="Module "+cell.x+"-"+cell.y;
                Box(id+" floor",center+new Vector3(0,-0.35f,0),new Vector3(10,0.5f,10),floors[zone]);
                Box(id+" ceiling",center+new Vector3(0,3,0),new Vector3(10,0.2f,10),ceiling,true);
                var ports=new List<Vector3>();
                foreach(var d in directions)
                {
                    var next=cell+d;bool connection=Linked(cell,next);
                    bool external=cell==new Vector2Int(2,2) && d==Vector2Int.right || cell==new Vector2Int(6,2) && d==Vector2Int.left;
                    var portal=external?center+new Vector3(d.x*5,0,0):Portal(cell,next);
                    if(connection || external)ports.Add(portal);
                    // Each shared boundary has one wall owner.
                    if(connection && (d==Vector2Int.left || d==Vector2Int.down) && next!=legacy)continue;
                    if(d.x!=0)
                    {
                        float x=center.x+d.x*5;
                        if(connection || external)GateZ(id+" doorway "+d,x,center.z-5,center.z+5,portal.z);
                        else WallZ(id+" edge "+d,x,center.z-5,center.z+5);
                    }
                    else
                    {
                        float z=center.z+d.y*5;
                        if(connection)GateX(id+" doorway "+d,center.x-5,center.x+5,z,portal.x);
                        else WallX(id+" edge "+d,center.x-5,center.x+5,z);
                    }
                }
                if(!IsRoom(cell))
                {
                    // Carve a three-metre corridor from a 1m authoring grid; merge closed cells into solid rectangles.
                    var closed=new bool[10,10];
                    for(int x=0;x<10;x++)for(int z=0;z<10;z++)
                    {
                        float px=center.x+x-4.5f,pz=center.z+z-4.5f;
                        bool open=Mathf.Abs(px-center.x)<=1.5f && Mathf.Abs(pz-center.z)<=1.5f;
                        foreach(var port in ports)
                            if(Mathf.Abs(port.x-center.x)>4)
                                open|=Mathf.Abs(px-center.x)<=1.5f && pz>=Mathf.Min(center.z,port.z)-1.5f && pz<=Mathf.Max(center.z,port.z)+1.5f ||
                                    Mathf.Abs(pz-port.z)<=1.5f && px>=Mathf.Min(center.x,port.x)-1.5f && px<=Mathf.Max(center.x,port.x)+1.5f;
                            else open|=Mathf.Abs(px-port.x)<=1.5f && pz>=Mathf.Min(center.z,port.z)-1.5f && pz<=Mathf.Max(center.z,port.z)+1.5f;
                        closed[x,z]=!open;
                    }
                    for(int z=0;z<10;z++)for(int x=0;x<10;x++)if(closed[x,z])
                    {
                        int width=1;while(x+width<10 && closed[x+width,z])width++;
                        int height=1;while(z+height<10 && Enumerable.Range(x,width).All(k=>closed[k,z+height]))height++;
                        Box(id+" corridor enclosure "+x+" "+z,new Vector3(center.x+x-5+width*0.5f,1.5f,center.z+z-5+height*0.5f),new Vector3(width,3,height),walls);
                        for(int dx=0;dx<width;dx++)for(int dz=0;dz<height;dz++)closed[x+dx,z+dz]=false;
                    }
                }
                else if(cell!=holding)
                    Box(id+" corner cabinet",new Vector3(center.x+3.5f,1.1f,center.z+3.5f),new Vector3(1,2.2f,1),metal);
                // Deliberately bounded lighting. Final art/atmosphere and FPS acceptance are separate.
                var light=new GameObject(id+" light").AddComponent<Light>();light.transform.SetParent(root.transform,false);
                light.transform.position=center+new Vector3(0,2.55f,0);light.type=LightType.Point;light.range=7.5f;light.intensity=0.6f;
                light.color=new Color(1,0.96f,0.8f);light.shadows=LightShadows.None;
                Box(id+" ceiling fixture",center+new Vector3(0,2.84f,0),new Vector3(0.4f,0.06f,1.9f),trim,true);
            }
            Transform Feet(string name,Vector3 p)
            {var node=new GameObject(name).transform;node.SetParent(root.transform,false);node.position=p;return node;}
            Vector3 P(float x,float z)=>new Vector3(x,0.1f,z);
            layout.SymbolsFeet=Feet("Symbols standing feet",P(-30,57));layout.TranslationFeet=Feet("Translation standing feet",P(0,82));
            layout.CodeFeet=Feet("Code standing feet",P(30,57));layout.SwitchFeet=Feet("Switch standing feet",P(-23,77));
            layout.FuseFeet=Feet("Fuse standing feet",P(3,37));layout.SecurityFeet=Feet("Security standing feet",P(-32.5f,37));
            // Existing private boards retain their owning group and all seven privacy renderers.
            var symbols=run.PrivateClues.Find("Room 1 symbol clue");var symbolText=run.PrivateClues.Find("Room 1 symbol clue text");
            var key=run.PrivateClues.Find("Room 2 translation key");var keyText=run.Terminal.TranslationLabel.transform;
            if(symbols==null || symbolText==null || key==null)throw new InvalidOperationException("Expected existing clue board bindings.");
            symbols.position=new Vector3(-30,1.55f,55.25f);symbolText.position=symbols.position+Vector3.forward*0.08f;
            key.position=new Vector3(0,1.55f,84.75f);keyText.position=key.position+Vector3.back*0.08f;keyText.rotation=Quaternion.identity;
            run.Terminal.transform.position=new Vector3(30,1.55f,55.25f);
            run.Devices.CctvPose.position=new Vector3(-34.7f,1.45f,37);run.Devices.CctvUse.position=layout.SecurityFeet.position;
            run.Devices.DefenseSwitch.position=new Vector3(-23,1.55f,75.25f);run.Devices.DefenseFuse.position=new Vector3(3,1.55f,35.25f);
            rooms.Captures.transform.position=new Vector3(-20,0,50);
            // Structural landmarks, still using prototype materials: paired shelving and large loading housings.
            foreach(float x in new[]{-33.4f,-26.6f})
                Box("Records tall shelving "+x,new Vector3(x,1.15f,63.5f),new Vector3(0.8f,2.3f,2),metal);
            foreach(float x in new[]{36.6f,43.4f})
                Box("Loading machinery "+x,new Vector3(x,1.1f,21),new Vector3(1,2.2f,3),metal);
            rooms.VoiceBounds.LocalMin=new Vector3(-45,-1,-5);rooms.VoiceBounds.LocalMax=new Vector3(45,4,85);
            // Three communication sectors retain their original front boundary planes and adjacent radio chain.
            // The central Relay spine is narrower than the west/east wings; room names do not create new acoustic zones.
            List<Vector3> Path(params Vector2Int[] stops)
            {
                var result=new List<Vector3>();
                foreach(var stop in stops)
                {
                    if(result.Count==0){result.Add(Center(stop));continue;}
                    var from=cells.First(c=>Vector3.Distance(Center(c),result.Last())<0.001f);
                    var previous=new Dictionary<Vector2Int,Vector2Int>();var queue=new Queue<Vector2Int>();var seen=new HashSet<Vector2Int>{from};queue.Enqueue(from);
                    while(queue.Count>0 && !seen.Contains(stop))
                    {var current=queue.Dequeue();foreach(var d in directions){var next=current+d;if(Linked(current,next) && seen.Add(next)){previous[next]=current;queue.Enqueue(next);}}}
                    if(!seen.Contains(stop))throw new InvalidOperationException("Disconnected authored module "+stop);
                    var chain=new List<Vector2Int>{stop};while(chain.Last()!=from)chain.Add(previous[chain.Last()]);chain.Reverse();
                    for(int i=1;i<chain.Count;i++)
                    {
                        var a=Center(chain[i-1]);var b=Center(chain[i]);var port=Portal(chain[i-1],chain[i]);
                        if(a.x!=b.x){result.Add(new Vector3(a.x,0.1f,port.z));result.Add(port);result.Add(new Vector3(b.x,0.1f,port.z));}
                        else {result.Add(new Vector3(port.x,0.1f,a.z));result.Add(port);result.Add(new Vector3(port.x,0.1f,b.z));}
                        result.Add(b);
                    }
                }
                return Simplify(result);
            }
            Transform[] Save(string name,IEnumerable<Vector3> points)=>points.Select((p,i)=>Feet(name+" "+i,p)).ToArray();
            var visits=new[]{new Vector2Int(2,2),new Vector2Int(0,2),new Vector2Int(1,4),holding,new Vector2Int(1,6),new Vector2Int(2,8),new Vector2Int(4,8),new Vector2Int(4,4),new Vector2Int(7,6),new Vector2Int(8,2),new Vector2Int(6,2)};
            var circuit=Path(visits);circuit.Insert(0,P(-14,20));circuit.Add(P(14,20));
            layout.Circuit=Save("Facility objective circuit",Simplify(circuit));
            FacilityLevelLayout.Walk Walk(string name,Vector2Int[] nodes,Vector3 end)
            {var path=Path(nodes);path.Add(end);return new FacilityLevelLayout.Walk{Name=name,Points=Save(name,Simplify(path))};}
            layout.Walks=new[]{
                Walk("Holding west approach",new[]{new Vector2Int(1,4),new Vector2Int(0,4),new Vector2Int(0,5),holding},P(-30,52.2f)),
                Walk("Holding east approach",new[]{new Vector2Int(1,4),new Vector2Int(2,4),new Vector2Int(2,5),holding},P(-30,52.2f)),
                Walk("Symbols approach",new[]{new Vector2Int(2,6),new Vector2Int(1,6)},layout.SymbolsFeet.position),
                Walk("Translator approach",new[]{new Vector2Int(4,7),new Vector2Int(4,8)},layout.TranslationFeet.position),
                Walk("Code approach",new[]{new Vector2Int(6,6),new Vector2Int(7,6)},layout.CodeFeet.position),
                Walk("Switch approach",new[]{new Vector2Int(2,7),new Vector2Int(2,8)},layout.SwitchFeet.position),
                Walk("Fuse approach",new[]{new Vector2Int(3,4),new Vector2Int(4,4)},layout.FuseFeet.position),
                Walk("Security approach",new[]{new Vector2Int(0,4),new Vector2Int(1,4)},layout.SecurityFeet.position)};
            layout.Cells=cells.OrderBy(c=>c.y).ThenBy(c=>c.x).ToArray();
            // Inspection stops now follow actual devices rather than obsolete front-room coordinates.
            rooms.Level.ObjectiveVisits=new[]{layout.SymbolsFeet,layout.TranslationFeet,layout.CodeFeet,layout.SwitchFeet,layout.FuseFeet,layout.SecurityFeet}
                .Concat(Enumerable.Range(0,3).Select(i=>Feet("Holding rescue inspection "+i,rooms.Captures.Anchor(i).position+Vector3.back*1.5f)))
                .Concat(new[]{Feet("Panel inspection",P(-6.9f,3)),Feet("Exit inspection",P(14,0)),Feet("Landing inspection",P(18,0))}).ToArray();
            void Sign(string name,string text,Vector3 p,float yaw)
            {
                var label=UnityEngine.Object.Instantiate(run.Panel.Label,root.transform);label.name=name;label.text=text;
                label.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));label.characterSize=0.04f;label.anchor=TextAnchor.MiddleCenter;
            }
            foreach(var entry in new[]{("RECEIVING",-40f,20f),("SECURITY / CCTV",-30f,40f),("HOLDING",-30f,50f),("RECORDS / SYMBOLS",-30f,60f),
                ("AUXILIARY POWER / SWITCH",-20f,80f),("RELAY / TRANSLATOR",0f,80f),("MAINTENANCE / FUSE",0f,40f),("CONTROL / CODE",30f,60f),("LOADING",40f,20f)})
                Sign(entry.Item1+" landmark",entry.Item1,new Vector3(entry.Item1=="RELAY / TRANSLATOR"?-3.5f:entry.Item2,2.65f,entry.Item3+4.8f),0);
            Sign("West junction directions","RECORDS / HOLDING\nSECURITY",new Vector3(-20,2.65f,44.8f),0);
            Sign("East junction directions","CONTROL / GENERATORS\nEXIT VIA FRONT POWER",new Vector3(20,2.65f,44.8f),0);
            Sign("Relay junction directions","TRANSLATOR NORTH\nFUSE / EXIT SOUTH",new Vector3(0,2.65f,64.8f),0);
            var camera=run.Session.OverviewCamera;camera.transform.position=new Vector3(0,100,-30);camera.transform.LookAt(new Vector3(0,0,40));camera.orthographicSize=53;
            foreach(var changed in new UnityEngine.Object[]{rooms.Level,rooms.Captures,rooms.VoiceBounds,run.Terminal,run.Devices})EditorUtility.SetDirty(changed);
            if(!layout.HasBindings || !run.Devices.IsValid || !rooms.Captures.IsValid)throw new InvalidOperationException("Authored facility references invalid.");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-FACILITY] Authored 90x90m footprint; "+cells.Count+" modules, eight owner-walk routes, distributed stations and two holding approaches.");
        }
        private static List<Vector3> Simplify(IEnumerable<Vector3> values)
        {
            var result=new List<Vector3>();foreach(var p in values)
            {if(result.Count>0 && Vector3.Distance(result.Last(),p)<0.001f)continue;
                while(result.Count>=2 && Vector3.Cross(result.Last()-result[result.Count-2],p-result.Last()).sqrMagnitude<0.00001f &&
                    Vector3.Dot(result.Last()-result[result.Count-2],p-result.Last())>=0)result.RemoveAt(result.Count-1);
                result.Add(p);}
            return result;
        }
    }
}
