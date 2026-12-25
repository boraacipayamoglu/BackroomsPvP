using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<PvpLobbyState> lobby = new NetworkVariable<PvpLobbyState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public PvpLobbyState Lobby => lobby.Value;
        public bool PvpEnabled => IsSpawned && Lobby.Phase != PvpPhase.TechnicalTest;
        public bool PvpRunning => PvpEnabled && Lobby.Phase == PvpPhase.Running;
        public bool JourneyInProgress => IsSpawned && Lobby.InProgress;
        public bool BetweenFloors => IsSpawned && Lobby.Phase == PvpPhase.Intermission;
        public bool GameplayOpen => !transitionInProgress && !IsComplete && (!PvpEnabled || PvpRunning);
        public VoiceRole AssignedRole(ulong clientId)
        {
            if (!PvpRunning) return VoiceRole.Unknown;
            if (!IsServer) return Lobby.RoleOf(clientId);
            if (acceptedJourneyRoster == null || !acceptedJourneyRoster.IsOpen ||
                !acceptedJourneyRoster.TryGetConnection(clientId, out var member) ||
                member.Mode != JourneyConnectionMode.RoundPlayer) return VoiceRole.Unknown;
            return member.OriginalRole == JourneyRosterRole.Monster ? VoiceRole.Monster : VoiceRole.Survivor;
        }

        private void SpawnPvpLobby()
        {
#if UNITY_EDITOR || DEBUG
            showTrialOptions = trialFans = holdingSharedTurn = fanStartNorth = false;
            trialMonsterIndex = 0;
            trialMessage = "";
#endif
            lobby.OnValueChanged += LobbyChanged;
            if (IsServer)
            {
                lobby.Value = Session != null && Session.UsePvpLobby ? PvpLobbyState.Empty : default;
                NetworkManager.OnClientDisconnectCallback += PvpDisconnected;
            }
            UpdateFloorSigns(Lobby);
        }

        private void DespawnPvpLobby()
        {
            lobby.OnValueChanged -= LobbyChanged;
            UpdateFloorSigns(default);
            if (NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= PvpDisconnected;
        }

        private void LobbyChanged(PvpLobbyState previous, PvpLobbyState current)
        {
            UpdateFloorSigns(current);
            if (IsServer && current.Phase == PvpPhase.Running &&
                NetworkManager.ConnectedClients.TryGetValue(current.Monster, out var client) && client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<LanPlayer>(out var monster)) monster.TurnOffFlashlightOnServer();
            UpdateHoldingMarkers();
            DrawSecurityAccess(security.Value);
            DrawFloorMap();
            if (Session != null) Session.GetComponent<LanVoice>()?.PvpStateChanged();
        }

        private void UpdateFloorSigns(PvpLobbyState state)
        {
            // A round shows its layout; the lobby and the elevator ride show today's Floor 1.
            byte shown = state.Phase == PvpPhase.Running ? state.Layout : FloorLayouts.Base;
            ApplyLayout(shown);
            var manager = NetworkManager;
            Session?.Rooms?.ShownLayout?.ApplyLight(manager != null && manager.IsConnectedClient && state.Monster == manager.LocalClientId);
            if (Elevator != null)
            {
                Elevator.gameObject.SetActive(state.Floor == 1 && state.InProgress);
                Exit?.RefreshLabel();
            }
            var signs = Session != null && Session.Rooms != null ? Session.Rooms.FloorTwoSigns : null;
            if (signs != null) signs.SetActive(shown == FloorLayouts.Ventilation);
        }

        // Shows one layout (FloorLayouts). A showing layout is hidden first, so today's floor gets its own places back.
        private void ApplyLayout(byte id)
        {
            var rooms = Session != null ? Session.Rooms : null;
            if (rooms == null) return;
            var target = rooms.LayoutFor(id);
            var shown = rooms.ShownLayout;
            if (shown == target || target != null && !target.HasBindings(rooms)) return;
            if (shown != null) shown.Show(false);
            if (target != null) target.Show(true);
            if (wallView != null)
            {
                ShowWall();
                wallView.Relocate();
                ApplyWallPose();
            }
            if (defenseView != null) PlaceDefense();
            if (stationRoot != null) PlaceCctvStation();
            if (cameraIndicatorRoot != null) PlaceCctvCameras();
            cardStand = target != null ? target.CardStand.position : baseCardStand;
            Physics.SyncTransforms();
        }

        private PvpLobbyState ReadRoster(PvpLobbyState state, ulong excluded = ulong.MaxValue)
        {
            var ids = new List<ulong>(4);
            foreach (var client in NetworkManager.ConnectedClients.Values)
                if (client.ClientId != excluded && Session.IsPlayerReady(client.ClientId) &&
                    client.PlayerObject != null && client.PlayerObject.IsSpawned)
                    ids.Add(client.ClientId);
            ids.Sort();
            state.Player0 = ids.Count > 0 ? ids[0] : ulong.MaxValue;
            state.Player1 = ids.Count > 1 ? ids[1] : ulong.MaxValue;
            state.Player2 = ids.Count > 2 ? ids[2] : ulong.MaxValue;
            state.Player3 = ids.Count > 3 ? ids[3] : ulong.MaxValue;
            return state;
        }

        private void UpdatePvpLobby()
        {
            if (IsServer && PvpEnabled && !JourneyInProgress && !NetworkManager.ShutdownInProgress)
            {
                var current = ReadRoster(Lobby);
                if (!current.Equals(Lobby)) lobby.Value = current;
            }
        }

        public bool TryStartPvpRound()
        {
            return StartPvpRound(Random.Range(0, 4));
        }

        public bool TryStartJourney()
        {
            return StartPvpRound(Random.Range(0, 4), twoFloors: true);
        }

        // One round on the new Floor 1 (decision 128, step 1b).
        public bool TryStartNewFloorRound() => StartPvpRound(Random.Range(0, 4), false, FloorLayouts.NewFloorOne);

        private bool StartPvpRound(int monsterIndex, bool twoFloors = false, byte layout = FloorLayouts.Base)
        {
            // A journey starts on today's Floor 1; a one-floor round may show any authored layout.
            if (twoFloors && layout != FloorLayouts.Base || layout != FloorLayouts.Base && Session?.Rooms?.LayoutFor(layout) == null ||
                (twoFloors && Elevator == null) || !IsHost || !PvpEnabled || JourneyInProgress || transitionInProgress || NetworkManager.ShutdownInProgress ||
                NetworkManager.ConnectedClients.Count != LanSession.PlayerLimit) return false;
            var current = ReadRoster(Lobby);
            if (!RoundLifecycleRules.TryStart(current,Stamp,monsterIndex,out var started,out uint nextStamp) ||
                !TryPrepareJourneyRoster(started,out var roster)) return false;
            started.Floor = twoFloors ? (byte)1 : (byte)0;
            started.Layout = layout;
            if (!ResetTestWorld(started)) return false;
            acceptedJourneyRoster?.Close(); acceptedJourneyRoster = roster;
            stamp.Value = nextStamp; // New generation invalidates all previously queued gameplay requests.
            lobby.Value = started;
            Debug.Log("[BPVP-LOBBY] Started role test round=" + started.Round + " monster=" + started.Monster + " layout=" + started.Layout);
            return true;
        }

        public bool TryEndPvpRound()
        {
            if (!IsHost || !JourneyInProgress || NetworkManager.ShutdownInProgress) return false;
            return EndPvpRound(PvpStopReason.HostEnded, ulong.MaxValue);
        }

        // As tall as its lines, which Unity measures while it draws them. In a low window the panel goes up, so that it ends above
        // the boxes at the bottom.
        private static float roleLines;
        private static Rect RolePanel
        {
            get
            {
                var manager = Active != null ? Active.NetworkManager : null;
                var player = manager != null && manager.IsConnectedClient && manager.LocalClient.PlayerObject != null
                    ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
                float lines = Mathf.Max(110, roleLines);
                return player != null && player.CctvAllowed ? SeatPanel(Screen.height) :
                    player != null && player.SpectatingAllowed ? new Rect(10, 250, 340, 240) :
                    new Rect(10, Mathf.Clamp(Screen.height - 195 - lines, 250, 395), 340, lines);
            }
        }
        // At the Security seat it has the most rows, and they end this far under its top.
        public const int SeatRows = 300;
        public static Rect SeatPanel(int height) => new Rect(10, 250, 340, Mathf.Min(330, height - 260));
        public static bool IsOverPvpPanel(Vector2 position) => Active != null && Active.PvpRunning &&
            RolePanel.Contains(new Vector2(position.x, Screen.height - position.y));

        private void DrawPvpLobby()
        {
            if (!PvpEnabled || !IsClient) return;
            if (PvpRunning)
            {
                GUILayout.BeginArea(RolePanel, GUI.skin.box);
                var local = NetworkManager.LocalClient.PlayerObject != null ? NetworkManager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
                string role = local != null && local.RejoinedSpectator ? "Spectator" : AssignedRole(NetworkManager.LocalClientId).ToString();
                GUILayout.Label("You: " + role);
                if (local != null && FindSetShown == null && HasFloorMap(local.OwnerClientId)) GUILayout.Label("Hold M to read your map");
                if (local != null && HasSecurityCard(local.OwnerClientId)) GUILayout.Label("Carrying the security card");
                if (local != null && local.CctvAllowed) local.DrawCctvControls();
                else if (local != null && local.SpectatingAllowed) local.DrawSpectatorControls();
                else if (DrawStoneHud(local)) GUILayout.Label(FloorExitReady ?
                    "Exit open: gather all free survivors on the landing.\nPrisoners do not block a survivor victory." :
                    AssignedRole(NetworkManager.LocalClientId) == VoiceRole.Monster ? "The survivors look for a key to the exit." :
                    "Find the stone wall and the exit key, then open the exit.");
                else if (Lobby.Floor == 1) GUILayout.Label(FloorExitReady ?
                    "Elevator open. Gather all free survivors inside." : "Solve the code to open the elevator.");
                else GUILayout.Label(FloorExitReady ?
                    "Exit open: gather all free survivors on the landing.\nPrisoners do not block a survivor victory." :
                    "Solve the puzzle, then gather at the exit.\nPrisoners do not block a survivor victory.");
#if UNITY_EDITOR || DEBUG
                if (IsHost && Debug.isDebugBuild && local != null && !local.CctvAllowed && !local.SpectatingAllowed) GUILayout.Label(HostJumpHelp);
#endif
                if (IsHost && GUILayout.Button("End test / return to lobby")) TryEndPvpRound();
                if (!IsHost) GUILayout.Label("Host can end this test.");
                if (Event.current.type == EventType.Repaint) roleLines = GUILayoutUtility.GetLastRect().yMax + 8;
                GUILayout.EndArea();
                return;
            }
            if (BetweenFloors)
            {
                float width = Mathf.Min(Screen.width - 16, 340);
                GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, Screen.height - 145, width, 138), GUI.skin.box);
                GUILayout.Label($"DESCENDING TO FLOOR 2     {elevatorReady.Value} / {elevatorParty.Value} ready");
                GUILayout.Label("Enable your microphone, then hold V to talk with everyone.");
                var player = NetworkManager.LocalClient.PlayerObject?.GetComponent<LanPlayer>();
                bool enabled = GUI.enabled;
                bool confirmed = player != null && player.ElevatorReadyFor(Stamp);
                GUI.enabled = enabled && player != null && !confirmed;
                if (GUILayout.Button(confirmed ? "Ready - waiting for the group" : "Ready for Floor 2")) player.ConfirmElevatorReady();
                GUI.enabled = enabled;
                if (IsHost && GUILayout.Button("End journey / return to lobby")) TryEndPvpRound();
                GUILayout.EndArea();
                return;
            }
            int depth = GUI.depth; GUI.depth = -20;
            float lobbyHeight = Mathf.Min(390, Screen.height);
            GUILayout.BeginArea(new Rect((Screen.width - 420) * 0.5f, (Screen.height - lobbyHeight) * 0.5f, 420, lobbyHeight), GUI.skin.box);
            GUILayout.Label("PVP LOBBY | " + Lobby.Count + "/4 players ready");
