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
        private void ProgressGuard()
        {
            Require(!Run.PvpRunning,"guard needs lobby");
            var stamp=Run.Stamp;var lobby=Run.Lobby;var result=Run.LastResult;int puzzle=Run.Terminal.PuzzleId;
            bool solved=Run.Terminal.IsSolved,panel=Run.Panel.IsOn;
            var positions=new Vector3[4];var epochs=new uint[4];var life=new uint[4];
            for(int i=0;i<4;i++){positions[i]=Player(i).transform.position;epochs[i]=Player(i).RepositionEpoch;life[i]=Player(i).Life.Epoch;}
            var owner=Run.Exit.Run;var terminal=Run.Exit.Terminal;
            try
            {
                for(int fault=0;fault<3;fault++)
                {
                    if(fault==0)Run.Exit.Run=null;
                    if(fault==1)Run.Exit.Terminal=null;
                    if(fault==2)Run.Exit.enabled=false;
                    Require(!Run.HasValidPuzzleBindings && !Run.TryGetFloorProgress(out _) && !Run.FloorExitReady,"invalid binding accepted");
                    if(slot==0)
                    {
                        Require(!Run.TryStartPvpRound() && Run.Stamp==stamp && Run.Lobby.Equals(lobby) && Run.LastResult.Equals(result),"invalid start mutated lifecycle");
                        Require(Run.Terminal.PuzzleId==puzzle && Run.Terminal.IsSolved==solved && Run.Panel.IsOn==panel,"invalid start mutated puzzle/world");
                        for(int i=0;i<4;i++)Require(Player(i).transform.position==positions[i] && Player(i).RepositionEpoch==epochs[i] && Player(i).Life.Epoch==life[i],"invalid start mutated player");
                    }
                    Run.Exit.Run=owner;Run.Exit.Terminal=terminal;Run.Exit.enabled=true;
                }
            }
            finally{Run.Exit.Run=owner;Run.Exit.Terminal=terminal;Run.Exit.enabled=true;}
            Require(Run.HasValidPuzzleBindings,"guard restoration failed");
        }
        private bool StepFloorProgress()
        {
            if(command==null || !command.StartsWith("progress-",StringComparison.Ordinal))return false;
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
            else if(command=="progress-terminal-missing")Require(!Run.FloorExitReady && !Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"missing source kept exit ready/restarted clock");
            else if(command=="progress-end-invalid")
            {if(Run.PvpRunning)return true;Require(Run.LastResult.Reason==PvpStopReason.HostEnded && Run.LastResult.PuzzleId==progressAcceptedPuzzle,"missing binding lost accepted puzzle/result");}
            else if(command=="progress-restore")Require(Run.FloorExitReady && Run.Exit.IsOpen && Run.Finale.Equals(progressClock),"restoration failed/restarted countdown");
            else if(command=="progress-pending")Require(Run.TryGetFloorProgress(out var pending) && pending.RequiredCount==1 && pending.CompletedCount==0 && !pending.AllComplete && !Run.FloorExitReady && !Run.Exit.IsOpen && !Run.Finale.Started,"fresh run retained progress/clock");
            else if(command=="progress-complete" || command=="progress-repeat" || command=="progress-retained")
                Require(Run.TryGetFloorProgress(out var complete) && complete.RequiredCount==1 && complete.CompletedCount==1 && Run.Exit.IsOpen && Run.FloorExitReady && (command=="progress-retained" || Run.Finale.Equals(progressClock)),"solved/duplicate/retained completion diverged");
            Debug.Log("[BPVP-FLOOR-PROGRESS-NATIVE] PASS command="+command+" slot="+slot+" ready="+Run.FloorExitReady);
            Ack();return true;
        }
#endif
    }
}
