using System;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private PvpLobbyState lifecycleRound;
        private uint lifecycleStamp;
        private int lifecyclePuzzle;
        private RoundResult lifecycleResult;
        private bool StepRoundLifecycle()
        {
            if (command == null || !command.StartsWith("round-",StringComparison.Ordinal)) return false;
            var local = Local;
            if (local == null || Run == null || !Run.IsSpawned) return true;
            local.SubmitTestInput(Vector2.zero,90);
            if (!acted)
            {
                acted = true;
                if (command == "round-running")
                {
                    lifecycleRound = Run.Lobby; lifecycleStamp = Run.Stamp; lifecyclePuzzle = Run.Terminal.PuzzleId;
                    Require(Run.PvpRunning && !Run.TryStartPvpRound() && Run.Stamp == lifecycleStamp,"repeat running start");
                    if (slot != 0) Require(!Run.TryEndPvpRound(),"client ended round");
                    Require(Run.LastResult.Equals(lifecycleResult),"start discarded previous result");
                }
                if (command == "round-invalid" && slot == 0)
                {
                    uint stamp = Run.Stamp, round = Run.Lobby.Round;
                    var epochs = new uint[4]; var life = new uint[4];
                    for (int i=0;i<4;i++) { epochs[i] = Player(i).RepositionEpoch; life[i] = Player(i).Life.Epoch; }
                    var rooms = session.Rooms;
                    try { session.Rooms = null; Require(!Run.TryStartPvpRound(),"missing layout accepted start"); }
                    finally { session.Rooms = rooms; }
                    var terminal = Run.Terminal;
                    try { Run.Terminal = null; Require(!Run.TryStartPvpRound(),"missing terminal accepted start"); }
                    finally { Run.Terminal = terminal; }
                    Require(Run.Stamp == stamp && Run.Lobby.Round == round && !Run.PvpRunning,"invalid preflight changed round");
                    for (int i=0;i<4;i++) Require(Player(i).RepositionEpoch == epochs[i] && Player(i).Life.Epoch == life[i],
                        "invalid preflight mutated player " + i);
                }
                if (command == "round-repeat-end")
                {
                    uint stamp = Run.Stamp; var lobby = Run.Lobby;
                    Require(!Run.TryEndPvpRound() && Run.Stamp == stamp && Run.Lobby.Equals(lobby),"duplicate end changed state");
                    Require(Run.LastResult.Equals(lifecycleResult),"duplicate end replaced result");
                }
                if (command == "round-reentrant-end" && slot == 0)
                {
                    int callbacks = 0;
                    var variable = (NetworkVariable<RoundResult>)typeof(RoomTestRun).GetField("lastResult",
                        BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Run);
                    void Changed(RoundResult previous,RoundResult next)
                    {
                        callbacks++;
                        Require(!Run.GameplayOpen && !Run.TryEndPvpRound() && !Run.TryStartPvpRound(),"reentrant transition accepted");
                    }
                    variable.OnValueChanged += Changed;
                    try { Require(Run.TryEndPvpRound() && callbacks == 1,"host end did not commit exactly one result"); }
                    finally { variable.OnValueChanged -= Changed; }
                }
            }
            if (Elapsed < 0.8) return true;
            switch (command)
            {
                case "round-idle":
                    Require(!Run.PvpRunning && Run.Lobby.Round == 0 && Run.Stamp == 2 && !Run.LastResult.HasResult,"fresh lobby baseline");
                    lifecycleResult = default; break;
                case "round-reentrant-end": if (Run.PvpRunning) return true; break;
                case "round-ended":
                    Require(!Run.PvpRunning && Run.Lobby.Reason == PvpStopReason.HostEnded && Run.Stamp == lifecycleStamp+2 &&
                        Run.Terminal.PuzzleId == lifecyclePuzzle,"host end baseline");
                    if (!CheckLifecycleResult(PvpStopReason.HostEnded)) return true; break;
                case "round-disconnected":
                    Require(!Run.PvpRunning && Run.Lobby.Reason == PvpStopReason.PlayerLeft && Run.Stamp == lifecycleStamp+2 &&
                        Run.Terminal.PuzzleId == lifecyclePuzzle,"disconnect baseline");
                    if (!CheckLifecycleResult(PvpStopReason.PlayerLeft)) return true; break;
                case "round-retained":
                    Require(!Run.PvpRunning && Run.Lobby.Reason == PvpStopReason.PlayerLeft && Run.Lobby.Count == 4 &&
                        Run.Stamp == lifecycleStamp+2 && Run.Terminal.PuzzleId == lifecyclePuzzle && Run.LastResult.Equals(lifecycleResult),
                        "rejoin changed prior result/context"); break;
            }
            Ack(); return true;
        }
        private bool CheckLifecycleResult(PvpStopReason reason)
        {
            var result = Run.LastResult;
            if (!result.HasResult || result.Reason != reason || result.RunStamp != lifecycleStamp)
            { Require(Elapsed < 5,"result did not arrive with matching round context"); return false; }
            Require(result.Round == lifecycleRound.Round && result.Monster == lifecycleRound.Monster && result.Count == 4 &&
                result.PuzzleId == lifecyclePuzzle && result.Protocol.Equals(new Unity.Collections.FixedString128Bytes(LanSession.RoomProtocol)) &&
                result.Content.Equals(new Unity.Collections.FixedString64Bytes("room-greybox")),"result identity/assignment");
            for (int i=0;i<4;i++) Require(result.PlayerAt(i) == lifecycleRound.PlayerAt(i) &&
                result.RoleOf(result.PlayerAt(i)) == lifecycleRound.RoleOf(result.PlayerAt(i)),"original result participant/role");
            Require(reason == PvpStopReason.PlayerLeft ? lifecycleRound.RoleOf(result.Departed) != VoiceRole.Unknown :
                result.Departed == ulong.MaxValue,"result departure identity");
            lifecycleResult = result; return true;
        }
#endif
    }
}
