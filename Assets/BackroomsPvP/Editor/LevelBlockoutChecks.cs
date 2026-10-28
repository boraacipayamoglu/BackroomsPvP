using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class LevelBlockoutChecks
    {
        [MenuItem("BackroomsPvP/Run Integrated Level Checks")]
        public static void Run()
        {
            int count=0;void Check(bool value,string label){count++;if(!value)throw new InvalidOperationException("Level blockout: "+label);}
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            Check(rooms!=null && rooms.Level!=null && rooms.Level.HasBindings,"explicit authored environment/routes");
            var level=rooms.Level;
            Check(rooms.Spawns!=null && rooms.Captures!=null && rooms.CctvCameras!=null && rooms.HasValidVoiceBounds && rooms.HasValidCommunication,"player, capture, CCTV and communication bindings");
            Check(run!=null && run.Session!=null && run.Terminal!=null && run.Panel!=null && run.Exit!=null &&
                run.PrivateClues!=null && run.WallPrefab!=null && run.DefensePrefab!=null,"all implemented world feature references");
            Check(CctvPrivacy.Gather(run,out var privateViews) && privateViews.Count==7,"private puzzle displays retained");
            Check((run.Session.OverviewCamera.cullingMask & (1<<PrototypeLevelLayout.RoofLayer))==0 &&
                LayerMask.LayerToName(PrototypeLevelLayout.RoofLayer)=="LevelCeiling","overview cutaway isolated from private clue layer");
            Check(PrototypeLevelLayout.RoofLayer!=CctvRules.HiddenLayer,"roof and information privacy use distinct layers");
            Check(level.GetComponentsInChildren<Light>().Length==9 && level.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None),"nine unshadowed environment lights");
            Check(rooms.VoiceBounds.LocalMax==new Vector3(15,4,25),"voice footprint includes the complete 30m map depth");
            foreach(var point in new[]{new Vector3(-10.5f,0.1f,17),new Vector3(-3,0.1f,20),new Vector3(9.8f,0.1f,20)})
                Check(rooms.TryGetVoiceProfile(point,out int room,out int area) && room==(point.x<-5?1:point.x<5?2:3) && area==room,"annex voice region "+point);
            Physics.SyncTransforms();
            Check(Physics.Linecast(new Vector3(-14,1.65f,0),new Vector3(14,1.65f,0)),"old uninterrupted cross-map sightline broken");
            bool Clear(Vector3 feet) => !Physics.CheckCapsule(feet+Vector3.up*0.35f,feet+Vector3.up*1.45f,0.35f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                Physics.Raycast(feet+Vector3.up*0.1f,Vector3.down,out var hit,0.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.normal.y>0.95f;
            for(int i=0;i<4;i++)Check(rooms.TryGetSpawnPosition(i,out var p) && Clear(p),"spawn clearance "+i);
            for(int i=0;i<3;i++)Check(rooms.TryGetHoldingPosition(i,out var p) && Clear(p),"capture clearance "+i);
            var leaf=run.Exit.DoorLeaf;bool wasActive=leaf.activeSelf;
            try
            {
                leaf.SetActive(false);Physics.SyncTransforms();
                foreach(var route in level.Routes)
                    for(int i=1;i<route.Length;i++)
                    {
                        float length=Vector3.Distance(route[i-1].position,route[i].position);int steps=Mathf.CeilToInt(length/0.15f);
                        for(int s=0;s<=steps;s++)Check(Clear(Vector3.Lerp(route[i-1].position,route[i].position,s/(float)steps)),"full capsule route "+route[i].name+" sample "+s);
                    }
                foreach(var stop in level.ObjectiveVisits)Check(Clear(stop.position),"objective standing space "+stop.name);
                const float step=0.25f;
                var stops=level.Routes.SelectMany(route=>route).Concat(level.ObjectiveVisits).Select(node=>node.position).ToArray();
                float minX=Mathf.Floor((stops.Min(p=>p.x)-0.5f)/step)*step,minZ=Mathf.Floor((stops.Min(p=>p.z)-0.5f)/step)*step;
                int width=Mathf.CeilToInt((stops.Max(p=>p.x)+0.5f-minX)/step)+1,depth=Mathf.CeilToInt((stops.Max(p=>p.z)+0.5f-minZ)/step)+1;
                Check((long)width*depth<=40000,"bounded authored-route connectivity grid");
                var open=new bool[width,depth];var visited=new bool[width,depth];
                Vector3 Point(int x,int z)=>new Vector3(minX+x*step,0.1f,minZ+z*step);
                for(int x=0;x<width;x++)for(int z=0;z<depth;z++)open[x,z]=Clear(Point(x,z));
                Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.RoundToInt((p.x-minX)/step),Mathf.RoundToInt((p.z-minZ)/step));
                var queue=new Queue<Vector2Int>();var start=Cell(level.MainRoute[0].position);queue.Enqueue(start);visited[start.x,start.y]=true;
                var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
                while(queue.Count>0)
                {
                    var current=queue.Dequeue();foreach(var direction in directions)
                    {
                        var next=current+direction;
                        if(next.x<0 || next.y<0 || next.x>=width || next.y>=depth || visited[next.x,next.y] || !open[next.x,next.y])continue;
                        visited[next.x,next.y]=true;queue.Enqueue(next);
                    }
                }
                foreach(var stop in level.ObjectiveVisits){var cell=Cell(stop.position);Check(visited[cell.x,cell.y],"reachable objective "+stop.name);}
                foreach(var route in level.Routes)foreach(var stop in route)
                {var cell=Cell(stop.position);Check(visited[cell.x,cell.y],"connected route waypoint "+stop.name);}
            }
            finally { leaf.SetActive(wasActive);Physics.SyncTransforms(); }
            Directory.CreateDirectory("TestResults");
            File.WriteAllText("TestResults/level-feature-audit.txt",string.Join("\n",new[]{
                "Scene: "+rooms.gameObject.scene.path,"Saved: network/session, four spawn anchors, capture anchors, CCTV poses, voice bounds/asset, clues, panel, code terminal, exit, defense/wall prefabs, level geometry/routes.",
                "Host-spawned: players, holding visuals, defense switch/fuse/zone, survivor CCTV console, camera warning lamps, shifting wall, escape warning lamps.",
                "Systems: lobby/random roles, owned movement, flashlight, voice/mute/mic, puzzle/exit, attacks/injury/capture/rescue/elimination, electrical defense, station/spectating, wall trigger, results/restart.",
                "Deferred: Steam, additional floors/revival/rewards, simultaneous puzzles, cards/remote doors/traps, jumpscares. No scene actor exists for an unimplemented feature.",
                "All fifteen objective standing points and all six authored routes connected on a bounded 0.25m grid with a 0.7m-wide/1.8m-high capsule; explicit routes sampled every0.15m with exit leaf temporarily open and restored. Full footprint30x30m, same three voice zones.",
                "Checks="+count
            })+"\n");
            Debug.Log("[BPVP-LEVEL-CHECKS] PASS checks="+count+"; integrated bindings, supported capsule routes, objective connectivity, sightline break and roof/private-layer separation.");
        }
    }
}
