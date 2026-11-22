using System;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceProfileChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Profile Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play before isolated profile checks.");
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Voice profile: "+label);}
            var asset=ScriptableObject.CreateInstance<FloorCommunicationAsset>();
            var root=new GameObject("Temporary floor profile parser");
            try
            {
                var manager=root.AddComponent<NetworkManager>();var rooms=root.AddComponent<RoomLayout>();
                var voice=root.AddComponent<LanVoice>();rooms.Communication=asset;
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                typeof(LanVoice).GetField("manager",flags).SetValue(voice,manager);
                var receiver=typeof(LanVoice).GetMethod("ReceiveState",flags);
                uint revision=9;
                void Configure(string json)
                { JsonUtility.FromJsonOverwrite(json,asset);asset.OnAfterDeserialize(); }
                void Send(VoiceScope scope,int room,int area,bool accepted,string label,bool authored=true,bool malformedSecond=false)
                {
                    typeof(LanVoice).GetField("roomLayout",flags).SetValue(voice,authored?rooms:null);
                    uint before=voice.Revision;var context=voice.CommunicationContext;
                    object entry=voice.Profiles.TryGetValue(1,out var found)?found:null;
                    var packet=new VoiceContext(17,scope,scope==VoiceScope.Technical || scope==VoiceScope.Unavailable?0u:2u,
                        scope==VoiceScope.Round?91UL:0UL);
                    using var writer=new FastBufferWriter(160,Allocator.Temp);
                    writer.WriteValueSafe(++revision);VoiceWire.WriteContext(writer,packet);writer.WriteValueSafe((byte)2);
                    for(int i=0;i<2;i++)
                    {
                        writer.WriteValueSafe((ulong)(i+1));writer.WriteValueSafe((byte)VoiceRole.Survivor);
                        writer.WriteValueSafe((byte)VoiceLifeState.Free);
                        writer.WriteValueSafe((byte)(malformedSecond && i==0?1:room));
                        writer.WriteValueSafe((byte)(malformedSecond && i==0?1:area<0?255:area));
                        writer.WriteValueSafe(7u);
                    }
                    Check(writer.Length==58 && VoiceWire.StateHeaderBytes==26,"state layout carries topology");
                    using var reader=new FastBufferReader(writer,Allocator.Temp);
                    receiver.Invoke(voice,new object[]{0UL,reader});
                    if(accepted)
                        Check(voice.Revision==revision && voice.CommunicationContext.Equals(packet) && voice.Profiles.Count==2 &&
                            voice.Profiles[2].Room==room && voice.Profiles[2].Area==area,label);
                    else
                        Check(voice.Revision==before && voice.CommunicationContext.Equals(context) &&
                            (entry==null?voice.Profiles.Count==0:ReferenceEquals(entry,voice.Profiles[1])),label+" remains atomic");
                }
                Configure(FloorCommunicationAssets.DefaultJson);
                Send(VoiceScope.Round,1,1,true,"current floor accepted");
                foreach(int room in new[]{0,1,2,3,4,10,254,255})
                foreach(int area in new[]{-1,0,1,2,3,4,7,254})
                {
                    bool expected=room==0?area==-1:room>=1 && room<=3 && (area==-1 || room==area);
                    Send(VoiceScope.Round,room,area,expected,"bound room/area pair");
                }
                Send(VoiceScope.Round,1,2,false,"valid prefix followed by wrong room/area",malformedSecond:true);
                rooms.Communication=null;
                Send(VoiceScope.Round,1,1,false,"missing floor denies assigned profile");
                Send(VoiceScope.Round,0,-1,true,"missing floor permits explicit outside state");
                foreach(var scope in new[]{VoiceScope.Party,VoiceScope.Unavailable})
                {
                    Send(scope,254,254,true,"session snapshot independent of floor");
                    Send(scope,255,1,false,"reserved room byte denied even in session scope");
                }
                rooms.Communication=asset;
                Configure("{\"roomIds\":[10,42,254],\"acousticRegions\":[{\"room\":10,\"area\":0},{\"room\":10,\"area\":7},{\"room\":42,\"area\":7},{\"room\":254,\"area\":254}],\"radioLinks\":[{\"first\":10,\"second\":254}]}");
                Check(asset.TryGetDefinition(out var definition,out _) && !rooms.HasValidCommunication,
                    "generic decoder support does not enable unsupported live topology");
                foreach(int room in new[]{-1,0,1,10,42,254,255,256})
                foreach(int area in new[]{-2,-1,0,1,7,254,255,256})
                {
                    bool expected=room==0?area==-1:(room==10 && (area==-1 || area==0 || area==7)) ||
                        (room==42 && (area==-1 || area==7)) || (room==254 && (area==-1 || area==254));
                    Check(definition.AcceptsSpatialProfile(room,area)==expected,"immutable sparse/multi-area membership");
                }
                foreach(var scope in new[]{VoiceScope.Round,VoiceScope.Technical})
                {
                    Send(scope,10,0,true,"area zero supported");Send(scope,10,7,true,"partitioned room supported by decoder");
                    Send(scope,42,7,true,"shared acoustic area supported by decoder");Send(scope,254,254,true,"highest IDs supported");
                    Send(scope,254,-1,true,"known room without current acoustic assignment");
                    Send(scope,42,254,false,"known labels with wrong membership denied");
                    Send(scope,1,1,false,"old prototype labels not an implicit fallback");
                    Send(scope,0,7,false,"outside cannot claim an acoustic area");
                }
                Configure("{\"roomIds\":[42],\"acousticRegions\":[],\"radioLinks\":[]}");
                Send(VoiceScope.Round,42,-1,true,"room with no acoustic coverage");
                Send(VoiceScope.Round,42,0,false,"no invented acoustic coverage");
                Configure("{\"roomIds\":[],\"acousticRegions\":[],\"radioLinks\":[]}");
                Send(VoiceScope.Technical,1,1,false,"malformed definition has no default");
                Send(VoiceScope.Party,10,7,true,"party independent of malformed definition");
                Configure(FloorCommunicationAssets.DefaultJson);rooms.enabled=false;
                Send(VoiceScope.Round,1,1,false,"disabled owner denies assigned profile");rooms.enabled=true;
                Send(VoiceScope.Round,3,3,true,"restored definition resumes parsing");
                foreach(int room in new[]{0,1,2,3,4,254,255})
                foreach(int area in new[]{-1,0,1,2,3,4,254})
                    Send(VoiceScope.Technical,room,area,room<=3 && area<=3,"legacy arena contract preserved",authored:false);
            }
            finally { UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(asset); }
            Debug.Log("[BPVP-VOICE-PROFILE-CHECKS] PASS checks="+checks+"; configured membership, sparse IDs, atomic decoding, session independence and legacy arena; no microphone opened.");
        }
    }
}
