using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP.Editor
{
    public static class IndustrialLabyrinthAssets
    {
        private const string Folder = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth";
        private const string MeshPath = Folder + "/SurfaceMeshes.asset";
        private const string GeometryName = "Continuous labyrinth partitions";
        private const string LandmarkRootName = "Industrial landmarks";

        [MenuItem("BackroomsPvP/Layout Trial/Apply Industrial Labyrinth Polish")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before editing the labyrinth.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var facility = run.Session.Rooms.Level.Facility;
            var geometry = facility.transform.Find(GeometryName);
            if (!facility.IsLabyrinth || geometry == null || run.Security == null)
                throw new InvalidOperationException("Prepare the labyrinth and security access before applying its finish.");
            string collision = SecurityMapAssets.Fingerprint(run);

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/BackroomsPvP/Materials", "IndustrialLabyrinth");
            IndustrialSurfaceTextures.Author(Folder);
            var walls = Material("Cast Concrete", "Concrete", new Color(0.91f, 0.9f, 0.86f), 0, 0.23f, 0.78f);
            var floor = Material("Worn Concrete Floor", "Concrete", new Color(0.55f, 0.57f, 0.59f), 0, 0.23f, 0.46f);
            var ceiling = Material("Steel Ceiling", "CeilingPanel", new Color(0.66f, 0.7f, 0.72f), 0.24f, 0.28f, 0.3f);
            var steel = Material("Slate Steel", "BrushedSteel", new Color(0.39f, 0.49f, 0.53f), 0.35f, 0.36f, 0.4f);
            var yellow = Material("Safety Yellow", "BrushedSteel", new Color(1f, 0.80f, 0.17f), 0.07f, 0.36f, 0.34f);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);

            void Surface(Transform surface, Material material, float tileMetres)
            {
                var mesh = surface.GetComponent<MeshFilter>();
                mesh.sharedMesh = TiledCube(mesh.sharedMesh, surface.lossyScale, tileMetres, meshes);
                surface.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            foreach (Transform surface in geometry)
            {
                if (surface.name == "One continuous 90m carpet" || surface.name == "Concrete slab")
                {
                    surface.name = "Concrete slab";
                    Surface(surface, floor, 4.6f);
                }
                else if (surface.name == "One continuous ceiling") Surface(surface, ceiling, 2.8f);
                else if (surface.name.EndsWith(" header", StringComparison.Ordinal)) Surface(surface, yellow, 1.5f);
                else if (surface.name.StartsWith("Ceiling seam ", StringComparison.Ordinal)) surface.GetComponent<MeshRenderer>().enabled = false;
                else if (Mathf.Approximately(surface.localScale.y, 3f))
                    Surface(surface, surface.name == "Console and static map backing" ? steel : walls, 3.2f);
            }
            foreach (var door in run.Security.Doors) Surface(door.transform, steel, 1.7f);
            Surface(run.Security.transform.Find("Security card stand"), steel, 1.2f);
            Surface(run.Security.Card.transform, yellow, 1f);
            foreach (Transform surface in run.Exit.transform)
            {
                if (surface.name.StartsWith("Exit frame", StringComparison.Ordinal) || surface.name.StartsWith("Exit landing side", StringComparison.Ordinal) ||
                    surface.name == "Exit landing end") Surface(surface, walls, 3.2f);
                else if (surface.name == "Exit lintel" || surface == run.Exit.DoorLeaf.transform) Surface(surface, steel, 1.7f);
            }

            if (facility.transform.Find(LandmarkRootName) == null)
            {
                var landmarks = Child(LandmarkRootName, facility.transform);
                void Panel(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
                {
                    var part = Primitive(parent, name, PrimitiveType.Cube, position, scale);
                    Surface(part, material, 1.45f);
                }

                var entry = Child("Yellow entrance frame", landmarks);
                Panel(entry, "Recessed steel backing", new Vector3(-10.7f, 1.44f, -4.756f), new Vector3(4.5f, 2.74f, 0.055f), steel);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -10.7f + side * 2.07f;
                    Panel(entry, "Yellow jamb", new Vector3(x, 1.46f, -4.698f), new Vector3(0.27f, 2.65f, 0.12f), yellow);
                    Panel(entry, "Steel kick guard", new Vector3(x, 0.37f, -4.623f), new Vector3(0.33f, 0.53f, 0.06f), steel);
                }
                Panel(entry, "Yellow crossbeam", new Vector3(-10.7f, 2.68f, -4.686f), new Vector3(4.4f, 0.22f, 0.15f), yellow);
                Panel(entry, "Inset panel", new Vector3(-10.7f, 1.29f, -4.712f), new Vector3(3.62f, 2.2f, 0.052f), steel);
                var fluorescent = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_Fluorescent.mat");
                Panel(entry, "Header lamp", new Vector3(-10.7f, 2.49f, -4.606f), new Vector3(1.7f, 0.075f, 0.07f), fluorescent);

                var security = Child("Steel security frontage", landmarks);
                Panel(security, "Security header", new Vector3(-29.5f, 2.918f, 35.196f), new Vector3(10.15f, 0.135f, 0.15f), steel);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -29.5f + side * 4.83f;
                    Panel(security, "Security side frame", new Vector3(x, 1.48f, 35.205f), new Vector3(0.32f, 2.82f, 0.17f), steel);
                    Panel(security, "Yellow frame marker", new Vector3(x, 2.41f, 35.313f), new Vector3(0.23f, 0.46f, 0.055f), yellow);
                }

                var pipes = Child("Three yellow risers", landmarks);
                Panel(pipes, "Pipe mounting panel", new Vector3(35.1f, 1.51f, 54.264f), new Vector3(2.62f, 2.85f, 0.075f), steel);
                for (int i = 0; i < 3; i++)
                {
                    float x = 34.4f + i * 0.7f;
                    var pipe = Primitive(pipes, "Painted riser " + (i + 1), PrimitiveType.Cylinder,
                        new Vector3(x, 1.53f, 54.475f), new Vector3(0.33f, 1.38f, 0.33f));
                    pipe.GetComponent<MeshRenderer>().sharedMaterial = yellow;
                    foreach (float y in new[] { 0.52f, 2.32f })
                    {
                        var clamp = Primitive(pipes, "Steel pipe collar", PrimitiveType.Cylinder,
                            new Vector3(x, y, 54.475f), new Vector3(0.415f, 0.063f, 0.415f));
                        clamp.GetComponent<MeshRenderer>().sharedMaterial = steel;
                    }
                }
            }

            Physics.SyncTransforms();
            if (collision != SecurityMapAssets.Fingerprint(run)) throw new InvalidOperationException("Visual polish changed the labyrinth collision fingerprint.");
            CheckWiring();
            SecurityAccessAssets.CheckWiring();
            CctvCameraAssets.CheckWiring();
            LevelPresentationChecks.Run();
            SecurityMapChecks.Run();
            LevelBlockoutChecks.Run();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var facility = run.Session.Rooms.Level.Facility;
            var landmarks = facility.transform.Find(LandmarkRootName);
            if (landmarks == null || landmarks.childCount != 3 || landmarks.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Expected three visual landmarks without additional collision.");
            var geometry = facility.transform.Find(GeometryName);
            var surfaces = geometry.Cast<Transform>().Where(surface => Mathf.Approximately(surface.localScale.y, 3f) ||
                surface.name == "Concrete slab" || surface.name == "One continuous ceiling");
            foreach (var surface in surfaces)
            {
                var material = surface.GetComponent<MeshRenderer>().sharedMaterial;
                if (material.GetTexture("_BaseMap") == null || material.GetTexture("_BumpMap") == null ||
                    AssetDatabase.GetAssetPath(surface.GetComponent<MeshFilter>().sharedMesh) != MeshPath)
                    throw new InvalidOperationException("Industrial surface is missing tiled maps: " + surface.name);
            }
            Debug.Log("[BPVP-INDUSTRIAL] PASS three landmarks, tiled surfaces, original collision fingerprint and saved Security map.");
        }

        public static void ApplyAndPreview()
        {
            Apply();
            Preview();
        }

        public static void Preview()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            const int width = 1440, height = 900;
            string output = Path.Combine(LocalPvpClients.Root, "TestResults/IndustrialLabyrinth");
            Directory.CreateDirectory(output);
            var root = new GameObject("Temporary industrial labyrinth preview camera");
            var camera = root.AddComponent<Camera>();
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var labels = new List<(MeshRenderer renderer, Material original, Material temporary)>();
            try
            {
                foreach (var label in UnityEngine.Object.FindObjectsByType<WorldLabel>())
                {
                    if (label.DepthShader == null) continue;
                    var renderer = label.GetComponent<MeshRenderer>();
                    var font = label.GetComponent<TextMesh>().font;
                    var temporary = new Material(renderer.sharedMaterial) { shader = label.DepthShader, mainTexture = font.material.mainTexture };
                    labels.Add((renderer, renderer.sharedMaterial, temporary));
                    renderer.sharedMaterial = temporary;
                }
                camera.fieldOfView = 66;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 150;
                camera.cullingMask = ~(1 << CctvRules.HiddenLayer);
                camera.targetTexture = target;
                bool firstFrame = true;

                Shot("02-corridor", new Vector3(-14f, 1.65f, 19f), new Vector3(-7f, 1.55f, 28f));
                Shot("03-security", new Vector3(-30.5f, 1.65f, 41f), new Vector3(-29.5f, 1.64f, 35.2f));
                Shot("04-risers", new Vector3(36.6f, 1.65f, 58.3f), new Vector3(35.1f, 1.62f, 54.3f));
                Shot("01-entrance", new Vector3(-9.15f, 1.65f, 0.65f), new Vector3(-10.8f, 1.55f, -4.7f));
                Shot("05-turn", new Vector3(4.5f, 1.65f, 23.5f), new Vector3(14f, 1.6f, 42f));

                void Shot(string name, Vector3 eye, Vector3 focus)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                    if (firstFrame)
                    {
                        // The batch Editor's first render can use materials still being prepared.
                        camera.Render();
                        firstFrame = false;
                    }
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
                }
            }
            finally
            {
                foreach (var label in labels)
                {
                    label.renderer.sharedMaterial = label.original;
                    UnityEngine.Object.DestroyImmediate(label.temporary);
                }
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("[BPVP-INDUSTRIAL] PASS rendered five industrial labyrinth reference views.");
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Transform Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.SetPositionAndRotation(position, Quaternion.identity);
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            return part.transform;
        }

        private static Material Material(string name, string texture, Color color, float metallic, float smoothness, float relief)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_BumpScale", relief);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "Color.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "Normal.png"));
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh TiledCube(Mesh source, Vector3 size, float metres, Dictionary<string, Mesh> meshes)
        {
            string name = FormattableString.Invariant($"Cube {size.x:R} {size.y:R} {size.z:R} tile {metres:R}");
            if (meshes.TryGetValue(name, out var existing)) return existing;
            var mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = name;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                var point = Vector3.Scale(vertices[i], size) / metres;
                Vector3 tangent = tangents[i];
                var bitangent = Vector3.Cross(normals[i], tangent) * tangents[i].w;
                uv[i] = new Vector2(Vector3.Dot(point, tangent), Vector3.Dot(point, bitangent));
            }
            mesh.uv = uv;
            if (meshes.Count == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
            else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            meshes.Add(name, mesh);
            return mesh;
        }
    }
}
