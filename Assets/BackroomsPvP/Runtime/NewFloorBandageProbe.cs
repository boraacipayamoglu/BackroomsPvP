using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The bandage (decision 137), in the test of the finds (NewFloorFindsProbe.cs).
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int Roll = 4;      // the first bandage among the finds
        private bool bandageHeldOver;    // client 1 winds on while the next commands run
        private uint bandageEpoch;

        // The host: this survivor stands there, whole or hurt, with a bandage at the belt or without one.
        private void Patient(int player, Vector3 at, bool hurt, int roll = -1)
        {
            var body = Player(player);
            Put(player, at, "the place of client " + player);
            if (body.Life.Condition != SurvivorCondition.Healthy) body.ResetLifeOnServer();
            if (hurt) Require(body.ReceiveHitOnServer(true) && body.Life.Condition == SurvivorCondition.Injured, "client " + player + " is hurt: " + body.Life.Condition);
            if (roll >= 0) Run.GiveTestFind(ids[player], roll);
        }

        private SurvivorCondition LifeOf(int player) => Player(player).Life.Condition;
        private FindInHands UseOf(int player) => Player(player).FindInUse;
        private bool Winds(int player, int arm) => UseOf(player).Kind == FindKind.Bandage && UseOf(player).For == ids[arm];

        private bool StepBandage(bool first)
        {
            var local = Local; var board = Run.Finds; float t = findTime; var gates = Run.GateSet; var opening = gates.Opening(TestGate);
            switch (command)
            {
                case "bandage-swap":
                    // With a full belt and the can in the hand client 2 takes a bandage: the two change places. Then back.
                    if (first && slot == 0) { Belt(Worker, Wood + 2, 0); PutAt(Worker, board[Roll].At, "the bandage"); findFrom = board[Roll].At; }
                    if (first) findFrom = findsBefore[Roll].At;
                    if (slot == Worker) findFace = findFrom + Vector3.up * FindSet.Lift;
                    if (Once(0, 1) && slot == Worker) PressOn(Roll, "Press E to take the bandage.\nThe energy drink stays here");
                    if (Once(1, 2.4f)) { Require(Has(Worker, Roll) && board.Lies(0) && Vector3.Distance(board[0].At, findFrom) < 0.01f, "the can and the bandage change places: " + board[0].State + " " + board[0].At + ", " + board[Roll].State); RequireFinds("a bandage for a can"); }
                    if (Once(2, 3) && slot == Worker) PressOn(0, "Press E to take the energy drink.\nThe bandage stays here");
                    if (!Once(3, 4.4f)) { if (Once(4, 5.2f) && slot == 0) { Run.LayTestFind(Wood + 2, findsBefore[Wood + 2].At); Belt(Worker, 0); } return t > 5.8f; }
                    Require(Has(Worker, 0) && board.Lies(Roll) && Vector3.Distance(board[Roll].At, findFrom) < 0.01f, "and back: " + board[0].State + ", " + board[Roll].State + " " + board[Roll].At);
                    RequireFinds("a can for a bandage"); RequireFindSounds("nothing was used");
                    return false;
                case "bandage-own":
                {
                    // Five seconds around the own arm, at 1.5 m/s with Shift held. The bandage is gone, the captures stay, and the next hit injures again and
                    // stops the monster.
                    var body = Player(Worker);
                    if (first && slot == 0) { PutInRow(37, 39); Patient(Worker, InRow(13), true, Roll); PutHomeNow(0); }
                    if (slot == Worker)
                    {
                        if (t > 1 && t < 7.4f && LifeOf(Worker) == SurvivorCondition.Injured) local.HoldTestUse();
                        if (Down(1.4f, 3.6f)) { findAxes.y = 1; findSprint = true; }
                        if (Winds(Worker, Worker)) findLineSeen |= local.TestFindLine.StartsWith("Winding the bandage around your arm\n", StringComparison.Ordinal);
                    }
                    if (Winds(Worker, Worker))
                    {
                        if (findMark < 0) { findMark = Run.NetworkManager.ServerTime.Time; bandageEpoch = body.Life.Epoch; }
                        findMost = Mathf.Max(findMost, UseOf(Worker).Seconds);
                    }
                    if (Once(0, 2.2f)) { findFrom = body.transform.position; findAtFixed = Time.fixedTimeAsDouble; }
                    if (Once(1, 3.2f))
                    {
                        float speed = Vector3.Distance(body.transform.position, findFrom) / (float)(Time.fixedTimeAsDouble - findAtFixed);
                        Require(Winds(Worker, Worker), "client 2 does not wind: " + UseOf(Worker).Kind);
                        if (slot == 0) Require(speed > 1.4f && speed < 1.6f, "who winds walks at " + speed + " m/s");
                        RequireFinds("a bandage around the own arm");
                    }
                    if (Once(2, 7.4f))
                    {
                        Require(LifeOf(Worker) == SurvivorCondition.Healthy && body.Life.Captures == 0 && body.Life.Epoch == bandageEpoch && board[Roll].State == FindState.Gone, "the bandage heals: " + LifeOf(Worker) + ", " + board[Roll].State);
                        Require(findMost > 4.6f && findMost < 5.3f, "it took " + findMost + " s");
                        RequireFinds("a used bandage");
                        if (slot == Worker) { Require(findLineSeen, "client 2 reads that the bandage goes around the arm"); RequireFindSounds("the own bandage", (FindSound.Wind, 8)); }
                        if (slot == 0) Put(0, body.transform.position + Vector3.right * 1.4f, "the monster before client 2");
                    }
                    if (slot == 0 && t > 7.4f) findYaw = 270;
                    if (Once(3, 8.6f) && slot == 0) { local.SendTestRawAttack(270, 0, Run.Stamp); }
                    if (Once(4, 9) && slot == 0) Require(local.MonsterStopped, "the hit stops the monster");
                    if (t < 9.6f) return false;
                    Require(LifeOf(Worker) == SurvivorCondition.Injured && body.Life.Captures == 0, "the next hit injures again: " + LifeOf(Worker));
                    return true;
                }
                case "bandage-friend":
                {
                    // Client 1 winds at client 2, who holds the test gate low all the time and does not lose it. Two and a half seconds. The one within 6 m
                    // hears it, and both screens say it.
                    float side = FreeSide(opening, 0.4f);
                    if (first && slot == 0)
                    {
                        Patient(Worker, GatePlace(opening, 0.4f, side * 0.8f), true); Patient(Searcher, GatePlace(opening, -0.9f, side * 1.3f), false, Roll + 1);
                        PutHomeNow(0); PutHomeNow(Carrier);
                    }
                    if (slot == Worker)
                    {
                        findFace = GatePlace(opening, 0.4f, 0) + Vector3.up * 0.8f; findCrouch = true;
                        if (t > 0.8f && t < 7.2f) local.HoldTestGate(TestGate);
                        if (Winds(Searcher, Worker) && UseOf(Searcher).Seconds > 0.4f) { findLineSeen = true; Require(local.TestTreatedLine != null && local.TestTreatedLine.Contains("Player " + ids[Searcher]), "client 2 reads who winds: " + (local.TestTreatedLine ?? "nothing")); }
                    }
                    if (slot == Searcher)
                    {
                        findFace = Player(Worker).transform.position + Vector3.up * 1.2f;
                        // The look goes through the gate: the line of the gate does not hide the one about the friend.
                        if (Down(0.9f, 2.4f)) findFace = GatePlace(opening, 0, 0) + Vector3.up * 1.2f;
                        if (Down(2, 2.4f)) Require(local.TestGateLine != null && local.TestHurtLine != null, "the look at a gate and a hurt friend reads: " + (local.TestGateLine ?? "nothing") + ", " + (local.TestHurtLine ?? "nothing"));
                        if (Down(2, 2.4f)) Require(voice.TestTalkLineTop >= LanPlayer.BodyPrompt.y + 40, "the line about the voice covers the one about the friend");
                        if (Once(0, 2.8f)) Require(local.TestHurtLine != null && local.TestHurtLine.StartsWith("Player " + ids[Worker] + " is hurt.", StringComparison.Ordinal), "the look at a hurt friend reads: " + (local.TestHurtLine ?? "nothing") + ", " + (local.TestStoneLine ?? "nothing"));
                        if (t > 3 && t < 6.4f && LifeOf(Worker) == SurvivorCondition.Injured) local.HoldTestUse();
                        if (Winds(Searcher, Worker)) findLineSeen |= local.TestFindLine.StartsWith("Winding the bandage around the arm of Player " + ids[Worker] + "\n", StringComparison.Ordinal);
                    }
                    if (slot == 0 && t > 2.6f && t < 6.9f) Require(Player(Worker).HoldingGate == TestGate && Run.GateLift(TestGate) > 0.5f, "client 2 loses the gate: " + Player(Worker).HoldingGate + ", " + Run.GateLift(TestGate) + " at " + t);
                    if (Winds(Searcher, Worker))
                    {
                        findMost = Mathf.Max(findMost, UseOf(Searcher).Seconds);
                        if (!findSeen && UseOf(Searcher).Seconds > 1.2f) { findSeen = true; RequireFinds("a friend's bandage"); }
                    }
                    if (t < 7) return false;
                    Require(findSeen && findMost > 2.2f && findMost < 2.8f && LifeOf(Worker) == SurvivorCondition.Healthy && board[Roll + 1].State == FindState.Gone, "a friend heals in " + findMost + " s: " + LifeOf(Worker) + ", " + board[Roll + 1].State);
                    Require(findLineSeen || slot == 0 || slot == Carrier, "both screens say it");
                    RequireFinds("a used bandage"); RequireFindSounds("a friend's bandage", (FindSound.Wind, slot == Worker || slot == Searcher ? 4 : 0));
                    return true;
                }
                case "bandage-stop":
                {
                    // Client 1 winds at client 2. A step of client 2 ends it, and the button that is still down starts nothing. The next press starts at 0, and a
                    // step of client 1 ends that one. Then client 1 winds at the own arm and lets go after four seconds. Nothing is used up.
                    if (first && slot == 0) { Patient(Worker, InRow(20), true); Patient(Searcher, InRow(18.4f), false, Roll + 1); Put(Carrier, InRow(37), "client 3's place"); PutHomeNow(0); }
                    if (slot == Worker) { findYaw = 270; if (Down(2.4f, 2.7f)) findAxes.x = 1; }
                    if (slot == Searcher)
                    {
                        if (Down(1, 3.8f) || Down(4.2f, 6)) local.HoldTestUse();
                        if (Down(5.2f, 5.34f)) findAxes.x = 1;        // half a metre: the friend stays before the hands
                        if (t > 6.8f && t < 12 && findMost < 3.8f) local.HoldTestUse();
                    }
                    if (Once(0, 2.2f)) Require(Winds(Searcher, Worker), "client 1 winds: " + UseOf(Searcher).Kind);
                    if (Down(3.3f, 3.6f)) Require(UseOf(Searcher).Kind == FindKind.None, "a step of the friend does not end it");
                    if (Once(1, 4.9f)) Require(Winds(Searcher, Worker) && UseOf(Searcher).Seconds < 1, "a new press starts at 0: " + UseOf(Searcher).Kind + ", " + UseOf(Searcher).Seconds);
                    if (Down(6, 6.2f)) Require(UseOf(Searcher).Kind == FindKind.None, "a step of the one who winds does not end it");
                    if (Once(2, 6.4f) && slot == 0) { Put(Worker, InRow(30), "client 2 goes away"); Require(Player(Searcher).ReceiveHitOnServer(true), "client 1 is hurt"); }
                    if (t > 6.6f && Winds(Searcher, Searcher)) findMost = Mathf.Max(findMost, UseOf(Searcher).Seconds);
                    if (t < 12.4f) return false;
                    Require(findMost > 3.6f && UseOf(Searcher).Kind == FindKind.None && Has(Searcher, Roll + 1) && LifeOf(Searcher) == SurvivorCondition.Injured && LifeOf(Worker) == SurvivorCondition.Injured,
                        "a bandage that was let go after " + findMost + " s is still there: " + board[Roll + 1].State + ", " + LifeOf(Searcher) + ", " + LifeOf(Worker));
                    RequireFinds("a bandage that was let go");
                    return true;
                }
                case "bandage-cannot":
                {
                    // A whole arm and a whole friend need none. A hurt friend too far away, behind the back or behind a closed gate gets none, and neither does the
                    // monster. A cursed hand winds none. Client 1's own computer says why; client 3 is a changed client and asks for all of it.
                    float side = FreeSide(opening, 0);
                    if (first && slot == 0)
                    {
                        Patient(Searcher, InRow(24), false, Roll + 1); Patient(Carrier, InRow(18), false, Roll + 2); Patient(Worker, InRow(19.5f), false); Put(0, InRow(16.4f), "the monster beside client 3");
                    }
                    if (slot == Searcher && Down(1, 1.8f)) { local.HoldTestUse(); findLineSeen |= local.TestFindLine != null && local.TestFindLine.StartsWith("You are not hurt", StringComparison.Ordinal); }
                    if (slot == Carrier)
                    {
                        findYaw = t < 2 || t > 3 ? 90 : 270;
                        if (Down(1, 1.4f)) local.HoldTestRawUse();
                        if (Down(1.6f, 2)) local.HoldTestRawUse(Player(Worker));
                        if (Down(2.4f, 2.8f)) local.HoldTestRawUse(Player(0));
                        if (Down(3.9f, 4.4f) || Down(5.7f, 6.4f) || Down(7.6f, 8.3f) || Down(9.4f, 9.9f)) local.HoldTestRawUse(Player(Worker));
                        if (t > 4.6f && t < 6.6f) findYaw = 270;
                        if (t > 6.6f && t < 8.5f) { findFace = Player(Worker).transform.position + Vector3.up * 1.2f; Require(t < 7.3f || local.TestHurtLine == null, "a hurt friend behind a closed gate reads: " + local.TestHurtLine); }
                    }
                    if (Once(0, 3.2f) && slot == 0) Patient(Worker, InRow(20.9f), true);                                  // 2.9 m away
                    if (Once(1, 4.8f) && slot == 0) Patient(Worker, InRow(19.5f), true);                                   // behind the back
                    if (Once(2, 6.6f) && slot == 0) { Patient(Worker, GatePlace(opening, 0, side * 0.9f), true); Put(Carrier, GatePlace(opening, 0, -side * 0.9f), "the other side of the gate"); }
                    if (Once(3, 8.6f) && slot == 0) { Patient(Worker, InRow(19.5f), true); Put(Carrier, InRow(18), "client 3 beside client 2"); Player(Carrier).CurseOnServer(Run.NetworkManager.ServerTime.Time + 1.8); }
                    for (int player = Searcher; player <= Carrier; player++) Require(UseOf(player).Kind == FindKind.None, "client " + player + " winds a bandage around the arm of " + UseOf(player).For + " at " + t);
                    if (t < 10.8f) return false;
                    Require(Has(Searcher, Roll + 1) && Has(Carrier, Roll + 2) && LifeOf(Worker) == SurvivorCondition.Injured && (slot != Searcher || findLineSeen), "nothing was used up, and client 1 reads why: " + findLineSeen);
                    RequireFinds("bandages that nobody needs"); RequireFindSounds("bandages that nobody needs");
                    return true;
                }
                case "bandage-two":
                    // Clients 1 and 3 wind at client 2 in the same moment: one of them has the arm, and one bandage is used up. Before that, client 2 winds at
                    // the own arm, and nobody else can.
                    if (first && slot == 0)
                    {
                        Patient(Worker, InRow(20), true, Roll); Patient(Searcher, InRow(18.4f), false, Roll + 1); Patient(Carrier, InRow(21.6f), false, Roll + 2); PutHomeNow(0);
                    }
                    if (slot == Carrier) findYaw = 270;
                    if (slot == Worker && Down(0.8f, 2.4f)) local.HoldTestUse();
                    if (slot != 0 && slot != Worker && (Down(1.4f, 2.2f) || t > 3 && t < 6.6f)) local.HoldTestRawUse(Player(Worker));
                    if (Once(0, 2)) Require(Winds(Worker, Worker) && UseOf(Searcher).Kind == FindKind.None && UseOf(Carrier).Kind == FindKind.None, "an arm that is in hands is held twice");
                    if (Once(1, 4.2f)) { Require(Winds(Searcher, Worker) != Winds(Carrier, Worker) && UseOf(Worker).Kind == FindKind.None, "one of the two has the arm: " + UseOf(Searcher).Kind + ", " + UseOf(Carrier).Kind); RequireFinds("two at one arm"); }
                    if (t < 7.4f) return false;
                    Require(LifeOf(Worker) == SurvivorCondition.Healthy && Has(Worker, Roll) && (board[Roll + 1].State == FindState.Gone) != (board[Roll + 2].State == FindState.Gone), "one bandage is used up: " + board[Roll + 1].State + ", " + board[Roll + 2].State);
                    RequireFinds("one of two bandages");
                    return true;
                case "bandage-chase":
                    // The monster hits client 2, and client 1 winds at once. The monster stands for two seconds and is there before the end.
                    if (first && slot == 0) { Patient(Worker, InRow(20), false); Patient(Searcher, InRow(21.5f), false, Roll + 1); Put(Carrier, InRow(37), "client 3's place"); Put(0, InRow(18.6f), "the monster's place"); }
                    if (slot == Worker || slot == Searcher) findYaw = 270;
                    if (Once(0, 1.2f) && slot == 0) local.SendTestRawAttack(90, 0, Run.Stamp);
                    if (slot == Searcher && t < 5 && (local.TestHurtLine != null || Winds(Searcher, Worker))) local.HoldTestUse();        // as soon as the screen says it
                    findSeen |= Winds(Searcher, Worker);
                    if (slot == 0 && t > 2.5f && LifeOf(Worker) == SurvivorCondition.Injured && t > findPress * 0.1f) { findPress = (int)(t / 0.1f) + 1; local.SendTestRawAttack(90, 0, Run.Stamp); }
                    if (t < 5) return false;
                    Require(findSeen && LifeOf(Worker) == SurvivorCondition.Imprisoned && Has(Searcher, Roll + 1) && UseOf(Searcher).Kind == FindKind.None, "the monster is there before the bandage: " + findSeen + ", " + LifeOf(Worker) + ", " + board[Roll + 1].State);
                    RequireFinds("a bandage that came too late");
                    return true;
                case "bandage-hit":
                    // A hit on client 1 who winds stops it. Then a hit on client 2 in the last moment: caught with the bandage unused, or healed and hurt again
                    // with the bandage used up, but never both.
                    if (first && slot == 0) { Patient(Worker, InRow(20), true); Patient(Searcher, InRow(18.4f), false, Roll + 1); Put(Carrier, InRow(37), "client 3's place"); PutHomeNow(0); }
                    if (slot == Worker) findYaw = 270;
                    if (slot == Searcher && (Down(1, 3.4f) || t > 3.8f && t < 7.4f)) local.HoldTestUse();
                    findSeen |= Winds(Searcher, Worker);        // a window can be some tenths of a second behind the host
                    if (t > 4 && UseOf(Searcher).Kind == FindKind.Bandage) { findHandSeen = true; Require(Winds(Searcher, Worker), "client 1, who is hurt too, winds the bandage around the own arm with a hurt friend in view"); }
                    if (Once(0, 2.2f) && slot == 0) { Require(findSeen, "client 1 winds"); Require(Player(Searcher).ReceiveHitOnServer(true), "a hit on client 1"); }
                    if (Down(2.8f, 3.2f)) Require(findSeen && UseOf(Searcher).Kind == FindKind.None && Has(Searcher, Roll + 1) && LifeOf(Searcher) == SurvivorCondition.Injured && LifeOf(Worker) == SurvivorCondition.Injured, "a hit does not stop the bandage: " + UseOf(Searcher).Kind);
                    if (slot == 0 && findPress == 0 && UseOf(Searcher).Seconds > FindRules.FriendBandageSeconds - 0.08f) { findPress = 1; Require(Player(Worker).ReceiveHitOnServer(true), "a hit on client 2"); }
                    if (t < 8.2f) return false;
                    Require(LifeOf(Worker) == SurvivorCondition.Imprisoned && Has(Searcher, Roll + 1) || LifeOf(Worker) != SurvivorCondition.Imprisoned && board[Roll + 1].State == FindState.Gone,
                        "client 2 is " + LifeOf(Worker) + " and the bandage is " + board[Roll + 1].State);
                    Require(findHandSeen && (slot != 0 || findPress == 1), "client 2 was hit in the last moment");
                    RequireFinds("a hit in the last moment");
                    return true;
                case "bandage-over":
                    // Client 1 winds at client 3, who leaves the game in the middle (floor-leave).
                    if (first && slot == 0) { Patient(Carrier, InRow(20), true); Patient(Searcher, InRow(18.4f), false, Roll + 1); PutHomeNow(Worker); PutHomeNow(0); }
                    bandageHeldOver = t > 0.8f;
                    return Winds(Searcher, Carrier) && UseOf(Searcher).Seconds > 0.2f;
                case "bandage-left":
                    bandageHeldOver = false;
                    if (t < 0.8f) return false;
                    Require(UseOf(Searcher).Kind == FindKind.None && Has(Searcher, Roll + 1), "a friend who left ends the bandage: " + UseOf(Searcher).Kind + ", " + board[Roll + 1].State);
                    RequireFinds("a friend who left");
                    return true;
                case "bandage-client-monster":
                {
                    // Another round, in which a client is the monster and the host a survivor. The client hits the host, who winds a bandage around the own arm.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster); var host = Player(0);
                    Require(monster > 0, "a client is the monster: " + monster);
                    if (first && slot == 0) { Patient(0, InRow(20), false, Roll); Put(monster, InRow(18.6f), "the monster's place"); }
                    if (slot == 0) { findYaw = 270; if (t > 2.2f && t < 8.4f && LifeOf(0) == SurvivorCondition.Injured) local.HoldTestUse(); }
                    if (Once(0, 1.2f) && slot == monster) local.SendTestRawAttack(90, 0, Run.Stamp);
                    if (Once(1, 2)) { Require(LifeOf(0) == SurvivorCondition.Injured, "the client hurts the host: " + LifeOf(0)); if (slot == 0) Put(monster, InRow(36), "the monster goes away"); }
                    if (Once(2, 4)) { Require(Winds(0, 0), "the host winds a bandage"); RequireFinds("the host's bandage"); }
                    if (t < 8.6f) return false;
                    Require(LifeOf(0) == SurvivorCondition.Healthy && board[Roll].State == FindState.Gone, "the host heals: " + LifeOf(0) + ", " + board[Roll].State);
                    RequireFinds("the host's used bandage");
                    return true;
                }
                default:
                    Require(false, "unknown step of the bandage " + command);
                    return false;
            }
        }
#endif
    }
}
