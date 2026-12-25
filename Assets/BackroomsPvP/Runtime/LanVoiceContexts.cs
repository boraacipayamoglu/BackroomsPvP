using System.Collections.Generic;

namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private readonly Dictionary<ulong,(VoiceRole,VoiceLifeState,int,int,VoiceContext)> publishedContexts =
            new Dictionary<ulong,(VoiceRole,VoiceLifeState,int,int,VoiceContext)>();
        private bool observedBoundary;
        private VoiceContext observedContext;

        private void ObserveVoiceBoundary()
        {
            var current=LiveVoiceContext;
            if (observedBoundary && !current.Equals(observedContext)) { ClearStreams();DiscardCaptureBacklog(); }
            observedContext=current;observedBoundary=true;
        }

        private void AdvanceProfileContexts(uint nextRevision,VoiceContext active)
        {
            foreach (var p in profiles.Values)
            {
                var context = active.Scope==VoiceScope.Party ? (VoiceRole.Unknown,VoiceLifeState.Free,0,-1,active) :
                    (p.Role,p.Life,p.Room,p.Area,active);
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
        {
            if (id == manager.LocalClientId) { ClearStreams();DiscardCaptureBacklog(); }
            else ClearSpeakerStreams(id);
        }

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
        // Where this computer plays that voice, or null.
        internal UnityEngine.Vector3? TestPlaybackAt(ulong id,VoiceChannel channel) =>
            UnityEngine.Debug.isDebugBuild && streams.TryGetValue((id,channel),out var stream) && stream.Object != null ? stream.Object.transform.position : (UnityEngine.Vector3?)null;
        public void SendTestOldCameraFrame(uint feedRevision, byte[] pcm)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsConnectedClient || manager.IsServer || pcm.Length != VoiceAudioBuffer.FrameBytes) return;
            using var writer = new Unity.Netcode.FastBufferWriter(UpBytes + CameraRevisionBytes, Unity.Collections.Allocator.Temp);
            VoiceWire.WriteFrameHeader(writer, revision, communicationContext, VoiceChannel.Camera, ++outgoingSequence);
            writer.WriteValueSafe(feedRevision);
            writer.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Up, Unity.Netcode.NetworkManager.ServerClientId, writer, Unity.Netcode.NetworkDelivery.Unreliable);
        }
        public void SendTestRevisionFrame(uint oldRevision,VoiceChannel channel,byte[] pcm,VoiceContext? contextOverride=null)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsConnectedClient || pcm.Length != VoiceAudioBuffer.FrameBytes) return;
            outgoingSequence++;
            var packetContext=contextOverride??communicationContext;
            if (manager.IsServer) Route(manager.LocalClientId,oldRevision,packetContext,channel,outgoingSequence,pcm);
            else
            {
                using var writer = new Unity.Netcode.FastBufferWriter(UpBytes,Unity.Collections.Allocator.Temp);
                VoiceWire.WriteFrameHeader(writer,oldRevision,packetContext,channel,outgoingSequence);writer.WriteBytesSafe(pcm);
                messaging.SendNamedMessage(Up,Unity.Netcode.NetworkManager.ServerClientId,writer,Unity.Netcode.NetworkDelivery.Unreliable);
            }
        }
        public void SendTestOldDown(ulong recipient,ulong speaker,uint oldRevision,byte[] pcm,
            VoiceContext? contextOverride=null,VoiceChannel channel=VoiceChannel.Proximity)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsServer) return;
            using var writer = new Unity.Netcode.FastBufferWriter(DownBytes,Unity.Collections.Allocator.Temp);
            VoiceWire.WriteFrameHeader(writer,oldRevision,contextOverride??communicationContext,channel,uint.MaxValue/2);
            writer.WriteValueSafe(speaker);writer.WriteBytesSafe(pcm);
            messaging.SendNamedMessage(Down,recipient,writer,Unity.Netcode.NetworkDelivery.Unreliable);
        }
        public void SendTestBrokenState(ulong recipient,int mutation=0)
        {
            if (!UnityEngine.Debug.isDebugBuild || !manager.IsServer || !profiles.TryGetValue(manager.LocalClientId,out var p)) return;
            using var writer = new Unity.Netcode.FastBufferWriter(160,Unity.Collections.Allocator.Temp);
            var broken=communicationContext;
            if(mutation==1)broken=new VoiceContext(broken.Session,(VoiceScope)255,broken.Stamp);
            if(mutation==2)broken=new VoiceContext(broken.Session,broken.Scope,1);
            if(mutation==3)broken=new VoiceContext(0,broken.Scope,broken.Stamp);
            if(mutation==4)broken=new VoiceContext(broken.Session==ulong.MaxValue?1:broken.Session+1,broken.Scope,broken.Stamp);
            writer.WriteValueSafe(VoiceRevisionPolicy.Next(revision));VoiceWire.WriteContext(writer,broken);
            int count=mutation==0?2:1;writer.WriteValueSafe((byte)count);
            for (int i=0;i<count;i++)
            {
                // Header mutations have an otherwise-valid single entry; duplication is an independent case.
                writer.WriteValueSafe(p.Id); writer.WriteValueSafe((byte)p.Role); writer.WriteValueSafe((byte)p.Life);
                byte room=(byte)p.Room,area=p.Area<0?byte.MaxValue:(byte)p.Area;
                if(mutation==5){room=4;area=1;}
                if(mutation==6){room=1;area=2;}
                if(mutation==7){room=0;area=1;}
                if(mutation==8){room=byte.MaxValue;area=1;}
                if(mutation==9){room=1;area=4;}
                writer.WriteValueSafe(room); writer.WriteValueSafe(area);
                writer.WriteValueSafe(p.Since);
            }
            messaging.SendNamedMessage(State,recipient,writer,Unity.Netcode.NetworkDelivery.ReliableSequenced);
        }
#endif
    }
}
