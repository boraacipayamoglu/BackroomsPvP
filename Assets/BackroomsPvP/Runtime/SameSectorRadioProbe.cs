using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool sectorWatching,sectorPeerMuted,sectorAllMuted;
        private double sectorNextFrame;
        private readonly long[] sectorHeard=new long[4],sectorBefore=new long[4];
        private readonly byte[] sectorPcm=new byte[VoiceAudioBuffer.FrameBytes];
        private void SectorReceived(ulong speaker,VoiceChannel channel)
        {if(channel==VoiceChannel.Radio)for(int i=0;i<4;i++)if(ids[i]==speaker)sectorHeard[i]++;}
        private void DetachSectorRadio(){if(sectorWatching && voice!=null)voice.PacketReceived-=SectorReceived;}
        private bool SectorBarrier(string suffix)
        {for(int i=0;i<4;i++)if(!File.Exists(Path.Combine(folder,sequence+"-"+i+suffix)))return false;return true;}
        private bool StepSectorRadio()
        {
            if(command==null || !command.StartsWith("radio-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.PvpRunning || voice.Profiles.Count!=4)return true;
            Local.SubmitTestInput(Vector2.zero,Run.CctvStationFacingYaw);
            if(!sectorWatching){sectorWatching=true;voice.PacketReceived+=SectorReceived;}
            bool place=command.EndsWith("-place",StringComparison.Ordinal);
            if(!acted)
            {
                acted=true;
                if(slot==0 && place)
                {
                    var points=new Vector3[4];
                    if(command=="radio-security-place")
                    {
                        points[1]=Run.CctvStationUsePosition;points[2]=new Vector3(-30,0.1f,60);points[3]=new Vector3(0,0.1f,40);
                    }
                    else if(command=="radio-central-place")
                    {points[1]=new Vector3(0,0.1f,40);points[2]=new Vector3(0,0.1f,80);points[3]=new Vector3(-30,0.1f,40);}
                    else if(command=="radio-east-place")
                    {points[1]=new Vector3(30,0.1f,60);points[2]=new Vector3(40,0.1f,20);points[3]=new Vector3(-30,0.1f,60);}
                    else if(command=="radio-life-place")
                    {points[1]=Run.CctvStationUsePosition;points[2]=new Vector3(30,0.1f,60);points[3]=Player(3).transform.position;}
                    else if(command=="radio-outside-place")
                    {points[1]=session.Rooms.VoiceBounds.transform.TransformPoint(new Vector3(-10,0.1f,session.Rooms.VoiceBounds.LocalMax.z+1));
                        points[2]=new Vector3(-30,0.1f,60);points[3]=new Vector3(0,0.1f,40);}
                    else throw new InvalidOperationException("Unknown radio placement");
                    points[0]=points[1]+Vector3.forward*2.5f;
                    for(int i=0;i<4;i++)if(Player(i).Life.IsFree)Player(i).ResetForRunOnServer(points[i]);
                }
                if(slot==2 && (command=="radio-mute-peer" || command=="radio-unmute-peer"))
                {sectorPeerMuted=command=="radio-mute-peer";voice.SetSpeakerMuted(ids[1],sectorPeerMuted);}
                if(slot==2 && (command=="radio-mute-all" || command=="radio-unmute-all"))
                {sectorAllMuted=command=="radio-mute-all";voice.SetListeningMuted(sectorAllMuted);}
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".sector-armed"),"ready");
            }
            if(!SectorBarrier(".sector-armed"))return true;
            if(place)
            {
                if(Elapsed<1.2)return true;
                int[] expected=command=="radio-security-place"?new[]{1,1,1,2}:command=="radio-central-place"?new[]{2,2,2,1}:
                    command=="radio-east-place"?new[]{3,3,3,1}:command=="radio-life-place"?new[]{1,1,3,1}:new[]{0,0,1,2};
                for(int i=0;i<4;i++)Require(voice.Profiles[ids[i]].Room==expected[i],"radio placement/profile sector "+i);
                if(command=="radio-security-place" || command=="radio-central-place" || command=="radio-east-place")
                    Require(Vector3.Distance(Player(1).transform.position,Player(2).transform.position)>15,"long-range fixture inside proximity distance");
                Ack();return true;
            }
            if(!sampled && Elapsed>=0.8)
            {
                sampled=true;Array.Copy(sectorHeard,sectorBefore,4);sectorNextFrame=Time.realtimeSinceStartupAsDouble;
                File.WriteAllText(Path.Combine(folder,sequence+"-"+slot+".sector-baseline"),"measured");
            }
            if(!sampled || !SectorBarrier(".sector-baseline"))return true;
            if(Time.realtimeSinceStartupAsDouble>=sectorNextFrame)
            {sectorNextFrame=Time.realtimeSinceStartupAsDouble+0.02;voice.SendTestFrame(VoiceChannel.Radio,sectorPcm);}
            if(Elapsed<3)return true;
            for(int i=0;i<4;i++)
            {
                // Independent literal acceptance oracle; do not call the routing implementation.
                int sourceSector=voice.Profiles[ids[i]].Room,targetSector=voice.Profiles[ids[slot]].Room;
                bool sourceAlive=Player(i).Life.Condition==SurvivorCondition.Healthy || Player(i).Life.Condition==SurvivorCondition.Injured ||
                    Player(i).Life.Condition==SurvivorCondition.Imprisoned;
                bool targetAlive=Local.Life.Condition==SurvivorCondition.Healthy || Local.Life.Condition==SurvivorCondition.Injured ||
                    Local.Life.Condition==SurvivorCondition.Imprisoned;
                bool expected=i!=slot && i!=monsterSlot && slot!=monsterSlot && sourceAlive && targetAlive && sourceSector>=1 && sourceSector<=3 && sourceSector==targetSector;
                Require(expected?sectorHeard[i]>sectorBefore[i]+5:sectorHeard[i]==sectorBefore[i],"same-sector audience source="+i+" target="+slot);
                bool audible=expected && !(slot==2 && (sectorAllMuted || sectorPeerMuted && i==1));
                Require(voice.TestPlaybackExists(ids[i],VoiceChannel.Radio)==audible,"radio playback/mute source="+i);
                if(audible)Require(GameObject.Find("Voice "+ids[i]+" Radio").GetComponent<AudioSource>().spatialBlend==0,"radio attenuates by physical distance");
            }
            View(Run.Station.Occupied && Run.Station.Operator==ids[slot]);
            Debug.Log("[BPVP-SECTOR-RADIO] PASS slot="+slot+" case="+command+" sector="+voice.Profiles[ids[slot]].Room+" life="+Local.Life.Condition);
            Ack();return true;
        }
#endif
    }
}
