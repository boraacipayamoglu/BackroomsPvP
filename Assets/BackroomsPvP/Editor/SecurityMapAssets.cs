using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class SecurityMapAssets
    {
        public const string ImagePath="Assets/BackroomsPvP/Materials/SecurityFloorMap.png";
        public const string MaterialPath="Assets/BackroomsPvP/Materials/SecurityFloorMap.mat";
        public static readonly string[] Names={"RECEIVING","SECURITY / YOU ARE HERE","HOLDING","RECORDS","AUXILIARY POWER","RELAY","MAINTENANCE","CONTROL","LOADING","EXIT","ENTRANCE"};
        public static readonly string[] LabyrinthNames={"A SOUTH","CONSOLE / YOU ARE HERE","HOLDING","A NORTH","A FAR","B NORTH","B SOUTH","C NORTH","C SOUTH","EXIT","ENTRANCE"};
        public static readonly Vector2[] Positions={new Vector2(-40,20),new Vector2(-27.2f,35.18f),new Vector2(-30,50),new Vector2(-30,60),
            new Vector2(-20,80),new Vector2(0,80),new Vector2(0,40),new Vector2(30,60),new Vector2(40,20),new Vector2(18,0),new Vector2(-10,0)};
        public static Vector3 OnBoard(Vector2 point)=>new Vector3(-0.65f+(point.x/90)*2.22f,((point.y-40)/90)*2.22f,-0.025f);
        private static BoxCollider[] Geometry(RoomTestRun run)=>UnityEngine.Object.FindObjectsByType<BoxCollider>()
            .Where(c=>c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
                (run.Exit.DoorLeaf==null || !c.transform.IsChildOf(run.Exit.DoorLeaf.transform)) &&
                (c.bounds.min.y<=0 && c.bounds.max.y<=0.25f || c.bounds.min.y<0.5f && c.bounds.max.y>1.45f))
            .Where(c=>c.bounds.max.x>=-45 && c.bounds.min.x<=45 && c.bounds.max.z>=-5 && c.bounds.min.z<=85).ToArray();
        public static string Fingerprint(RoomTestRun run)
        {
            Physics.SyncTransforms();
            string Number(float x)=>x.ToString("R",CultureInfo.InvariantCulture);
            var rows=Geometry(run).Select(c=>string.Join("|",new[]{c.bounds.min.x,c.bounds.min.y,c.bounds.min.z,
                c.bounds.max.x,c.bounds.max.y,c.bounds.max.z}.Select(Number))).OrderBy(x=>x,StringComparer.Ordinal);
            using var hash=SHA256.Create();return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n",rows)))).Replace("-","");
        }
        public static void Ensure()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=RoomPrototypeBuilder.ScenePath || rooms==null ||
                run==null || rooms.Level==null || rooms.Level.Facility==null || !rooms.Level.Facility.HasBindings)
                throw new InvalidOperationException("Prepare the saved facility outside Play before authoring its map.");
            var facility=rooms.Level.Facility;
            if(facility.SecurityMap!=null)
            {if(!facility.SecurityMap.HasBindings || facility.SecurityMap.GeometryFingerprint!=Fingerprint(run))
                throw new InvalidOperationException("Repair the authored Security map or explicitly regenerate it after geometry changes; existing data is preserved.");return;}
            if(facility.GetComponentInChildren<SecurityFloorMap>(true)!=null || File.Exists(ImagePath) || File.Exists(MaterialPath))
                throw new InvalidOperationException("Existing map content needs explicit binding; it will not be overwritten.");
            if(rooms.VoiceBounds.LocalMin!=new Vector3(-45,-1,-5) || rooms.VoiceBounds.LocalMax!=new Vector3(45,4,85) ||
                rooms.VoiceBounds.transform.localToWorldMatrix!=Matrix4x4.identity)
                throw new InvalidOperationException("Custom facility bounds: author the map explicitly.");
            string fingerprint=Fingerprint(run);var geometry=Geometry(run);
            const int size=1800;var pixels=Enumerable.Repeat(new Color32(22,28,36,255),size*size).ToArray();
            var colours=new[]{new Color32(153,180,142,255),new Color32(145,175,209,255),new Color32(210,166,143,255)};
            int X(float x)=>Mathf.Clamp(Mathf.RoundToInt((x+45)*20),0,size-1);
            int Z(float z)=>Mathf.Clamp(Mathf.RoundToInt((z+5)*20),0,size-1);
            void Paint(Bounds b,bool floor,Color32 colour)
            {
                for(int z=Z(b.min.z);z<=Z(b.max.z);z++)for(int x=X(b.min.x);x<=X(b.max.x);x++)
                    pixels[z*size+x]=floor?colours[x<800?0:x<1000?1:2]:colour;
            }
            foreach(var c in geometry.Where(c=>c.bounds.max.y<=0.25f))Paint(c.bounds,true,default);
            foreach(var c in geometry.Where(c=>c.bounds.max.y>1.45f))Paint(c.bounds,false,new Color32(36,43,51,255));
            var amber=new Color32(255,206,71,255);
            Paint(new Bounds(new Vector3(-5,0,0),new Vector3(0.7f,0.1f,3)),false,amber);
            foreach(var c in run.Exit.DoorLeaf.GetComponentsInChildren<BoxCollider>())Paint(c.bounds,false,amber);
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(ImagePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(ImagePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(ImagePath);importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaSource=TextureImporterAlphaSource.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.filterMode=FilterMode.Point;importer.SaveAndReimport();
            var diagram=AssetDatabase.LoadAssetAtPath<Texture2D>(ImagePath);
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetTexture("_BaseMap",diagram);material.SetColor("_BaseColor",Color.white);
            AssetDatabase.CreateAsset(material,MaterialPath);
            var root=new GameObject("Security - static public floor map");root.transform.SetParent(facility.transform,false);
            root.transform.SetPositionAndRotation(new Vector3(-27.2f,1.5f,35.265f),Quaternion.Euler(0,180,0));
            var map=root.AddComponent<SecurityFloorMap>();map.Owner=facility;facility.SecurityMap=map;
            map.Diagram=diagram;map.GeometryFingerprint=fingerprint;
            var backing=GameObject.CreatePrimitive(PrimitiveType.Cube);backing.name="Map frame";backing.transform.SetParent(root.transform,false);
            backing.transform.localScale=new Vector3(3.75f,2.65f,0.04f);UnityEngine.Object.DestroyImmediate(backing.GetComponent<Collider>());
            backing.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_ServiceMetal.mat");
            var face=GameObject.CreatePrimitive(PrimitiveType.Quad);face.name="Static geometry diagram";face.transform.SetParent(root.transform,false);
            face.transform.localPosition=new Vector3(-0.65f,0,-0.025f);face.transform.localScale=new Vector3(2.22f,2.22f,1);
            UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());map.Face=face.GetComponent<Renderer>();map.Face.sharedMaterial=material;
            TextMesh Text(string name,string text,Vector3 point,float height,TextAnchor anchor=TextAnchor.MiddleCenter)
            {
                var label=UnityEngine.Object.Instantiate(run.Panel.Label,root.transform);label.name=name;label.text=text;
                label.transform.localPosition=point;label.transform.localRotation=Quaternion.identity;label.transform.localScale=Vector3.one;
                label.fontSize=64;label.characterSize=height;label.anchor=anchor;label.alignment=TextAlignment.Left;label.color=Color.white;
                return label;
            }
            map.Title=Text("Map title","FACILITY / SECURITY    N ^",new Vector3(-1.78f,1.20f,-0.05f),0.02f,TextAnchor.MiddleLeft);
            map.Legend=Text("Public destination legend",string.Join("\n",Names.Select((n,i)=>(i<9?(i+1).ToString():i==9?"E":"S")+"  "+n)),
                new Vector3(0.54f,1.02f,-0.05f),0.0135f,TextAnchor.UpperLeft);
            map.Note=Text("Static map note","GREEN 1 / BLUE 2 / RED 3: RADIO SECTORS\nAMBER: CHANGEABLE PASSAGE\nSTATIC PLAN - NO PLAYER TRACKING",new Vector3(-1.78f,-1.20f,-0.05f),0.008f,TextAnchor.MiddleLeft);
            map.Markers=Positions.Select((p,i)=>Text("Map marker "+i,i<9?(i+1).ToString():i==9?"E":"S",OnBoard(p)+Vector3.back*0.015f,0.018f)).ToArray();
            foreach (var renderer in map.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            EditorUtility.SetDirty(facility);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-SECURITY-MAP] Saved static geometry-derived diagram and public destinations; existing signs/landmarks retained. No player tracking or clues.");
        }
    }
}
