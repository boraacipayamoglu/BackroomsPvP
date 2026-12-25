using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // PvP roles/life and location come from server gameplay; ordinary Host retains diagnostic profiles.
    public sealed partial class LanVoice : MonoBehaviour
    {
        private const string Up = "BPVP.Voice.Up.3", Down = "BPVP.Voice.Down.3", State = "BPVP.Voice.State.4";
        private const int UpBytes = VoiceWire.UpBytes, DownBytes = VoiceWire.DownBytes;
        private const int CameraRevisionBytes = sizeof(uint);
        public sealed class TestProfile
        {
            public ulong Id;
            public VoiceRole Role = VoiceRole.Survivor;
            public VoiceLifeState Life = VoiceLifeState.Free;
            public int Room = 1, Area;
            public uint Since { get; internal set; }
        }
        private sealed class RateState
        {
            public double Time;
            public double Tokens = 6;
            public uint Sequence;
            public bool HasSequence;
        }
        private sealed class Stream
        {
            public readonly VoiceAudioBuffer Buffer = new VoiceAudioBuffer();
            public GameObject Object;
            public uint Sequence;
            public bool HasSequence;
            public double LastPacket;
            public uint CameraRevision;
            public PipeMouth End;       // where a voice comes out of a pipe
        }
        private NetworkManager manager;
        private RoomLayout roomLayout;
        public bool AutomaticRooms => roomLayout != null;
        private CustomMessagingManager messaging;
        private readonly Dictionary<ulong, TestProfile> profiles = new Dictionary<ulong, TestProfile>();
        private readonly Dictionary<ulong, RateState> rates = new Dictionary<ulong, RateState>();
        private readonly Dictionary<(ulong, VoiceChannel), Stream> streams = new Dictionary<(ulong, VoiceChannel), Stream>();
        private readonly HashSet<ulong> muted = new HashSet<ulong>();
        private uint revision, outgoingSequence;
        private bool muteAll;
        public long SentPackets { get; private set; }
        public long ReceivedPackets { get; private set; }
        public long PlaybackPackets { get; private set; }
        public long DroppedPackets { get; private set; }
        public long ForwardedPackets { get; private set; }
        public uint Revision => revision;
        public IReadOnlyDictionary<ulong, TestProfile> Profiles => profiles;
        public event Action<ulong, VoiceChannel> PacketReceived;

        private void Awake()
        {
            manager = GetComponent<NetworkManager>();
            roomLayout = GetComponent<LanSession>().Rooms;
            AudioSettings.OnAudioConfigurationChanged += SoundDeviceChanged;
            manager.OnServerStarted += Started;
            manager.OnClientStarted += Started;
            manager.OnClientConnectedCallback += Connected;
            manager.OnClientDisconnectCallback += Disconnected;
            manager.OnClientStopped += Stopped;
            manager.OnServerStopped += Stopped;
        }

        private void Started()
        {
            if (messaging != null) return;
            messaging = manager.CustomMessagingManager;
            messaging.RegisterNamedMessageHandler(Up, ReceiveUp);
            messaging.RegisterNamedMessageHandler(Down, ReceiveDown);
            messaging.RegisterNamedMessageHandler(State, ReceiveState);
            revision = manager.IsServer ? 1u : 0u;
            voiceSession=manager.IsServer?BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0):0;
            if(manager.IsServer && voiceSession==0)voiceSession=1;
            communicationContext=default;hasCommunicationContext=false;
            outgoingSequence = 0;
            SentPackets = ReceivedPackets = PlaybackPackets = DroppedPackets = ForwardedPackets = 0;
            StartSymbols();
        }

        private void Connected(ulong id)
        {
            if (!manager.IsServer) return;
            var profile = new TestProfile { Id = id, Room = profiles.Count % 3 + 1 };
            profiles[id] = profile;
            if (AutomaticRooms) RefreshSpatialProfiles(forceBroadcast: true);
            else BroadcastState();
        }

        private void Disconnected(ulong id)
        {
            if (!manager.IsServer) return;
            bool removed = profiles.Remove(id);
            rates.Remove(id);
            symbolRates.Remove(id);
            // Approval rejection also raises disconnect: no member changed, so queued speech stays valid.
            if (removed && !manager.ShutdownInProgress) BroadcastState();
        }

