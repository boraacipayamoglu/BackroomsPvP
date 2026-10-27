#if UNITY_EDITOR || DEBUG
using System;
using System.Globalization;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Read-only, opt-in diagnostics. Never subscribes to/reads transport payloads or changes NGO state.
    public sealed partial class LanSession
    {
        private bool traceChecked,traceEnabled,traceWriting;
        private uint traceAttempt,traceSequence;
        private double traceNextPoll,traceNextHeartbeat;
        private string tracePreviousState;
        private NetworkSceneManager traceScenes;

        private bool TraceEnabled
        {
            get
            {
                if(!traceChecked)
                {
                    traceChecked=true;
                    traceEnabled=Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(),"-lanTrace")>=0;
                }
                return traceEnabled;
            }
        }
        partial void TraceEvent(string phase,ulong id,string detail)
        {
            if(!TraceEnabled || traceWriting)return;
            try
            {
                traceWriting=true;
                if(phase=="start-attempt")traceAttempt++;
                TraceWrite(phase,id,detail,TraceState());
            }
            catch(Exception){traceEnabled=false;Debug.LogWarning("[BPVP-SESSION] observer-disabled; networking continues unchanged.");}
            finally{traceWriting=false;}
        }
        private void TraceWrite(string phase,ulong id,string detail,string state)
        {
            // Fixed fields, invariant numbers and escaped detail keep each event on one line.
            string safe=Uri.EscapeDataString((detail??"").Substring(0,Math.Min(240,(detail??"").Length)));
            Debug.Log("[BPVP-SESSION] seq="+(++traceSequence)+" attempt="+traceAttempt+
                " time="+Time.realtimeSinceStartupAsDouble.ToString("F3",CultureInfo.InvariantCulture)+
                " event="+phase+" id="+id+" detail="+(safe.Length==0?"-":safe)+" "+state);
        }
        private string TraceState()
        {
            var local=manager.LocalClient?.PlayerObject;
            string pending=manager.IsServer?string.Join(",",manager.PendingClients.OrderBy(p=>p.Key).Select(p=>p.Key+":"+p.Value.ConnectionState)):"-";
            string connected=manager.IsServer?string.Join(",",manager.ConnectedClientsIds.OrderBy(id=>id)):"-";
            string spawned=manager.IsServer?string.Join(",",manager.ConnectedClients.OrderBy(p=>p.Key).Select(p=>p.Key+":"+
                (p.Value.PlayerObject!=null && p.Value.PlayerObject.IsSpawned?p.Value.PlayerObject.NetworkObjectId.ToString():"none"))):"-";
            var run=RoomTestRun.Active;
            return "listening="+manager.IsListening+" stopping="+manager.ShutdownInProgress+" server="+manager.IsServer+
                " connected="+manager.IsConnectedClient+" local="+manager.LocalClientId+
                " localPlayer="+(local!=null && local.IsSpawned?local.NetworkObjectId.ToString():"none")+
                " pending="+(pending.Length==0?"-":pending)+" peers="+(connected.Length==0?"-":connected)+
                " players="+(spawned.Length==0?"-":spawned)+" slots="+slots.Count+" ready="+readyClients.Count+
                " runSpawned="+(run!=null && run.IsSpawned)+" lobby="+(run!=null && run.IsSpawned?run.Lobby.Count:-1)+
                " drivers="+LanNetworkConditions.DriversCreated;
        }
        partial void TracePoll()
        {
            if(!TraceEnabled || traceWriting || manager==null)return;
            try
            {
                if(!ReferenceEquals(traceScenes,manager.SceneManager))
                {
                    TraceDetach();traceScenes=manager.SceneManager;
                    if(traceScenes!=null){traceScenes.OnSceneEvent+=TraceScene;TraceEvent("scene-bound",ulong.MaxValue,"");}
                }
                double now=Time.realtimeSinceStartupAsDouble;
                if(now<traceNextPoll)return;
                traceNextPoll=now+0.5;
                string state=TraceState();
                if(state==tracePreviousState && now<traceNextHeartbeat)return;
                tracePreviousState=state;traceNextHeartbeat=now+5;
                TraceWrite("snapshot",ulong.MaxValue,"",state);
            }
            catch(Exception){traceEnabled=false;TraceDetach();Debug.LogWarning("[BPVP-SESSION] observer-disabled; networking continues unchanged.");}
        }
        private void TraceScene(SceneEvent scene)
        { if(scene!=null)TraceEvent("scene",scene.ClientId,scene.SceneEventType.ToString()); }
        private void TraceDetach()
        {
            if(traceScenes==null)return;
            traceScenes.OnSceneEvent-=TraceScene;traceScenes=null;
            TraceEvent("scene-detached",ulong.MaxValue,"");
        }
        partial void TraceDispose(){TraceDetach();traceEnabled=false;}
    }
}
#endif
