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
        public RoomSwitch Panel;
        public RoomExitDoor Exit;
        public LanSession Session;
        public static RoomTestRun Active { get; private set; }
        // One atomic value: even = running, odd = complete; each transition invalidates old requests.
        private readonly NetworkVariable<uint> stamp = new NetworkVariable<uint>(2,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public uint Stamp => stamp.Value;
        public bool IsComplete => IsSpawned && (Stamp & 1) != 0;
        private bool isolateExitFixture;
        private readonly CctvPrivacy cctvPrivacy = new CctvPrivacy();
        public bool CctvReady { get; private set; }
        public System.Collections.Generic.IReadOnlyList<Renderer> CctvPrivateRenderers => cctvPrivacy.Renderers;

        public override void OnNetworkSpawn()
        {
            Active = this;
            if (Exit == null || !Exit.HasValidLanding) Debug.LogError("[BPVP-LEVEL] Exit landing binding is missing or invalid; round start is blocked.");
            if (IsServer) stamp.Value = 2;
            SpawnPvpLobby();
            CreateHoldingMarkers();
            CreateDefense();
            CctvReady = cctvPrivacy.Prepare(this);
            CreateCctvWarning();
            CreateCctvStation();
            CreateShiftingWall();
            CreateEscapeFinale();
            if (!CctvReady) Debug.LogError("[BPVP-CCTV] Feed privacy unavailable; CCTV will show no scene.");
#if UNITY_EDITOR || DEBUG
            // The older collision-only fixture must walk beyond the finish point to check the end wall.
            isolateExitFixture = Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "-exitSmoke") >= 0;
#endif
        }

        public override void OnNetworkDespawn()
        {
            DespawnPvpLobby();
            DestroyDefense();
            DestroyCctvWarning();
            DestroyCctvStation();
            DestroyShiftingWall();
            DestroyEscapeFinale();
            CctvReady = false; cctvPrivacy.Release();
            if (holdingMarkers != null) Destroy(holdingMarkers);
            if (Active == this) Active = null;
        }

        private void Update()
        {
            UpdatePvpLobby();
            UpdateDefenseView();
            UpdateCctvWarning();
            UpdateCctvStation();
            UpdateEscapeFinale();
            if (PvpEnabled) { CheckPvpOutcome(); return; }
            if (!IsSpawned || !IsServer || IsComplete || isolateExitFixture ||
                Terminal == null || !Terminal.IsSpawned || !Terminal.IsSolved || Exit == null || !Exit.IsOpen) return;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (client.PlayerObject == null || !client.PlayerObject.IsSpawned) continue;
                Vector3 feet = client.PlayerObject.transform.position;
                if (Exit.ContainsLanding(feet))
                {
                    stamp.Value++;
                    Debug.Log("[BPVP-RUN] Test complete; run=" + (Stamp / 2));
                    break;
                }
            }
        }

        public bool TryRestart()
        {
            if (!IsSpawned || !IsHost || PvpEnabled || !IsComplete || !ResetTestWorld()) return false;
            stamp.Value++;
            Debug.Log("[BPVP-RUN] Restarted without disconnect; run=" + (Stamp / 2));
            return true;
        }

        private bool ResetTestWorld()
        {
            if (!IsServer || Session == null || Session.Rooms == null || Terminal == null || Panel == null ||
                Exit == null || !Exit.HasValidLanding) return false;
            // Teleport everyone away from the aperture before putting its collider back.
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (client.PlayerObject == null || !Session.TryGetSpawnPosition(client.ClientId, out var position)) return false;
            }
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                Session.TryGetSpawnPosition(client.ClientId, out var position);
                var player = client.PlayerObject.GetComponent<LanPlayer>();
                player.ResetLifeOnServer();
                player.ResetForRunOnServer(position);
            }
            Terminal.ResetOnServer();
            Panel.ResetOnServer();
            defense.Value = Defense.Reset();
            warning.Value = default;
            station.Value = Station.Change(ulong.MaxValue);
            shiftingWall.Value = Wall.Reset();
            ResetWallCrossings();
            escapeFinale.Value = Finale.Reset();
            return true;
        }

        private void OnGUI()
        {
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
