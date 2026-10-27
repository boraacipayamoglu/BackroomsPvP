using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool boundsWatching, boundsShifted, boundsInvalid, boundsMuted;
        private double nextBoundsFrame;
        private readonly byte[] boundsPcm = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly long[] boundsHeard = new long[4], boundsBefore = new long[4];
        private void BoundsReceived(ulong speaker, VoiceChannel channel)
        { for (int i=0;i<4;i++) if (ids[i]==speaker) boundsHeard[i]++; }
        private void DetachVoiceBounds()
        { if (boundsWatching && voice!=null) voice.PacketReceived-=BoundsReceived; }
        private bool BoundsBarrier(string suffix)
        {
            for(int i=0;i<4;i++) if(!File.Exists(Path.Combine(folder,sequence+"-"+i+suffix)))return false;
            return true;
        }
        private bool StepVoiceBounds()
        {
            if (!command.StartsWith("bounds-",StringComparison.Ordinal)) return false;
            if(command=="bounds-invalid-host")
            {
                if(slot==0 && !acted)
                {
                    acted=true;var saved=session.Rooms.VoiceBounds;
                    try { session.Rooms.VoiceBounds=null;Require(!session.StartTestSession(true),"invalid voice bounds hosted"); }
                    finally { session.Rooms.VoiceBounds=saved; }
                }
                if(Elapsed>0.8){Require(Offline(),"invalid host left session state");Ack();}return true;
            }
            if(Local==null || Run==null || !Run.IsSpawned || voice.Profiles.Count!=4)return true;
            Local.SubmitTestInput(Vector2.zero,90);
            if(!boundsWatching){boundsWatching=true;voice.PacketReceived+=BoundsReceived;}
            var definition=session.Rooms.VoiceBounds;
            bool audio=command=="bounds-proximity" || command=="bounds-radio" || command=="bounds-denied" ||
                command=="bounds-denied-radio" || command=="bounds-party" || command=="bounds-mute" || command=="bounds-unmute";
            bool party=command=="bounds-party";
            var channel=party?VoiceChannel.Party:command.Contains("radio")?VoiceChannel.Radio:VoiceChannel.Proximity;
            if(!acted)
            {
                acted=true;
                if(command=="bounds-shift") boundsShifted=true;
                if(command=="bounds-default") boundsShifted=false;
                if(command=="bounds-invalidate") boundsInvalid=true;
                if(command=="bounds-restore") boundsInvalid=false;
                if(slot==0)
                {
                    if(command=="bounds-shift" || command=="bounds-default")
                    { definition.transform.position=boundsShifted?Vector3.right*10:Vector3.zero;definition.name="Authored voice footprint"; }
                    if(command=="bounds-invalidate" || command=="bounds-restore") definition.SecondBoundary=boundsInvalid?-5:5;
                    if(command=="bounds-place")
                        for(int i=0;i<4;i++)if(Player(i).Life.IsFree)Player(i).ResetForRunOnServer(
                            (i==0?new Vector3(-11,0.1f,-2):i==1?new Vector3(-12,0.1f,0):i==2?new Vector3(-10,0.1f,0):new Vector3(0,0.1f,0))+
                            (boundsShifted?Vector3.right*10:Vector3.zero));
                    if(command=="bounds-boundaries")
                    { Player(1).ResetForRunOnServer(new Vector3(-5,0.1f,0));Player(2).ResetForRunOnServer(new Vector3(5,0.1f,0)); }
                    if(command=="bounds-outside")Player(1).ResetForRunOnServer(new Vector3(-10,0.1f,6));
                    if(command=="bounds-invalid-reset")
                    {
                        var saved=session.Rooms.VoiceBounds;var lobby=Run.Lobby;uint stamp=Run.Stamp;int puzzle=Run.Terminal.PuzzleId;
                        var lives=new SurvivorState[4];var positions=new Vector3[4];
                        for(int i=0;i<4;i++){lives[i]=Player(i).Life;positions[i]=Player(i).transform.position;}
                        try
                        {
                            session.Rooms.VoiceBounds=null;Require(!Run.StartTestPvpRound(0),"missing voice definition started round");
                            Require(Run.Stamp==stamp && Run.Lobby.Equals(lobby) && Run.Terminal.PuzzleId==puzzle,"failed reset changed round/puzzle");
                            for(int i=0;i<4;i++)Require(Player(i).Life.Equals(lives[i]) && Player(i).transform.position.Equals(positions[i]),"failed reset changed player");
                        }
                        finally { session.Rooms.VoiceBounds=saved; }
                    }
                }
                if(slot==2 && (command=="bounds-mute" || command=="bounds-unmute"))
                { boundsMuted=command=="bounds-mute";voice.SetSpeakerMuted(ids[1],boundsMuted); }
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".bounds-armed"),"ready");
            }
            if(!BoundsBarrier(".bounds-armed"))return true;
            if(!audio)
            {
                if(Elapsed<1)return true;
                if(command=="bounds-place")for(int i=0;i<4;i++)
                {
                    int expected=Player(i).Life.IsFree?(i==3?2:1):1;
                    Require(voice.Profiles[ids[i]].Room==expected && voice.Profiles[ids[i]].Area==expected,"authored server region not replicated");
                }
                if(command=="bounds-shift" || command=="bounds-default")
                    Require(definition.transform.position==(slot==0 && boundsShifted?Vector3.right*10:Vector3.zero),"client region fixture unexpectedly moved its own geometry");
                if(command=="bounds-boundaries")Require(voice.Profiles[ids[1]].Room==2 && voice.Profiles[ids[2]].Room==3,"exact doorway ownership changed");
                if(command=="bounds-outside")Require(voice.Profiles[ids[1]].Room==0 && voice.Profiles[ids[1]].Area==-1,"outside region not unassigned");
                if(command=="bounds-invalidate")foreach(var p in voice.Profiles.Values)Require(p.Room==0 && p.Area==-1,"invalid whole set retained spatial permission");
                Ack();return true;
            }
            if(!sampled && Elapsed>=0.8)
            {
                sampled=true;Array.Copy(boundsHeard,boundsBefore,4);nextBoundsFrame=Time.realtimeSinceStartupAsDouble;
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".bounds-baseline"),"measured");
            }
            if(!sampled || !BoundsBarrier(".bounds-baseline"))return true;
            if(Time.realtimeSinceStartupAsDouble>=nextBoundsFrame)
            { nextBoundsFrame=Time.realtimeSinceStartupAsDouble+0.02;voice.SendTestFrame(channel,boundsPcm); }
            if(Elapsed<2.8)return true;
            foreach(int i in new[]{0,1,2,3})
            {
                var source=voice.Profiles[ids[i]];var recipient=voice.Profiles[ids[slot]];
                bool expected=party?i!=slot:VoiceRoutingPolicy.CanReceive(
                    new VoiceParticipant(ids[i],Run.AssignedRole(ids[i]),Player(i).Life.VoiceLife,boundsInvalid?0:source.Room,boundsInvalid?-1:source.Area,Player(i).transform.position),
                    new VoiceParticipant(ids[slot],Run.AssignedRole(ids[slot]),Local.Life.VoiceLife,boundsInvalid?0:recipient.Room,boundsInvalid?-1:recipient.Area,Local.transform.position),channel);
                Require(expected?boundsHeard[i]>boundsBefore[i]+5:boundsHeard[i]==boundsBefore[i],"voice audience changed for source "+i+" in "+command);
                bool audible=expected && !(slot==2 && boundsMuted && i==1);
                Require(voice.TestPlaybackExists(ids[i],channel)==audible,"playback/mute ownership changed for source "+i);
            }
            Ack();return true;
        }
#endif
    }
}
