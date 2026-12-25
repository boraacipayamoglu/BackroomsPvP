using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;

namespace BackroomsPvP.Editor
{
    public static class RoundLifecycleChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Round Lifecycle Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value,string name) { checks++; if (!value) throw new InvalidOperationException("Round lifecycle: " + name); }
            var lobby = PvpLobbyState.Empty; lobby.Player0 = 10; lobby.Player1 = 20; lobby.Player2 = 30; lobby.Player3 = 40;
            FixedString128Bytes protocol = LanSession.RoomProtocol;
            FixedString64Bytes content = "room-greybox";
            var empty = default(RoundResult);
            Check(!empty.HasResult && empty.Count == 0 && empty.Monster == ulong.MaxValue && empty.Departed == ulong.MaxValue &&
                empty.PuzzleId == -1 && empty.RoleOf(0) == VoiceRole.Unknown,"empty result has no participants/role");
            for (int monster = 0; monster < 4; monster++)
            {
                Check(RoundLifecycleRules.TryStart(lobby,2,monster,out var running,out uint started) && started == 4 &&
                    running.Round == 1 && running.Monster == lobby.PlayerAt(monster),"start assignment/generation");
                Check(!RoundLifecycleRules.TryStart(running,started,monster,out var unchanged,out uint same) &&
                    unchanged.Equals(running) && same == started,"running start cannot overwrite state");
                foreach (var reason in new[] {PvpStopReason.PlayerLeft,PvpStopReason.HostEnded,PvpStopReason.MonsterWon,
                    PvpStopReason.SurvivorsWon,PvpStopReason.EveryoneDefeated})
                {
                    ulong departed = reason == PvpStopReason.PlayerLeft ? running.PlayerAt((monster+1)%4) : ulong.MaxValue;
                    Check(RoundLifecycleRules.TryStop(running,started,reason,departed,out var stopped,out uint ended) &&
                        ended == 6 && stopped.Phase == PvpPhase.Lobby && stopped.Reason == reason &&
                        stopped.Monster == ulong.MaxValue && stopped.Departed == departed,"stop reason/generation");
                    Check(RoundResult.TryCreate(running,started,reason,departed,0,protocol,content,out var result) &&
                        result.HasResult && result.Round == 1 && result.RunStamp == 4 && result.Reason == reason &&
                        result.Departed == departed && result.Monster == running.Monster && result.Count == 4 && result.PuzzleId == 0,
                        "snapshot accepted context");
                    for (int i=0;i<4;i++) Check(result.PlayerAt(i) == lobby.PlayerAt(i) &&
                        result.RoleOf(lobby.PlayerAt(i)) == (i == monster ? VoiceRole.Monster : VoiceRole.Survivor),"snapshot participant/role");
                    var saved = result;
                    stopped.Player0 = 99; stopped.Monster = 99; stopped.Round++;
                    Check(result.Equals(saved) && result.PlayerAt(0) == 10 && result.Monster == running.Monster &&
                        result.RoleOf(99) == VoiceRole.Unknown,"mutable next lobby cannot alter result");
                    Check(!RoundLifecycleRules.TryStop(stopped,ended,PvpStopReason.HostEnded,ulong.MaxValue,out _,out uint repeated) &&
                        repeated == ended,"terminal state accepted only once");
                    using var writer = new FastBufferWriter(512,Allocator.Temp);
                    writer.WriteNetworkSerializable(result);
                    using var reader = new FastBufferReader(writer,Allocator.Temp);
                    reader.ReadNetworkSerializable(out RoundResult restored);
                    Check(restored.Equals(result) && restored.Protocol.Equals(protocol) && restored.Content.Equals(content),"result wire round trip");
                }
            }
            RoundLifecycleRules.TryStart(lobby,2,0,out var active,out _);
            foreach (uint stamp in new[] {0u,2u,uint.MaxValue-1})
            {
                Check(RoundLifecycleRules.TryStart(lobby,stamp,0,out _,out uint start) && start == unchecked(stamp+2),"start wraps generation");
                Check(RoundLifecycleRules.TryStop(active,stamp,PvpStopReason.HostEnded,ulong.MaxValue,out _,out uint end) &&
                    end == unchecked(stamp+2),"end wraps generation");
                Check(RoundLifecycleRules.TryCompleteNeutral(stamp,out uint complete) && complete == unchecked(stamp+1) &&
                    !RoundLifecycleRules.TryCompleteNeutral(complete,out _),"neutral completes once");
                Check(RoundLifecycleRules.TryRestartNeutral(complete,out uint restart) && restart == unchecked(stamp+2) &&
                    !RoundLifecycleRules.TryRestartNeutral(restart,out _),"neutral restart parity/wrap");
            }
            Check(!RoundLifecycleRules.TryStart(lobby,3,0,out _,out _) &&
                !RoundLifecycleRules.TryStop(active,3,PvpStopReason.HostEnded,ulong.MaxValue,out _,out _),"odd PvP generation rejected");
            foreach (var reason in new[] {PvpStopReason.None,(PvpStopReason)255})
                Check(!RoundLifecycleRules.TryStop(active,4,reason,ulong.MaxValue,out _,out _),"invalid reason");
            Check(!RoundLifecycleRules.TryStop(active,4,PvpStopReason.PlayerLeft,99,out _,out _) &&
                !RoundLifecycleRules.TryStop(active,4,PvpStopReason.HostEnded,10,out _,out _),"departure context rejected");
            Check(RoundLifecycleRules.TryStop(active,4,PvpStopReason.PlayerLeft,10,out _,out _),"monster disconnect also interrupts");
            var onLayout = active; onLayout.Layout = FloorLayouts.NewFloorOne; onLayout.FastMonster = true;
            Check(RoundLifecycleRules.TryStop(onLayout,4,PvpStopReason.HostEnded,ulong.MaxValue,out var backHome,out _) &&
                backHome.Layout == FloorLayouts.Base && backHome.Floor == 0 && backHome.FastMonster,"stop returns to today's Floor 1 layout and keeps the monster's speed");
            var broken = active; broken.Player3 = ulong.MaxValue;
            Check(!RoundLifecycleRules.ValidRunningRoster(broken),"incomplete original roster");
            broken = active; broken.Player3 = broken.Player0;
            Check(!RoundLifecycleRules.ValidRunningRoster(broken),"duplicate participant");
            broken = active; broken.Monster = 99;
            Check(!RoundLifecycleRules.ValidRunningRoster(broken),"missing assigned monster");
            Check(!RoundResult.TryCreate(active,4,PvpStopReason.HostEnded,ulong.MaxValue,-2,protocol,content,out _) &&
                !RoundResult.TryCreate(active,4,PvpStopReason.HostEnded,ulong.MaxValue,PuzzleMapping.Count,protocol,content,out _),"invalid puzzle identity");
            Check(RoundResult.TryCreate(active,4,PvpStopReason.HostEnded,ulong.MaxValue,-1,protocol,content,out var unknown) &&
                unknown.PuzzleId == -1,"missing terminal can still produce explicit unknown identity on host end");
            Check(!RoundResult.TryCreate(active,4,PvpStopReason.HostEnded,ulong.MaxValue,0,default,content,out _) &&
                !RoundResult.TryCreate(active,4,PvpStopReason.HostEnded,ulong.MaxValue,0,protocol,default,out _),"empty content/protocol identity");
            UnityEngine.Debug.Log("[BPVP-ROUND-CHECKS] PASS checks=" + checks + "; transition/idempotence/wrap, fixed roles/participants, immutable results and wire round trips.");
        }
    }
}
