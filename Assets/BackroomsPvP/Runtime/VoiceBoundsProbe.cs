using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool boundsWatching, boundsShifted, boundsInvalid, boundsMuted, boundsCommunicationInvalid;
        private string boundsSavedRegions;
        private FloorCommunicationAsset boundsSavedCommunication,boundsUnsupportedCommunication;
        [Serializable]
        private sealed class TestRegions
        {
            public RoomVoiceBounds.Region[] regions;
        }
        private double nextBoundsFrame;
        private readonly byte[] boundsPcm = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly long[] boundsHeard = new long[4], boundsBefore = new long[4];
        private void BoundsReceived(ulong speaker, VoiceChannel channel)
        { for (int i=0;i<4;i++) if (ids[i]==speaker) boundsHeard[i]++; }
        private void DetachVoiceBounds()
        {
            if (boundsWatching && voice!=null) voice.PacketReceived-=BoundsReceived;
            RestoreBoundsCommunication();
            if (session != null && session.Rooms != null) RestoreBoundsRegions(session.Rooms.VoiceBounds);
        }
        private void RestoreBoundsRegions(RoomVoiceBounds definition)
        {
            if (definition != null && boundsSavedRegions != null)
            {
                JsonUtility.FromJsonOverwrite(boundsSavedRegions, definition);
                definition.OnAfterDeserialize();
            }
            boundsSavedRegions = null;
        }
        private void OverrideBoundsRegions(RoomVoiceBounds definition, params RoomVoiceBounds.Region[] regions)
        {
            Require(boundsSavedRegions == null && definition.HasAuthoredRegions, "expected saved authored region data");
            boundsSavedRegions = JsonUtility.ToJson(definition);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new TestRegions { regions = regions }), definition);
            definition.OnAfterDeserialize();
        }
        private static RoomVoiceBounds.Region VoiceRegion(int room, int area, float minX, float maxX, float minZ, float maxZ) =>
            new RoomVoiceBounds.Region(room, area, new Vector3(minX, -1, minZ), new Vector3(maxX, 4, maxZ));
        private void RestoreBoundsCommunication()
        {
            if(boundsSavedCommunication!=null && session!=null && session.Rooms!=null)session.Rooms.Communication=boundsSavedCommunication;
            boundsSavedCommunication=null;
            if(boundsUnsupportedCommunication!=null)Destroy(boundsUnsupportedCommunication);
            boundsUnsupportedCommunication=null;
        }
        private bool BoundsBarrier(string suffix)
        {
            for(int i=0;i<4;i++) if(!File.Exists(Path.Combine(folder,sequence+"-"+i+suffix)))return false;
            return true;
        }
        private bool SawCommunicationDenial()
        {
            using var log = new FileStream(Path.Combine(folder, "peer-0.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(log);
            string line;
            while ((line = reader.ReadLine()) != null)
                if (line.Contains(" event=approval-rejected ") && line.Contains(" detail=communication-asset ")) return true;
            return false;
        }
        private bool StepVoiceBounds()
        {
            if (!command.StartsWith("bounds-",StringComparison.Ordinal)) return false;
            if(command=="bounds-comm-deny-admission")
            {
                string armed=Path.Combine(folder,sequence+".comm-denial-armed"),rejected=Path.Combine(folder,sequence+".comm-join-rejected");
                if(slot==0 && !acted)
                {
                    acted=true;boundsSavedCommunication=session.Rooms.Communication;session.Rooms.Communication=null;
                    File.WriteAllText(armed,"invalid server data");
                }
                if(!File.Exists(armed))return true;
                if(slot==1)
                {
                    if(!acted)
                    {
                        // Offline also includes the existing per-command settling/readiness gate.
                        if(!Offline())return true;
                        acted=true;
                        Require(session.StartTestSession(false),"denied admission did not attempt connection");
                    }
                    if (!Offline() || Elapsed < 1 || !SawCommunicationDenial()) return true;
                    bool simulated = Array.IndexOf(Environment.GetCommandLineArgs(), "-lanSim") >= 0;
                    bool explicitReason = manager.DisconnectReason?.Contains("communication data") == true;
                    Require(explicitReason || simulated, "normal join did not report the authored-data rejection");
                    Debug.Log("[BPVP-VOICE-AREAS-ADMISSION] PASS serverGuard=communication-asset explicitClientReason=" + explicitReason);
                    File.WriteAllText(rejected,"authoritative communication-data rejection");Ack();return true;
                }
                if(!File.Exists(rejected))return true;
                if(slot==0)
                {
                    Require(manager.ConnectedClientsIds.Count==3 && Run.Lobby.Count==3,"rejected admission changed joined roster");
                    RestoreBoundsCommunication();
                }
                Ack();return true;
            }
            if(command=="bounds-invalid-host" || command=="bounds-comm-invalid-host")
            {
                if(slot==0 && !acted)
                {
                    acted=true;var saved=session.Rooms.VoiceBounds;var communication=session.Rooms.Communication;
                    try
                    {
                        if(command=="bounds-invalid-host")session.Rooms.VoiceBounds=null;else session.Rooms.Communication=null;
                        Require(!session.StartTestSession(true),"invalid communication hosted");
                    }
                    finally { session.Rooms.VoiceBounds=saved;session.Rooms.Communication=communication; }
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
                if(command=="bounds-comm-invalidate" || command=="bounds-comm-unsupported") boundsCommunicationInvalid=true;
                if(command=="bounds-comm-restore") boundsCommunicationInvalid=false;
                if(slot==0)
                {
                    if(command=="bounds-comm-invalidate" || command=="bounds-comm-unsupported")
                    {
                        Require(boundsSavedCommunication==null,"overlapping communication fixture fault");
                        boundsSavedCommunication=session.Rooms.Communication;
                        if(command=="bounds-comm-unsupported")
                        {
                            boundsUnsupportedCommunication=Instantiate(boundsSavedCommunication);
                            JsonUtility.FromJsonOverwrite("{\"radioLinks\":[]}",boundsUnsupportedCommunication);boundsUnsupportedCommunication.OnAfterDeserialize();
                            Require(boundsUnsupportedCommunication.TryGetDefinition(out _,out _) && !boundsUnsupportedCommunication.TryGetPrototypeDefinition(out _),"unsupported graph fixture invalid");
                        }
                        session.Rooms.Communication=boundsUnsupportedCommunication;
                    }
                    if(command=="bounds-comm-restore")RestoreBoundsCommunication();
                    if(command=="bounds-shift" || command=="bounds-default")
                    { definition.transform.position=boundsShifted?Vector3.right*10:Vector3.zero;definition.name="Authored voice footprint"; }
                    if (command == "bounds-invalidate") OverrideBoundsRegions(definition);
                    if (command == "bounds-custom")
                        OverrideBoundsRegions(definition, VoiceRegion(1, 1, -45, -5, -5, -1),
                            VoiceRegion(1, 1, -45, -11, -1, 85), VoiceRegion(1, -1, -11, -5, -1, 85),
                            VoiceRegion(2, 2, -5, 5, -5, 85), VoiceRegion(3, 3, 5, 45, -5, 85));
                    if (command == "bounds-restore" || command == "bounds-custom-restore") RestoreBoundsRegions(definition);
                    if(command=="bounds-place")
                        for(int i=0;i<4;i++)if(Player(i).Life.IsFree)Player(i).ResetForRunOnServer(
                            (i==0?new Vector3(-11,0.1f,-2):i==1?new Vector3(-12,0.1f,0):i==2?new Vector3(-10,0.1f,0):new Vector3(0,0.1f,0))+
                            (boundsShifted?Vector3.right*10:Vector3.zero));
                    if(command=="bounds-boundaries")
                    { Player(1).ResetForRunOnServer(new Vector3(-5,0.1f,0));Player(2).ResetForRunOnServer(new Vector3(5,0.1f,0)); }
                    if(command=="bounds-outside")Player(1).ResetForRunOnServer(definition.transform.TransformPoint(new Vector3(-10,0.1f,definition.LocalMax.z+1)));
                    if(command=="bounds-annex-place")
                    {
                        Player(0).ResetForRunOnServer(new Vector3(-12,0.1f,3));
                        Player(1).ResetForRunOnServer(new Vector3(-10.5f,0.1f,17));
                        Player(2).ResetForRunOnServer(new Vector3(-10.5f,0.1f,19));
                        Player(3).ResetForRunOnServer(new Vector3(-3.7f,0.1f,20));
                    }
                    if(command=="bounds-invalid-reset" || command=="bounds-comm-invalid-reset")
                    {
                        var saved=session.Rooms.VoiceBounds;var communication=session.Rooms.Communication;var lobby=Run.Lobby;uint stamp=Run.Stamp;int puzzle=Run.Terminal.PuzzleId;
                        var lives=new SurvivorState[4];var positions=new Vector3[4];
                        for(int i=0;i<4;i++){lives[i]=Player(i).Life;positions[i]=Player(i).transform.position;}
                        try
                        {
                            if(command=="bounds-invalid-reset")session.Rooms.VoiceBounds=null;else session.Rooms.Communication=null;
                            Require(!Run.StartTestPvpRound(0),"missing communication definition started round");
                            Require(Run.Stamp==stamp && Run.Lobby.Equals(lobby) && Run.Terminal.PuzzleId==puzzle,"failed reset changed round/puzzle");
                            for(int i=0;i<4;i++)Require(Player(i).Life.Equals(lives[i]) && Player(i).transform.position.Equals(positions[i]),"failed reset changed player");
                        }
                        finally { session.Rooms.VoiceBounds=saved;session.Rooms.Communication=communication; }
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
                if (command == "bounds-custom" || command == "bounds-custom-restore")
                {
                    Require(voice.Profiles[ids[1]].Room == 1 && voice.Profiles[ids[1]].Area == 1 &&
                        voice.Profiles[ids[2]].Room == 1 && voice.Profiles[ids[2]].Area == (command == "bounds-custom" ? -1 : 1),
                        "server-authored radio-only area or restoration did not replicate");
                    Require(session.Rooms.TryGetVoiceProfile(new Vector3(-10, 0.1f, 0), out int sector, out int area) &&
                        sector == 1 && area == (slot == 0 && command == "bounds-custom" ? -1 : 1),
                        "custom geometry unexpectedly changed on a remote client");
                }
                if(command=="bounds-outside")Require(voice.Profiles[ids[1]].Room==0 && voice.Profiles[ids[1]].Area==-1,"outside region not unassigned");
                if(command=="bounds-invalidate" || command=="bounds-comm-invalidate" || command=="bounds-comm-unsupported")
                    foreach(var p in voice.Profiles.Values)Require(p.Room==0 && p.Area==-1,"invalid whole set retained spatial permission");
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
                    new VoiceParticipant(ids[i],Run.AssignedRole(ids[i]),Player(i).Life.VoiceLife,boundsInvalid || boundsCommunicationInvalid?0:source.Room,boundsInvalid || boundsCommunicationInvalid?-1:source.Area,Player(i).transform.position),
                    new VoiceParticipant(ids[slot],Run.AssignedRole(ids[slot]),Local.Life.VoiceLife,boundsInvalid || boundsCommunicationInvalid?0:recipient.Room,boundsInvalid || boundsCommunicationInvalid?-1:recipient.Area,Local.transform.position),channel,session.Rooms.TryGetCommunication(out var communication)?communication:null);
                Require(expected?boundsHeard[i]>boundsBefore[i]+5:boundsHeard[i]==boundsBefore[i],"voice audience changed for source "+i+" in "+command);
                bool audible=expected && !(slot==2 && boundsMuted && i==1);
                Require(voice.TestPlaybackExists(ids[i],channel)==audible,"playback/mute ownership changed for source "+i);
            }
            Ack();return true;
        }
#endif
    }
}
