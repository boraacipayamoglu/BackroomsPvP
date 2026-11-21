using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool partyWatching,partyBadStateSent;
        private double nextPartyVoiceFrame;
        private readonly byte[] partyPcm=new byte[VoiceAudioBuffer.FrameBytes];
        private readonly long[] partyHeard=new long[4],partyHeardBefore=new long[4],roundHeard=new long[4],roundHeardBefore=new long[4];
        private VoiceContext savedPartySession,savedRoundContext;
        private uint partyStateBefore,partySourceSince;
        private long partyDroppedBefore;
        private object partyUnchanged,partyAcrossJoin;
        private void PartyReceived(ulong speaker,VoiceChannel channel)
        { for(int i=0;i<4;i++)if(ids[i]==speaker){if(channel==VoiceChannel.Party)partyHeard[i]++;else roundHeard[i]++;} }
        private void DetachPartyVoice()
        { if(partyWatching && voice!=null)voice.PacketReceived-=PartyReceived; }
        private bool PartyFileBarrier(string suffix)
        {
            for(int i=0;i<4;i++)if(!File.Exists(Path.Combine(folder,sequence+"-"+i+suffix)))return false;
            return true;
        }
        private bool StepPartyVoice()
        {
            if(command==null || !command.StartsWith("party-",StringComparison.Ordinal))return false;
            bool three=command=="party-three",round=command.StartsWith("party-round-",StringComparison.Ordinal) ||
                command=="party-no-party" || command=="party-reject-old-round" || command=="party-reject-future-round";
            bool negative=command=="party-no-party" || command.StartsWith("party-reject-",StringComparison.Ordinal);
            bool place=command=="party-place-lobby" || command=="party-round-place";
            if(three && slot==1 && !manager.IsConnectedClient)
            {
                if(!acted){acted=true;File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".party-armed"),"offline");}
                if(Elapsed>=0.8)File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".party-baseline"),"offline");
                if(Elapsed>2.8 && PartyFileBarrier(".party-armed")){Require(Offline(),"offline peer retained voice");Ack();}
                return true;
            }
            if(Local==null || Run==null || !Run.IsSpawned || voice.Profiles.Count!=(three?3:4))return true;
            if(round ? !Run.PvpRunning || voice.CommunicationContext.Scope!=VoiceScope.Round || voice.CommunicationContext.Stamp!=Run.Stamp : !voice.PartyVoice)return true;
            if(!partyWatching){partyWatching=true;voice.PacketReceived+=PartyReceived;}
            Local.SubmitTestInput(Vector2.zero,90);
            if(!acted)
            {
                acted=true;partyBadStateSent=false;partyStateBefore=voice.Revision;
                partySourceSince=voice.Profiles.TryGetValue(ids[1],out var first)?first.Since:0;
                partyUnchanged=voice.TestStreamIdentity(ids[1],VoiceChannel.Party);
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".party-armed"),"ready");
            }
            if(!PartyFileBarrier(".party-armed"))return true;
            if(!selected)
            {
                selected=true;
                if(slot==0 && command=="party-place-lobby")
                    for(int i=0;i<4;i++)Player(i).ResetForRunOnServer(i==0?new Vector3(-12,0.1f,0):
                        i==1?new Vector3(0,0.1f,-2):i==2?new Vector3(10,0.1f,-2):new Vector3(17,0.1f,0));
                if(slot==0 && command=="party-move")Player(1).ResetForRunOnServer(new Vector3(9,0.1f,2));
                if(slot==0 && command=="party-round-place")
                    for(int i=0;i<4;i++)if(Player(i).Life.IsFree)Player(i).ResetForRunOnServer(i==0?new Vector3(-11,0.1f,1):
                        i==1?new Vector3(-12,0.1f,-1):new Vector3(-11+i,0.1f,1));
                if(slot==2 && command=="party-mute-peer3")voice.SetSpeakerMuted(ids[3],true);
                if(slot==2 && command=="party-unmute-peer3")voice.SetSpeakerMuted(ids[3],false);
                if(slot==2 && command=="party-mute-all")voice.SetListeningMuted(true);
                if(slot==2 && command=="party-unmute-all")voice.SetListeningMuted(false);
            }
            if(place){if(Elapsed>1)Ack();return true;}
            if(!sampled && Elapsed>=0.8)
            {
                sampled=true;partyDroppedBefore=voice.DroppedPackets;nextPartyVoiceFrame=Time.realtimeSinceStartupAsDouble;
                Array.Copy(partyHeard,partyHeardBefore,4);Array.Copy(roundHeard,roundHeardBefore,4);
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".party-baseline"),"measured");
            }
            if(!sampled || !PartyFileBarrier(".party-baseline"))return true;
            var bad=command=="party-reject-old-round"?savedRoundContext:command=="party-reject-future-round"?
                new VoiceContext(voice.CommunicationContext.Session,VoiceScope.Round,Run.Stamp+2,91):savedPartySession;
            var rejectedChannel=round && command!="party-no-party"?VoiceChannel.Proximity:VoiceChannel.Party;
            for(int burst=0;burst<3 && Time.realtimeSinceStartupAsDouble>=nextPartyVoiceFrame;burst++)
            {
                nextPartyVoiceFrame+=0.02;
                if(negative)
                {
                    if(slot==1)voice.SendTestRevisionFrame(voice.Revision,rejectedChannel,partyPcm,bad);
                    if(slot==0)voice.SendTestOldDown(ids[rejectedChannel==VoiceChannel.Party?2:3],ids[rejectedChannel==VoiceChannel.Party?0:2],
                        voice.Revision,partyPcm,bad,rejectedChannel);
                }
                else if(round)
                {if(slot<=2)voice.SendTestFrame(VoiceChannel.Proximity,partyPcm);}
                else voice.SendTestFrame(VoiceChannel.Party,partyPcm);
            }
            if(Time.realtimeSinceStartupAsDouble-nextPartyVoiceFrame>0.1)nextPartyVoiceFrame=Time.realtimeSinceStartupAsDouble+0.02;
            if(command=="party-malformed" && slot==0 && !partyBadStateSent)
            {
                partyBadStateSent=true;
                for(int mutation=0;mutation<=4;mutation++)for(int recipient=1;recipient<4;recipient++)voice.SendTestBrokenState(ids[recipient],mutation);
            }
            if(Elapsed<2.8)return true;
            if(negative)
            {
                for(int i=0;i<4;i++)Require(partyHeard[i]==partyHeardBefore[i] && roundHeard[i]==roundHeardBefore[i],"old/future context reached a listener");
                if(slot==0)Require(voice.DroppedPackets>partyDroppedBefore+5,"bad-context upstream did not exercise server rejection");
                if(command=="party-reject-old-session")Require(bad.Session!=voice.CommunicationContext.Session &&
                    bad.Scope==voice.CommunicationContext.Scope && bad.Stamp==voice.CommunicationContext.Stamp,"old-session test must isolate nonce");
                if(command=="party-reject-old-round")Require(bad.Session==voice.CommunicationContext.Session && bad.Scope==VoiceScope.Round &&
                    bad.Stamp!=Run.Stamp,"old-round test must isolate generation");
            }
            else if(round)
            {
                for(int i=0;i<4;i++)
                {
                    var p=voice.Profiles[ids[i]];var local=voice.Profiles[manager.LocalClientId];
                    bool expected=i<=2 && VoiceRoutingPolicy.CanReceive(new VoiceParticipant(p.Id,p.Role,p.Life,p.Room,p.Area,Player(i).transform.position),
                        new VoiceParticipant(local.Id,local.Role,local.Life,local.Room,local.Area,Local.transform.position),VoiceChannel.Proximity);
                    Require(expected?roundHeard[i]>roundHeardBefore[i]+5:roundHeard[i]==roundHeardBefore[i],"active-round voice permission changed for sender "+i);
                    Require(partyHeard[i]==partyHeardBefore[i],"party speech leaked into a round");
                }
                bool setup=Run.AssignedRole(manager.LocalClientId)==VoiceRole.Survivor && Local.Life.Condition!=SurvivorCondition.Eliminated;
                Require(voice.TestCanSetupMicrophone()==setup,"active-round capture eligibility changed");
                if(!savedRoundContext.IsUsable)savedRoundContext=voice.CommunicationContext;
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    bool expected=i!=slot && !(three && i==1);
                    Require(expected?partyHeard[i]>partyHeardBefore[i]+5:partyHeard[i]==partyHeardBefore[i],"party audience/self-echo incorrect for sender "+i);
                    bool audible=expected && !(slot==2 && (command=="party-mute-all" || command=="party-mute-peer3" && i==3));
                    Require(voice.TestPlaybackExists(ids[i],VoiceChannel.Party)==audible,"party mute/playback state incorrect for sender "+i);
                    if(audible)Require(GameObject.Find("Voice "+ids[i]+" Party").GetComponent<AudioSource>().spatialBlend==0,"party playback still attenuates by room/distance");
                }
                Require(voice.TestCanSetupMicrophone(),"party still restricted by previous role/life");
                if(command=="party-save-session")savedPartySession=voice.CommunicationContext;
                if(command=="party-after-rehost")Require(savedPartySession.IsUsable && savedPartySession.Session!=voice.CommunicationContext.Session &&
                    savedPartySession.Stamp==voice.CommunicationContext.Stamp,"new session identity was not established");
                if(command=="party-move" || command=="party-mute-peer3" || command=="party-unmute-peer3")
                {
                    Require(voice.Profiles[ids[1]].Since==partySourceSince,"irrelevant party profile change invalidated speech");
                    if(slot==2)Require(ReferenceEquals(partyUnchanged,voice.TestStreamIdentity(ids[1],VoiceChannel.Party)),"unrelated party stream was replaced");
                }
                if(command=="party-malformed")Require(voice.Revision==partyStateBefore && voice.Profiles.Count==4,"malformed state partially committed");
                if(command=="party-three" && slot==2)partyAcrossJoin=voice.TestStreamIdentity(ids[3],VoiceChannel.Party);
                if(command=="party-after-join" && slot==2)Require(ReferenceEquals(partyAcrossJoin,voice.TestStreamIdentity(ids[3],VoiceChannel.Party)),"joining member interrupted unaffected party speech");
            }
            Debug.Log("[BPVP-PARTY-VOICE] PASS slot="+slot+" case="+command+" scope="+voice.CommunicationContext.Scope+" stamp="+voice.CommunicationContext.Stamp);
            Ack();return true;
        }
#endif
    }
}
