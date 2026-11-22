using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorProgressChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Floor Progress Checks")]
        public static void Run()
        {
            int checks=0;void Check(bool ok,string reason){checks++;if(!ok)throw new InvalidOperationException("Floor progress: "+reason);}
            var invalid=default(FloorPuzzleProgress);
            Check(!invalid.IsValid && !invalid.AllComplete && !invalid.GateUnlocked(1) && !invalid.TryComplete(0,out _),"default cannot unlock/complete");
            for(int count=1;count<=3;count++)for(int mask=0;mask<(1<<count);mask++)
            {
                Check(FloorPuzzleProgress.TryCreate(count,mask,out var progress),"valid completion subset");
                int solved=Convert.ToString(mask,2).Replace("0","").Length;
                Check(progress.RequiredCount==count && progress.SolvedMask==mask && progress.CompletedCount==solved && progress.AllComplete==(solved==count),"independent subset/count oracle");
                foreach(int gate in new[]{-1,0,1,2,3,4,int.MaxValue})
                    Check(progress.GateUnlocked(gate)==(gate>=1 && gate<=count && gate<=solved),"gate by completed count, not puzzle identity");
                for(int index=-1;index<=count;index++)
                {
                    bool expected=index>=0 && index<count && (mask & (1<<index))==0;
                    Check(progress.TryComplete(index,out var next)==expected,"duplicate/invalid completion denied");
                    Check(progress.SolvedMask==mask && next.RequiredCount==count && next.CompletedCount==solved+(expected?1:0),"original immutable; exactly one new solve");
                }
            }
            foreach(int count in new[]{int.MinValue,-1,0,4,int.MaxValue})Check(!FloorPuzzleProgress.TryCreate(count,0,out var denied) && !denied.IsValid,"invalid required count");
            for(int count=1;count<=3;count++)foreach(int mask in new[]{-1,int.MinValue,1<<count,255,int.MaxValue})
                Check(!FloorPuzzleProgress.TryCreate(count,mask,out var denied) && !denied.AllComplete,"unknown/negative solved bits denied");
            foreach(var order in new[]{new[]{0,1,2},new[]{0,2,1},new[]{1,0,2},new[]{1,2,0},new[]{2,0,1},new[]{2,1,0}})
            {
                FloorPuzzleProgress.TryCreate(3,0,out var progress);
                for(int n=0;n<3;n++)
                {
                    var before=progress;Check(progress.TryComplete(order[n],out progress),"all solve orders accepted");
                    Check(before.CompletedCount==n && progress.CompletedCount==n+1 && progress.GateUnlocked(n+1),"next gate rewards any newly completed puzzle");
                    Check(progress.AllComplete==(n==2),"escape eligible only after all three");
                    Check(!progress.TryComplete(order[n],out var duplicate) && duplicate.SolvedMask==progress.SolvedMask,"repeat cannot award another gate");
                }
                Check(FloorPuzzleProgress.TryCreate(3,0,out var reset) && !reset.AllComplete && reset.CompletedCount==0 && progress.AllComplete,"new floor value independent of old snapshot");
            }
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            Check(run!=null && run.HasValidPuzzleBindings && run.Exit.Run==run,"saved explicit one-puzzle coordinator");
            Check(!run.TryGetFloorProgress(out _) && !run.FloorExitReady,"unspawned authoring cannot open exit");
            var original=run.Exit.Run;
            try
            {
                run.Exit.Run=null;Check(!run.HasValidPuzzleBindings && !run.FloorExitReady,"missing owner denied");run.Exit.Run=original;
                var terminal=run.Exit.Terminal;run.Exit.Terminal=null;Check(!run.HasValidPuzzleBindings,"mismatched terminal denied");run.Exit.Terminal=terminal;
                run.Exit.enabled=false;Check(!run.HasValidPuzzleBindings,"disabled exit denied");run.Exit.enabled=true;
                Check(run.HasValidPuzzleBindings,"restored authoring");
            }
            finally{run.Exit.Run=original;}
            Debug.Log("[BPVP-FLOOR-PROGRESS-CHECKS] PASS checks="+checks+"; all subsets/orders, duplicate rejection, count gates/all-complete timing policy and current one-puzzle bindings.");
        }
    }
}
