using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool continuitySending,continuityOld,continuityWatching,continuityRadio;
        private double nextContinuityFrame;
        private readonly byte[] continuityPcm = new byte[VoiceAudioBuffer.FrameBytes];
        private readonly long[] continuityHeard = new long[4];
        private long continuityBefore,continuityThirdBefore,continuityDropBefore;
        private uint continuityRevision,continuityOneSince,continuityTwoSince,continuityThirdSince,continuityStateBefore;
        private object continuityStream;
        private void ContinuityReceived(ulong speaker,VoiceChannel channel)
        { for (int i=0;i<4;i++) if (ids[i]==speaker) continuityHeard[i]++; }
        private void DetachContinuity()
        { if (continuityWatching && voice != null) voice.PacketReceived -= ContinuityReceived; }

        private bool StepVoiceContinuity()
        {
            if (command == "stop-host" || command == "finish") continuitySending = false;
            bool tick = Time.realtimeSinceStartupAsDouble >= nextContinuityFrame;
            if (tick) nextContinuityFrame = Time.realtimeSinceStartupAsDouble+0.04;
            if (tick && continuitySending && Run != null && Run.PvpRunning && Local != null && (slot==1 || slot==2))
            {
                var channel = continuityRadio ? VoiceChannel.Radio : VoiceChannel.Proximity;
                if (continuityOld) voice.SendTestRevisionFrame(continuityRevision,channel,continuityPcm);
                else voice.SendTestFrame(channel,continuityPcm);
            }
            if (command == null || !command.StartsWith("voice-",StringComparison.Ordinal)) return false;
            if (Local == null || Run == null || !Run.IsSpawned || voice.Profiles.Count != 4) return true;
            Local.SubmitTestInput(Vector2.zero,90);
            int partner = slot==1 ? 2 : 1;
            var heardChannel = continuityRadio ? VoiceChannel.Radio : VoiceChannel.Proximity;
            if (!continuityWatching) { continuityWatching=true; voice.PacketReceived += ContinuityReceived; }
            if (!acted)
            {
                acted=true; continuityBefore=continuityHeard[partner]; continuityThirdBefore=continuityHeard[3];
                continuityDropBefore=voice.DroppedPackets;
                continuityStateBefore=voice.Revision;
                if (command == "voice-prime") { continuitySending=true; continuityOld=false; }
                if (command == "voice-place") { continuityRadio=false; continuityOld=false; }
                if (command == "voice-radio-place") { continuityRadio=true; continuityOld=false; }
                if (command == "voice-return") continuityOld=false;
                if (slot==0)
                {
                    if (command=="voice-place")
                    {
                        Player(0).ResetForRunOnServer(new Vector3(-12,0.1f,3));
                        Player(1).ResetForRunOnServer(new Vector3(-11,0.1f,-1));
                        Player(2).ResetForRunOnServer(new Vector3(-9,0.1f,-1));
                        Player(3).ResetForRunOnServer(new Vector3(0,0.1f,0));
                    }
                    if (command=="voice-move-third") Player(3).ResetForRunOnServer(new Vector3(-8,0.1f,1));
                    if (command=="voice-radio-place")
                    {
                        Player(2).ResetForRunOnServer(new Vector3(-9,0.1f,-1));
                        Player(3).ResetForRunOnServer(new Vector3(10,0.1f,0));
                    }
                    if (command=="voice-local-change") Player(2).ResetForRunOnServer(new Vector3(10,0.1f,0));
                    if (command=="voice-return") Player(2).ResetForRunOnServer(new Vector3(-9,0.1f,-1));
                    if (command=="voice-old-down") voice.SendTestOldDown(ids[2],ids[1],continuityRevision,continuityPcm);
                    if (command=="voice-invalid-state") voice.SendTestBrokenState(ids[2]);
                    if (command=="voice-invalid-profiles")
                        for(int mutation=5;mutation<=9;mutation++)voice.SendTestBrokenState(ids[2],mutation);
                }
                if (command=="voice-mute-third" && slot==2) voice.SetSpeakerMuted(ids[3],true);
                if (command=="voice-unmute-third" && slot==2) voice.SetSpeakerMuted(ids[3],false);
                if (command=="voice-stopped") continuitySending=false;
            }
            if (tick && slot==3)
            {
                if (command=="voice-reject-third") voice.SendTestRevisionFrame(continuityRevision,VoiceChannel.Radio,continuityPcm);
                if (command=="voice-current-third" || command=="voice-mute-third" || command=="voice-unmute-third" ||
                    command=="voice-eliminated") voice.SendTestFrame(VoiceChannel.Radio,continuityPcm);
            }
            if (Elapsed < 2) return true;
            switch (command)
            {
                case "voice-invalid-state": case "voice-invalid-profiles":
                    Require(voice.Revision==continuityStateBefore && voice.Profiles.Count==4,"malformed state partially applied");
                    if (slot==1 || slot==2) Require(ReferenceEquals(continuityStream,voice.TestStreamIdentity(ids[partner],heardChannel)) &&
                        continuityHeard[partner]>continuityBefore+5,"malformed state interrupted live stream"); break;
                case "voice-prime":
                    if (slot==1 || slot==2)
                    {
                        continuityStream=voice.TestStreamIdentity(ids[partner],heardChannel);
                        Require(continuityStream!=null && continuityHeard[partner]>continuityBefore+5,"partner PCM did not prime");
                    }
                    continuityRevision=voice.Revision;
                    continuityOneSince=voice.Profiles[ids[1]].Since; continuityTwoSince=voice.Profiles[ids[2]].Since;
                    continuityThirdSince=voice.Profiles[ids[3]].Since; continuityOld=true; break;
                case "voice-unaffected": case "voice-life-unaffected": case "voice-eliminated":
                    Require(VoiceRevisionPolicy.Newer(voice.Profiles[ids[3]].Since,continuityThirdSince) &&
                        voice.Profiles[ids[1]].Since==continuityOneSince && voice.Profiles[ids[2]].Since==continuityTwoSince,
                        "third participant changed unrelated minimum contexts");
                    if (slot==1 || slot==2) Require(ReferenceEquals(continuityStream,voice.TestStreamIdentity(ids[partner],heardChannel)) &&
                        continuityHeard[partner]>continuityBefore+5,"unrelated conversation/stream interrupted");
                    if (command=="voice-eliminated") Require(continuityHeard[3]==continuityThirdBefore,"eliminated source delivered voice");
                    break;
                case "voice-reject-third":
                    Require(continuityHeard[3]==continuityThirdBefore,"old source context delivered voice");
                    if (slot==0) Require(voice.DroppedPackets>continuityDropBefore+5,"server did not reject former-context source"); break;
                case "voice-current-third":
                    if (slot==1 || slot==2) Require(continuityHeard[3]>continuityThirdBefore+5,"fresh same-sector radio denied"); break;
                case "voice-mute-third": case "voice-unmute-third":
                    if (slot==2) Require(ReferenceEquals(continuityStream,voice.TestStreamIdentity(ids[1],VoiceChannel.Proximity)) &&
                        voice.TestPlaybackExists(ids[3],VoiceChannel.Radio)==(command=="voice-unmute-third"),"speaker mute disturbed another stream or replayed muted audio");
                    break;
                case "voice-local-change":
                    if (slot==2) Require(VoiceRevisionPolicy.Newer(voice.Profiles[ids[2]].Since,continuityTwoSince) &&
                        voice.TestStreamIdentity(ids[1],VoiceChannel.Proximity)==null,"changed recipient retained forbidden stream"); break;
                case "voice-old-down":
                    if (slot==2) Require(continuityHeard[1]==continuityBefore && !voice.TestPlaybackExists(ids[1],VoiceChannel.Proximity),
                        "authenticated old down frame crossed recipient context"); break;
                case "voice-return":
                    if (slot==1 || slot==2) Require(voice.TestPlaybackExists(ids[partner],heardChannel) &&
                        continuityHeard[partner]>continuityBefore+5,"fresh context did not recover"); break;
                case "voice-stopped":
                    Require(!Run.PvpRunning && voice.TestStreamIdentity(ids[1],VoiceChannel.Proximity)==null &&
                        voice.TestStreamIdentity(ids[2],VoiceChannel.Radio)==null,"round end retained speech"); break;
            }
            Ack(); return true;
        }
#endif
    }
}
