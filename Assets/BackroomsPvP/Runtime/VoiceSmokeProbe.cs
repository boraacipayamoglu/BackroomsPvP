using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Synthetic PCM only; never accesses the microphone. Enabled explicitly in development builds.
    public sealed class VoiceSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanVoice voice;
        private int phase = -1;
        private bool baseline, checkedPhase, done;
        private bool burstSent;
        private bool ready,sendingDone;
        private string folder,side;
        private int framesSent;
        private long received, playback, dropped;
        private double nextSend,settleAt,sendAt,quietAt,finishAt,lastUpdate,maxFrameGap;
        private const int FramesPerPhase=25;
        private readonly byte[] tone = new byte[VoiceAudioBuffer.FrameBytes];
        private static readonly string[] Names = { "proximity", "adjacent radio", "blocked 1-3 radio", "acoustic separation",
            "monster listens", "monster radio blocked", "prisoner radio", "eliminated client", "eliminated host",
            "listener mute", "out of range", "restored proximity" };

        private void Start()
        {
            if (!Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-voiceSmoke") < 0)
            { enabled = false; return; }
            manager = GetComponent<NetworkManager>(); voice = GetComponent<LanVoice>();
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-voiceSmokeFolder");
            if(index<0 || index+1>=args.Length || !Directory.Exists(args[index+1]))
            { Fail("Run the coordinated voice check through Scripts/Test-Prototype.ps1.");return; }
            folder=args[index+1];side=Array.IndexOf(args,"-lanHost")>=0?"host":"client";
            Application.targetFrameRate = 60;
            var samples = new float[VoiceAudioBuffer.FrameSamples];
            for (int i = 0; i < samples.Length; i++) samples[i] = 0.1f * Mathf.Sin(i * 2 * Mathf.PI * 400 / VoiceAudioBuffer.SampleRate);
            VoiceAudioBuffer.Encode(samples, tone);
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 60) { Fail("timeout"); return; }
            try { Step(); }
            catch(IOException) { /* Retry a transient file lock; phase barriers stay unacknowledged. */ }
            catch(Exception error) { Fail(error.Message); }
        }
        private string Marker(string label,string peer) => Path.Combine(folder,phase+"-"+peer+"."+label);
        private bool Both(string label) => File.Exists(Marker(label,"host")) && File.Exists(Marker(label,"client"));
        private void PublishPhase(int next)
        {
            string path=Path.Combine(folder,"phase.txt"),pending=Path.Combine(folder,"phase.next");
            File.WriteAllText(pending,next.ToString());
            if(File.Exists(path))File.Replace(pending,path,null);else File.Move(pending,path);
        }
        private void EnterPhase(int next)
        {
            if(next!=phase+1)throw new InvalidOperationException("phase skipped before both peer checks");
            phase=next;baseline=checkedPhase=burstSent=ready=sendingDone=false;framesSent=0;
            nextSend=settleAt=sendAt=quietAt=maxFrameGap=0;lastUpdate=Time.realtimeSinceStartupAsDouble;
            voice.SetListeningMuted(phase==9 && !manager.IsServer);
        }
        private bool ProfilesReady()
        {
            if(voice.Profiles.Count!=2 || !voice.Profiles.TryGetValue(NetworkManager.ServerClientId,out var host) ||
                host.Role!=VoiceRole.Survivor || host.Life!=(phase==8?VoiceLifeState.Eliminated:VoiceLifeState.Free) || host.Room!=1 || host.Area!=0)return false;
            foreach(var pair in voice.Profiles)
                if(pair.Key!=NetworkManager.ServerClientId)
                {
                    var peer=pair.Value;
                    return peer.Role==(phase==4 || phase==5?VoiceRole.Monster:VoiceRole.Survivor) &&
                        peer.Life==(phase==6?VoiceLifeState.Imprisoned:phase==7?VoiceLifeState.Eliminated:VoiceLifeState.Free) &&
                        peer.Room==(phase==2?3:2) && peer.Area==(phase==3?1:0);
                }
            return false;
        }
        private void Step()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if(manager.IsServer && phase<0 && manager.IsConnectedClient && voice.Profiles.Count==2)
            {
                foreach(var client in manager.ConnectedClients.Values)if(client.PlayerObject==null || !client.PlayerObject.IsSpawned)return;
                Configure(0);PublishPhase(0);EnterPhase(0);
            }
            string command=Path.Combine(folder,"phase.txt");
            if(!File.Exists(command) || !int.TryParse(File.ReadAllText(command),out int nextPhase))return;
            if(nextPhase==Names.Length)
            {
                if(phase!=Names.Length-1 || !checkedPhase)throw new InvalidOperationException("incomplete phases");
                if(side=="host")
                { if(finishAt==0)finishAt=now;if(now-finishAt<1.5)return; }
                Debug.Log("[BPVP-VOICE-SMOKE] PASS phases=12. Synthetic PCM transport and routing; physical hearing/microphones not tested.");
                done = true; manager.Shutdown(); Application.Quit(0); return;
            }
            if(!manager.IsConnectedClient)return;
            if(nextPhase!=phase)EnterPhase(nextPhase);
            maxFrameGap=Math.Max(maxFrameGap,now-lastUpdate);lastUpdate=now;
            if(!ready)
            {
                if(!ProfilesReady())return;
                File.WriteAllText(Marker("ready",side),"profiles applied");ready=true;
            }
            if(!Both("ready"))return;
            if(settleAt==0)settleAt=now+0.5;
            if(!baseline)
            {
                if(now<settleAt)return;
                received=voice.ReceivedPackets;playback=voice.PlaybackPackets;dropped=voice.DroppedPackets;
                File.WriteAllText(Marker("armed",side),"baseline captured");baseline=true;
            }
            if(!Both("armed"))return;
            if(sendAt==0)sendAt=now+0.25;
            if (!sendingDone && framesSent<FramesPerPhase && now>=sendAt && now>=nextSend)
            {
                nextSend = now + 0.04;
                bool radio = phase == 1 || phase == 2 || phase == 5 || phase == 6 || phase == 8;
                voice.SendTestFrame(radio ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
                if (!manager.IsServer)
                {
                    voice.SendMalformedTestFrame();
                    voice.SendReplayAndForgedTestFrames(radio ? VoiceChannel.Radio : VoiceChannel.Proximity, tone);
                    if (phase == 11 && !burstSent)
                    {
                        for (int i = 0; i < 100; i++) voice.SendTestFrame(VoiceChannel.Proximity, tone);
                        burstSent = true;
                    }
                }
                framesSent++;
            }
            if(!sendingDone && framesSent>=FramesPerPhase)
            { File.WriteAllText(Marker("sent",side),"25 paced send attempts complete");sendingDone=true; }
            if(!Both("sent"))return;
            if(quietAt==0)quietAt=now+0.5;
            if (!checkedPhase && now>=quietAt)
            {
                if (manager.IsServer && (phase == 10 || phase == 11))
                {
                    float distance = ParticipantDistance();
                    if ((phase == 10 && distance <= VoiceRoutingPolicy.DefaultProximityRange) ||
                        (phase == 11 && distance > VoiceRoutingPolicy.DefaultProximityRange))
                    { Fail("distance fixture invalid: " + distance); return; }
                    Debug.Log("[BPVP-VOICE-SMOKE] server distance=" + distance);
                }
                bool allowed = phase == 0 || phase == 1 || phase == 6 || phase == 9 || phase == 11 ||
                               (phase == 4 && !manager.IsServer);
                long delta = voice.ReceivedPackets - received, play = voice.PlaybackPackets - playback;
                bool shouldPlay = allowed && !(phase == 9 && !manager.IsServer);
                if ((allowed ? delta < 10 : delta != 0) || (shouldPlay ? play < 10 : play != 0))
                { Fail(Names[phase] + " received=" + delta + " playback=" + play + " allowed=" + allowed); return; }
                if (manager.IsServer && voice.DroppedPackets <= dropped) { Fail("malformed packet was not rejected"); return; }
                if (phase == 11 && manager.IsServer && delta > 72) { Fail("packet burst exceeded rate bound: " + delta); return; }
                Debug.Log("[BPVP-VOICE-SMOKE] phase=" + phase + " " + Names[phase] + " received=" + delta +
                    " playback=" + play + " consumed=" + voice.ConsumedTestSamples()+" sent="+framesSent+" maxFrameGapMs="+(maxFrameGap*1000).ToString("F1"));
                checkedPhase = true;
            }
            if(checkedPhase)File.WriteAllText(Marker("checked",side),"strict packet/playback checks passed");
            if(manager.IsServer && Both("checked"))
            {
                int next=phase+1;
                if(next<Names.Length){Configure(next);PublishPhase(next);EnterPhase(next);}
                else { PublishPhase(next);finishAt=now; }
            }
        }

        private void Configure(int step)
        {
            ulong peer = ulong.MaxValue;
            foreach (ulong id in voice.Profiles.Keys) if (id != NetworkManager.ServerClientId) peer = id;
            if (peer == ulong.MaxValue) { Fail("missing client"); return; }
            var client = manager.ConnectedClients[peer].PlayerObject;
            PlacePlayer(manager.ConnectedClients[NetworkManager.ServerClientId].PlayerObject, new Vector3(-2, 0.1f, -2));
            PlacePlayer(client, new Vector3(step == 10 ? 8 : 2, 0.1f, -2));
            voice.SetTestProfile(0, VoiceRole.Survivor, step == 8 ? VoiceLifeState.Eliminated : VoiceLifeState.Free, 1, 0);
            var role = step == 4 || step == 5 ? VoiceRole.Monster : VoiceRole.Survivor;
            var life = step == 6 ? VoiceLifeState.Imprisoned : step == 7 ? VoiceLifeState.Eliminated : VoiceLifeState.Free;
            voice.SetTestProfile(peer, role, life, step == 2 ? 3 : 2, step == 3 ? 1 : 0);
        }

        private static void PlacePlayer(NetworkObject player, Vector3 position)
        {
            // Resync the physics controller as well as the authoritative network transform.
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, Vector3.one);
            Physics.SyncTransforms();
            controller.enabled = true;
        }

        private float ParticipantDistance()
        {
            Vector3 host = manager.ConnectedClients[NetworkManager.ServerClientId].PlayerObject.transform.position;
            foreach (var client in manager.ConnectedClients.Values)
                if (client.ClientId != NetworkManager.ServerClientId)
                    return Vector3.Distance(host, client.PlayerObject.transform.position);
            return float.NaN;
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-VOICE-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }
#endif
    }
}
