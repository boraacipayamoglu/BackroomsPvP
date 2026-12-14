using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    // An explicit, repeatable Editor blockout operation. Nothing generates at runtime.
    public static class LabyrinthLevelAssets
    {
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before changing the saved layout.");
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>(); var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var level = rooms.Level; var facility = level.Facility;
            if (facility.IsLabyrinth) { LevelBlockoutChecks.Run(); return; }
            var map = facility.SecurityMap;
            // Preserve network actors, feature references and path data; replace only static scenery.
            foreach (var renderer in level.GetComponentsInChildren<Renderer>(true))
                if (!renderer.transform.IsChildOf(map.transform)) UnityEngine.Object.DestroyImmediate(renderer.gameObject);
            foreach (var light in level.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(light.gameObject);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.GetComponent<Renderer>() != null && root.GetComponent<Unity.Netcode.NetworkObject>() == null)
                    UnityEngine.Object.DestroyImmediate(root);
            Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/" + name + ".mat");
            var walls = Mat("Level_Partitions"); var carpet = Mat("Room1Floor"); var trim = Mat("Level_Trim");
            var ceiling = Mat("Level_Ceiling"); var glow = Mat("Level_Fluorescent");
            var geometry = new GameObject("Continuous labyrinth partitions").transform; geometry.SetParent(facility.transform, false);
            GameObject Box(string name, Vector3 point, Vector3 size, Material material, bool roof = false)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(geometry, false);
                go.transform.position = point; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = material;
                if (roof) { go.layer = PrototypeLevelLayout.RoofLayer; go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
                return go;
            }
            void X(string name, float a, float b, float z) => Box(name, new Vector3((a + b) / 2, 1.5f, z), new Vector3(b - a, 3, 0.25f), walls);
            void Z(string name, float x, float a, float b) => Box(name, new Vector3(x, 1.5f, (a + b) / 2), new Vector3(0.25f, 3, b - a), walls);
            Box("One continuous 90m carpet", new Vector3(0, -0.25f, 40), new Vector3(90, 0.5f, 90), carpet);
            // The continuous carpet also covers the old landing; keep its support without coplanar rendering.
            run.Exit.transform.Find("Exit landing floor").GetComponent<Renderer>().enabled = false;
            Box("One continuous ceiling", new Vector3(0, 3.1f, 40), new Vector3(90, 0.2f, 90), ceiling, true);
            X("South perimeter", -45, 45, -5); X("North perimeter", -45, 45, 85);
            Z("West perimeter", -45, -5, 85); Z("East perimeter", 45, -5, 85);
            // Staggered freestanding ribbons: no module grid, doorway frames or repeated enclosed rooms.
            var ribbons = new (float z, float a, float b)[] {
                (10,-43,-27),(10,-20,-8),(10,4,18),(10,25,42),
                (22,-36,-26),(22,-19,-8),(22,-1,14),(22,21,34),
                (32,-42,-28),(32,-21,-6),(32,2,19),(32,26,42),
                (44,-45,-37),(44,-22,-8),(44,3,16),(44,23,35),(44,42,45),
                (54,-41,-35),(54,-24,-8),(54,1,17),(54,24,38),
                (66,-45,-36),(66,-29,-13),(66,-6,10),(66,17,32),(66,39,45),
                (74,-40,-27),(74,-20,-7),(74,4,18),(74,25,40),
                (16,-28,-20),(16,3,11),(28,-42,-34),(28,-6,4),(28,32,42),
                (38,-21,-8),(38,10,22),(50,-42,-38),(50,-10,2),(50,16,25),
                (60,-12,-1),(70,-34,-26),(70,2,10),(70,27,37),(80,-41,-34),(80,15,25)
            };
            int number = 0; foreach (var r in ribbons) X("Offset ribbon " + number++, r.a, r.b, r.z);
            var fins = new (float x, float a, float b)[] {
                (-36,10,17),(-16,12,22),(0,10,17),(28,10,17),
                (-30,24,32),(-10,22,28),(12,24,32),(30,24,32),
                (-40,34,44),(-16,36,44),(10,32,39),(27,36,44),
                (-42,46,54),(-16,46,54),(8,44,51),(30,46,54),
                (-38,56,66),(-20,58,66),(4,56,63),(24,56,63),
                (-32,68,74),(-12,66,71),(14,68,74),(36,66,72),
                (-36,76,83),(-12,76,85),(12,74,81),(32,76,83)
            };
            number = 0; foreach (var r in fins) Z("Return fin " + number++, r.x, r.a, r.b);
            // Two open approaches to a holding pocket, with no single gate to camp.
            X("Holding south baffle", -34.5f, -25.5f, 45); X("Holding north baffle", -34.5f, -25.5f, 55);
            X("Console and static map backing", -35, -24, 35); Z("Console side baffle", -35, 35, 41);
            // Retain the local shifting-wall test as one junction in the continuous floor.
            Z("Shifting junction south", -5, -5, -1.5f); Z("Shifting junction north", -5, 1.5f, 4);
            Z("Central sightline baffle", 1, -1.9f, 1.9f);
            // Boards stay at their established interaction locations, on small independent backings.
            X("Symbol backing", -32, -28, 55.12f); X("Translator backing", -2, 2, 84.9f);
            X("Code backing", 28, 32, 55.12f); X("Switch backing", -25, -21, 75.12f);
            X("Fuse backing", 1, 5, 35.12f);
            for (int x = 0; x < 6; x++) for (int z = 0; z < 6; z++)
            {
                var p = new Vector3(-37.5f + x * 15, 2.88f, 2.5f + z * 15);
                Box("Fluorescent strip " + x + " " + z, p, new Vector3(0.35f, 0.06f, 2.4f), glow, true);
                var light = new GameObject("Ceiling light " + x + " " + z).AddComponent<Light>(); light.transform.SetParent(geometry, false);
                light.transform.position = p - Vector3.up * 0.18f; light.type = LightType.Point; light.range = 10;
                light.intensity = 0.6f; light.color = new Color(1, 0.96f, 0.8f); light.shadows = LightShadows.None;
            }
            for (int n = 0; n <= 45; n++)
            {
                Box("Ceiling seam X " + n, new Vector3(-45 + n * 2, 2.995f, 40), new Vector3(0.012f, 0.006f, 90), trim, true).GetComponent<Collider>().enabled = false;
                Box("Ceiling seam Z " + n, new Vector3(0, 2.995f, -5 + n * 2), new Vector3(90, 0.006f, 0.012f), trim, true).GetComponent<Collider>().enabled = false;
            }
            facility.IsLabyrinth = true; facility.name = "Continuous labyrinth - 90m trial";
            Physics.SyncTransforms(); AuthorWalks(rooms, run);
            // Neutral, physical labels. No replacement room names or objective arrows.
            void Sign(string text, Vector3 p, float yaw)
            {
                var sign = UnityEngine.Object.Instantiate(run.Panel.Label, facility.transform); sign.name = text;
                sign.text = text; sign.characterSize = 0.04f; sign.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            }
            Sign("SECTOR A", new Vector3(-30, 2.35f, 31.84f), 0);
            Sign("SECTOR B", new Vector3(0.84f, 2.35f, 0), 90);
            Sign("SECTOR C", new Vector3(30, 2.35f, 31.84f), 0);
            for (int i = 0; i < CctvRules.CameraCount; i++) rooms.CctvCameras.Feeds[i].Name = "Camera " + (i + 1).ToString("00");
            foreach(var text in run.PrivateClues.GetComponentsInChildren<TextMesh>())
                if(text.name=="Room 1 symbol clue text")text.text=PuzzleMapping.SymbolText;
            RefreshMap(run, map);
            EditorUtility.SetDirty(rooms.CctvCameras); EditorUtility.SetDirty(facility); EditorUtility.SetDirty(level);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            CctvCameraAssets.CheckWiring(); PvpEntryChecks.Run(); SecurityMapChecks.Run(); LevelBlockoutChecks.Run();
            Debug.Log("[BPVP-LABYRINTH] Authored continuous 90x90m trial; static geometry, paths, neutral labels and map saved.");
        }
        private static bool Clear(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.65f,
            0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        internal static void AuthorWalks(RoomLayout rooms, RoomTestRun run)
        {
            var f = rooms.Level.Facility;
            // Path data is measured against actual authored collision; never used as AI/navigation at runtime.
            const float step = 0.5f; const int width = 179, depth = 179;
            Vector3 Point(Vector2Int c) => new Vector3(-44.5f + c.x * step, 0.1f, -4.5f + c.y * step);
            Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x + 44.5f) / step), Mathf.RoundToInt((p.z + 4.5f) / step));
            var open = new bool[width, depth]; for (int x = 0; x < width; x++) for (int z = 0; z < depth; z++) open[x,z] = Clear(Point(new Vector2Int(x,z)));
            Transform[] Save(string name, params Vector3[] stops)
            {
                var points = new List<Vector3>();
                for (int n = 1; n < stops.Length; n++)
                {
                    var a = Cell(stops[n-1]); var b = Cell(stops[n]); var previous = new Dictionary<Vector2Int, Vector2Int>();
                    var queue = new Queue<Vector2Int>(); var seen = new HashSet<Vector2Int>{a}; queue.Enqueue(a);
                    while (queue.Count > 0 && !seen.Contains(b))
                    {
                        var c = queue.Dequeue(); foreach (var d in new[]{Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down})
                        { var next = c+d; if(next.x>=0 && next.y>=0 && next.x<width && next.y<depth && open[next.x,next.y] && seen.Add(next)) { previous[next]=c;queue.Enqueue(next); } }
                    }
                    if (!seen.Contains(b)) throw new InvalidOperationException("Labyrinth disconnected/blocked route: " + name + " to " + stops[n]);
                    var chain = new List<Vector3>{stops[n]}; var cursor=b;
                    while(cursor!=a){chain.Add(Point(cursor));cursor=previous[cursor];} chain.Add(stops[n-1]); chain.Reverse();
                    foreach(var p in chain)
                    {
                        if(points.Count>0 && Vector3.Distance(points.Last(),p)<0.001f)continue;
                        while(points.Count>=2 && Vector3.Cross(points.Last()-points[points.Count-2],p-points.Last()).sqrMagnitude<0.00001f &&
                            Vector3.Dot(points.Last()-points[points.Count-2],p-points.Last())>=0)points.RemoveAt(points.Count-1);
                        points.Add(p);
                    }
                }
                return points.Select((p,i)=>{var t=new GameObject(name+" "+i).transform;t.SetParent(f.transform,false);t.position=p;return t;}).ToArray();
            }
            Vector3 P(float x,float z)=>new Vector3(x,0.1f,z);
            foreach(var p in f.Circuit.Concat(f.Walks.SelectMany(w=>w.Points)).Distinct())UnityEngine.Object.DestroyImmediate(p.gameObject);
            f.Circuit=Save("Labyrinth circuit",P(-14,20),f.SecurityFeet.position,P(-36,50),f.SymbolsFeet.position,f.SwitchFeet.position,
                f.TranslationFeet.position,f.FuseFeet.position,f.CodeFeet.position,P(40,20),P(14,20));
            var inputs=new[]{new[]{P(-30,40),P(-36,50),P(-30,52.2f)},new[]{P(-30,40),P(-24,50),P(-30,52.2f)},
                new[]{P(-18,60),f.SymbolsFeet.position},new[]{P(0,70),f.TranslationFeet.position},new[]{P(20,60),f.CodeFeet.position},
                new[]{P(-20,70),f.SwitchFeet.position},new[]{P(0,30),f.FuseFeet.position},new[]{P(-30,40),f.SecurityFeet.position}};
            for(int i=0;i<f.Walks.Length;i++)f.Walks[i].Points=Save(f.Walks[i].Name,inputs[i]);
            foreach(var p in rooms.Level.ServiceRoute.Concat(rooms.Level.ArchiveRoute).Concat(rooms.Level.UtilityRoute).Concat(rooms.Level.GeneratorRoute).Distinct())
                UnityEngine.Object.DestroyImmediate(p.gameObject);
            rooms.Level.ServiceRoute=Save("Labyrinth south bypass",P(-11.5f,7),P(-11.5f,20),P(11.5f,20),P(11.5f,7));
            rooms.Level.ArchiveRoute=Save("Sector A local loop",P(-13.5f,7),P(-8,17),P(-13.5f,23),P(-13.5f,7));
            rooms.Level.UtilityRoute=Save("Sector B local loop",P(-3.5f,7),P(-3,20),P(3,20),P(3.5f,7));
            rooms.Level.GeneratorRoute=Save("Sector C local loop",P(6.5f,7),P(12,17),P(6.5f,23),P(6.5f,7));
            // Sample supported points across all sectors without treating them as square rooms.
            // A sample sealed inside a solid block is clear of walls but not part of the maze; keep only reachable ones.
            var reached = new HashSet<Vector2Int>{Cell(f.Circuit[0].position)}; var frontier = new Queue<Vector2Int>(reached);
            while (frontier.Count > 0)
            {
                var c = frontier.Dequeue(); foreach (var d in new[]{Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down})
                { var next = c+d; if(next.x>=0 && next.y>=0 && next.x<width && next.y<depth && open[next.x,next.y] && reached.Add(next)) frontier.Enqueue(next); }
            }
            f.Cells=Enumerable.Range(0,9).SelectMany(x=>Enumerable.Range(0,9).Select(z=>new Vector2Int(x,z)))
                .Where(c=>Clear(new Vector3(-40+c.x*10,0.1f,c.y*10)) && reached.Contains(Cell(new Vector3(-40+c.x*10,0.1f,c.y*10)))).ToArray();
        }
        internal static void RefreshMap(RoomTestRun run, SecurityFloorMap map)
        {
            // Reuse the established map renderer/importer; replace only its fixed-geometry pixels and labels.
            map.GeometryFingerprint=SecurityMapAssets.Fingerprint(run);
            const int size=1800;var pixels=Enumerable.Repeat(new Color32(27,30,27,255),size*size).ToArray();
            int X(float x)=>Mathf.Clamp(Mathf.RoundToInt((x+45)*20),0,size-1);
            int Z(float z)=>Mathf.Clamp(Mathf.RoundToInt((z+5)*20),0,size-1);
            var floors=new[]{new Color32(166,179,145,255),new Color32(153,177,195,255),new Color32(198,165,142,255)};
            foreach(var c in UnityEngine.Object.FindObjectsByType<BoxCollider>().Where(c=>c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy &&
                !c.transform.IsChildOf(run.Exit.DoorLeaf.transform) && c.bounds.min.y<0.5f && c.bounds.max.y>1.45f))
                for(int z=Z(c.bounds.min.z);z<=Z(c.bounds.max.z);z++)for(int x=X(c.bounds.min.x);x<=X(c.bounds.max.x);x++)pixels[z*size+x]=new Color32(32,35,31,255);
            // Shade only the inside of the drawn wings. North-south boundary segments
            // toggle the fill as each row crosses the perimeter of a corridor.
            var edges = run.Session.Rooms.Level.Facility.GetComponentsInChildren<BoxCollider>()
                .Where(c => c.name == "Wing boundary" && c.bounds.size.z > c.bounds.size.x)
                .Select(c => c.bounds).ToArray();
            for(int z=0;z<size;z++)
            {
                float worldZ=(z+0.5f)/20f-5;
                var crossings=edges.Where(b=>worldZ>=b.min.z+0.21f && worldZ<b.max.z-0.21f)
                    .Select(b=>X(b.center.x)).OrderBy(x=>x).ToArray();
                int next=0;
                for(int x=0;x<size;x++)
                {
                    while(next<crossings.Length && crossings[next]<=x)next++;
                    if(pixels[z*size+x].r==27 && (edges.Length==0 || next%2==1))
                        pixels[z*size+x]=floors[x<800?0:x<1000?1:2];
                }
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(SecurityMapAssets.ImagePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SecurityMapAssets.ImagePath,ImportAssetOptions.ForceSynchronousImport);
            map.Title.text="SECTORS A / B / C    N ^";
            map.Legend.text=string.Join("\n",SecurityMapAssets.LabyrinthNames.Select((n,i)=>(i<9?(i+1).ToString():i==9?"E":"S")+"  "+n));
            map.Note.text="A GREEN / B BLUE / C RED: RADIO SECTORS\nCHANGEABLE PASSAGE AT SOUTH JUNCTION\nSTATIC PLAN - NO PLAYER TRACKING";
            EditorUtility.SetDirty(map);
        }
    }
}