#if UNITY_EDITOR || DEBUG
        public void SimulateTestRejectedDisconnect()
        { if (Debug.isDebugBuild && manager.IsServer) Disconnected(ulong.MaxValue); }
#endif

        public void SetTestProfile(ulong id, VoiceRole role, VoiceLifeState life, int room, int area)
        {
            if (RoomTestRun.Active != null && RoomTestRun.Active.PvpEnabled) return;
            if (!manager.IsServer || !profiles.TryGetValue(id, out var profile)) return;
            if ((role != VoiceRole.Survivor && role != VoiceRole.Monster) ||
                (life != VoiceLifeState.Free && life != VoiceLifeState.Imprisoned && life != VoiceLifeState.Eliminated) ||
                (role == VoiceRole.Monster && life != VoiceLifeState.Free)) return;
            if (!AutomaticRooms && (room < 1 || room > 3 || area < 0 || area > 1)) return;
            profile.Role = role; profile.Life = life;
            if (AutomaticRooms) AssignSpatialProfile(profile);
            else { profile.Room = room; profile.Area = area; }
            BroadcastState();
        }

        private bool AssignSpatialProfile(TestProfile profile)
        {
            int room = 0,area=-1;
            if (manager.ConnectedClients.TryGetValue(profile.Id, out var client) &&
                client.PlayerObject != null && client.PlayerObject.IsSpawned)
                roomLayout.TryGetVoiceProfile(client.PlayerObject.transform.position, SpatialLayout, out room, out area);
            bool changed = profile.Room != room || profile.Area != area;
            profile.Room = room; profile.Area = area;
            return changed;
        }

        private void RefreshSpatialProfiles(bool forceBroadcast = false)
        {
            if (!manager.IsServer || manager.ShutdownInProgress || messaging == null) return;
            bool changed = forceBroadcast || !hasCommunicationContext || !communicationContext.Equals(LiveVoiceContext);
            foreach (var profile in profiles.Values)
            {
                if(!AutomaticRooms)continue;
                changed |= AssignSpatialProfile(profile);
                var run = RoomTestRun.Active;
                if (run != null && run.PvpEnabled)
                {
                    var role = run.AssignedRole(profile.Id);
                    var life = VoiceLifeState.Eliminated;
                    if (manager.ConnectedClients.TryGetValue(profile.Id, out var client) && client.PlayerObject != null)
                        life = client.PlayerObject.GetComponent<LanPlayer>().Life.VoiceLife;
                    changed |= profile.Role != role || profile.Life != life;
                    profile.Role = role; profile.Life = life;
                }
            }
            if (changed) BroadcastState(); // Invalidates affected contexts, preserving unrelated conversations.
        }

        private void BroadcastState()
        {
            uint nextRevision = VoiceRevisionPolicy.Next(revision);
            var nextContext=LiveVoiceContext;
            AdvanceProfileContexts(nextRevision,nextContext);
            revision = nextRevision;
            communicationContext=nextContext;hasCommunicationContext=true;
            using var writer = new FastBufferWriter(160, Allocator.Temp);
            writer.WriteValueSafe(revision);
            VoiceWire.WriteContext(writer,nextContext);
            writer.WriteValueSafe((byte)profiles.Count);
            foreach (var p in profiles.Values)
            {
                writer.WriteValueSafe(p.Id);
                writer.WriteValueSafe((byte)p.Role); writer.WriteValueSafe((byte)p.Life);
                writer.WriteValueSafe((byte)p.Room); writer.WriteValueSafe(p.Area < 0 ? byte.MaxValue : (byte)p.Area);
                writer.WriteValueSafe(p.Since);
            }
            foreach (ulong id in manager.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId) messaging.SendNamedMessage(State, id, writer);
            Debug.Log("[BPVP-VOICE] State revision=" + revision + " players=" + profiles.Count);
        }

        private void ReceiveState(ulong from, FastBufferReader reader)
        {
            // Remote named messages retain NGO's already-read hash in Length;
            // host-local delivery starts at zero. Validate only unread bytes.
            if (manager.IsServer || from != NetworkManager.ServerClientId || reader.Length - reader.Position < VoiceWire.StateHeaderBytes) return;
            reader.ReadValueSafe(out uint nextRevision);
            var nextContext=VoiceWire.ReadContext(reader);
            reader.ReadValueSafe(out byte count);
            if (!nextContext.IsValid || voiceSession!=0 && voiceSession!=nextContext.Session ||
                count > LanSession.PlayerLimit || reader.Length - reader.Position != count * 16 || nextRevision == 0 ||
                revision != 0 && !VoiceRevisionPolicy.Newer(nextRevision,revision)) return;
            var next = new Dictionary<ulong,TestProfile>();
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out byte role); reader.ReadValueSafe(out byte life);
                reader.ReadValueSafe(out byte room); reader.ReadValueSafe(out byte area);
                reader.ReadValueSafe(out uint since);
                if (id == ulong.MaxValue || next.ContainsKey(id) || role > (byte)VoiceRole.Monster || life < (byte)VoiceLifeState.Free ||
                    life > (byte)VoiceLifeState.Eliminated || !AcceptsStateLocation(nextContext,room,area==byte.MaxValue?-1:area) ||
                    !VoiceRevisionPolicy.AcceptUp(since,nextRevision,since)) return;
                next[id] = new TestProfile { Id = id, Role = (VoiceRole)role, Life = (VoiceLifeState)life,
                    Room = room, Area = area == byte.MaxValue ? -1 : area, Since = since };
            }
            if(!hasCommunicationContext || !communicationContext.Equals(nextContext))
            { ClearStreams();DiscardCaptureBacklog(); }
            foreach (var p in profiles.Values)
                if (!next.TryGetValue(p.Id,out var replacement) || replacement.Since != p.Since) InvalidateParticipant(p.Id);
            foreach (var p in next.Values) if (!profiles.ContainsKey(p.Id)) InvalidateParticipant(p.Id);
            profiles.Clear();
            foreach (var entry in next) profiles.Add(entry.Key,entry.Value);
            revision = nextRevision;
            voiceSession=nextContext.Session;communicationContext=nextContext;hasCommunicationContext=true;
            Debug.Log("[BPVP-VOICE] Received state revision=" + revision + " players=" + profiles.Count);
        }

        private bool AcceptsStateLocation(VoiceContext context,int room,int area)
        {
            // Preserve the original arena's independent diagnostic profile contract.
            if(!AutomaticRooms)return room<=3 && area<=3;
            if(room>FloorCommunicationDefinition.MaximumId || area>FloorCommunicationDefinition.MaximumId)return false;
            // Session voice must not depend on a playable/available floor definition.
            if(context.Scope==VoiceScope.Party || context.Scope==VoiceScope.Unavailable)return true;
            if(room==0)return area==-1;
            // Reliable voice state can arrive before the replicated lobby update. Verify sector D against
            // the packet's topology; playback still requires the local lobby and voice context to agree.
            if (room == 4)
                return context.Scope == VoiceScope.Round && context.IsUsable && RoomTestRun.Active != null &&
                    roomLayout.TryGetCommunication(FloorLayouts.Ventilation, out var floorTwo) && floorTwo.AcceptsSpatialProfile(room, area) &&
                    (context.Topology == TopologyFor(RoomTestRun.Active, floorTwo, FloorLayouts.Ventilation, 2) ||
                     context.Topology == TopologyFor(RoomTestRun.Active, floorTwo, FloorLayouts.Ventilation, 0));
            return roomLayout.isActiveAndEnabled && roomLayout.Communication!=null &&
                roomLayout.Communication.TryGetDefinition(out var definition,out _) && definition.AcceptsSpatialProfile(room,area);
        }

        private bool Snapshot(ulong id, out VoiceParticipant participant)
        {
            participant = default;
            if (!LiveVoiceContext.IsUsable) return false;
            if (!profiles.TryGetValue(id, out var p) || !manager.ConnectedClients.TryGetValue(id, out var client) ||
                client.PlayerObject == null || !client.PlayerObject.IsSpawned) return false;
            participant = new VoiceParticipant(id, p.Role, p.Life, p.Room, p.Area, client.PlayerObject.transform.position);
            return true;
        }

        private void SendFrame(VoiceChannel channel, byte[] pcm)
        {
            if (!manager.IsConnectedClient || revision == 0 || pcm.Length != VoiceAudioBuffer.FrameBytes ||
                !HasCurrentVoiceContext || !VoiceCommunicationPolicy.AllowsChannel(communicationContext,channel)) return;
            bool camera = channel == VoiceChannel.Camera;
            uint cameraRevision = camera && RoomTestRun.Active != null ? RoomTestRun.Active.Station.FeedRevision : 0;
            outgoingSequence++;
            if (manager.IsServer) Route(manager.LocalClientId, revision, communicationContext, channel, outgoingSequence, pcm, cameraRevision);
            else
            {
                using var writer = new FastBufferWriter(UpBytes + (camera ? CameraRevisionBytes : 0), Allocator.Temp);
                VoiceWire.WriteFrameHeader(writer,revision,communicationContext,channel,outgoingSequence);
                if (camera) writer.WriteValueSafe(cameraRevision);
                writer.WriteBytesSafe(pcm);
                messaging.SendNamedMessage(Up, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
            }
            SentPackets++;
        }

        private void ReceiveUp(ulong from, FastBufferReader reader)
        {
            if (!manager.IsServer) return;
            int bytes = reader.Length - reader.Position;
            if (bytes != UpBytes && bytes != UpBytes + CameraRevisionBytes) { DroppedPackets++; return; }
            VoiceWire.ReadFrameHeader(reader,out uint packetRevision,out var packetContext,out var channel,out uint sequence);
            bool camera = channel == VoiceChannel.Camera;
            if (camera != (bytes == UpBytes + CameraRevisionBytes)) { DroppedPackets++; return; }
            uint cameraRevision = 0;
            if (camera) reader.ReadValueSafe(out cameraRevision);
            var pcm = new byte[VoiceAudioBuffer.FrameBytes];
            reader.ReadBytesSafe(ref pcm, pcm.Length);
            Route(from, packetRevision, packetContext, channel, sequence, pcm, cameraRevision);
        }

        private void Route(ulong from, uint packetRevision, VoiceContext packetContext, VoiceChannel channel, uint sequence, byte[] pcm,
            uint cameraRevision = 0)
        {
            // Re-evaluate before routing as network input may arrive before this frame's Update.
            RefreshSpatialProfiles();
            if (!HasCurrentVoiceContext || !packetContext.Equals(communicationContext) ||
                !VoiceCommunicationPolicy.AllowsChannel(packetContext,channel) ||
                !profiles.TryGetValue(from,out var profile) || !VoiceRevisionPolicy.AcceptUp(packetRevision,revision,profile.Since) ||
                !Snapshot(from, out var sender)) { DroppedPackets++; return; }
            bool camera = channel == VoiceChannel.Camera;
            if (camera)
            {
                if (sender.Role != VoiceRole.Survivor || sender.LifeState != VoiceLifeState.Free ||
                    !TryGetCameraSpeaker(from, cameraRevision, out var position) ||
                    !roomLayout.TryGetVoiceProfile(position, SpatialLayout, out int room, out int area)) { DroppedPackets++; return; }
                sender = new VoiceParticipant(from, sender.Role, sender.LifeState, room, area, position);
            }
            double now = Time.realtimeSinceStartupAsDouble;
            if (!rates.TryGetValue(from, out var rate)) rates[from] = rate = new RateState { Time = now };
            rate.Tokens = Math.Min(6, rate.Tokens + Math.Max(0, now - rate.Time) * 50);
            rate.Time = now;
            if ((rate.HasSequence && unchecked((int)(sequence - rate.Sequence)) <= 0) || rate.Tokens < 1)
            { DroppedPackets++; return; }
            rate.HasSequence = true; rate.Sequence = sequence; rate.Tokens--;
            using var writer = new FastBufferWriter(DownBytes + (camera ? CameraRevisionBytes : 0), Allocator.Temp);
            VoiceWire.WriteFrameHeader(writer,revision,communicationContext,channel,sequence);
            writer.WriteValueSafe(from);
            if (camera) writer.WriteValueSafe(cameraRevision);
            writer.WriteBytesSafe(pcm);
            bool allowed = false;
            var definition=SpatialCommunication;
            foreach (ulong id in manager.ConnectedClientsIds)
            {
                if (!Snapshot(id, out var recipient) || !VoiceCommunicationPolicy.CanReceive(communicationContext, sender, recipient,
                    camera ? VoiceChannel.Proximity : channel, definition)) continue;
                // Includes host playback only when the host is an allowed listener.
                messaging.SendNamedMessage(Down, id, writer, NetworkDelivery.Unreliable);
                ForwardedPackets++; allowed = true;
            }
            if (channel == VoiceChannel.Proximity && RoutePipe(from, sender, sequence, pcm)) allowed = true;
            if (!allowed) DroppedPackets++;
        }

        private void ReceiveDown(ulong from, FastBufferReader reader)
        {
            if (!HasCurrentVoiceContext) return;
            int extra = reader.Length - reader.Position - DownBytes;
            if (from != NetworkManager.ServerClientId || (extra != 0 && extra != CameraRevisionBytes && extra != PipeEndBytes)) return;
            VoiceWire.ReadFrameHeader(reader,out uint packetRevision,out var packetContext,out var channel,out uint sequence);
            reader.ReadValueSafe(out ulong speaker);
            bool camera = channel == VoiceChannel.Camera, pipe = channel == VoiceChannel.Pipe;
            if (extra != (camera ? CameraRevisionBytes : pipe ? PipeEndBytes : 0)) return;
            uint cameraRevision = 0;
            var end = PipeMouth.None;
            Vector3 at = default;       // a camera's speaker and a pipe's opening stay where they are
            if (camera)
            {
                reader.ReadValueSafe(out cameraRevision);
                if (!TryGetCameraSpeaker(speaker, cameraRevision, out at)) return;
            }
            if (pipe)
            {
                // The voice can come before the board that shows the pipe out of the stone wall. Then it is not heard yet.
                reader.ReadValueSafe(out byte named); end = (PipeMouth)named;
                if (!TryGetPipeMouth(end, out at)) return;
            }
            if (!packetContext.Equals(communicationContext) || !VoiceCommunicationPolicy.AllowsChannel(packetContext,pipe ? VoiceChannel.Proximity : channel) ||
                speaker == manager.LocalClientId || !profiles.TryGetValue(speaker,out var senderProfile) ||
                !profiles.TryGetValue(manager.LocalClientId,out var recipientProfile) ||
                !VoiceRevisionPolicy.AcceptDown(packetRevision,senderProfile.Since,recipientProfile.Since)) return;
            var key = (speaker, channel);
            if (!streams.TryGetValue(key, out var stream)) streams[key] = stream = new Stream();
            if (camera && stream.CameraRevision != cameraRevision)
            {
                stream.Buffer.Clear();
                stream.CameraRevision = cameraRevision;
            }
            if (stream.End != end) { stream.Buffer.Clear(); stream.End = end; }
            if (stream.HasSequence && unchecked((int)(sequence - stream.Sequence)) <= 0) return;
            stream.HasSequence = true; stream.Sequence = sequence;
            ReceivedPackets++;
            PacketReceived?.Invoke(speaker, channel);
            if (muteAll || muted.Contains(speaker)) return;
            var pcm = new byte[VoiceAudioBuffer.FrameBytes];
            reader.ReadBytesSafe(ref pcm, pcm.Length);
            if (stream.Object == null) stream.Object = VoicePlayback.Create("Voice " + speaker + " " + channel, transform, channel, stream.Buffer).gameObject;
            if (camera || pipe) stream.Object.transform.position = at;
            stream.Buffer.Push(pcm);
            stream.LastPacket = Time.realtimeSinceStartupAsDouble;
            PlaybackPackets++;
        }

        private void Update()
        {
            RefreshSpatialProfiles();
            ObserveVoiceBoundary();
            UpdateSymbols();
            UpdateCapture();
            foreach (var entry in streams)
            {
                if (Time.realtimeSinceStartupAsDouble - entry.Value.LastPacket > 0.25) entry.Value.Buffer.Clear();
                if (entry.Value.Object == null) continue;
                if (entry.Key.Item2 == VoiceChannel.Camera)
                {
                    if (!TryGetCameraSpeaker(entry.Key.Item1, entry.Value.CameraRevision, out _)) entry.Value.Buffer.Clear();
                    continue;
                }
                if (entry.Key.Item2 == VoiceChannel.Pipe)
                {
                    // It sounds at the opening, wherever its speaker walks, and the metal there trembles.
                    if (Time.realtimeSinceStartupAsDouble - entry.Value.LastPacket < 0.1 && RoomTestRun.Active != null) RoomTestRun.Active.ShowPipeVoice(entry.Value.End);
                    continue;
                }
                foreach (var player in manager.SpawnManager.SpawnedObjectsList)
                    if (player.IsPlayerObject && player.OwnerClientId == entry.Key.Item1 && player.TryGetComponent<LanPlayer>(out var speaker))
                        entry.Value.Object.transform.position = speaker.MouthShown;
            }
        }

        private bool TryGetCameraSpeaker(ulong speaker, uint cameraRevision, out Vector3 position)
        {
            position = default;
            var run = RoomTestRun.Active;
            return run != null && roomLayout != null && run.Session != null && run.Session.Rooms == roomLayout && run.CctvReady &&
                run.Station.Occupied && run.Station.Operator == speaker && run.Station.FeedRevision == cameraRevision &&
                run.HasSecurityCard(speaker) && run.TryGetCctvPose(run.Station.Camera, out position, out _);
        }

        public void SetListeningMuted(bool value)
        {
            if (muteAll == value) return;
            muteAll = value;
            ClearStreams();
            ClearSymbolContent();
        }

        internal void PvpStateChanged()
        {
            ObserveVoiceBoundary(); ClearSymbolContent();
            if (!CanCapture()) StopCapture();
            RefreshSpatialProfiles();
        }

        private void ClearStreams()
        {
            foreach (var stream in streams.Values) ReleaseStream(stream);
            streams.Clear();
        }

        private void Stopped(bool wasHost)
        {
            StopSymbols();
            StopCapture(); ClearStreams(); profiles.Clear(); rates.Clear(); muted.Clear(); revision = 0;
            publishedContexts.Clear(); observedBoundary = false;
            topologyDefinition = null; topologyLayout = null; topologyId = 0;
            voiceSession=0;communicationContext=default;hasCommunicationContext=false;
            if (messaging == null) return;
            messaging.UnregisterNamedMessageHandler(Up); messaging.UnregisterNamedMessageHandler(Down);
            messaging.UnregisterNamedMessageHandler(State); messaging = null;
        }

        private void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= SoundDeviceChanged;
            Stopped(false);
            if (manager == null) return;
            manager.OnServerStarted -= Started; manager.OnClientStarted -= Started;
            manager.OnClientConnectedCallback -= Connected; manager.OnClientDisconnectCallback -= Disconnected;
            manager.OnClientStopped -= Stopped; manager.OnServerStopped -= Stopped;
        }

