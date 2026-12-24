using System;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceScopeChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Scope Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play before running isolated voice scope checks.");
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Voice scope: "+label);}
            foreach(ulong session in new[]{0UL,17UL,ulong.MaxValue})
            foreach(VoiceScope scope in new[]{VoiceScope.Unavailable,VoiceScope.Technical,VoiceScope.Party,VoiceScope.Round,(VoiceScope)255})
            foreach(uint stamp in new[]{0u,1u,2u,3u,4u,uint.MaxValue-1,uint.MaxValue})
            foreach(ulong topology in new[]{0UL,91UL})
            {
                var c=new VoiceContext(session,scope,stamp,topology);
                bool valid=session!=0 && (scope==VoiceScope.Round || topology==0) &&
                    ((scope==VoiceScope.Unavailable || scope==VoiceScope.Technical)?stamp==0:
                    (scope==VoiceScope.Party || scope==VoiceScope.Round) && stamp%2==0);
                Check(c.IsValid==valid && c.IsUsable==(valid && scope!=VoiceScope.Unavailable &&
                    (scope!=VoiceScope.Round || topology!=0)),"bounded mode/session/generation/topology");
            }
            var party=new VoiceContext(17,VoiceScope.Party,2);
            var roster=PvpLobbyState.Empty;roster.Player0=0;roster.Player1=1;roster.Player2=2;roster.Player3=3;
            Check(RoundLifecycleRules.TryStart(roster,uint.MaxValue-1,0,out var running,out uint startStamp) && startStamp==0 &&
                new VoiceContext(17,VoiceScope.Round,startStamp,91).IsUsable,"actual PvP start wrap remains voice-eligible");
            Check(RoundLifecycleRules.TryStop(running,uint.MaxValue-1,PvpStopReason.HostEnded,ulong.MaxValue,out _,out uint stopStamp) &&
                stopStamp==0 && new VoiceContext(17,VoiceScope.Party,stopStamp).IsUsable,"actual PvP stop wrap remains party-eligible");
            Check(party.Equals(new VoiceContext(17,VoiceScope.Party,2)) && party.GetHashCode()==new VoiceContext(17,VoiceScope.Party,2).GetHashCode(),"value identity");
            Check(!party.Equals(new VoiceContext(18,VoiceScope.Party,2)) && !party.Equals(new VoiceContext(17,VoiceScope.Party,3)) &&
                !party.Equals(new VoiceContext(17,VoiceScope.Round,2)),"independent session, scope and epoch fences");
            Check(!new VoiceContext(17,VoiceScope.Round,2,91).Equals(new VoiceContext(17,VoiceScope.Round,2,92)) &&
                !VoiceCommunicationPolicy.AllowsChannel(new VoiceContext(17,VoiceScope.Round,2),VoiceChannel.Proximity),
                "independent topology fence and no audio without topology");
            foreach(VoiceScope scope in new[]{VoiceScope.Unavailable,VoiceScope.Technical,VoiceScope.Party,VoiceScope.Round})
            foreach(VoiceRole senderRole in Enum.GetValues(typeof(VoiceRole)))
            foreach(VoiceRole recipientRole in Enum.GetValues(typeof(VoiceRole)))
            foreach(VoiceLifeState senderLife in new[]{VoiceLifeState.Free,VoiceLifeState.Imprisoned,VoiceLifeState.Eliminated})
            foreach(VoiceLifeState recipientLife in new[]{VoiceLifeState.Free,VoiceLifeState.Imprisoned,VoiceLifeState.Eliminated})
            foreach(int room in new[]{1,2})
            foreach(VoiceChannel channel in Enum.GetValues(typeof(VoiceChannel)))
            {
                var c=new VoiceContext(17,scope,scope==VoiceScope.Party || scope==VoiceScope.Round?2u:0u,
                    scope==VoiceScope.Round?91UL:0UL);
                var sender=new VoiceParticipant(1,senderRole,senderLife,1,1,new Vector3(-10,1,0));
                var recipient=new VoiceParticipant(2,recipientRole,recipientLife,room,room,new Vector3(room==1?-9:0,1,0));
                bool expected=scope==VoiceScope.Party?channel==VoiceChannel.Party:scope!=VoiceScope.Unavailable &&
                    VoiceRoutingPolicy.CanReceive(sender,recipient,channel);
                Check(VoiceCommunicationPolicy.CanReceive(c,sender,recipient,channel)==expected,"party broadens only the selected scope; gameplay routing unchanged");
            }
            Check(VoiceCommunicationPolicy.AllowsChannel(new VoiceContext(17,VoiceScope.Round,2,91),VoiceChannel.Camera) &&
                !VoiceCommunicationPolicy.AllowsChannel(party,VoiceChannel.Camera) &&
                !VoiceCommunicationPolicy.AllowsChannel(new VoiceContext(17,VoiceScope.Technical,0),VoiceChannel.Camera), "camera audio requires active room PvP scope");
            var unknown=new VoiceParticipant(1,VoiceRole.Unknown,VoiceLifeState.Unknown,0,-1,new Vector3(float.NaN,0,0));
            var other=new VoiceParticipant(2,VoiceRole.Monster,VoiceLifeState.Eliminated,3,3,new Vector3(999,0,0));
            Check(VoiceCommunicationPolicy.CanReceive(party,unknown,other,VoiceChannel.Party),"joined party ignores irrelevant gameplay diagnostics");
            Check(!VoiceCommunicationPolicy.CanReceive(party,unknown,unknown,VoiceChannel.Party) &&
                !VoiceCommunicationPolicy.CanReceive(party,new VoiceParticipant(ulong.MaxValue,VoiceRole.Unknown,VoiceLifeState.Free,0,0,Vector3.zero),other,VoiceChannel.Party),"no self echo or invalid participant id");
            foreach(VoiceScope scope in new[]{VoiceScope.Unavailable,VoiceScope.Technical,VoiceScope.Party,VoiceScope.Round})
            foreach(bool enabled in new[]{false,true})foreach(bool speak in new[]{false,true})foreach(bool focused in new[]{false,true})
            foreach(bool pointer in new[]{false,true})foreach(bool v in new[]{false,true})foreach(bool b in new[]{false,true})
            {
                var expected=VoiceChannel.Unknown;
                if(enabled && speak && focused)
                {
                    if(scope==VoiceScope.Party && v)expected=VoiceChannel.Party;
                    if((scope==VoiceScope.Round || scope==VoiceScope.Technical) && pointer)
                        expected=b?VoiceChannel.Radio:v?VoiceChannel.Proximity:VoiceChannel.Unknown;
                }
                Check(VoiceInputPolicy.Channel(scope,enabled,speak,focused,pointer,v,b)==expected,"mic opt-in/focus/PTT/pointer policy");
                Check(VoiceInputPolicy.Channel(scope,enabled,speak,focused,pointer,v,b,true)==expected,"a floor with a radio");
                // Where there is no radio B does nothing, and V still talks while B is down.
                var without=expected==VoiceChannel.Radio?(v?VoiceChannel.Proximity:VoiceChannel.Unknown):expected;
                Check(VoiceInputPolicy.Channel(scope,enabled,speak,focused,pointer,v,b,false)==without,"a floor without a radio");
            }
            var pcm=Enumerable.Range(0,VoiceAudioBuffer.FrameBytes).Select(i=>(byte)(i%251)).ToArray();
            foreach(var c in new[]{party,new VoiceContext(ulong.MaxValue,VoiceScope.Round,uint.MaxValue-1,ulong.MaxValue),new VoiceContext(17,VoiceScope.Technical,0)})
            {
                using var writer=new FastBufferWriter(VoiceWire.DownBytes,Allocator.Temp);
                VoiceWire.WriteFrameHeader(writer,31,c,VoiceChannel.Party,45);writer.WriteValueSafe(91UL);writer.WriteBytesSafe(pcm);
                Check(writer.Length==VoiceWire.DownBytes && VoiceWire.UpBytes==670 && VoiceWire.DownBytes==678,"exact frame layout");
                using var reader=new FastBufferReader(writer,Allocator.Temp);
                VoiceWire.ReadFrameHeader(reader,out uint revision,out var decoded,out var channel,out uint sequence);
                reader.ReadValueSafe(out ulong speaker);var payload=new byte[pcm.Length];reader.ReadBytesSafe(ref payload,payload.Length);
                Check(decoded.Equals(c) && revision==31 && channel==VoiceChannel.Party && sequence==45 && speaker==91 &&
                    payload.SequenceEqual(pcm) && reader.Length==reader.Position,"actual codec roundtrip and cursor advancement");
            }
            var root=new GameObject("Temporary voice state parser checks");
            try
            {
                var manager=root.AddComponent<NetworkManager>();var voice=root.AddComponent<LanVoice>();
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                typeof(LanVoice).GetField("manager",flags).SetValue(voice,manager);
                var receive=typeof(LanVoice).GetMethod("ReceiveState",flags);
                void State(VoiceContext c,uint revision,int mutation=0)
                {
                    using var writer=new FastBufferWriter(160,Allocator.Temp);
                    writer.WriteValueSafe(revision);VoiceWire.WriteContext(writer,c);writer.WriteValueSafe((byte)2);
                    for(int i=0;i<2;i++)
                    {
                        writer.WriteValueSafe((ulong)(mutation==1?1:i+1));writer.WriteValueSafe((byte)(mutation==2 && i==1?255:0));
                        writer.WriteValueSafe((byte)(mutation==3 && i==1?0:1));writer.WriteValueSafe((byte)(mutation==4 && i==1?4:1));
                        writer.WriteValueSafe((byte)(mutation==5 && i==1?4:1));writer.WriteValueSafe(mutation==6 && i==1?0u:7u);
                    }
                    if(mutation==7)writer.WriteValueSafe((byte)1);
                    Check(writer.Length==(mutation==7?59:58) && VoiceWire.StateHeaderBytes==26,"state layout including all profiles");
                    using var reader=new FastBufferReader(writer,Allocator.Temp);
                    receive.Invoke(voice,new object[]{0UL,reader});
                }
                State(party,9);
                Check(voice.Revision==9 && voice.Profiles.Count==2 && voice.CommunicationContext.Equals(party),"valid authoritative state");
                foreach(var invalid in new[]{new VoiceContext(0,VoiceScope.Party,2),new VoiceContext(18,VoiceScope.Party,2),
                    new VoiceContext(17,(VoiceScope)255,2),new VoiceContext(17,VoiceScope.Party,1),new VoiceContext(17,VoiceScope.Round,3,91),
                    new VoiceContext(17,VoiceScope.Party,2,91)})
                {
                    State(invalid,10);
                    Check(voice.Revision==9 && voice.CommunicationContext.Equals(party) && voice.Profiles.Count==2,"bad context cannot partially commit state");
                }
                for(int mutation=1;mutation<=7;mutation++)
                {
                    State(party,10,mutation);
                    Check(voice.Revision==9 && voice.CommunicationContext.Equals(party) && voice.Profiles.Count==2 &&
                        voice.Profiles[2].Since==7,"malformed body remains atomic");
                }
                State(party,9);Check(voice.Revision==9,"duplicate revision ignored");
                var next = new VoiceContext(17,VoiceScope.Round,4,91);
                State(next,10);
                Check(voice.Revision==10 && voice.CommunicationContext.Equals(next),"same-session new context accepted");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("[BPVP-VOICE-SCOPE-CHECKS] PASS checks="+checks+"; explicit contexts, permission scopes, PTT, wire layouts and atomic state parsing; no microphone opened.");
        }
    }
}
