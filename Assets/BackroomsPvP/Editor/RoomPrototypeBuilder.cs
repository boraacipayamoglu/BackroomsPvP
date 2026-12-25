using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP.Editor
{
    public static class RoomPrototypeBuilder
    {
        public const string ScenePath = "Assets/BackroomsPvP/Scenes/RoomGreybox.unity";

        [MenuItem("BackroomsPvP/Open Room Greybox")]
        public static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        internal static bool OpenSceneForMigration()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            CreateAssets();
            EditorSceneManager.OpenScene(ScenePath);
            RoomSpawnAssets.EnsureSpawns();
            FloorCommunicationAssets.Ensure();
            VoiceBoundsAssets.Ensure();
            RoomCaptureAssets.Ensure();
            InteractionAssets.EnsurePanel();
            PuzzleClueAssets.EnsureClues();
            CodeTerminalAssets.EnsureTerminal();
            PuzzleClueAssets.BindTerminal();
            ExitDoorAssets.EnsureExit();
            TestRunAssets.EnsureRun();
            FloorProgressAssets.Ensure();
            CluePrivacyAssets.Ensure();
            DefensePresentationAssets.Ensure();
            ShiftingWallAssets.Ensure();
            LevelBlockoutAssets.Ensure();
            ServiceLoopAssets.Ensure();
            RoomDeviceAssets.Ensure();
            FacilityLevelAssets.Ensure();
            CctvCameraAssets.Ensure();
            PvpEntryAssets.Ensure();
            SecurityMapAssets.Ensure();
            FloorContentAssets.Ensure();
            return true;
        }

        public static void CreateAssets()
        {
            if (File.Exists(ScenePath)) return; // Preserve user edits.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LanPrototypeBuilder.PrefabPath);
            if (prefab == null) throw new InvalidOperationException("The existing LAN player prefab is required.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var walls = LanPrototypeBuilder.MaterialAsset("Walls", new Color(0.72f, 0.68f, 0.4f));
            var colors = new[] { new Color(0.32f, 0.37f, 0.30f), new Color(0.29f, 0.34f, 0.40f), new Color(0.40f, 0.32f, 0.28f) };
            for (int room = 1; room <= 3; room++)
            {
                float x = (room - 2) * RoomLayout.RoomWidth;
                var floor = LanPrototypeBuilder.MaterialAsset("Room" + room + "Floor", colors[room - 1]);
                LanPrototypeBuilder.Box("Room " + room + " floor", new Vector3(x, -0.25f, 0), new Vector3(10, 0.5f, 10), floor);
                var sign = new GameObject("Room " + room + " sign").AddComponent<TextMesh>();
                sign.text = "ROOM " + room;
                sign.anchor = TextAnchor.MiddleCenter; sign.alignment = TextAlignment.Center;
                sign.characterSize = 0.18f; sign.fontSize = 64; sign.color = Color.black;
                sign.transform.position = new Vector3(x, 2.1f, 4.82f);
            }
            LanPrototypeBuilder.Box("North wall", new Vector3(0, 1.5f, 5.15f), new Vector3(30.6f, 3, 0.3f), walls);
            LanPrototypeBuilder.Box("South wall", new Vector3(0, 1.5f, -5.15f), new Vector3(30.6f, 3, 0.3f), walls);
            foreach (float x in new[] { -15.15f, 15.15f })
                LanPrototypeBuilder.Box("End wall " + x, new Vector3(x, 1.5f, 0), new Vector3(0.3f, 3, 10), walls);
            foreach (float x in new[] { -5f, 5f })
            {
                foreach (float z in new[] { -3.25f, 3.25f })
                    LanPrototypeBuilder.Box("Partition " + x + " " + z, new Vector3(x, 1.5f, z), new Vector3(0.3f, 3, 3.5f), walls);
                LanPrototypeBuilder.Box("Door lintel " + x, new Vector3(x, 2.75f, 0), new Vector3(0.3f, 0.5f, 3), walls);
            }
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.5f;
            light.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);
            var overview = new GameObject("Overview Camera").AddComponent<Camera>();
            overview.transform.position = new Vector3(0, 23, -20);
            overview.transform.rotation = Quaternion.Euler(48, 0, 0);
            overview.clearFlags = CameraClearFlags.SolidColor;
            overview.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            overview.gameObject.AddComponent<AudioListener>();
            var network = new GameObject("Room Session");
            var rooms = network.AddComponent<RoomLayout>();
            var transport = network.AddComponent<UnityTransport>();
            var manager = network.AddComponent<NetworkManager>();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.PlayerPrefab = prefab;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.EnableSceneManagement = true;
            manager.NetworkConfig.TickRate = 30;
            manager.NetworkConfig.ProtocolVersion = 1;
            var session = network.AddComponent<LanSession>();
            session.Rooms = rooms; session.OverviewCamera = overview;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-ROOM] Created fixed three-room scene.");
        }

        [MenuItem("BackroomsPvP/Build Windows Room Test")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, LocalPvpClients.PlayerPathFor(false));

        [MenuItem("BackroomsPvP/Build Mac Room Test")]
        public static void BuildMac() => LanMacBuilder.WithAppleSilicon(() => Build(BuildTarget.StandaloneOSX, LocalPvpClients.PlayerPathFor(true)));

        private static void Build(BuildTarget target, string defaultOutput)
        {
            RulesAssemblyChecks.Run();
            JourneyDisconnectChecks.Run();
            LanIdentityChecks.Run();
            JourneyRosterChecks.Run();
            VoicePanelChecks.Run();
            FrameLimitChecks.Run();
            VoiceScopeChecks.Run();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            FloorCommunicationAssets.CheckWiring();
            RoomSpawnChecks.Run();
            VoiceBoundsChecks.Run();
            VoiceBoundsAssets.CheckWiring();
            FloorTwoVoiceAssets.CheckWiring();
            CaptureBindingChecks.Run();
            RoomCaptureAssets.CheckWiring();
            RoundLifecycleChecks.Run();
            PuzzleMappingChecks.Run();
            SymbolMessageChecks.Run();
            PvpLobbyChecks.Run();
            AttackGeometryChecks.Run();
            CaptureChecks.Run();
            EscapeChecks.Run();
            EscapeFinaleChecks.Run();
            DefenseChecks.Run();
            PuzzleMappingChecks.CheckWiring();
            CluePrivacyChecks.Run();
            CluePrivacyChecks.CheckSetupIdempotence();
            DefensePresentationChecks.Run();
            CctvCameraChecks.Run();
            CctvCameraAssets.CheckWiring();
            PvpEntryChecks.Run();
            SecurityMapChecks.Run();
            FloorContentChecks.Run();
            FloorProgressChecks.Run();
            FloorPuzzleSlotChecks.Run();
            LevelPresentationChecks.Run();
            CctvFinishAssets.CheckWiring(UnityEngine.Object.FindAnyObjectByType<RoomTestRun>());
            SecurityAccessAssets.CheckWiring();
            IndustrialLabyrinthAssets.CheckWiring();
            LabyrinthFitAssets.CheckWiring();
            LabyrinthWallFixAssets.CheckWiring();
            HandheldMapAssets.CheckWiring();
            NewFloorOneAssets.CheckSaved();
            NewFloorOneAssets.CheckLayout();
            ChaseChecks.Run();
            GateRulesChecks.Run();
            BodyRulesChecks.Run();
            GateKeyChecks.Run();
            FindChecks.Run();
            HandChecks.Run();
            NewFloorOneAssets.CheckHandFrames();
            StonePuzzleChecks.Run();   // the stone puzzle's rules are in the game since part 1
            ChaseAssets.CheckWiring();
            LevelBlockoutChecks.Run();
            DefenseZoneChecks.Run();
            TestRunAssets.CheckRun();
            CctvChecks.Run(); CctvChecks.CheckWiring();
            CctvWarningChecks.Run();
            ExitDoorAssets.CheckExit();
            ExitLandingChecks.Run();
            CodeTerminalAssets.CheckTerminal();
            InteractionAssets.CheckPanel();
            RoomLayoutChecks.Run();
            ShiftingWallPresentationChecks.Run();
            ShiftingWallChecks.Run();
            AutomaticWallChecks.Run();
            InputSequenceChecks.Run();
            ViewPositionChecks.Run();
            SpectatorViewChecks.Run();
            VoiceAudioChecks.Run();
            VoiceRevisionChecks.Run();
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-lanBuildOutput");
            string output = index >= 0 && index + 1 < args.Length ? args[index + 1] : defaultOutput;
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            // Input System temporarily changes preloadedAssets during BuildPlayer and restores it later.
            // Fingerprint the saved authoring inputs before those build callbacks run.
            string[] sourceInputs = LocalPvpClients.SourceInputs();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = output,
                target = target, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Room build failed: " + report.summary.result);
            // Persist the Input System's restored preloaded assets before another Play session validates the client.
            AssetDatabase.SaveAssets();
            LocalPvpClients.WriteReceipt(output, sourceInputs);
            Debug.Log("[BPVP-LOCAL-CLIENT] Saved authoring-source and runtime receipt.");
            Debug.Log("[BPVP-ROOM] BUILD SUCCEEDED: " + output);
        }
    }
}