#if UNITY_EDITOR || DEBUG
        public void SendTestFrame(VoiceChannel channel, byte[] pcm)
        { if (Debug.isDebugBuild) SendFrame(channel, pcm); }
        public long ConsumedTestSamples()
        { long total = 0; foreach (var stream in streams.Values) total += stream.Buffer.ConsumedSamples; return total; }
        public void SendMalformedTestFrame()
        {
            if (!Debug.isDebugBuild || manager.IsServer) return;
            using var writer = new FastBufferWriter(1, Allocator.Temp);
            writer.WriteValueSafe((byte)1);
            messaging.SendNamedMessage(Up, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
        }
        public void SendReplayAndForgedTestFrames(VoiceChannel channel, byte[] pcm)
        {
            if (!Debug.isDebugBuild || manager.IsServer) return;
            using var replay = new FastBufferWriter(UpBytes, Allocator.Temp);
            VoiceWire.WriteFrameHeader(replay,revision,communicationContext,channel,outgoingSequence);replay.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Up, NetworkManager.ServerClientId, replay, NetworkDelivery.Unreliable);
            using var forged = new FastBufferWriter(DownBytes, Allocator.Temp);
            VoiceWire.WriteFrameHeader(forged,revision,communicationContext,VoiceChannel.Proximity,uint.MaxValue/2);
            forged.WriteValueSafe(manager.LocalClientId); forged.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Down, NetworkManager.ServerClientId, forged, NetworkDelivery.Unreliable);
        }
#endif
    }
}
