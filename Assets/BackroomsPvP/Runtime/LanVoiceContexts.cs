using System.Collections.Generic;

namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private readonly Dictionary<ulong,(VoiceRole,VoiceLifeState,int,int,uint)> publishedContexts =
            new Dictionary<ulong,(VoiceRole,VoiceLifeState,int,int,uint)>();
        private bool observedBoundary;
        private uint observedStamp;
        private PvpPhase observedPhase;

        private void ObserveVoiceBoundary()
        {
            var run = RoomTestRun.Active;
            uint stamp = run != null && run.PvpEnabled ? run.Stamp : 0;
            var phase = run != null && run.PvpEnabled ? run.Lobby.Phase : PvpPhase.TechnicalTest;
            if (observedBoundary && (stamp != observedStamp || phase != observedPhase)) ClearStreams();
            observedStamp = stamp; observedPhase = phase; observedBoundary = true;
        }

        private void AdvanceProfileContexts(uint nextRevision)
        {
            var run = RoomTestRun.Active;
            uint stamp = run != null && run.PvpEnabled ? run.Stamp : 0;
            foreach (var p in profiles.Values)
            {
                var context = (p.Role,p.Life,p.Room,p.Area,stamp);
                if (!publishedContexts.TryGetValue(p.Id,out var previous) || !previous.Equals(context))
                {
                    p.Since = nextRevision;
                    InvalidateParticipant(p.Id);
                    publishedContexts[p.Id] = context;
                }
            }
            var removed = new List<ulong>();
            foreach (ulong id in publishedContexts.Keys) if (!profiles.ContainsKey(id)) removed.Add(id);
            foreach (ulong id in removed) { InvalidateParticipant(id); publishedContexts.Remove(id); }
        }

        private void InvalidateParticipant(ulong id)
        { if (id == manager.LocalClientId) ClearStreams(); else ClearSpeakerStreams(id); }

        private void ClearSpeakerStreams(ulong id)
        {
            var remove = new List<(ulong,VoiceChannel)>();
            foreach (var entry in streams) if (entry.Key.Item1 == id) remove.Add(entry.Key);
            foreach (var key in remove) { ReleaseStream(streams[key]); streams.Remove(key); }
        }

        private static void ReleaseStream(Stream stream)
        {
            stream.Buffer.Clear();
            if (stream.Object != null) { stream.Object.GetComponent<UnityEngine.AudioSource>().Stop(); Destroy(stream.Object); }
            if (stream.Clip != null) Destroy(stream.Clip);
        }

        public void SetSpeakerMuted(ulong id,bool value)
        {
            bool changed = value ? muted.Add(id) : muted.Remove(id);
            if (!changed) return;
            ClearSpeakerStreams(id); ClearSymbolContent();
        }

#if UNITY_EDITOR || DEBUG
        public object TestStreamIdentity(ulong id,VoiceChannel channel) =>
            UnityEngine.Debug.isDebugBuild && streams.TryGetValue((id,channel),out var stream) ? stream : null;
        public bool TestPlaybackExists(ulong id,VoiceChannel channel) =>
            UnityEngine.Debug.isDebugBuild && streams.TryGetValue((id,channel),out var stream) && stream.Object != null;
        public void SendTestRevisionFrame(uint oldRevision,VoiceChannel channel,byte[] pcm)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsConnectedClient || pcm.Length != VoiceAudioBuffer.FrameBytes) return;
            outgoingSequence++;
            if (manager.IsServer) Route(manager.LocalClientId,oldRevision,channel,outgoingSequence,pcm);
            else
            {
                using var writer = new Unity.Netcode.FastBufferWriter(UpBytes,Unity.Collections.Allocator.Temp);
                writer.WriteValueSafe(oldRevision); writer.WriteValueSafe((byte)channel);
                writer.WriteValueSafe(outgoingSequence); writer.WriteBytesSafe(pcm);
                messaging.SendNamedMessage(Up,Unity.Netcode.NetworkManager.ServerClientId,writer,Unity.Netcode.NetworkDelivery.Unreliable);
            }
        }
        public void SendTestOldDown(ulong recipient,ulong speaker,uint oldRevision,byte[] pcm)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsServer) return;
            using var writer = new Unity.Netcode.FastBufferWriter(DownBytes,Unity.Collections.Allocator.Temp);
            writer.WriteValueSafe(oldRevision); writer.WriteValueSafe((byte)VoiceChannel.Proximity);
            writer.WriteValueSafe(uint.MaxValue/2); writer.WriteValueSafe(speaker); writer.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Down,recipient,writer,Unity.Netcode.NetworkDelivery.Unreliable);
        }
        public void SendTestBrokenState(ulong recipient)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsServer || !profiles.TryGetValue(manager.LocalClientId,out var p)) return;
            using var writer = new Unity.Netcode.FastBufferWriter(160,Unity.Collections.Allocator.Temp);
            writer.WriteValueSafe(VoiceRevisionPolicy.Next(revision)); writer.WriteValueSafe((byte)2);
            for (int i=0;i<2;i++)
            {
                // First entry is valid; the duplicate second entry must not partially replace live state.
                writer.WriteValueSafe(p.Id); writer.WriteValueSafe((byte)p.Role); writer.WriteValueSafe((byte)p.Life);
                writer.WriteValueSafe((byte)p.Room); writer.WriteValueSafe(p.Area<0?byte.MaxValue:(byte)p.Area);
                writer.WriteValueSafe(p.Since);
            }
            messaging.SendNamedMessage(State,recipient,writer,Unity.Netcode.NetworkDelivery.ReliableSequenced);
        }
#endif
    }
}
