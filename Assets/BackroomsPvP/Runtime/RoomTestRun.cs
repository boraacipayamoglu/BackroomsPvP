using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Neutral test completion and the optional PvP round lifecycle share this scene component.
    [RequireComponent(typeof(NetworkObject))]
    public sealed partial class RoomTestRun : NetworkBehaviour
    {
        public RoomCodeTerminal Terminal;
        public FloorPuzzleSlots PuzzleSlots;
        public RoomSwitch Panel;
        public RoomExitDoor Exit;
        public LanSession Session;
        public Transform PrivateClues;
        public RoomDeviceLayout Devices;
        public bool HasDeviceLayout => Devices!=null && Devices.transform!=transform && Devices.transform.IsChildOf(transform) && Devices.IsValid;
        public static RoomTestRun Active { get; private set; }
        // One atomic value: even = running, odd = complete; each transition invalidates old requests.
        private readonly NetworkVariable<uint> stamp = new NetworkVariable<uint>(2,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public uint Stamp => stamp.Value;
        public bool IsComplete => IsSpawned && (Stamp & 1) != 0;
        private bool isolateExitFixture;
        private readonly CctvPrivacy cctvPrivacy = new CctvPrivacy();
        private bool cctvPrivacyReady;
        public bool RemoteViewPrivacyReady => cctvPrivacyReady;
        public bool CctvReady => HasDeviceLayout && cctvPrivacyReady && TryGetCctvPose(0,out _,out _);
        public bool TryGetCctvPose(int index,out Vector3 position,out Quaternion rotation)
        {
            position=default;rotation=Quaternion.identity;
            return Session!=null && Session.Rooms!=null && Session.Rooms.TryGetCctvPose(index,out position,out rotation);
        }
        public System.Collections.Generic.IReadOnlyList<Renderer> CctvPrivateRenderers => cctvPrivacy.Renderers;
        public bool TryGetCctvSignal(int index,out Vector3 position)
        {
            position=default;
            return Session!=null && Session.Rooms!=null && Session.Rooms.TryGetCctvSignal(index,out position);
        }
        public string CctvFeedName(int index) => Session!=null && Session.Rooms!=null && Session.Rooms.CctvCameras!=null ?
            Session.Rooms.CctvCameras.FeedName(index) : "Unavailable";

        public override void OnNetworkSpawn()
        {
            Active = this;
            InitializeRoundLifecycle();
            if (Exit == null || !Exit.HasValidLanding) Debug.LogError("[BPVP-LEVEL] Exit landing binding is missing or invalid; round start is blocked.");
            if (IsServer) stamp.Value = 2;
            SpawnPvpLobby();
            CreateHoldingMarkers();
            UpdateHoldingMarkers();
            CreateDefense();
            cctvPrivacyReady = cctvPrivacy.Prepare(this);
            CreateCctvWarning();
            CreateCctvStation();
            CreateCctvCameraIndicators();
            SpawnFloorMap();
            SpawnSecurityAccess();
            CreateShiftingWall();
            CreateGates();
            CreateStones();
            ResetGateKeysOnServer();
            ResetFindsOnServer();
            CreateEscapeFinale();
            InitializeFloorProgression();
            if (!RemoteViewPrivacyReady) Debug.LogError("[BPVP-CCTV] Feed privacy unavailable; remote views will show no scene.");
            else if (!CctvReady) Debug.LogError("[BPVP-CCTV] Camera binding unavailable; station feeds are disabled.");
#if UNITY_EDITOR || DEBUG
            // The older collision-only fixture must walk beyond the finish point to check the end wall.
            isolateExitFixture = Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "-exitSmoke") >= 0;
#endif
        }

        public override void OnNetworkDespawn()
        {
            ClearJourneyRoster();
            ClearFloorProgression();
            DespawnPvpLobby();
            DestroyDefense();
            DestroyCctvWarning();
            DestroyCctvStation();
            DestroyCctvCameraIndicators();
            DespawnFloorMap();
            DespawnSecurityAccess();
            DestroyShiftingWall();
            DestroyGates();
            DestroyStones();
            DestroyEscapeFinale();
            cctvPrivacyReady = false; cctvPrivacy.Release();
            DestroyHoldingMarkers();
            if (Active == this) Active = null;
            transitionInProgress = false;acceptedContent=null;acceptedPuzzleId=-1;
        }

        private void Update()
        {
            UpdatePvpLobby();
            UpdateHoldingMarkers();
            UpdateDefenseView();
            UpdateCctvWarning();
            UpdateCctvStation();
            UpdateCctvCameraIndicators();
            UpdateSecurityAccess();
            UpdateEscapeFinale();
            UpdateGateViews();
            UpdateStoneView();
            if (PvpEnabled) { CheckPvpOutcome(); return; }
            if (!IsSpawned || !IsServer || IsComplete || isolateExitFixture ||
                !FloorExitReady || Exit == null || !Exit.IsOpen) return;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (client.PlayerObject == null || !client.PlayerObject.IsSpawned) continue;
                Vector3 feet = client.PlayerObject.transform.position;
                if (Exit.ContainsLanding(feet))
                {
                    if (!RoundLifecycleRules.TryCompleteNeutral(Stamp,out uint nextStamp)) break;
                    stamp.Value = nextStamp;
                    Debug.Log("[BPVP-RUN] Test complete; run=" + (Stamp / 2));
                    break;
                }
            }
        }

        public bool TryRestart()
        {
            if (!IsSpawned || !IsHost || PvpEnabled || transitionInProgress ||
                !RoundLifecycleRules.TryRestartNeutral(Stamp,out uint nextStamp) || !ResetTestWorld()) return false;
            stamp.Value = nextStamp;
            Debug.Log("[BPVP-RUN] Restarted without disconnect; run=" + (Stamp / 2));
            return true;
        }

        private void OnGUI()
        {
            var localPlayer = IsSpawned && IsClient ? NetworkManager.LocalClient?.PlayerObject?.GetComponent<LanPlayer>() : null;
            if (localPlayer != null && localPlayer.CodeWindowOpen) return;
            DrawPvpLobby();
            if (!IsSpawned || !IsClient || !IsComplete) return;
            int depth = GUI.depth;
            GUI.depth = -20;
            GUILayout.BeginArea(new Rect((Screen.width - 400) * 0.5f, (Screen.height - 160) * 0.5f, 400, 160), GUI.skin.box);
            GUILayout.Label("TEST COMPLETE");
            GUILayout.Label("A player reached the exit. Run " + (Stamp / 2) + " finished.");
            GUILayout.Label("Prototype test result - final PvP victory rules come later.");
            if (IsHost)
            {
                if (GUILayout.Button("Restart test")) TryRestart();
            }
            else GUILayout.Label("Waiting for the host to restart.");
            GUILayout.EndArea();
            GUI.depth = depth;
        }
    }
}
