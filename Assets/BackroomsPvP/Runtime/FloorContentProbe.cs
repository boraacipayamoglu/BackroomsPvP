using System;
using System.IO;
using System.Reflection;
using Unity.Collections;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private FloorContentAsset contentOriginal;
        private string contentOriginalJson;
        private PvpLobbyState contentRound;
        private uint contentStamp;
        private int contentPuzzle;
        private ulong contentDeparted;
        private RoundResult contentLast;
        private bool contentTraceWatching,contentDisconnectWatching;
        private string contentApprovalTrace,contentClientReason;
        private void ContentDisconnected(ulong id)
        {
            // NGO may replace the reason during shutdown; retain the actual disconnect callback value.
            if(slot==1 && contentClientReason==null && command!=null && command.StartsWith("content-deny-",StringComparison.Ordinal))
                contentClientReason=manager.DisconnectReason??"";
        }
        private void ContentTrace(string message,string stack,LogType kind)
        {
            // Observe the actual server guard; do not replace NGO's single approval callback.
            if(slot==0 && command!=null && command.StartsWith("content-deny-",StringComparison.Ordinal) &&
                message.StartsWith("[BPVP-SESSION] ",StringComparison.Ordinal) && message.Contains(" event=approval-rejected ") &&
                message.Contains(" detail=content-asset "))contentApprovalTrace=message;
        }
        private void DetachContentTrace()
        {
            if(contentTraceWatching){Application.logMessageReceived-=ContentTrace;contentTraceWatching=false;}
            if(contentDisconnectWatching && manager!=null)manager.OnClientDisconnectCallback-=ContentDisconnected;
            contentDisconnectWatching=false;
        }
        private void RememberContent()
        {
            if(contentOriginal!=null)return;
            contentOriginal=session.Rooms.Content;Require(contentOriginal!=null,"original saved content missing");
            contentOriginalJson=JsonUtility.ToJson(contentOriginal);
        }
        private void RestoreContent()
        {
            if(contentOriginal==null || session==null || session.Rooms==null)return;
            JsonUtility.FromJsonOverwrite(contentOriginalJson,contentOriginal);contentOriginal.OnAfterDeserialize();session.Rooms.Content=contentOriginal;
        }
        private void ContentFault(string kind)
        {
            RememberContent();RestoreContent();
            if(kind=="missing"){session.Rooms.Content=null;return;}
            string json=kind=="invalid"?"{\"floorId\":\"BAD\",\"layoutId\":\"base\"}":
                kind=="floor"?"{\"floorId\":\"other-floor\",\"layoutId\":\"base\"}":"{\"floorId\":\"room-greybox\",\"layoutId\":\"other\"}";
            JsonUtility.FromJsonOverwrite(json,contentOriginal);contentOriginal.OnAfterDeserialize();
            Require(contentOriginal.TryGetIdentity(out _)==(kind!="invalid"),"fault fixture generic validity "+kind);
        }
        private void AssertContentResetAtomicity()
        {
            var lobby=Run.Lobby;uint stamp=Run.Stamp;int puzzle=Run.Terminal.PuzzleId;var result=Run.LastResult;
            var positions=new Vector3[4];var epochs=new uint[4];var life=new uint[4];
            for(int i=0;i<4;i++){positions[i]=Player(i).transform.position;epochs[i]=Player(i).RepositionEpoch;life[i]=Player(i).Life.Epoch;}
            foreach(string fault in new[]{"missing","invalid","floor","layout"})
            {
                ContentFault(fault);
                Require(!Run.StartTestPvpRound(0) && Run.Lobby.Equals(lobby) && Run.Stamp==stamp &&
                    Run.Terminal.PuzzleId==puzzle && Run.LastResult.Equals(result),"content fault mutated round/result "+fault);
                for(int i=0;i<4;i++)Require(Player(i).transform.position==positions[i] && Player(i).RepositionEpoch==epochs[i] && Player(i).Life.Epoch==life[i],"content fault mutated player "+i);
            }
        }
        private bool StepFloorContent()
        {
            if(command==null || !command.StartsWith("content-",StringComparison.Ordinal))return false;
            if(command=="content-invalid-host")
            {
                if(!Offline())return true;
                if(slot==0 && !acted)
                {
                    acted=true;
                    try{foreach(string fault in new[]{"missing","invalid","floor","layout"})
                    {ContentFault(fault);Require(!session.StartTestSession(true) && !manager.IsListening && !manager.ShutdownInProgress,"content fault hosted "+fault);}}
                    finally{RestoreContent();}
                }
                if(Elapsed>0.8)Ack();return true;
            }
            if(command.StartsWith("content-deny-",StringComparison.Ordinal))
            {
                string armed=Path.Combine(folder,sequence+".content-armed"),denied=Path.Combine(folder,sequence+".content-denied"),proof=Path.Combine(folder,sequence+".content-server-proof");
                if(slot==0 && !acted)
                {
                    acted=true;contentApprovalTrace=null;
                    if(!contentTraceWatching){contentTraceWatching=true;Application.logMessageReceived+=ContentTrace;}
                    ContentFault(command.Substring("content-deny-".Length));File.WriteAllText(armed,"server fault ready");
                }
                if(!File.Exists(armed))return true;
                if(slot==0 && contentApprovalTrace!=null && !File.Exists(proof))File.WriteAllText(proof,contentApprovalTrace);
                if(slot==1)
                {
                    if(!acted)
                    {
                        if(!Offline())return true;acted=true;contentClientReason=null;
                        if(!contentDisconnectWatching){contentDisconnectWatching=true;manager.OnClientDisconnectCallback+=ContentDisconnected;}
                        Require(session.StartTestSession(false),"denied join did not attempt connection");
                    }
                    if(!Offline() || Elapsed<1)return true;
                    if(!File.Exists(proof))return true;
                    string reason=contentClientReason??"";bool explicitReason=reason.Contains("content identity");
                    bool simulated=Array.IndexOf(Environment.GetCommandLineArgs(),"-lanSim")>=0;
                    Require(explicitReason || simulated && reason.Contains("ClosedByRemote"),"unexpected client rejection reason: "+reason);
                    Require(File.ReadAllText(proof).Contains(" event=approval-rejected ") && File.ReadAllText(proof).Contains(" detail=content-asset "),"missing authoritative content rejection");
                    Debug.Log("[BPVP-CONTENT-ADMISSION] PASS case="+command+" serverGuard=content-asset explicitClientReason="+explicitReason+" simulated="+simulated);
                    File.WriteAllText(denied,"authoritative rejection observed");Ack();return true;
                }
                if(!File.Exists(denied))return true;
                if(slot==0)
                {
                    var slots=typeof(LanSession).GetField("slots",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session) as System.Collections.IDictionary;
                    Require(manager.ConnectedClientsIds.Count==3 && Run.Lobby.Count==3 && slots!=null && slots.Count==3,"rejection consumed admission slot/roster");RestoreContent();
                }
                Ack();return true;
            }
            if(command=="content-restore")
            {
                RestoreContent();
                Require(session.Rooms.TryGetContentIdentity(out _),"content restore failed");
                if(Elapsed>0.8)Ack();return true;
            }
            if(Local==null || Run==null || !Run.IsSpawned)return true;
            Local.SubmitTestInput(Vector2.zero,90);RememberContent();
            if(!acted)
            {
                acted=true;
                if(command=="content-snapshot")
                {Require(Run.PvpRunning,"snapshot outside round");contentRound=Run.Lobby;contentStamp=Run.Stamp;contentPuzzle=Run.Terminal.PuzzleId;contentDeparted=ids[1];}
                if(slot==0 && command=="content-invalid-reset")
                {try{AssertContentResetAtomicity();}finally{RestoreContent();}}
                if(slot==0 && command=="content-edit-running")ContentFault("layout");
                if(slot==0 && command=="content-remove-running")ContentFault("missing");
            }
            if(Elapsed<0.8)return true;
            if(command=="content-default")
            {
                Require(session.Rooms.TryGetContentIdentity(out var identity) && identity.FloorId=="room-greybox" && identity.LayoutId=="base" &&
                    identity.ResultTag=="room-greybox","explicit saved current content");
                Require(!Run.LastResult.HasResult && !Run.PvpRunning,"rehost retained completed result");
            }
            else if(command=="content-edit-running" || command=="content-remove-running")
            {Require(Run.PvpRunning && Run.Stamp==contentStamp && Run.Lobby.Equals(contentRound),"late asset edit changed active round");if(slot==0)Require(!session.Rooms.TryGetContentIdentity(out _),"late fault did not invalidate authoring");}
            else if(command=="content-result-host" || command=="content-result-left")
            {
                var result=Run.LastResult;var reason=command=="content-result-host"?PvpStopReason.HostEnded:PvpStopReason.PlayerLeft;
                if(!result.HasResult || result.RunStamp!=contentStamp){Require(Elapsed<5,"matching result did not arrive");return true;}
                Require(!Run.PvpRunning && result.Reason==reason && result.Round==contentRound.Round && result.Monster==contentRound.Monster &&
                    result.PuzzleId==contentPuzzle && result.Content.Equals(new FixedString64Bytes("room-greybox")) &&
                    result.Protocol.Equals(new FixedString128Bytes(LanSession.RoomProtocol)),"result changed accepted identity/round");
                for(int i=0;i<4;i++)Require(result.PlayerAt(i)==contentRound.PlayerAt(i) && result.RoleOf(result.PlayerAt(i))==contentRound.RoleOf(result.PlayerAt(i)),"result participants changed");
                Require(result.Departed==(reason==PvpStopReason.PlayerLeft?contentDeparted:ulong.MaxValue),"result departure changed");contentLast=result;
            }
            else if(command=="content-retained")Require(Run.LastResult.Equals(contentLast),"restore/rejoin rewrote completed result");
            Debug.Log("[BPVP-CONTENT] PASS slot="+slot+" case="+command+" tag="+(Run.LastResult.HasResult?Run.LastResult.Content.ToString():"none"));
            Ack();return true;
        }
#endif
    }
}
