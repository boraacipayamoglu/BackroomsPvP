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
        private const string Up = "BPVP.Voice.Up.1", Down = "BPVP.Voice.Down.1", State = "BPVP.Voice.State.2";
        private const int UpBytes = 9 + VoiceAudioBuffer.FrameBytes;
        private const int DownBytes = UpBytes + 8;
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
            public AudioClip Clip;
            public uint Sequence;
            public bool HasSequence;
            public double LastPacket;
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
            outgoingSequence = 0;
            SentPackets = ReceivedPackets = PlaybackPackets = DroppedPackets = ForwardedPackets = 0;
            StartSymbols();
        }

        private void Connected(ulong id)
        {
            if (!manager.IsServer) return;
            var profile = new TestProfile { Id = id, Room = profiles.Count % 3 + 1 };
            profiles[id] = profile;
            if (AutomaticRooms) AssignSpatialProfile(profile);
            BroadcastState();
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
            int room = 0;
            if (manager.ConnectedClients.TryGetValue(profile.Id, out var client) &&
                client.PlayerObject != null && client.PlayerObject.IsSpawned)
                room = RoomLayout.RoomAt(client.PlayerObject.transform.position);
            int area = RoomLayout.AreaForRoom(room);
            bool changed = profile.Room != room || profile.Area != area;
            profile.Room = room; profile.Area = area;
            return changed;
        }

        private void RefreshSpatialProfiles()
        {
            if (!AutomaticRooms || !manager.IsServer || manager.ShutdownInProgress || messaging == null) return;
            bool changed = false;
            foreach (var profile in profiles.Values)
            {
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
            AdvanceProfileContexts(nextRevision);
            revision = nextRevision;
            using var writer = new FastBufferWriter(160, Allocator.Temp);
            writer.WriteValueSafe(revision);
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
            if (manager.IsServer || from != NetworkManager.ServerClientId || reader.Length - reader.Position < 5) return;
            reader.ReadValueSafe(out uint nextRevision);
            reader.ReadValueSafe(out byte count);
            if (count > LanSession.PlayerLimit || reader.Length - reader.Position != count * 16 || nextRevision == 0 ||
                revision != 0 && !VoiceRevisionPolicy.Newer(nextRevision,revision)) return;
            var next = new Dictionary<ulong,TestProfile>();
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out ulong id);
                reader.ReadValueSafe(out byte role); reader.ReadValueSafe(out byte life);
                reader.ReadValueSafe(out byte room); reader.ReadValueSafe(out byte area);
                reader.ReadValueSafe(out uint since);
                if (id == ulong.MaxValue || next.ContainsKey(id) || role > (byte)VoiceRole.Monster || life < (byte)VoiceLifeState.Free ||
                    life > (byte)VoiceLifeState.Eliminated || room > 3 || area != byte.MaxValue && area > 3 ||
                    !VoiceRevisionPolicy.AcceptUp(since,nextRevision,since)) return;
                next[id] = new TestProfile { Id = id, Role = (VoiceRole)role, Life = (VoiceLifeState)life,
                    Room = room, Area = area == byte.MaxValue ? -1 : area, Since = since };
            }
            foreach (var p in profiles.Values)
                if (!next.TryGetValue(p.Id,out var replacement) || replacement.Since != p.Since) InvalidateParticipant(p.Id);
            foreach (var p in next.Values) if (!profiles.ContainsKey(p.Id)) InvalidateParticipant(p.Id);
            profiles.Clear();
            foreach (var entry in next) profiles.Add(entry.Key,entry.Value);
            revision = nextRevision;
            Debug.Log("[BPVP-VOICE] Received state revision=" + revision + " players=" + profiles.Count);
        }

        private bool Snapshot(ulong id, out VoiceParticipant participant)
        {
            participant = default;
            if (RoomTestRun.Active != null && RoomTestRun.Active.PvpEnabled && !RoomTestRun.Active.PvpRunning) return false;
            if (!profiles.TryGetValue(id, out var p) || !manager.ConnectedClients.TryGetValue(id, out var client) ||
                client.PlayerObject == null || !client.PlayerObject.IsSpawned) return false;
            participant = new VoiceParticipant(id, p.Role, p.Life, p.Room, p.Area, client.PlayerObject.transform.position);
            return true;
        }

        private void SendFrame(VoiceChannel channel, byte[] pcm)
        {
            if (!manager.IsConnectedClient || revision == 0 || pcm.Length != VoiceAudioBuffer.FrameBytes) return;
            outgoingSequence++;
            if (manager.IsServer) Route(manager.LocalClientId, revision, channel, outgoingSequence, pcm);
            else
            {
                using var writer = new FastBufferWriter(UpBytes, Allocator.Temp);
                writer.WriteValueSafe(revision); writer.WriteValueSafe((byte)channel);
                writer.WriteValueSafe(outgoingSequence); writer.WriteBytesSafe(pcm);
                messaging.SendNamedMessage(Up, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
            }
            SentPackets++;
        }

        private void ReceiveUp(ulong from, FastBufferReader reader)
        {
            if (!manager.IsServer) return;
            if (reader.Length - reader.Position != UpBytes) { DroppedPackets++; return; }
            reader.ReadValueSafe(out uint packetRevision); reader.ReadValueSafe(out byte channel);
            reader.ReadValueSafe(out uint sequence);
            var pcm = new byte[VoiceAudioBuffer.FrameBytes];
            reader.ReadBytesSafe(ref pcm, pcm.Length);
            Route(from, packetRevision, (VoiceChannel)channel, sequence, pcm);
        }

        private void Route(ulong from, uint packetRevision, VoiceChannel channel, uint sequence, byte[] pcm)
        {
            // Re-evaluate before routing as network input may arrive before this frame's Update.
            RefreshSpatialProfiles();
            if (!profiles.TryGetValue(from,out var profile) || !VoiceRevisionPolicy.AcceptUp(packetRevision,revision,profile.Since) ||
                (channel != VoiceChannel.Proximity && channel != VoiceChannel.Radio) ||
                !Snapshot(from, out var sender)) { DroppedPackets++; return; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (!rates.TryGetValue(from, out var rate)) rates[from] = rate = new RateState { Time = now };
            rate.Tokens = Math.Min(6, rate.Tokens + Math.Max(0, now - rate.Time) * 50);
            rate.Time = now;
            if ((rate.HasSequence && unchecked((int)(sequence - rate.Sequence)) <= 0) || rate.Tokens < 1)
            { DroppedPackets++; return; }
            rate.HasSequence = true; rate.Sequence = sequence; rate.Tokens--;
            using var writer = new FastBufferWriter(DownBytes, Allocator.Temp);
            writer.WriteValueSafe(revision); writer.WriteValueSafe((byte)channel); writer.WriteValueSafe(sequence);
            writer.WriteValueSafe(from); writer.WriteBytesSafe(pcm);
            bool allowed = false;
            foreach (ulong id in manager.ConnectedClientsIds)
            {
                if (!Snapshot(id, out var recipient) || !VoiceRoutingPolicy.CanReceive(sender, recipient, channel)) continue;
                // Includes host playback only when the host is an allowed listener.
                messaging.SendNamedMessage(Down, id, writer, NetworkDelivery.Unreliable);
                ForwardedPackets++; allowed = true;
            }
            if (!allowed) DroppedPackets++;
        }

        private void ReceiveDown(ulong from, FastBufferReader reader)
        {
            if (RoomTestRun.Active != null && RoomTestRun.Active.PvpEnabled && !RoomTestRun.Active.PvpRunning) return;
            if (from != NetworkManager.ServerClientId || reader.Length - reader.Position != DownBytes) return;
            reader.ReadValueSafe(out uint packetRevision); reader.ReadValueSafe(out byte rawChannel);
            reader.ReadValueSafe(out uint sequence); reader.ReadValueSafe(out ulong speaker);
            var channel = (VoiceChannel)rawChannel;
            if (speaker == manager.LocalClientId || !profiles.TryGetValue(speaker,out var senderProfile) ||
                !profiles.TryGetValue(manager.LocalClientId,out var recipientProfile) ||
                !VoiceRevisionPolicy.AcceptDown(packetRevision,senderProfile.Since,recipientProfile.Since) ||
                (channel != VoiceChannel.Proximity && channel != VoiceChannel.Radio)) return;
            var key = (speaker, channel);
            if (!streams.TryGetValue(key, out var stream)) streams[key] = stream = new Stream();
            if (stream.HasSequence && unchecked((int)(sequence - stream.Sequence)) <= 0) return;
            stream.HasSequence = true; stream.Sequence = sequence;
            ReceivedPackets++;
            PacketReceived?.Invoke(speaker, channel);
            if (muteAll || muted.Contains(speaker)) return;
            var pcm = new byte[VoiceAudioBuffer.FrameBytes];
            reader.ReadBytesSafe(ref pcm, pcm.Length);
            if (stream.Object == null) CreatePlayback(stream, speaker, channel);
            stream.Buffer.Push(pcm);
            stream.LastPacket = Time.realtimeSinceStartupAsDouble;
            PlaybackPackets++;
        }

        private void CreatePlayback(Stream stream, ulong speaker, VoiceChannel channel)
        {
            stream.Object = new GameObject("Voice " + speaker + " " + channel);
            stream.Object.transform.SetParent(transform, false);
            var source = stream.Object.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = true; source.volume = 0.8f;
            source.spatialBlend = channel == VoiceChannel.Proximity ? 1 : 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 2;
            source.maxDistance = VoiceRoutingPolicy.DefaultProximityRange;
            stream.Object.AddComponent<VoicePlayback>().Buffer = stream.Buffer;
            stream.Clip = AudioClip.Create("Voice carrier silence", VoiceAudioBuffer.SampleRate,
                1, VoiceAudioBuffer.SampleRate, false);
            source.clip = stream.Clip;
            source.Play();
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
                foreach (var player in manager.SpawnManager.SpawnedObjectsList)
                    if (player.IsPlayerObject && player.OwnerClientId == entry.Key.Item1)
                        entry.Value.Object.transform.position = player.transform.position + Vector3.up * 1.5f;
            }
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
            if (messaging == null) return;
            messaging.UnregisterNamedMessageHandler(Up); messaging.UnregisterNamedMessageHandler(Down);
            messaging.UnregisterNamedMessageHandler(State); messaging = null;
        }

        private void OnDestroy()
        {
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
            replay.WriteValueSafe(revision); replay.WriteValueSafe((byte)channel);
            replay.WriteValueSafe(outgoingSequence); replay.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Up, NetworkManager.ServerClientId, replay, NetworkDelivery.Unreliable);
            using var forged = new FastBufferWriter(DownBytes, Allocator.Temp);
            forged.WriteValueSafe(revision); forged.WriteValueSafe((byte)VoiceChannel.Proximity);
            forged.WriteValueSafe(uint.MaxValue / 2); forged.WriteValueSafe(manager.LocalClientId); forged.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Down, NetworkManager.ServerClientId, forged, NetworkDelivery.Unreliable);
        }
#endif
    }
}
