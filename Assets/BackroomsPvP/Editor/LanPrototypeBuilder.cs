using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class LanPrototypeBuilder
    {
        private const string Root = "Assets/BackroomsPvP";
        public const string ScenePath = Root + "/Scenes/LanConnectionTest.unity";
        internal const string PrefabPath = Root + "/Prefabs/LanPlayer.prefab";

        [MenuItem("BackroomsPvP/Open LAN Test Scene")]
        public static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        // Batch entry point. Existing generated assets are preserved on subsequent runs.
        public static void CreateAssets()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            if (File.Exists(ScenePath))
            {
                ValidateSavedTest();
                Debug.Log("[BPVP] Scene already exists; preserving it.");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material floorMaterial = MaterialAsset("Floor", new Color(0.26f, 0.29f, 0.26f));
            Material wallMaterial = MaterialAsset("Walls", new Color(0.72f, 0.68f, 0.40f));
            Material playerMaterial = MaterialAsset("Player", new Color(0.1f, 0.7f, 0.9f));
            Material markerMaterial = MaterialAsset("Marker", new Color(0.95f, 0.4f, 0.14f));
            Box("Floor", new Vector3(0, -0.25f, 0), new Vector3(20, 0.5f, 20), floorMaterial);
            Box("North wall", new Vector3(0, 1.5f, 10), new Vector3(20, 3, 0.5f), wallMaterial);
            Box("South wall", new Vector3(0, 1.5f, -10), new Vector3(20, 3, 0.5f), wallMaterial);
            Box("East wall", new Vector3(10, 1.5f, 0), new Vector3(0.5f, 3, 20), wallMaterial);
            Box("West wall", new Vector3(-10, 1.5f, 0), new Vector3(0.5f, 3, 20), wallMaterial);
            Box("Orientation marker", new Vector3(0, 0.75f, 5), new Vector3(1.5f, 1.5f, 1.5f), markerMaterial);
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);
            var overview = new GameObject("Overview Camera").AddComponent<Camera>();
            overview.transform.position = new Vector3(0, 13, -13);
            overview.transform.rotation = Quaternion.Euler(45, 0, 0);
            overview.clearFlags = CameraClearFlags.SolidColor;
            overview.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            overview.gameObject.AddComponent<AudioListener>();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                var player = new GameObject("LanPlayer");
                player.AddComponent<NetworkObject>();
                var networkTransform = player.AddComponent<NetworkTransform>();
                networkTransform.SyncScaleX = networkTransform.SyncScaleY = networkTransform.SyncScaleZ = false;
                networkTransform.SyncRotAngleX = networkTransform.SyncRotAngleZ = false;
                var controller = player.AddComponent<CharacterController>();
                controller.height = 2;
                controller.radius = 0.35f;
                controller.center = new Vector3(0, 1, 0);
                controller.enabled = false;
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(player.transform, false);
                body.transform.localPosition = Vector3.up;
                UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().sharedMaterial = playerMaterial;
                var cameraObject = new GameObject("Local Camera");
                cameraObject.transform.SetParent(player.transform, false);
                cameraObject.transform.localPosition = new Vector3(0, 1.65f, 0);
                var camera = cameraObject.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.fieldOfView = 75;
                camera.enabled = false;
                cameraObject.AddComponent<AudioListener>().enabled = false;
                var movement = player.AddComponent<LanPlayer>();
                movement.LocalCamera = camera;
                movement.BodyRenderer = body.GetComponent<Renderer>();
                prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
                UnityEngine.Object.DestroyImmediate(player);
            }

            var network = new GameObject("LAN Session");
            var transport = network.AddComponent<UnityTransport>();
            var manager = network.AddComponent<NetworkManager>();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.PlayerPrefab = prefab;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.EnableSceneManagement = true;
            manager.NetworkConfig.TickRate = 30;
            manager.NetworkConfig.ProtocolVersion = 1;
            // The default PlayerPrefab is registered automatically by NetworkManager.
            network.AddComponent<LanSession>().OverviewCamera = overview;
            network.AddComponent<LanSmokeProbe>();
            PlayerSettings.productName = "BackroomsPvP";
            PlayerSettings.runInBackground = true;
            // The runnable build entry point below passes its scene explicitly.
            // Keep the template scene available and select the test scene first in Build Profiles.
            var previous = EditorBuildSettings.scenes;
            var scenes = new EditorBuildSettingsScene[previous.Length + 1];
            scenes[0] = new EditorBuildSettingsScene(ScenePath, true);
            Array.Copy(previous, 0, scenes, 1, previous.Length);
            EditorBuildSettings.scenes = scenes;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            ValidateSavedTest();
            PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            Debug.Log("[BPVP] Created LAN scene and player prefab.");
        }

        internal static void ValidateSavedTest()
        {
            if (!File.Exists(ScenePath)) throw new FileNotFoundException("The saved LAN test scene is missing.", ScenePath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || prefab.GetComponent<NetworkObject>() == null)
                throw new InvalidOperationException("LAN player prefab or NetworkObject is missing.");
            var serialized = new SerializedObject(prefab.GetComponent<NetworkObject>());
            uint hash = serialized.FindProperty("GlobalObjectIdHash").uintValue;
            if (hash == 0) throw new InvalidOperationException("NGO prefab hash is zero; reimport the prefab before building.");
            Debug.Log("[BPVP] Validated player prefab hash=" + hash);
        }

        [MenuItem("BackroomsPvP/Build Windows LAN Test")]
        public static void BuildWindows()
        {
            RulesAssemblyChecks.Run();
            VoicePanelChecks.Run();
            VoiceScopeChecks.Run();
            VoiceRevisionChecks.Run();
            InputSequenceChecks.Run();
            ViewPositionChecks.Run();
            ValidateSavedTest();
            string[] args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-lanBuildOutput");
            string output = outputIndex >= 0 && outputIndex + 1 < args.Length ? args[outputIndex + 1]
                : Path.GetFullPath("Builds/LanPrototype/BackroomsPvP.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("LAN build failed: " + report.summary.result);
            Debug.Log("[BPVP] BUILD SUCCEEDED: " + output);
        }

        internal static Material MaterialAsset(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is missing.");
            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static void Box(string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
