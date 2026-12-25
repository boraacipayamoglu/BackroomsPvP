using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The stun gun (decision 137), in the test of the finds (NewFloorFindsProbe.cs). There is one in a round, so the host gives it out again
    // for each shot. The host is the monster, and client 2 shoots.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int Gun = 11, DoorGate = 6;
        private const string MissedLine = "The bolt missed.\nThe stun gun is empty", HitLine = "Hit. The monster stands still for 3 seconds",
            DownLine = "The stun gun is down again.\nLet go of the button and press it once more";
        private double stunBegan, stunEnded; private Vector3 stunStood; private int stunShots, stunSwings; private bool stunNow;

        // The owner aims at a body where this picture shows it; beside: the aim passes it so many metres to the right.
        private void AimAtBody(int player, float beside = 0, float high = 1.2f)
        {
            Vector3 eye = Local.PhysicalEye, at = Player(player).transform.position + Vector3.up * high, way = at - eye; way.y = 0;
            findFace = at;
            if (beside != 0) findFace = eye + Quaternion.Euler(0, Mathf.Asin(Mathf.Clamp(beside / way.magnitude, -1, 1)) * Mathf.Rad2Deg, 0) * way + Vector3.up * (at.y - eye.y);
        }
        // How many shots this computer has shown since the step began.
        private int Shots => Run.TestShotsShown - stunShots;
        private float ToTheShot(int player) => Vector3.Distance(Local.transform.position, Player(player).transform.position);

        // Every frame: when the monster's stop began and ended on this computer, and where it stood.
        private void WatchStun(LanPlayer monster)
        {
            if (monster.Stunned == stunNow) return;
            stunNow = monster.Stunned;
            if (stunNow) { stunBegan = findTime; stunStood = monster.transform.position; } else stunEnded = findTime;
        }

        private bool StepStun(bool first)
        {
            var local = Local; var board = Run.Finds; float t = findTime; var set = Run.GateSet; var gates = Run.Gates; var monster = Player(Mathf.Max(0, Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster))); var view = Run.TestStunView;
            Require(FindRules.KindOf(Gun) == FindKind.StunGun && view != null, "find " + Gun + " is the stun gun");
            if (first) { stunShots = Run.TestShotsShown; stunBegan = stunEnded = -1; stunNow = false; stunSwings = -1; stunStood = Vector3.zero; }
            WatchStun(monster);
            switch (command)
            {
                case "stun-hit":
                {
                    // Client 2 holds the gun up for a second and lets go, 3.5 m before the monster. It stands for 3 seconds and does nothing, whatever its computer
                    // asks for, and it can look around. After that everything works at once.
                    if (first && slot == 0) { Patient(Worker, InRow(23.5f), false, Gun); Put(Searcher, InRow(38), "client 1's place"); PutHomeNow(Carrier); Put(0, InRow(20), "the monster's place"); }
                    if (Once(0, 0.5f)) findHigh = ToTheShot(Worker);
                    if (slot == Worker) { AimAtBody(0); if (Down(1, 2)) local.HoldTestUse(); if (Once(1, 2)) { Require(local.TestGunUp, "the gun is up in the hand"); local.ReleaseTestUse(); } }
                    if (Down(1.6f, 1.9f))
                    {
                        Require(UseOf(Worker).Kind == FindKind.StunGun && Has(Worker, Gun) && !monster.Stunned && Shots == 0, "the gun is up, and there is no shot: " + UseOf(Worker).Kind + ", " + Shots);
                        if (!findSeen) { findSeen = true; RequireFinds("a raised gun"); RequireFindSounds("a raised gun"); }
                        if (slot == Worker) Require(local.TestFindLine == "Let go of the button: one shot, 4 m far\nE lowers the stun gun", "who holds the gun up reads: " + local.TestFindLine);
                    }
                    if (slot == 0)
                    {
                        // The monster walks ahead from the shot on, clicks all the time and asks for a lunge.
                        findYaw = stunBegan > 0 && t < stunBegan + 1.5f ? 200 : 90;
                        if (stunBegan < 0) Require(t < 3, "the bolt does not reach the monster: " + Run.TestLastBolt);
                        else
                        {
                            float since = t - (float)stunBegan;
                            if (stunSwings < 0) stunSwings = local.AttackFeedbackCount;
                            if (stunEnded < 0 || t < stunEnded + 0.4f) { findAxes.y = 1; local.SendTestAttack(findYaw); if (stunNow && since < 2.8f) { local.SendTestRawAttack(findYaw, 0, Run.Stamp); local.SendTestLunge(Run.Stamp); } }
                            if (stunNow)
                            {
                                Require(Flat(local.transform.position, stunStood, 0.02f) && local.AttackFeedbackCount == stunSwings && local.LungePhaseOnServer == LungePhase.Ready && local.MonsterStopped,
                                    "the monster moves or strikes " + since + " s after the hit: " + (local.transform.position - stunStood) + ", " + (local.AttackFeedbackCount - stunSwings) + ", " + local.LungePhaseOnServer);
                                Require(local.TestStunnedLine != null && local.TestStunnedLine.Contains("You cannot move for " + Mathf.CeilToInt(local.StunLeft) + " s"), "the monster reads: " + local.TestStunnedLine);
                                if (since > 0.6f && since < 1.4f) Require(Mathf.Abs(Mathf.DeltaAngle(local.transform.eulerAngles.y, 200)) < 1, "the monster cannot look around: " + local.transform.eulerAngles.y);
                            }
                            else if (Once(1, (float)stunEnded + 0.25f))
                            {
                                Require(Mathf.Abs((float)(stunEnded - stunBegan) - FindRules.StunSeconds) < 0.1f, "the monster stood for " + (stunEnded - stunBegan) + " s");
                                Require(!Flat(local.transform.position, stunStood, 0.5f) && local.AttackFeedbackCount == stunSwings + 1, "everything works again at once: " + (local.transform.position - stunStood) + ", " + (local.AttackFeedbackCount - stunSwings));
                            }
                        }
                    }
                    else if (stunNow && t > stunBegan + 0.5f && t < stunBegan + 1.9f)
                    {
                        Require(Flat(monster.transform.position, stunStood, 0.25f) && view.SparksShown > 0 && Flat(view.SparkAt, monster.transform.position, 1), "the monster stands in sparks: " + (monster.transform.position - stunStood) + ", " + view.SparksShown);
                        findHandSeen = true;
                    }
                    if (Shots == 1 && view.BoltShown && !findLineSeen)
                    {
                        // The bolt goes from the gun to the monster, in this picture.
                        var ends = view.BoltEnds; findLineSeen = true;
                        Require(Flat(ends.From, Player(Worker).transform.position, 0.9f) && Flat(ends.To, monster.transform.position, 0.6f), "the bolt goes from " + (ends.From - Player(Worker).transform.position) + " to " + (ends.To - monster.transform.position));
                    }
                    if (slot == Worker && stunNow && t > stunBegan + 0.3f && t < stunBegan + 1.5f) Require(local.TestFindLine == HitLine, "who hits reads: " + local.TestFindLine);
                    if (t < 7) return false;
                    Require(findSeen && findLineSeen && Shots == 1 && board[Gun].State == FindState.Gone && !monster.Stunned && stunEnded > stunBegan && view.SparksShown == 0 && !view.BoltShown,
                        "one shot, one bolt, and it is over: " + findSeen + ", " + findLineSeen + ", " + Shots + ", " + board[Gun].State + ", " + view.SparksShown);
                    Require(slot == 0 ? findStage == 2 && Run.TestLastBolt == BoltEnd.Monster : findHandSeen, "this computer saw the monster stand");
                    RequireFinds("an empty gun"); RequireFindSounds("a shot " + findHigh + " m away", (FindSound.Shot, findHigh < FindRules.ShotHeardMetres ? 1 : 0));
                    return true;
                }
                case "stun-miss":
                {
                    // Three shots that do not count: 1.5 m beside the monster, from 4.8 m, and one that a short click fires into the air. The gun is empty each time.
                    float at = t % 2.6f; int shot = (int)(t / 2.6f);
                    if (slot == 0 && shot < 3 && findPress == shot)
                    {
                        findPress++;
                        Patient(Worker, InRow(shot == 1 ? 24.8f : 23.2f), false, Gun);
                        if (shot == 0) { Put(Searcher, InRow(38), "client 1's place"); PutHomeNow(Carrier); Put(0, InRow(20), "the monster's place"); }
                    }
                    if (slot == Worker && shot < 3)
                    {
                        if (shot == 2) { findYaw = 270; findFace = local.PhysicalEye + new Vector3(-1, 1.2f, 0); } else AimAtBody(0, shot == 0 ? 1.5f : 0);
                        if (at > 1 && at < (shot == 2 ? 1.05f : 1.4f)) local.HoldTestUse();
                        if (at > (Simulated ? 2.2f : 1.9f) && at < 2.4f) Require(local.TestFindLine == MissedLine, "who misses reads: " + local.TestFindLine);
                    }
                    Require(!monster.Stunned && (slot != 0 || !local.MonsterStopped), "shot " + shot + " stops the monster");
                    if (at > (Simulated ? 2.3f : 2) && at < 2.55f && shot < 3)
                    {
                        Require(Shots == shot + 1 && board[Gun].State == FindState.Gone, "shot " + shot + " is gone: " + Shots + ", " + board[Gun].State);
                        if (slot == 0) Require(shot == 0 ? Run.TestLastBolt == BoltEnd.Wall || Run.TestLastBolt == BoltEnd.Nothing : Run.TestLastBolt == (shot == 1 ? BoltEnd.Nothing : Run.TestLastBolt == BoltEnd.Wall ? BoltEnd.Wall : BoltEnd.Nothing), "shot " + shot + " met " + Run.TestLastBolt);
                        if (findStage == shot) { findStage++; RequireFinds("shot " + shot); }
                    }
                    if (t < 7.9f) return false;
                    Require(findStage == 3, "three shots: " + findStage);
                    RequireFindSounds("three shots", (FindSound.Shot, ToTheShot(Worker) < FindRules.ShotHeardMetres ? 3 : 0));
                    return true;
                }
                case "stun-wall":
                {
                    // A closed gate, the wall beside it and a friend take the bolt. The host checks each line in the moment before the shot too.
                    var opening = set.Opening(DoorGate); float half = Mathf.Max(opening.size.x, opening.size.z) / 2, near = 0, along = 0, away = 0;
                    if (first && slot == 0)
                    {
                        // A place behind the wall beside the opening, near the edge, on either side of the gate and of the opening.
                        for (int i = 0; i < 48 && along == 0; i++)
                        {
                            float a = (half + 0.75f + i / 8 * 0.1f) * (i % 2 == 0 ? 1 : -1), n = i / 2 % 2 == 0 ? 1 : -1, far = i / 4 % 2 == 0 ? 0.95f : 0.7f;
                            if (StandFree(GatePlace(opening, a, -n * far)) && StandFree(GatePlace(opening, 0, n * 1.6f)) && StandFree(GatePlace(opening, Mathf.Sign(a) * half * 0.6f, n * 1.8f)) && StandFree(GatePlace(opening, 0, -n * 1.4f))) { along = a; near = n; away = far; }
                        }
                        Require(along != 0, "a place behind the wall beside gate " + DoorGate);
                        stunStood = new Vector3(along, near, away);
                        Patient(Worker, GatePlace(opening, 0, near * 1.6f), false, Gun); Put(0, GatePlace(opening, 0, -near * 1.4f), "the monster's place behind the gate"); PutHomeNow(Searcher); PutHomeNow(Carrier);
                    }
                    along = stunStood.x; near = stunStood.y; away = stunStood.z;
                    BoltEnd Line(int from, float beside = 0)
                    {
                        var eye = Player(from).PhysicalEye; Vector3 at = monster.transform.position + Vector3.up * 1.2f; var way = at - eye;
                        return Run.BoltOnServer(Player(from), new Ray(eye, Quaternion.Euler(0, Mathf.Atan2(beside, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, 0) * way.normalized), new ulong[0], new Vector3[0], out _, out _);
                    }
                    if (slot == Worker) { AimAtBody(0); if (Down(1.2f, 1.6f) || Down(5.2f, 5.6f)) local.HoldTestUse(); }
                    if (slot == 0)
                    {
                        if (Once(0, 1)) Require(Line(Worker) == BoltEnd.Wall && Line(Worker, 0.3f) == BoltEnd.Wall, "a closed gate lets the bolt through: " + Line(Worker));
                        if (Once(1, 2.4f))
                        {
                            Require(Run.TestLastBolt == BoltEnd.Wall && board[Gun].State == FindState.Gone, "the gate takes the shot: " + Run.TestLastBolt);
                            // The gate is up now, and the monster stands behind the wall beside the opening: an aim at the opening's edge passes it in 0.3 m and less.
                            Run.SetTestGateOpen(DoorGate, true);
                            Put(0, GatePlace(opening, along, -near * away), "the monster's place behind the wall"); Put(Worker, GatePlace(opening, Mathf.Sign(along) * half * 0.6f, near * 1.8f), "client 2's second place");
                        }
                        if (Once(2, 3.4f))
                        {
                            bool edge = false;
                            for (float beside = -0.9f; beside <= 0.9f; beside += 0.05f) { var met = Line(Worker, beside); edge |= met == BoltEnd.Nothing; Require(met != BoltEnd.Monster, "the bolt goes through the edge of the doorway, " + beside + " m beside the monster"); }
                            Require(edge, "an aim into the opening is free");
                            Put(0, GatePlace(opening, 0, -near * 1.4f), "the monster's place behind the open gate");
                        }
                        if (Once(3, 4.2f))
                        {
                            Require(gates.Lift(DoorGate) > 0.9f && Line(Worker) == BoltEnd.Monster, "an open gate stops the bolt: " + Line(Worker) + ", " + gates.Lift(DoorGate));
                            Run.SetTestGateOpen(DoorGate, false);
                            Patient(Worker, InRow(23.4f), false, Gun); Put(0, InRow(20), "the monster's place in Cell Row"); Put(Searcher, InRow(21.8f), "a friend in the line");
                        }
                        if (Once(4, 5.1f)) Require(Line(Worker) == BoltEnd.Friend && Line(Searcher) == BoltEnd.Monster, "the line past a friend: " + Line(Worker) + ", " + Line(Searcher));
                        if (Once(5, 6.4f)) Require(Run.TestLastBolt == BoltEnd.Friend && board[Gun].State == FindState.Gone, "the friend takes the shot: " + Run.TestLastBolt);
                    }
                    // A friend who was caught still has a body: in Holding the bolt does not go through it either.
                    if (slot == 0 && Once(6, 7)) { Require(Player(Searcher).ReceiveHitOnServer(false) && LifeOf(Searcher) == SurvivorCondition.Imprisoned, "client 1 is caught"); Put(Searcher, InRow(21.8f), "a prisoner in the line"); }
                    if (slot == 0 && Once(7, 7.4f)) { Require(Line(Worker) == BoltEnd.Friend, "the line past a prisoner: " + Line(Worker)); Player(Searcher).ResetLifeOnServer(); PutHomeNow(Searcher); }
                    Require(!monster.Stunned, "a bolt that something else took stops the monster");
                    if (t > 6.1f && t < 6.9f)
                    {
                        Require(LifeOf(Searcher) == SurvivorCondition.Healthy, "the bolt hurts a friend");
                        if (slot == Worker) Require(local.TestFindLine == "The bolt hit Player " + ids[Searcher] + ".\nThe stun gun is empty", "who hits a friend reads: " + local.TestFindLine);
                    }
                    if (t < 8) return false;
                    Require(Shots == 2 && (slot != 0 || findStage == 8) && LifeOf(Searcher) == SurvivorCondition.Healthy, "two shots: " + Shots);
                    RequireFinds("a friend who took the bolt");
                    return true;
                }
                case "stun-lunge":
                {
                    // The host stops itself in the warning of a lunge, and later in the dash: the lunge is over at once, and its 8 seconds of rest begin.
                    // Client 3 is eliminated and watches the monster at the second stop: no sparks before its eyes, and client 1 sees them.
                    if (first && slot == 0) { Put(0, InRow(14), "the monster's place"); PutHomeNow(Worker); PutHomeNow(Searcher); PutHomeNow(Carrier); }
                    if (slot == 0)
                    {
                        void Stop(LungePhase phase)
                        {
                            Require(local.LungePhaseOnServer == phase, "the lunge is in its " + phase + ": " + local.LungePhaseOnServer);
                            local.StunOnServer(FindRules.StunSeconds); findFrom = local.transform.position; findMark = Run.NetworkManager.ServerTime.Time;
                            Require(local.LungePhaseOnServer == LungePhase.Ready && Math.Abs(local.LungeReadyAt - findMark - Run.Chase.Tuning.LungeCooldownSeconds) < 0.05, "the rest of a broken lunge: " + local.LungePhaseOnServer + ", " + (local.LungeReadyAt - findMark));
                        }
                        if (Once(0, 1)) local.SendTestLunge(Run.Stamp);
                        if (findStage == 1 && t > findAt + 0.12f) { findStage = 2; Stop(LungePhase.Warning); }
                        if (Once(2, 4.6f)) { Require(!local.Stunned && Flat(local.transform.position, findFrom, 0.02f), "a lunge that was stopped in its warning still dashes: " + (local.transform.position - findFrom)); local.SendTestLunge(Run.Stamp); }
                        if (Once(3, 5.2f))
                        {
                            Require(local.LungePhaseOnServer == LungePhase.Ready && Flat(local.transform.position, findFrom, 0.02f), "the monster lunges again without a rest: " + local.LungePhaseOnServer);
                            local.ResetForRunOnServer(InRow(14));        // a new place has no rest to wait for
                        }
                        if (Once(4, 5.8f)) local.SendTestLunge(Run.Stamp);
                        if (findStage == 5 && local.LungePhaseOnServer == LungePhase.Dash && local.LastDashDistanceOnServer > 1) { findStage = 6; Stop(LungePhase.Dash); }
                        if (findStage == 5) Require(t < 7.5f, "the second lunge does not dash");
                        if (findStage == 6 && local.Stunned) Require(Flat(local.transform.position, findFrom, 0.02f), "a lunge that was stopped in its dash goes on: " + (local.transform.position - findFrom));
                    }
                    if (slot == 0)
                    {
                        if (findPress == 0 && t > 0.3f) { findPress = 1; Require(Player(Carrier).ReceiveHitOnServer(false), "client 3 is caught"); }
                        if (findPress == 1 && t > 0.6f) { findPress = 2; Player(Carrier).RescueOnServer(); Require(LifeOf(Carrier) == SurvivorCondition.Healthy, "client 3 is rescued"); }
                        if (findPress == 2 && t > 4) { findPress = 3; Require(Player(Carrier).ReceiveHitOnServer(false) && LifeOf(Carrier) == SurvivorCondition.Eliminated, "client 3 is eliminated: " + LifeOf(Carrier)); }
                    }
                    if (slot == Carrier && t > 4.8f && findPress == 0 && local.SelectSpectatorTarget(ids[0])) findPress = 1;
                    if (stunNow && t > 6 && t > stunBegan + 0.6f && t < stunBegan + 2.4f && slot != 0)
                    {
                        findSeen = true;
                        Require(slot == Carrier ? local.SpectatorTargetId == ids[0] && view.SparksShown == 0 : view.SparksShown > 0, "the sparks of a monster " + (slot == Carrier ? "whose eyes the picture shows: " : "far away: ") + view.SparksShown);
                    }
                    if (t < 10) return false;
                    if (slot == 0) { Player(Carrier).ResetLifeOnServer(); PutHomeNow(Carrier); }
                    Require(slot == 0 || findSeen, "this computer saw the second stop");
                    Require(slot != 0 || findStage == 6, "two lunges were stopped: " + findStage);
                    return true;
                }
                case "stun-gate":
                {
                    // The monster lifts a gate, and client 2 shoots it from behind: the gate falls out of its hands and stays down, although E is still held.
                    var opening = set.Opening(TestGate); float near = FreeSide(opening, 0), far = 3.4f; bool up = gates.Lift(TestGate) > 0.25f;
                    while (far > 2.4f && !StandFree(GatePlace(opening, 0, near * far))) far -= 0.2f;
                    if (first && slot == 0) { Put(0, GatePlace(opening, 0, near * 0.9f), "the monster's place at the gate"); Patient(Worker, GatePlace(opening, 0, near * far), false, Gun); PutHomeNow(Searcher); PutHomeNow(Carrier); }
                    if (slot == 0) { findFace = opening.center; if (t > 1.6f && t < 5.4f) local.HoldTestGate(TestGate); }
                    if (slot == Worker) { AimAtBody(0); if (t > 1 && !findSeen) { local.HoldTestUse(); if (up) { findSeen = true; local.ReleaseTestUse(); } } }
                    findMost = Mathf.Max(findMost, gates.Lift(TestGate));
                    if (stunNow && t > stunBegan + 1 && t < stunBegan + 2.7f) { findHandSeen = true; Require(gates.Lift(TestGate) == 0, "the gate is still up " + (t - stunBegan) + " s after the hit: " + gates.Lift(TestGate)); }
                    if (slot == 0 && stunNow && t > stunBegan + 1) Require(local.HoldingGate < 0, "the monster has a gate in the hands: " + local.HoldingGate);
                    if (t < 6.6f) return false;
                    Require(findHandSeen && findMost > 0.25f && findMost < 2 && Shots == 1 && gates.Lift(TestGate) == 0, "the gate fell out of the monster's hands: " + findHandSeen + ", " + findMost + ", " + Shots + ", " + gates.Lift(TestGate));
                    return true;
                }
                case "stun-stop":
                {
                    // The end that is later counts, and stops do not add up. The host is at the end of a pipe: while the gun holds it, it cannot knock either.
                    var stones = Run.StoneSetShown; var mouthSet = stones.MouthAt(Run.Stones, PipeMouth.Fire, out var mouth);
                    if (first && slot == 0)
                    {
                        Require(mouthSet, "the pipe at the fire");
                        Put(0, mouth - stones.PipeOf(Run.Stones, PipeMouth.Fire).forward * 0.7f + Vector3.up * (0.1f - mouth.y), "the place at the pipe"); PutHomeNow(Worker); PutHomeNow(Searcher); PutHomeNow(Carrier);
                    }
                    if (slot == 0)
                    {
                        void Knock() { LookAt(local.PhysicalEye, mouth, out float yaw, out float pitch); local.SendTestKnock(PipeMouth.Fire, yaw, pitch); }
                        findFace = mouth;
                        // 2 s for an injury, and after half a second 3 s of the gun: 3.5 s.
                        if (Once(0, 0.6f)) { local.StopMonsterOnServer(2); findMark = Time.realtimeSinceStartupAsDouble; stunSwings = Run.PipeRings(PipeMouth.Fire); Knock(); }
                        if (Once(1, 1.1f)) { Require(Run.PipeRings(PipeMouth.Fire) == stunSwings + 1, "a monster that stands after a hit can knock"); local.StunOnServer(3); findStood.x = (float)(Time.realtimeSinceStartupAsDouble - findMark); }
                        if (Once(2, 1.8f)) Knock();
                        if (Once(3, 2.2f)) Require(Run.PipeRings(PipeMouth.Fire) == stunSwings + 1, "a stunned monster knocks");
                        if (findStage == 4 && !local.MonsterStopped) { findStage = 5; float held = (float)(Time.realtimeSinceStartupAsDouble - findMark); Require(Mathf.Abs(held - findStood.x - 3) < 0.1f, "an injury and the gun stop it for " + held + " s"); }
                        // 3 s of the gun, and after half a second 1 s and 2 s of something else: still 3 s.
                        if (Once(5, 5)) { local.StunOnServer(3); findMark = Time.realtimeSinceStartupAsDouble; }
                        if (Once(6, 5.5f)) { local.StopMonsterOnServer(2); Require(local.Stunned && local.MonsterStopped, "a shorter stop ends the longer one"); }
                        if (findStage == 7 && !local.MonsterStopped) { findStage = 8; float held = (float)(Time.realtimeSinceStartupAsDouble - findMark); Require(Mathf.Abs(held - 3) < 0.1f, "the gun and a shorter stop hold it for " + held + " s"); Knock(); }
                    }
                    if (t < 8.8f) return false;
                    Require(slot != 0 || findStage == 8 && Run.PipeRings(PipeMouth.Fire) == stunSwings + 2, "both stops ended: " + findStage + ", " + Run.PipeRings(PipeMouth.Fire));
                    return true;
                }
                case "stun-cannot":
                {
                    // What does not fire: a cursed hand, a press that E takes back, hands at a gate, a hit in the moment of the shot, and shots that a changed client sends
                    // without a raised gun. The gun is still there each time.
                    var opening = set.Opening(TestGate); float near = FreeSide(opening, 0);
                    if (first && slot == 0) { Patient(Worker, InRow(23.4f), false, Gun); Put(0, InRow(20), "the monster's place"); Put(Searcher, InRow(38), "client 1's place"); PutHomeNow(Carrier); }
                    if (Once(0, 0.6f) && slot == 0) Player(Worker).CurseOnServer(Run.NetworkManager.ServerTime.Time + 1.4);
                    if (slot == Worker)
                    {
                        AimAtBody(0);
                        if (Down(1.1f, 1.5f)) { local.HoldTestUse(); Require(!local.TestGunUp, "a cursed hand raises the gun"); if (t > 1.2f) Require(local.TestFindLine == "Your hand is cursed.", "a cursed hand reads: " + local.TestFindLine); }
                        // E takes the gun down. The button is still held and then let go: nothing more happens.
                        if (Down(2.4f, 3.6f)) { local.HoldTestUse(); if (Once(1, 2.9f)) { Require(local.TestGunUp, "the gun is up before E"); local.LowerTestGun(); } if (t > 3.1f) Require(!local.TestGunUp && local.TestFindLine == null, "E does not lower the gun"); }
                        // A changed client shoots without a raised gun, with numbers that are none, and with the gun of nobody.
                        if (Once(2, 4.1f))
                        {
                            LookAt(local.PhysicalEye, monster.transform.position + Vector3.up * 1.2f, out float yaw, out float pitch); var who = new[] { ids[0] }; var where = new[] { monster.transform.position };
                            local.SendTestShot(yaw, pitch, local.PhysicalEye, who, where); local.SendTestShot(float.NaN, pitch, local.PhysicalEye, who, where); local.SendTestShot(yaw, 90, local.PhysicalEye, who, where);
                            local.SendTestShot(yaw, pitch, Vector3.positiveInfinity, who, where); local.SendTestShot(yaw, pitch, local.PhysicalEye, who, new Vector3[0]); local.SendTestShot(yaw, pitch, local.PhysicalEye, new ulong[40], new Vector3[40]);
                        }
                        // The button goes up in the moment in which the monster's hit comes.
                        if (t > 4.8f && t < 6.4f && !findSeen) { local.HoldTestUse(); if (local.TestGunUp) findMost = t; if (LifeOf(Worker) == SurvivorCondition.Injured) { findSeen = true; local.ReleaseTestUse(); } }
                    }
                    if (slot == 0 && findStage == 1 && t > 5.6f) { findStage = 2; Require(UseOf(Worker).Kind == FindKind.StunGun, "the gun is up before the hit: " + UseOf(Worker).Kind); Require(Player(Worker).ReceiveHitOnServer(true), "a hit on client 2"); }
                    if (Down(1.3f, 1.6f) || Down(3.3f, 3.9f) || Down(6.4f, 7)) Require(UseOf(Worker).Kind == FindKind.None && Has(Worker, Gun), "the gun is at the belt at " + t + ": " + UseOf(Worker).Kind + ", " + board[Gun].State);
                    // Hands that pull a gate up raise no gun.
                    if (slot == 0 && findStage == 2 && t > 7) { findStage = 3; Player(Worker).ResetForRunOnServer(GatePlace(opening, 0, near * 0.9f)); }
                    if (slot == Worker && t > 7)
                    {
                        findFace = opening.center;
                        if (Down(7.8f, 9.4f)) local.HoldTestGate(TestGate);
                        if (Down(8.6f, 9)) { local.HoldTestUse(); Require(!local.TestGunUp && local.TestGateHold.Gate == TestGate, "hands at a gate raise the gun: " + local.TestGateHold.Gate); findHandSeen = true; }
                    }
                    Require(!monster.Stunned && Shots == 0, "something fired at " + t);
                    if (t < 10.6f) return false;
                    Require(Has(Worker, Gun) && (slot != Worker || findSeen && findHandSeen && findStage == 3 && findMost > 5), "the gun is still there: " + board[Gun].State + ", " + findSeen + ", " + findHandSeen + ", " + findStage);
                    RequireFinds("a gun that did not fire"); RequireFindSounds("no shot");
                    return true;
                }
                case "stun-down":
                {
                    // The monster hits client 2, who holds the gun up. The gun goes down on every screen, the own one too, and says so; the button that is still down
                    // and its release do nothing. The next press works. Then no packet of client 2 comes for half a second: the same.
                    if (first && slot == 0) { Patient(Worker, InRow(20), false, Gun); Put(0, InRow(18.6f), "the monster's place"); Put(Searcher, InRow(38), "client 1's place"); PutHomeNow(Carrier); }
                    if (Once(0, 1.8f) && slot == 0) { Require(UseOf(Worker).Kind == FindKind.StunGun, "the gun is up before the hit"); local.SendTestRawAttack(90, 0, Run.Stamp); }
                    if (t < 6) findSeen |= Shots == 1 && board[Gun].State == FindState.Gone && stunBegan > 0;      // the host has it back at the belt a moment later
                    if (Once(1, 5.5f) && slot == 0) Run.GiveTestFind(ids[Worker], Gun);
                    if (Once(2, 6)) Require(findSeen, "the press after a hit fires: " + Shots + ", " + board[Gun].State);
                    if (slot == Worker)
                    {
                        AimAtBody(0);
                        if (Down(1, 3.4f) || Down(4, 4.5f) || Down(6.2f, 8) || Down(9, 9.5f)) local.HoldTestUse(); else local.ReleaseTestUse();
                        if (Down(1.4f, 1.7f) || Down(6.5f, 6.8f)) Require(local.TestGunUp, "the gun is up");
                        if (Once(3, 6.8f)) local.SuspendTestInputSending = true;
                        if (Once(4, 7.3f)) local.SuspendTestInputSending = false;
                        bool late = Simulated;
                        if (Down(late ? 2.6f : 2.2f, 3.4f) || Down(late ? 7.8f : 7.6f, 8)) { findPress++; Require(!local.TestGunUp && local.FindInUse.Kind == FindKind.None && local.TestFindLine == DownLine, "the own screen keeps the gun up: " + local.TestGunUp + ", " + local.TestFindLine); }
                    }
                    if (Down(2.8f, 3.9f)) Require(LifeOf(Worker) == SurvivorCondition.Injured && UseOf(Worker).Kind == FindKind.None && Has(Worker, Gun) && Shots == 0, "a hit takes the gun down: " + LifeOf(Worker) + ", " + UseOf(Worker).Kind + ", " + Shots);
                    if (Down(8, 8.4f)) Require(UseOf(Worker).Kind == FindKind.None && Has(Worker, Gun) && Shots == 1, "a gap takes the gun down: " + UseOf(Worker).Kind + ", " + Shots);
                    if (t < 10.6f) return false;
                    Require(Shots == 2 && board[Gun].State == FindState.Gone && (slot != Worker || findPress > 10), "the press after a gap fires: " + Shots + ", " + board[Gun].State);
                    RequireFinds("an empty gun");
                    return true;
                }
                case "stun-raw":
                {
                    // Client 2 is a changed client. From 6.5 m away it names an eye 3 m before the monster, and then a monster 3 m before its own eye: both miss.
                    // Then it fires in every frame from the first packet of a raised gun on: the host lets the shot go when the gun is up, and not before.
                    int part = Mathf.Min((int)(t / 2.6f), 2); float at = t - part * 2.6f;
                    if (slot == 0 && findPress == part)
                    {
                        findPress++;
                        if (part == 0) { Put(Searcher, InRow(38), "client 1's place"); PutHomeNow(Carrier); Put(0, InRow(20), "the monster's place"); }
                        Patient(Worker, InRow(part < 2 ? 26.5f : 23.2f), false, Gun);
                    }
                    if (slot == Worker)
                    {
                        AimAtBody(0);
                        Vector3 body = monster.transform.position, eye = local.PhysicalEye, way = Vector3.right * 3.5f; var who = new[] { ids[0] };
                        if (at > 1 && at < 2 && Has(Worker, Gun)) local.HoldTestRawUse();
                        if (part < 2 ? at > 1.6f && findStage == part : at > 1 && at < 2 && Has(Worker, Gun))
                        {
                            findStage = part + 1;
                            LookAt(eye, body + Vector3.up * 1.2f + (part == 2 ? Vector3.forward * 0.5f : Vector3.zero), out float yaw, out float pitch);        // the last one passes beside the body
                            local.SendTestShot(yaw, pitch, part == 0 ? eye - way : eye, who, new[] { part == 1 ? body + way : body });
                        }
                    }
                    if (part < 2) Require(!monster.Stunned, "a changed client hits from 6.5 m in part " + part);
                    if (part < 2 && Down(part * 2.6f + 2.2f, part * 2.6f + 2.6f)) Require(Shots == part + 1 && board[Gun].State == FindState.Gone, "part " + part + " fired: " + Shots + ", " + board[Gun].State);
                    if (part == 2 && monster.Stunned) findSeen = true;
                    if (t < 7.8f) return false;
                    Require(findSeen && Shots == 3 && board[Gun].State == FindState.Gone, "a shot a hand beside the body hits: " + findSeen + ", " + Shots);
                    if (slot == 0) Require(Player(Worker).TestShotRaised > 0.099f && Player(Worker).TestShotRaised < 0.3f, "the host lets a gun fire that was up for " + Player(Worker).TestShotRaised + " s");
                    return true;
                }
                case "stun-lag":
                {
                    // The monster runs past at full speed, and client 2 walks the other way and aims at its picture: the bolt hits, although the monster is
                    // somewhere else by then. In the second and the third run client 2 aims 1.2 m before and behind the picture: it misses.
                    float at = t % 5; int run = (int)(t / 5);
                    if (slot == 0 && run < 3 && findPress == run)
                    {
                        findPress++;
                        if (run == 0) { Put(Searcher, InRow(39), "client 1's place"); PutHomeNow(Carrier); }
                        Patient(Worker, new Vector3(27, 0.1f, 73.1f), false, Gun); Put(0, new Vector3(13, 0.1f, 74.9f), "the monster's start");
                    }
                    if (slot == 0 && at > 1 && at < 3.6f) findAxes.y = 1;        // to the east
                    if (slot == Worker && run < 3)
                    {
                        var seen = monster.transform.position; float ahead = seen.x - local.transform.position.x;
                        if (at > 1.7f && at < 3.6f) findAxes = StrafeWest(findYaw = Yaw(run));
                        if (at > 1 && at < 3.6f && findStage == run) { local.HoldTestUse(); if (at > 1.7f && ahead > -0.5f) { findStage++; local.ReleaseTestUse(); } }
                        float Yaw(int which) { AimAtBody(0, which == 0 ? 0 : which == 1 ? 1.2f : -1.2f); LookAt(local.PhysicalEye, findFace.Value, out float yaw, out _); return yaw; }
                        if (at > 3.8f && at < 4.4f) Require(local.TestFindLine == (run == 0 ? HitLine : MissedLine) || findStage <= run, "run " + run + " reads: " + local.TestFindLine);
                    }
                    if (at > 4.2f && at < 4.8f && run < 3)
                    {
                        Require(Shots == run + 1 && board[Gun].State == FindState.Gone, "one shot in each run: " + Shots + ", " + board[Gun].State);
                        Require(monster.Stunned == (run == 0), "run " + run + ": the monster is " + (monster.Stunned ? "" : "not ") + "stunned");
                        if (slot == 0 && findStage == run) { findStage++; Debug.Log("[BPVP-NEW-FLOOR-FINDS] run " + run + ": the monster was " + Run.TestLastLag.ToString("0.00") + " m further than in the shooter's picture, bolt " + Run.TestLastBolt); if (run == 0) findMost = Run.TestLastLag; }
                    }
                    if (t < 15) return false;
                    Require(slot != 0 && slot != Worker || findStage == 3, "three runs: " + findStage);
                    if (slot == 0) Require(findMost > (Simulated ? 0.8f : 0.2f), "the shooter's picture was only " + findMost + " m behind");
                    return true;
                }
                case "stun-set":
                    // Client 3 leaves and comes back while the gun still holds the monster. The host makes it hold for longer.
                    if (first && slot == 0) { Put(0, InRow(20), "the monster's place"); PutHomeNow(Worker); PutHomeNow(Searcher); PutHomeNow(Carrier); }
                    if (Once(0, 0.6f) && slot == 0) local.StunOnServer(300);
                    return t > 1.2f && monster.Stunned;
                case "stun-return":
                    // It sees the monster in sparks, and neither a shot nor the sound of one. A new place ends it for everybody.
                    if (Down(1, 2.4f)) { Require(monster.Stunned && (slot == 0 || view.SparksShown > 0) && !view.BoltShown, "the monster is still stunned: " + monster.Stunned + ", " + view.SparksShown); findSeen = true; }
                    if (Once(0, 2.5f) && slot == 0) PutHomeNow(0);
                    if (t < 3.6f) return false;
                    Require(findSeen && !monster.Stunned && view.SparksShown == 0 && (slot != Carrier || Run.TestShotsShown == 0 && Run.FindSounds(FindSound.Shot) == 0), "a new place ends it: " + monster.Stunned + ", " + view.SparksShown + ", " + Run.TestShotsShown);
                    RequireFindSounds("a stunned monster after a return");
                    return true;
                case "stun-client-monster":
                {
                    // Another round, in which a client is the monster and the host a survivor. The host shoots it; its own computer clicks all the time, and the first
                    // click after the three seconds strikes.
                    int who = Array.IndexOf(ids, monster.OwnerClientId);
                    Require(who > 0, "a client is the monster: " + who);
                    if (first && slot == 0) { Patient(0, InRow(20), false, Gun); Put(who, InRow(23.4f), "the monster's place"); }
                    if (slot == 0) { AimAtBody(who); if (Down(1.2f, 1.7f)) local.HoldTestUse(); }
                    if (slot == who)
                    {
                        findYaw = 90;
                        if (stunBegan > 0 && (stunEnded < 0 || t < stunEnded + 0.6f))
                        {
                            if (stunSwings < 0) stunSwings = local.AttackFeedbackCount;
                            findAxes.y = 1; local.SendTestAttack(90);
                            if (stunNow) Require(local.AttackFeedbackCount == stunSwings && local.TestStunnedLine != null && Flat(local.transform.position, stunStood, 0.2f), "the stunned client strikes or walks: " + (local.transform.position - stunStood));
                        }
                        if (stunEnded > 0 && Once(0, (float)stunEnded + 0.6f)) Require(local.AttackFeedbackCount == stunSwings + 1 && !Flat(local.transform.position, stunStood, 0.5f), "the client strikes and walks at once after it: " + (local.AttackFeedbackCount - stunSwings));
                    }
                    if (t < 6.6f) return false;
                    Require(stunBegan > 0 && stunEnded - stunBegan < 3.15 && stunEnded - stunBegan > (Simulated ? 2.5 : 2.85) && Shots == 1 && board[Gun].State == FindState.Gone && (slot != who || findStage == 1), "the host stuns the client: " + stunBegan + " to " + stunEnded + ", " + Shots);
                    RequireFinds("the host's empty gun");
                    return true;
                }
                default:
                    Require(false, "unknown step of the stun gun " + command);
                    return false;
            }
        }

        // To the west along Cell Row, whatever way the view goes.
        private static Vector2 StrafeWest(float yaw) { var way = Quaternion.Euler(0, -yaw, 0) * Vector3.left; return new Vector2(way.x, way.z); }
#endif
    }
}