#if UNITY_EDITOR || DEBUG
            if (IsHost && Debug.isDebugBuild && showTrialOptions)
            {
                DrawNavigationTrialOptions();
                GUILayout.EndArea(); GUI.depth = depth;
                return;
            }
#endif
            GUILayout.Label("One random monster and three survivors on start.");
            bool entriesReady=Session!=null && Session.Rooms!=null && Session.Rooms.PvpEntries!=null && Session.Rooms.PvpEntries.IsValid;
            bool contentReady=Session!=null && Session.Rooms!=null && Session.Rooms.TryGetContentIdentity(out _);
            var newFloor = contentReady ? Session.Rooms.NewFloorLayout : null;
            bool newFloorReady = newFloor != null && newFloor.HasBindings(Session.Rooms);
            if(IsHost && !contentReady)GUILayout.Label("Floor content identity is missing, invalid or unsupported. Repair the scene before starting.");
            if(IsHost && !entriesReady)GUILayout.Label("PvP start positions are missing or invalid. Repair the scene before starting.");
            if (Lobby.Reason == PvpStopReason.PlayerLeft)
                GUILayout.Label(LastResult.Floor > 0 ? "Journey interrupted: the monster disconnected." : "Round interrupted: the monster disconnected.");
            else if (Lobby.Reason == PvpStopReason.FloorUnavailable) GUILayout.Label("Journey interrupted: Floor 2 could not be prepared.");
            else if (Lobby.Reason == PvpStopReason.HostEnded) GUILayout.Label("The host ended the role test.");
            else if (Lobby.Reason == PvpStopReason.MonsterWon) GUILayout.Label("MONSTER WINS: no survivors remain free to rescue.");
            else if (Lobby.Reason == PvpStopReason.SurvivorsWon) GUILayout.Label("SURVIVORS WIN: every remaining free survivor reached the exit.");
            else if (Lobby.Reason == PvpStopReason.EveryoneDefeated) GUILayout.Label("EVERYONE DEFEATED: escape time expired.");
            for (int i = 0; i < Lobby.Count; i++)
                GUILayout.Label("Player " + Lobby.PlayerAt(i) + (Lobby.PlayerAt(i) == NetworkManager.LocalClientId ? " (you)" : ""));
            GUILayout.Label("Hold V for shared voice while you wait.");
            bool previous = GUI.enabled;
            GUI.enabled = previous && IsHost && Lobby.Count == 4 && entriesReady && contentReady;
            if (GUILayout.Button("Start PvP test")) TryStartPvpRound();
            if (GUILayout.Button("Start two-floor journey")) TryStartJourney();
            GUI.enabled = previous && IsHost && Lobby.Count == 4 && entriesReady && contentReady && newFloorReady;
            if (GUILayout.Button("Start new Floor 1 test")) TryStartNewFloorRound();
            GUI.enabled = previous;
            DrawMonsterSpeed();
#if UNITY_EDITOR || DEBUG
            if (IsHost && Debug.isDebugBuild && GUILayout.Button("Navigation trials")) showTrialOptions = true;
#endif
            GUILayout.Label(IsHost ? "Exactly four connected players are required." : "Waiting for the host to start.");
            GUILayout.EndArea(); GUI.depth = depth;
        }

#if UNITY_EDITOR || DEBUG
        public bool StartTestPvpRound(int monsterIndex) => Debug.isDebugBuild && StartPvpRound(monsterIndex);
        public bool StartTestJourney(int monsterIndex) => Debug.isDebugBuild && StartPvpRound(monsterIndex, twoFloors: true);
        public bool StartTestPvpRound(int monsterIndex, byte layout) => Debug.isDebugBuild && StartPvpRound(monsterIndex, false, layout);
#endif
    }
}
