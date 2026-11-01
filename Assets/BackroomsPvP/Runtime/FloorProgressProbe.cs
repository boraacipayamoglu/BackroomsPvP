using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private RoomTestRun progressSavedOwner;
        private EscapeFinaleState progressClock;
        private int progressActor;
        private RoomCodeTerminal progressSavedTerminal;
        private int progressAcceptedPuzzle;
        private FloorPuzzleSlots progressSavedSlots;
        private FloorPuzzleSlots contractSavedSlots;
        private Unity.Netcode.NetworkBehaviour contractSavedSource;
        private bool contractSavedSolved;
        private static Action<bool> SourceListeners(object source) => (Action<bool>)typeof(RoomCodeTerminal)
            .GetField(nameof(IPuzzleProgressSource.SolvedStateChanged), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .GetValue(source);
        private void ProgressGuard()
        {
            Require(!Run.PvpRunning,"guard needs lobby");
            var stamp=Run.Stamp;var lobby=Run.Lobby;var result=Run.LastResult;int puzzle=Run.Terminal.PuzzleId;
            bool solved=Run.Terminal.IsSolved,panel=Run.Panel.IsOn;
            var positions=new Vector3[4];var epochs=new uint[4];var life=new uint[4];
            for(int i=0;i<4;i++){positions[i]=Player(i).transform.position;epochs[i]=Player(i).RepositionEpoch;life[i]=Player(i).Life.Epoch;}
            var owner=Run.Exit.Run;var terminal=Run.Exit.Terminal;
            var slots=Run.PuzzleSlots;var entries=slots.Slots;string slotId=entries[0].Id;
            var source=entries[0].Source;
            try
            {
                for(int fault=0;fault<7;fault++)
                {
                    if(fault==0)Run.Exit.Run=null;
                    if(fault==1)Run.Exit.Terminal=null;
                    if(fault==2)Run.Exit.enabled=false;
                    if(fault==3)Run.PuzzleSlots=null;
                    if(fault==4)entries[0].Id="unsupported-slot";
                    if(fault==5)slots.Slots=new[]{entries[0],entries[0]};
                    if(fault==6)entries[0].Source=Run.Panel;
                    Require(!Run.HasValidPuzzleBindings && !Run.TryGetFloorProgress(out _) && !Run.FloorExitReady,"invalid binding accepted");
                    if(slot==0)
                    {
                        Require(!Run.TryStartPvpRound() && Run.Stamp==stamp && Run.Lobby.Equals(lobby) && Run.LastResult.Equals(result),"invalid start mutated lifecycle");
                        Require(Run.Terminal.PuzzleId==puzzle && Run.Terminal.IsSolved==solved && Run.Panel.IsOn==panel,"invalid start mutated puzzle/world");
                        for(int i=0;i<4;i++)Require(Player(i).transform.position==positions[i] && Player(i).RepositionEpoch==epochs[i] && Player(i).Life.Epoch==life[i],"invalid start mutated player");
                    }
                    Run.Exit.Run=owner;Run.Exit.Terminal=terminal;Run.Exit.enabled=true;
                    Run.PuzzleSlots=slots;entries[0].Id=slotId;slots.Slots=entries;entries[0].Source=source;
                }
            }
            finally{Run.Exit.Run=owner;Run.Exit.Terminal=terminal;Run.Exit.enabled=true;Run.PuzzleSlots=slots;slots.Slots=entries;entries[0].Id=slotId;entries[0].Source=source;}
            Require(Run.HasValidPuzzleBindings,"guard restoration failed");
        }
        private bool StepFloorProgress()
        {
            if(command==null || !command.StartsWith("progress-",StringComparison.Ordinal))return false;
            if(command=="progress-source-cleanup")
            {
                if(manager.IsListening || manager.ShutdownInProgress || Elapsed<0.3)return true;
                Require(!ReferenceEquals(contractSavedSource,null) && SourceListeners(contractSavedSource)==null,"accepted publisher retained subscriber after despawn with changed authoring");
                if(contractSavedSlots!=null)contractSavedSlots.Slots[0].Source=contractSavedSource;
                Debug.Log("[BPVP-PUZZLE-SOURCE-NATIVE] PASS cached publisher detached after wrong public source; slot="+slot);
                Ack();return true;
            }
            Require(Local!=null && Run!=null && Run.IsSpawned,"floor progress fixture unavailable");
            Local.SubmitTestInput(Vector2.zero,180);
            if(!acted)
            {
                acted=true;
                if(command=="progress-guard")ProgressGuard();
                if(command=="progress-place")
                {
                    progressActor=-1;for(int i=0;i<4;i++)if(Run.AssignedRole(ids[i])==VoiceRole.Survivor){progressActor=i;break;}
                    Require(progressActor>=0,"no code actor");
                    if(slot==0)for(int i=0;i<4;i++)Player(i).ResetForRunOnServer(i==progressActor?Run.Terminal.StandingFeet:new Vector3(-12+i*1.2f,0.1f,-2));
                }
                if(command=="progress-missing"){progressSavedOwner=Run.Exit.Run;progressClock=Run.Finale;Run.Exit.Run=null;}
                if(command=="progress-slot-missing"){progressSavedSlots=Run.PuzzleSlots;progressClock=Run.Finale;Run.PuzzleSlots=null;}
                if(command=="progress-slot-restore")Run.PuzzleSlots=progressSavedSlots;
                if(command=="progress-source-wrong")
                {
                    contractSavedSlots=Run.PuzzleSlots;contractSavedSource=contractSavedSlots.Slots[0].Source;
                    contractSavedSolved=((IPuzzleProgressSource)contractSavedSource).IsSolved;
                    progressClock=Run.Finale;contractSavedSlots.Slots[0].Source=Run.Panel;
                }
                if(command=="progress-source-restore")contractSavedSlots.Slots[0].Source=contractSavedSource;
                if(command=="progress-hint-true" || command=="progress-hint-false")
                {
                    var listeners=SourceListeners(Run.Terminal);
                    Require(listeners!=null && listeners.GetInvocationList().Length==1,"expected exactly one accepted progress subscriber");
                    progressClock=Run.Finale;listeners(command=="progress-hint-true");
                }
                if(command=="progress-presentation" && slot==0)CapturePresentation();
                if(command=="progress-terminal-missing"){progressSavedTerminal=Run.Terminal;progressAcceptedPuzzle=Run.Terminal.PuzzleId;Run.Terminal=null;}
                if(command=="progress-restore"){Run.Exit.Run=progressSavedOwner;if(progressSavedTerminal!=null)Run.Terminal=progressSavedTerminal;}
                if(command=="progress-repeat"){progressClock=Run.Finale;}
                if(command=="progress-end-invalid" && slot==0)Require(Run.TryEndPvpRound(),"invalid authoring prevented accepted round outcome");
            }
            if((command=="progress-solve" || command=="progress-repeat") && slot==progressActor && !sampled && Elapsed>0.5)
            {sampled=true;Local.SendTestStaleCode(Run.Stamp,Run.Terminal.NetworkObject,PuzzleMapping.Answer(Run.Terminal.PuzzleId),180);}
            if(command=="progress-solve")
            {
                if(!Run.FloorExitReady || !Run.Exit.IsOpen || !Run.Finale.Started || Elapsed<0.9)return true;
                Require(Run.TryGetFloorProgress(out var progress) && progress.RequiredCount==1 && progress.CompletedCount==1 && progress.GateUnlocked(1) && !progress.GateUnlocked(2),"live floor silently activated future puzzles/gates");
                Require(Run.Finale.Deadline==Run.Finale.StartedAt+EscapeFinaleState.Duration,"escape deadline differs from configured duration");
                progressClock=Run.Finale;Ack();return true;
            }
            if(Elapsed<0.9)return true;
            if(command=="progress-missing")Require(!Run.FloorExitReady && !Run.Exit.IsOpen && !Run.TryGetFloorProgress(out _) && Run.Finale.Equals(progressClock),"missing coordinator kept gate open/restarted clock");
            else if(command=="progress-hint-true")Require(!Run.Terminal.IsSolved && !Run.FloorExitReady && !Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"true notification authorized a completion/clock");
            else if(command=="progress-hint-false")Require(Run.Terminal.IsSolved && Run.FloorExitReady && Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"false notification rolled back completion/clock");
            else if(command=="progress-source-wrong")Require(!Run.HasValidPuzzleBindings && !Run.FloorExitReady && !Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"wrong source accepted/restarted clock");
            else if(command=="progress-source-restore")Require(Run.HasValidPuzzleBindings && Run.FloorExitReady==contractSavedSolved && Run.Exit.IsOpen==contractSavedSolved && Run.Finale.Equals(progressClock),"restoring source changed completion/clock");
            else if(command=="progress-slot-missing")Require(!Run.FloorExitReady && !Run.Exit.IsOpen && !Run.TryGetFloorProgress(out _) && Run.Finale.Equals(progressClock),"missing inventory kept exit ready/restarted clock");
            else if(command=="progress-slot-restore")Require(Run.FloorExitReady && Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"restored inventory lost source/restarted clock");
            else if(command=="progress-terminal-missing")Require(!Run.FloorExitReady && !Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"missing source kept exit ready/restarted clock");
            else if(command=="progress-end-invalid")
            {if(Run.PvpRunning)return true;Require(Run.LastResult.Reason==PvpStopReason.HostEnded && Run.LastResult.PuzzleId==progressAcceptedPuzzle,"missing binding lost accepted puzzle/result");}
            else if(command=="progress-restore")Require(Run.FloorExitReady && Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"restoration failed/restarted countdown");
            else if(command=="progress-pending")Require(Run.TryGetFloorProgress(out var pending) && pending.RequiredCount==1 && pending.CompletedCount==0 && !pending.AllComplete && !Run.FloorExitReady && !Run.Exit.IsOpen && !Run.Finale.Started,"fresh run retained progress/clock");
            else if(command=="progress-complete" || command=="progress-repeat" || command=="progress-retained")
                Require(Run.TryGetFloorProgress(out var complete) && complete.RequiredCount==1 && complete.CompletedCount==1 && Run.Exit.IsOpen && Run.FloorExitReady && (command=="progress-retained" || Run.Finale.Equals(progressClock)),"solved/duplicate/retained completion diverged");
            Require(SourceListeners(Run.Exit.Terminal)?.GetInvocationList().Length==1,"missing/duplicate accepted publisher subscription");
            Debug.Log("[BPVP-FLOOR-PROGRESS-NATIVE] PASS command="+command+" slot="+slot+" ready="+Run.FloorExitReady);
            Ack();return true;
        }
        private void CapturePresentation()
        {
            var camera=Local.LocalCamera;var p=camera.transform.position;var q=camera.transform.rotation;float angle=camera.fieldOfView;
            var root=session.Rooms.Level.Facility.transform.Find("Wall signs and CCTV mounts");
            try
            {
                camera.fieldOfView=65;
                foreach(var sign in root.GetComponentsInChildren<TextMesh>())
                {
                    camera.transform.SetPositionAndRotation(sign.transform.position-sign.transform.forward*2-Vector3.up*0.25f,
                        Quaternion.LookRotation(sign.transform.forward*2+Vector3.up*0.25f));
                    RenderWarning("sign-"+sign.name.Replace(" ","-")+".png");
                }
                for(int i=0;i<10;i++)
                {
                    Require(Run.TryGetCctvPose(i,out var eye,out _),"physical camera pose");
                    var mount=root.Find("Camera "+(i+1).ToString("00")+" mount");
                    var observer=eye+mount.forward*1.7f-Vector3.up*0.9f;
                    camera.transform.SetPositionAndRotation(observer,Quaternion.LookRotation((eye+Vector3.up*0.1f)-observer));
                    RenderWarning("camera-mount-"+(i+1).ToString("00")+".png");
                }
            }
            finally{camera.transform.SetPositionAndRotation(p,q);camera.fieldOfView=angle;}
        }
#endif
    }
}
