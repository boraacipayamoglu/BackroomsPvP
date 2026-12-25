using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace BackroomsPvP
{
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed partial class LanSession : MonoBehaviour
    {
        public Camera OverviewCamera;
        public RoomLayout Rooms;
        public const int PlayerLimit = 4;
        public const string RoomProtocol = "BackroomsPvP-LAN-NEW-FLOOR-LOOPS-v90";
        public const string ArenaProtocol = "BackroomsPvP-LAN-LIGHT-v14";
        private string Protocol => Rooms != null ? RoomProtocol : ArenaProtocol;
        public bool UsePvpLobby { get; private set; }
        private readonly Dictionary<ulong, int> slots = new Dictionary<ulong, int>();
        private readonly HashSet<ulong> readyClients = new HashSet<ulong>();
        internal bool IsPlayerReady(ulong id) => readyClients.Contains(id);
        private NetworkManager manager;
        private UnityTransport transport;
        private string address = "127.0.0.1";
        private string portText = "7777";
        private string status = "Ready. Host, or enter the host computer's LAN IPv4 address.";
        private double lastFrameTime, frameWindow, longestFrame;
        private int frameCount;
        public string FrameTimingText { get; private set; } = "Measuring frame rate...";

        private void Awake()
        {
            Application.runInBackground = true;
            lastFrameTime = Time.realtimeSinceStartupAsDouble;
            manager = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            ConfigureLanIdentity();
            LanNetworkConditions.ConfigureFromCommandLine();
            if (GetComponent<LanVoice>() == null) gameObject.AddComponent<LanVoice>();
#if UNITY_EDITOR || DEBUG
            if (GetComponent<VoiceSmokeProbe>() == null) gameObject.AddComponent<VoiceSmokeProbe>();
            if (GetComponent<FlashlightSmokeProbe>() == null) gameObject.AddComponent<FlashlightSmokeProbe>();
            if (Rooms != null && GetComponent<RoomSmokeProbe>() == null) gameObject.AddComponent<RoomSmokeProbe>();
            if (GetComponent<ViewSmokeProbe>() == null) gameObject.AddComponent<ViewSmokeProbe>();
            if (Rooms != null && GetComponent<InteractionSmokeProbe>() == null) gameObject.AddComponent<InteractionSmokeProbe>();
            if (Rooms != null && GetComponent<CodeSmokeProbe>() == null) gameObject.AddComponent<CodeSmokeProbe>();
            if (Rooms != null && GetComponent<ExitSmokeProbe>() == null) gameObject.AddComponent<ExitSmokeProbe>();
            if (Rooms != null && GetComponent<RunSmokeProbe>() == null) gameObject.AddComponent<RunSmokeProbe>();
            if (Rooms != null && GetComponent<SymbolSmokeProbe>() == null) gameObject.AddComponent<SymbolSmokeProbe>();
            if (Rooms != null && GetComponent<LobbySmokeProbe>() == null) gameObject.AddComponent<LobbySmokeProbe>();
            if (Rooms != null && GetComponent<AttackSmokeProbe>() == null) gameObject.AddComponent<AttackSmokeProbe>();
            if (Rooms != null && GetComponent<CaptureSmokeProbe>() == null) gameObject.AddComponent<CaptureSmokeProbe>();
            if (Rooms != null && GetComponent<EscapeSmokeProbe>() == null) gameObject.AddComponent<EscapeSmokeProbe>();
            if (Rooms != null && GetComponent<DefenseSmokeProbe>() == null) gameObject.AddComponent<DefenseSmokeProbe>();
            if (Rooms != null && GetComponent<CctvSmokeProbe>() == null) gameObject.AddComponent<CctvSmokeProbe>();
            if (Rooms != null && GetComponent<CctvLifecycleProbe>() == null) gameObject.AddComponent<CctvLifecycleProbe>();
            if (Rooms != null && GetComponent<SpectatorPerformanceProbe>() == null) gameObject.AddComponent<SpectatorPerformanceProbe>();
            if (Rooms != null && GetComponent<NetworkConditionProbe>() == null) gameObject.AddComponent<NetworkConditionProbe>();
#endif
            manager.NetworkConfig.ConnectionApproval = true;
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += Connected;
            manager.OnClientDisconnectCallback += Disconnected;
            manager.OnTransportFailure += TransportFailed;
            manager.OnServerStopped += ServerStopped;
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-lanPort") portText = args[i + 1];
            if (Array.IndexOf(args, "-lanHost") >= 0) StartSession(true, Array.IndexOf(args, "-pvpLobby") >= 0);
            int join = Array.IndexOf(args, "-lanJoin");
            if (join >= 0 && join + 1 < args.Length)
            {
                address = args[join + 1];
                StartSession(false);
            }
        }

        private void Update()
        {
            TracePoll();
            LocalFrameLimit.Follow();
            double now = Time.realtimeSinceStartupAsDouble;
            double frame = now - lastFrameTime;
            lastFrameTime = now;
            if (frame > 0)
            {
                frameWindow += frame; frameCount++;
                longestFrame = Math.Max(longestFrame, frame);
                if (frameWindow >= 0.5)
                {
                    FrameTimingText = $"{frameCount / frameWindow:F0} FPS | {1000 * frameWindow / frameCount:F1} ms avg | {1000 * longestFrame:F1} ms worst";
                    frameWindow = longestFrame = 0; frameCount = 0;
                }
            }
            if (OverviewCamera == null) return;
            bool hasPlayer = manager.IsConnectedClient && manager.LocalClient != null &&
                             manager.LocalClient.PlayerObject != null;
            OverviewCamera.enabled = !hasPlayer;
            AudioListener listener = OverviewCamera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = !hasPlayer;
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            TraceEvent("approval-request",request.ClientNetworkId,"");
            response.Pending = false;
            Guid profile = Guid.Empty;
            if (Rooms != null ? !LanJoinPayload.TryDecode(request.Payload, Protocol, out profile) :
                Encoding.UTF8.GetString(request.Payload ?? Array.Empty<byte>()) != Protocol)
            {
                response.Reason = "Prototype version differs. Use the same build on both computers.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"version");
                return;
            }
            var run = RoomTestRun.Active;
            bool rejoining = run != null && run.Session == this && run.JourneyInProgress;
            if (rejoining && (!lanParticipants.TryGetRememberedParticipant(profile, out var original) ||
                !run.CanRejoinAsSpectator(original)))
            {
                response.Reason = "A round is running. Only disconnected survivors from this round can return.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"running");
                return;
            }
            if (slots.Count >= PlayerLimit)
            {
                response.Reason = "Test session is full (four total players, including the host).";
                TraceEvent("approval-rejected",request.ClientNetworkId,"full");
                return;
            }
            if (Rooms != null && !Rooms.HasValidVoiceBounds)
            {
                response.Reason = "Room voice bounds are missing or invalid. The host must repair the scene.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"voice-bounds");
                return;
            }
            if (Rooms != null && !Rooms.HasValidCommunication)
            {
                response.Reason = "Room communication data is missing, invalid or unsupported. The host must repair the scene.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"communication-asset");
                return;
            }
            if (Rooms != null && !Rooms.TryGetContentIdentity(out _))
            {
                response.Reason = "Room content identity is missing, invalid or unsupported. The host must repair the scene.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"content-asset");return;
            }
            int slot = 0;
            while (slots.ContainsValue(slot)) slot++;
            if (!TryGetSlotSpawn(slot, out var position))
            {
                response.Reason = "Room spawn references are missing or invalid. The host must repair the scene.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"spawn");
                return;
            }
            ulong participant = 0;
            if (Rooms != null && !lanParticipants.TryBind(profile, request.ClientNetworkId, out participant, out _))
            {
                response.Reason = "This LAN identity is already connected or the session identity limit was reached. Use a different local profile or rehost.";
                TraceEvent("approval-rejected",request.ClientNetworkId,"identity");return;
            }
            if (rejoining && !run.TryRejoinAsSpectator(participant, request.ClientNetworkId))
            {
                lanParticipants.Release(request.ClientNetworkId);
                response.Reason = "The round could not reserve a spectator seat. Try joining in the lobby.";
                TraceEvent("approval-rejected", request.ClientNetworkId, "spectator");
                return;
            }
            slots[request.ClientNetworkId] = slot;
            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = position;
            response.Rotation = Rooms != null ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            TraceEvent("approval-accepted", request.ClientNetworkId, rejoining ? "spectator" : "slot-" + slot);
        }

        internal bool TryGetSpawnPosition(ulong clientId, out Vector3 position)
        {
            position = default;
            if (!slots.TryGetValue(clientId, out int slot)) return false;
            return TryGetSlotSpawn(slot, out position);
        }

        private bool TryGetSlotSpawn(int slot, out Vector3 position)
        {
            if (Rooms != null) return Rooms.TryGetSpawnPosition(slot, out position);
            position = new Vector3(slot % 2 == 0 ? -2f : 2f, 0.1f, slot < 2 ? -2f : 2f);
            return true;
        }

        private void StartSession(bool host, bool pvp = false)
        {
            TraceEvent("start-attempt",ulong.MaxValue,host?"host":"client");
            if (manager.IsListening || manager.ShutdownInProgress)
            { TraceEvent("start-skipped",ulong.MaxValue,"listening-or-stopping");return; }
            if (host && Rooms != null && !Rooms.HasValidVoiceBounds)
            {
                status = "Room voice bounds are missing or invalid. Repair the scene before hosting.";
                TraceEvent("start-skipped",ulong.MaxValue,"voice-bounds");
                return;
            }
            if (host && Rooms != null && !Rooms.HasValidCommunication)
            {
                status = "Room communication data is missing, invalid or unsupported. Repair the scene before hosting.";
                TraceEvent("start-skipped",ulong.MaxValue,"communication-asset");
                return;
            }
            if (host && Rooms != null && !Rooms.TryGetContentIdentity(out _))
            {
                status = "Room content identity is missing, invalid or unsupported. Repair the scene before hosting.";
                TraceEvent("start-skipped",ulong.MaxValue,"content-asset");return;
            }
            if (host && Rooms != null && !Rooms.TryGetSpawnPosition(0, out _))
            {
                status = "Room spawn references are missing or invalid. Repair the scene before hosting.";
                TraceEvent("start-skipped",ulong.MaxValue,"spawn");
                return;
            }
            if (!ushort.TryParse(portText, out ushort port) || port == 0)
            {
                status = "Enter a port between 1 and 65535.";
                TraceEvent("start-skipped",ulong.MaxValue,"port");
                return;
            }
            if (!host && (!IPAddress.TryParse(address.Trim(), out IPAddress ip) ||
                          ip.AddressFamily != AddressFamily.InterNetwork))
            {
                status = "Enter the host computer's IPv4 address, for example 192.168.1.20.";
                TraceEvent("start-skipped",ulong.MaxValue,"address");
                return;
            }
            slots.Clear();
            readyClients.Clear();
            lanParticipants.Clear();
            UsePvpLobby = host && pvp && Rooms != null;
            if (Rooms != null) { if (!PrepareLanPayload(host)) return; }
            else manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Protocol);
            transport.SetConnectionData(host ? "127.0.0.1" : address.Trim(), port, host ? "0.0.0.0" : null);
            status = host ? "Starting host..." : "Connecting...";
            try
            {
                bool started = host ? manager.StartHost() : manager.StartClient();
                TraceEvent("start-returned",ulong.MaxValue,started?"true":"false");
                TracePoll();
                if (!started) status = "Could not start. Check the Console or Player.log.";
                else if (host) status = "Hosting on UDP " + port + ". Waiting for players.";
            }
            catch (Exception exception)
            {
                status = "Start failed: " + exception.Message;
                TraceEvent("start-threw",ulong.MaxValue,exception.GetType().Name);
                Debug.LogException(exception);
                manager.Shutdown();
            }
        }

#if UNITY_EDITOR || DEBUG
        // Exercise the same start/join path as the UI, including session bookkeeping after shutdown.
        public bool StartTestSession(bool host)
        {
            if (!Debug.isDebugBuild) return false;
            StartSession(host, host);
            return manager.IsListening;
        }
#endif

        private void Connected(ulong clientId)
        {
            if (manager.IsServer) readyClients.Add(clientId);
            status = manager.IsHost ? "Host active. Players may join." : "Connected to host.";
            Debug.Log("[BPVP] Connected client=" + clientId + " local=" + manager.LocalClientId);
            TraceEvent("connected",clientId,"");
        }

        private void Disconnected(ulong clientId)
        {
            slots.Remove(clientId);
            readyClients.Remove(clientId);
            lanParticipants.Release(clientId);
            if (manager.IsServer)
                status = UsePvpLobby ? "A player left the session." : "A client left. The connection test remains open.";
            else
                status = string.IsNullOrEmpty(manager.DisconnectReason)
                    ? "Disconnected: host stopped, connection failed, or connection was lost. You can reconnect."
                    : "Disconnected: " + manager.DisconnectReason;
            Debug.Log("[BPVP] Disconnected client=" + clientId);
            TraceEvent("disconnected",clientId,manager.DisconnectReason);
        }

        private void TransportFailed() { TraceEvent("transport-failed",ulong.MaxValue,"");status = "Network transport failed. Stop and retry; check the log."; }
        private void ServerStopped(bool wasHost) { slots.Clear(); readyClients.Clear(); lanParticipants.Clear(); status = "Host stopped. Ready for a new test.";TraceEvent("server-stopped",ulong.MaxValue,wasHost?"host":"server"); }

        private void OnGUI()
        {
            var localPlayer = manager.IsConnectedClient && manager.LocalClient.PlayerObject != null
                ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
            if (localPlayer != null && localPlayer.CodeWindowOpen) return;
            GUILayout.BeginArea(new Rect(10, 10, 340, Rooms != null && !manager.IsListening ? 254 : 230), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("BackroomsPvP | LAN test");
            if (GUILayout.Button("Limit to 120 FPS: " + (LocalFrameLimit.On ? "ON" : "OFF"), GUILayout.Width(160))) LocalFrameLimit.Toggle();
            GUILayout.EndHorizontal();
            if (!manager.IsListening && !manager.ShutdownInProgress)
            {
                if (Rooms != null) DrawLanProfile();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Host IPv4", GUILayout.Width(70));
                address = GUILayout.TextField(address, 45);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("UDP port", GUILayout.Width(70));
                portText = GUILayout.TextField(portText, 5);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Host")) StartSession(true);
                if (Rooms != null && GUILayout.Button("Host PvP")) StartSession(true, true);
                if (GUILayout.Button("Join")) StartSession(false);
                GUILayout.EndHorizontal();
            }
            else if (!manager.ShutdownInProgress)
            {
                GUILayout.Label(manager.IsHost ? "HOST | total connected: " + manager.ConnectedClientsIds.Count
                    : "CLIENT | local ID: " + manager.LocalClientId);
                if (GUILayout.Button("Disconnect / Stop host"))
                {
                    manager.Shutdown();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    status = "Stopping session...";
                }
            }
            GUILayout.Label(status);
            GUILayout.Label("Click world: capture mouse | WASD: walk | Mouse: look | Esc: release mouse");
            string light = localPlayer != null && !localPlayer.FlashlightRoleAllowed ? "Monster has no flashlight" :
                "F: flashlight" + (localPlayer != null ? (localPlayer.FlashlightIsOn ? " ON" : " OFF") : "");
            GUILayout.Label(light + (Rooms != null ? " | E: interact/rescue/station | AUTO-WALL-v22" : ""));
            if (Rooms != null && RoomTestRun.Active != null) RoomTestRun.Active.DrawShiftingWallControls();
            if (Rooms != null && RoomTestRun.Active != null) RoomTestRun.Active.DrawEscapeCountdown();
            GUILayout.EndArea();
            if (RoomTestRun.Active != null && RoomTestRun.Active.PvpRunning)
            {
                if (TimingShows(Screen.height, localPlayer != null && localPlayer.CctvAllowed)) GUI.Box(TimingBox(Screen.height, true), SmallTiming(FrameTimingText, LocalFrameLimit.On, LanNetworkConditions.Enabled));
                return;
            }
            GUILayout.BeginArea(TimingBox(Screen.height, false), GUI.skin.box);
            GUILayout.Label(FrameTimingText);
            GUILayout.Label(LanNetworkConditions.Enabled ? LanNetworkConditions.Description :
                (Application.isFocused ? "Focused window" : "Background window") + (LocalFrameLimit.On ? " | limited to 120 FPS" : " | 0.5-second sample"));
            GUILayout.Label(localPlayer == null ? "VIEW-v1 | Host or join to compare" : manager.IsHost
                ? "F8: host smoothing " + (localPlayer.HostViewSmoothing ? "ON" : "OFF") + " | VIEW-v1"
                : "Client movement uses network smoothing | VIEW-v1");
            GUILayout.EndArea();
        }

        // The frame rate at the bottom left. In a round it is one row, below the box with the keys (LanPlayer.KeyRow).
        public static Rect TimingBox(int height, bool small) => small ? new Rect(10, height - 29, 340, 24) : new Rect(10, height - 82, 340, 72);
        // In a low window the rows of the Security seat stand there.
        public static bool TimingShows(int height, bool seated) => !seated || TimingBox(height, true).yMin >= RoomTestRun.SeatPanel(height).yMin + RoomTestRun.SeatRows;
        public static string SmallTiming(string timing, bool limited, bool simulated) => timing + (limited ? " | limit" : "") + (simulated ? " | sim" : "");

        private void OnDestroy()
        {
            lanParticipants.Clear();
            TraceDispose();
            if (manager == null) return;
            manager.ConnectionApprovalCallback = null;
            manager.OnClientConnectedCallback -= Connected;
            manager.OnClientDisconnectCallback -= Disconnected;
            manager.OnTransportFailure -= TransportFailed;
            manager.OnServerStopped -= ServerStopped;
        }
        // Calls and declarations disappear from nondevelopment IL when no implementation is compiled.
        partial void TraceEvent(string phase,ulong id,string detail);
        partial void TracePoll();
        partial void TraceDispose();
    }
}
