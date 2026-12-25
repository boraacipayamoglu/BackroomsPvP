using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The small gates step of the new floor plan, inside the new floor's round test (Scripts/NewFloorRoundFixtureCommands.txt):
    // the unlocked gates in a four-player round. The host is the monster, client 1 stands behind the bars, client 2 lifts.
    // Gate 0 is the test gate. Nothing reaches through closed bars and the monster cannot swing while it lifts (decision 131).
    // The locked gates have a test of their own (NewFloorKeysProbe.cs); here they stay locked.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int TestGate = 0, Lifter = 2;
        private float gateSeen, gateDipSeen;
        private double gateMark, gateDone;
        private int gateFeedback, gatePhase;
        private bool gatePulled;
        private Vector3 gateFrom;
        // What the steps of this round have done to the gates, on every computer: the one that stands open, whose locks are off
        // (a bit for each), the one that is broken, and how often each was punched.
        private int openGate = -1, brokenGate = -1;
        private uint locksOff;
        private readonly int[] gatePunched = new int[GateRules.MaxGates];
        private void ForgetGates() { openGate = brokenGate = -1; locksOff = 0; Array.Clear(gatePunched, 0, gatePunched.Length); }

        private void RequireGates(JourneyFloorLayout floor, int open) { openGate = open; RequireGates(floor); }

        // Every gate of the shown floor stands as the steps left it: openGate open and fully up, every other closed and down, with
        // the bars and what stops bodies and rays at the same place on this computer, locks that hang or lie on the floor, and
        // bars that are bent as often as they were punched.
        private void RequireGates(JourneyFloorLayout floor)
        {
            var set = Run.GateSet; var view = Run.TestGateView;
            Require(set != null && set == floor.Gates && set.Count == 26 && view != null, "the new floor has its 26 gates: " + (set != null ? set.Count.ToString() : "no set"));
            for (int g = 0; g < set.Count; g++)
            {
                string name = "gate " + g + " (" + set.Gates[g].Name + ")";
                bool up = g == openGate, broken = g == brokenGate, lockable = g >= 20, locked = lockable && (locksOff & 1u << g) == 0;
                Require(Run.GateOpen(g) == up && Run.GateLift(g) == (up ? 1 : 0), name + (up ? " stands open: " : " stands closed: ") + Run.GateLift(g));
                Require(Mathf.Abs(set.BarsLift(g) - (up ? 1 : 0)) < 0.01f && Mathf.Abs(set.StopsLift(g) - (up ? 1 : 0)) < 0.01f,
                    name + " shows its bars " + (up ? "up: " : "down: ") + set.BarsLift(g) + ", stops " + set.StopsLift(g));
                Require(set.Gates[g].Locked == lockable && Run.Gates.Locked(g) == locked && Run.Gates.Broken(g) == broken && Run.Gates.Bend(g) == gatePunched[g] && Run.Gates.Turned(g) == 0,
                    name + " is locked " + Run.Gates.Locked(g) + ", broken " + Run.Gates.Broken(g) + ", bent " + Run.Gates.Bend(g) + ", its key turned " + Run.Gates.Turned(g));
                // A ray across the opening meets this gate's own box, on this computer, unless the gate is open or broken.
                var opening = set.Opening(g); var across = (opening.size.x > opening.size.z ? Vector3.forward : Vector3.right) * 0.45f;
                bool stops = Physics.Linecast(opening.center + across, opening.center - across, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    hit.collider.transform.IsChildOf(set.Gates[g].Stops);
                Require(stops == !(up || broken), name + (stops ? " stops a ray" : " lets a ray through"));
                if (!lockable) continue;
                Require(set.Gates[g].Bars.GetComponent<Renderer>().enabled == (gatePunched[g] == 0 && !broken) && set.Gates[g].Bent.gameObject.activeSelf == broken, name + " shows the wrong bars");
                for (int k = 0; k < GateRules.Punches; k++) Require(set.Gates[g].Bends[k].gameObject.activeSelf == (!broken && gatePunched[g] == k + 1), name + " shows bars bent " + (k + 1) + " times");
                foreach (bool front in new[] { true, false })
                {
                    var box = view.BoxAt(g, front) - set.LockAt(g);
                    Require(locked ? box.magnitude < 0.07f : view.BoxAt(g, front).y < 0.12f && new Vector2(box.x, box.z).magnitude < 0.25f,
                        name + (locked ? " has no lock box: " : " still has its lock box: ") + view.BoxAt(g, front));
                }
            }
        }

        // The places at the test gate: `side` metres across (plus is the side the survivors start on), `along` metres along.
        private static Vector3 GatePlace(Bounds opening, float along, float side)
        {
            bool alongX = opening.size.x > opening.size.z;
            return new Vector3(opening.center.x, 0.1f, opening.center.z) + (alongX ? Vector3.right : Vector3.forward) * along +
                (alongX ? Vector3.forward : Vector3.right) * side;
        }
        // The yaw that looks across the opening toward the plus side.
        private static float GateYaw(Bounds opening) => opening.size.x > opening.size.z ? 0 : 90;
        private static float Across(Bounds opening, Vector3 p) => opening.size.x > opening.size.z ? p.z - opening.center.z : p.x - opening.center.x;
        private static float Along(Bounds opening, Vector3 p) => opening.size.x > opening.size.z ? p.x - opening.center.x : p.z - opening.center.z;

        // What the monster's hit meets on its way to the survivor behind the gate, on this computer: the bars' box, or nothing.
        private bool BarsInTheWay()
        {
            var eye = Player(monsterSlot).PhysicalEye; var other = Player(targetSlot).PhysicalEye;
            return Physics.Raycast(eye, (other - eye).normalized, out var hit, Vector3.Distance(eye, other), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.name == "Blocker";
        }

        private bool StepNewFloorGates()
        {
            if (!command.StartsWith("gate-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            var floor = session.Rooms.NewFloorLayout;
            Require(floor != null, "the scene has the new Floor 1");
            if (command == "gate-check-closed")
            {
                // A new round starts with every gate closed, on every computer.
                if (Elapsed < 0.5) return true;
                Require(Run.PvpRunning && session.Rooms.ShownLayout == floor, "the new floor shows");
                RequireGates(floor, -1);
                for (int i = 0; i < 4; i++) if (slot == 0 && Player(i) != null) Require(Player(i).HoldingGate < 0, "player " + i + " holds no gate");
                Ack();
                return true;
            }
            var set = Run.GateSet;
            Require(set != null && set.Count > TestGate, "the new floor has a gate set");
            var opening = set.Opening(TestGate);
            float toPlus = GateYaw(opening), toMinus = toPlus + 180;
            var monster = Player(monsterSlot); var victim = Player(targetSlot); var lifter = Player(Lifter);
            // The monster stands on the minus side and looks at the survivors on the plus side.
            float facing = slot == monsterSlot ? toPlus : toMinus;
            Vector2 axes = Vector2.zero;
            switch (command)
            {
                case "gate-place":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        var places = new[] { GatePlace(opening, -0.7f, -0.9f), GatePlace(opening, -0.7f, 0.9f), GatePlace(opening, 0.7f, 0.9f) };
                        foreach (var place in places) RequireStand(place, "the place at the test gate " + place);
                        monster.ResetForRunOnServer(places[0]); victim.ResetForRunOnServer(places[1]); lifter.ResetForRunOnServer(places[2]);
                    }
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (Elapsed < 0.8) return true;
                    Require(Vector3.Distance(monster.transform.position, GatePlace(opening, -0.7f, -0.9f)) < 0.3f &&
                        Vector3.Distance(victim.transform.position, GatePlace(opening, -0.7f, 0.9f)) < 0.3f &&
                        Vector3.Distance(lifter.transform.position, GatePlace(opening, 0.7f, 0.9f)) < 0.3f, "the three stand at the test gate");
                    Require(Vector3.Distance(monster.PhysicalEye, victim.PhysicalEye) < monster.AttackReach, "the survivor stands within the monster's reach");
                    break;
                case "gate-hit-through":
                    // Decision 131: the monster's hit stops at closed bars. Every computer has the bars' box in the way.
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (!acted)
                    {
                        if (Elapsed < 0.4) return true;
                        acted = true; gateFeedback = monster.AttackFeedbackCount;
                        Require(BarsInTheWay(), "closed bars stand between the monster and the survivor on this computer");
                        if (slot == monsterSlot) Require(local.SendTestAttack(toPlus), "the monster swings at the survivor behind the bars");
                    }
                    if (Elapsed < 1.2) return true;
                    if (slot == monsterSlot)
                        Require(local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.Miss,
                            "the monster's hit goes through closed bars: " + local.LastAttackResult + ", feedback " + gateFeedback + "->" + local.AttackFeedbackCount);
                    Require(victim.Life.Condition == SurvivorCondition.Healthy, "the survivor behind closed bars is hurt: " + victim.Life.Condition);
                    break;
                case "gate-walk-closed":
                    // A survivor walks at the closed gate and stays on their side.
                    if (slot == Lifter) axes = Elapsed > 0.2 && Elapsed < 1.2 ? Vector2.up : Vector2.zero;
                    local.SubmitTestInput(axes, facing);
                    if (Elapsed < 1.6) return true;
                    Require(Across(opening, lifter.transform.position) > 0.2f, "a survivor walks through the closed gate: " + lifter.transform.position);
                    Require(Run.GateLift(TestGate) == 0, "walking at a gate moves it");
                    break;
                case "gate-lift-early":
                {
                    // Held for about a second and let go: the gate comes part way up, the lifter's eye goes down, and the gate falls shut.
                    if (!acted) { acted = true; gateSeen = 0; gateDipSeen = 0; }
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (slot == Lifter && Elapsed > 0.3 && Elapsed < 1.2) local.HoldTestGate(TestGate);
                    gateSeen = Mathf.Max(gateSeen, Run.GateLift(TestGate));
                    Require(!Run.GateOpen(TestGate), "a gate let go before the latch is open");
                    if (slot == Lifter) gateDipSeen = Mathf.Min(gateDipSeen, local.TestGateHold.Dip);
                    if (Elapsed < 3.2) return true;
                    Require(gateSeen > 0.1f && gateSeen < 0.95f, "the gate comes part way up in about a second: " + gateSeen);
                    if (slot == Lifter) Require(gateDipSeen < -0.5f && Mathf.Abs(local.TestGateHold.Dip) < 0.01f && local.TestGateHold.Gate < 0,
                        "the lifter's eye goes down to the lower bar and comes back: lowest " + gateDipSeen + ", now " + local.TestGateHold.Dip);
                    if (slot == 0) Require(lifter.HoldingGate < 0, "the lifter still holds the gate");
                    RequireGates(floor, -1);
                    Require(Across(opening, lifter.transform.position) > 0.2f, "the lifter passed a gate that was never up");
                    break;
                }
                case "gate-lift":
                {
                    // Held to the latch: open after 1.5 s. E held on after that starts nothing.
                    if (!acted) { acted = true; gateMark = gateDone = -1; }
                    local.SubmitTestInput(Vector2.zero, facing);
                    double now = Time.realtimeSinceStartupAsDouble;
                    // After the latch E stays down for 0.9 s; in the middle of it the lifter looks away and back.
                    if (slot == Lifter && Elapsed > 0.3 && (gateDone < 0 || now - gateDone < 0.9))
                        local.HoldTestGate(gateDone > 0 && now - gateDone > 0.2 && now - gateDone < 0.4 ? -1 : TestGate);
                    if (slot == 0 && gateMark < 0 && lifter.HoldingGate == TestGate) gateMark = now;
                    if (gateDone < 0)
                    {
                        if (!Run.GateOpen(TestGate)) return true;
                        gateDone = now;
                        if (slot == 0) Require(gateMark > 0 && now - gateMark > 1.3 && now - gateMark < 1.8, "a survivor latches a gate in 1.5 s: " + (now - gateMark));
                    }
                    Require(Run.GateOpen(TestGate), "a latched gate comes down while E is still held");
                    if (slot == 0 && now - gateDone > 0.1) Require(lifter.HoldingGate < 0, "E held on after the latch takes the gate again");
                    if (now - gateDone < 2.0) return true;
                    RequireGates(floor, TestGate);
                    Require(!BarsInTheWay(), "the open gate still has its bars in the way on this computer");
                    break;
                }
                case "gate-walk-open":
                    // The lifter walks through the open gate.
                    if (slot == Lifter) axes = Elapsed > 0.2 && Elapsed < 0.8 ? Vector2.up : Vector2.zero;
                    local.SubmitTestInput(axes, facing);
                    if (Elapsed < 1.3) return true;
                    Require(Across(opening, lifter.transform.position) < -0.5f, "a survivor walks through the open gate: " + lifter.transform.position);
                    break;
                case "gate-monster-tug":
                    // The monster cannot pull a gate down.
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (slot == monsterSlot && Elapsed > 0.2 && Elapsed < 1.0) local.HoldTestGate(TestGate);
                    Require(Run.GateOpen(TestGate) && Run.GateLift(TestGate) == 1, "the monster pulls an open gate down");
                    if (slot == 0) Require(monster.HoldingGate < 0, "the monster takes hold of an open gate");
                    if (Elapsed < 1.3) return true;
                    break;
                case "gate-hit-open":
                    // The control for gate-hit-through: from the same places the same swing lands when the gate is open.
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (!acted)
                    {
                        if (Elapsed < 0.4) return true;
                        acted = true; gateFeedback = monster.AttackFeedbackCount;
                        Require(Run.GateOpen(TestGate) && !BarsInTheWay(), "the gate is open and no bars stand in the way on this computer");
                        if (slot == monsterSlot) Require(local.SendTestAttack(toPlus), "the monster swings at the survivor through the open gate");
                    }
                    if (Elapsed < 1.2) return true;
                    if (slot == monsterSlot)
                        Require(local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.HitSeen,
                            "the monster's hit lands through the open gate: " + local.LastAttackResult);
                    Require(victim.Life.Condition == SurvivorCondition.Injured, "the survivor behind the open gate is injured: " + victim.Life.Condition);
                    break;
                case "gate-hit-under":
                {
                    // Decision 131: under a half-lifted gate the gap is open, and players see through the bars. A survivor
                    // lifts; the monster swings down under the bars at a survivor who stands close behind them and looks at
                    // it. The hit is a seen one: an injury, not a capture. The lifter lets go and the gate falls shut.
                    // The swing comes while the legs straighten (the lower edge at 0.9 m and rising): from 0.9 m before the
                    // bars it passes under them 47 degrees down and still reaches the survivor's body within the 2 m reach.
                    if (!acted)
                    {
                        acted = true; gatePhase = 0; gateSeen = 0; gateFeedback = monster.AttackFeedbackCount;
                        // 0.4 m forward from the survivor's own place, so no free-place check: it would meet the survivor.
                        if (slot == 0) victim.ResetForRunOnServer(GatePlace(opening, -0.7f, 0.5f));
                    }
                    local.SubmitTestInput(Vector2.zero, facing);
                    float lift = Run.GateLift(TestGate);
                    gateSeen = Mathf.Max(gateSeen, lift);
                    // The lifter lets go at the first sight of the gate 0.3 up; the host hears of it 0.15 s later or more.
                    if (slot == Lifter && Elapsed > 0.8 && gateSeen < 0.3f) local.HoldTestGate(TestGate);
                    Require(!Run.GateOpen(TestGate), "the gate latches before the lifter lets go");
                    if (slot == monsterSlot && gatePhase == 0 && lift >= 0.38f)
                    {
                        gatePhase = 1;
                        Require(victim.Life.Condition == SurvivorCondition.Healthy, "the survivor is healthy before the swing: " + victim.Life.Condition);
                        Require(Mathf.Abs(Across(opening, victim.transform.position) - 0.5f) < 0.15f, "the survivor stands close behind the bars: " + victim.transform.position);
                        Require(BarsInTheWay(), "the half-lifted bars hang between the two eyes at lift " + lift);
                        Require(local.SendTestAttack(toPlus, 47), "the monster swings under the half-lifted gate");
                    }
                    if (Elapsed < 4.0) return true;
                    if (slot == monsterSlot)
                        Require(gatePhase == 1 && local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.HitSeen,
                            "the hit under the half-lifted gate is a seen one: " + local.LastAttackResult + ", highest lift " + gateSeen);
                    Require(victim.Life.Condition == SurvivorCondition.Injured, "the survivor behind the half-lifted gate is injured, not captured: " + victim.Life.Condition);
                    RequireGates(floor, -1);
                    break;
                }
                case "gate-monster-drop":
                {
                    // Decision 132: the monster lifts a gate part of the way and lets go. Its hand stays on the falling gate:
                    // a swing under it and a lunge are refused. When the gate is down it swings again. The survivor close
                    // behind the bars is still the injured one of gate-hit-under: a swing that landed would capture them.
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (!acted) { acted = true; gatePhase = 0; gateSeen = 0; gateMark = -1; gateFeedback = monster.AttackFeedbackCount; }
                    local.SubmitTestInput(Vector2.zero, facing);
                    float lift = Run.GateLift(TestGate);
                    gateSeen = Mathf.Max(gateSeen, lift);
                    Require(!Run.GateOpen(TestGate), "the gate latches before the monster lets go");
                    if (slot == monsterSlot)
                    {
                        if (Elapsed > 0.5 && gateSeen < 0.3f) local.HoldTestGate(TestGate);
                        if (gatePhase == 0 && gateSeen >= 0.3f && lift < gateSeen - 0.02f)
                        {
                            // The gate falls, with its lower edge still over a metre up.
                            gatePhase = 1;
                            Require(lift > 0.4f, "the gate falls from at least 0.4: " + lift);
                            Require(victim.Life.Condition == SurvivorCondition.Injured && Mathf.Abs(Across(opening, victim.transform.position) - 0.5f) < 0.15f,
                                "the injured survivor stands close behind the bars: " + victim.Life.Condition + " " + victim.transform.position);
                            gatePulled = monster.HoldingGate == TestGate && local.TestGateHold.Action == GateAction.Fall;
                            local.SendTestRawAttack(toPlus, 47, Run.Stamp);
                            Require(local.SendTestLunge(Run.Stamp), "the lunge request is sent");
                        }
                        if (gatePhase == 1 && lift == 0) { gatePhase = 2; gateMark = now; }
                        if (gatePhase == 2 && now - gateMark > 0.2)
                        {
                            gatePhase = 3;
                            Require(local.AttackFeedbackCount == gateFeedback, "a swing under a gate the monster let go is refused: " + local.LastAttackResult + ", survivor " + victim.Life.Condition);
                            Require(monster.LungePhaseOnServer == LungePhase.Ready, "a lunge while the gate falls is refused: " + monster.LungePhaseOnServer);
                            Require(gatePulled, "the monster's hand stays on the gate that falls");
                            Require(monster.HoldingGate < 0 && local.TestGateHold.Gate < 0, "the monster's hand is free when the gate is down");
                            local.SendTestRawAttack(toPlus, 0, Run.Stamp);
                        }
                    }
                    if (Elapsed < 4.5) return true;
                    if (slot == monsterSlot) Require(gatePhase == 3 && local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.Miss,
                        "the monster swings again when the gate is down, at closed bars: phase " + gatePhase + ", " + local.LastAttackResult);
                    Require(victim.Life.Condition == SurvivorCondition.Injured, "the survivor behind the falling gate is hit again: " + victim.Life.Condition);
                    RequireGates(floor, -1);
                    break;
                }
                case "gate-rest-on-body":
                    // A survivor stands in the opening. Another tugs the latch free: the gate stays over the body.
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        victim.ResetForRunOnServer(GatePlace(opening, -0.7f, 0));
                        lifter.ResetForRunOnServer(GatePlace(opening, 0.7f, 0.9f));
                    }
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (slot == Lifter && Elapsed > 0.6 && Elapsed < 1.2) local.HoldTestGate(TestGate);
                    if (Elapsed > 1.4) Require(!Run.GateOpen(TestGate) && Run.GateLift(TestGate) > 0.99f, "a freed gate comes down on a body: " + Run.GateLift(TestGate));
                    if (Elapsed < 2.6) return true;
                    Require(Mathf.Abs(Across(opening, victim.transform.position)) < 0.2f, "the survivor stands in the opening");
                    break;
                case "gate-fall":
                {
                    // The survivor steps out: the gate falls shut in less than a second, with its bars in the way again.
                    if (!acted)
                    {
                        acted = true; gateMark = Time.realtimeSinceStartupAsDouble; gateDone = -1;
                        if (slot == 0) victim.ResetForRunOnServer(GatePlace(opening, -0.7f, 0.9f));
                    }
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (gateDone < 0 && Run.GateLift(TestGate) == 0) gateDone = Time.realtimeSinceStartupAsDouble;
                    if (Elapsed < 1.6) return true;
                    Require(gateDone > 0 && gateDone - gateMark < 1.2, "the freed gate falls shut when the opening is free: " + (gateDone - gateMark));
                    RequireGates(floor, -1);
                    Require(BarsInTheWay(), "the fallen gate has its bars in the way on this computer");
                    break;
                }
                case "gate-monster-lift":
                {
                    // The monster lifts with one hand in 1.1 s and moves slowly meanwhile. A swing and a lunge in the middle of the
                    // lift are refused (decision 131); after it has let go, it swings again.
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (!acted) { acted = true; gateMark = gateDone = -1; gatePhase = 0; gateFeedback = monster.AttackFeedbackCount; gateFrom = monster.transform.position; MarkGateSounds(); }
                    bool lifting = Elapsed > 0.3 && gateDone < 0;
                    if (slot == monsterSlot)
                    {
                        if (lifting) local.HoldTestGate(TestGate);
                        // Sideways along the gate for half a second of the lift.
                        axes = lifting && gateMark > 0 && now - gateMark < 0.5 ? Vector2.right : Vector2.zero;
                        if (gatePhase == 0 && gateMark > 0 && now - gateMark > 0.6 && gateDone < 0)
                        {
                            gatePhase = 1;
                            local.SendTestRawAttack(toPlus, 0, Run.Stamp);
                            Require(local.SendTestLunge(Run.Stamp), "the lunge request is sent");
                        }
                    }
                    local.SubmitTestInput(axes, facing);
                    if (gateMark < 0 && (slot == 0 ? monster.HoldingGate == TestGate : Run.GateLift(TestGate) > 0)) gateMark = now;
                    if (gateDone < 0)
                    {
                        if (!Run.GateOpen(TestGate)) return true;
                        gateDone = now;
                        if (slot == 0)
                        {
                            Require(gateMark > 0 && now - gateMark > 0.95 && now - gateMark < 1.4, "the monster latches a gate in 1.1 s: " + (now - gateMark));
                            float moved = Vector3.Distance(gateFrom, monster.transform.position);
                            Require(moved > 0.4f && moved < 1.0f, "the monster moves at the lifting speed for half a second: " + moved + " m");
                            Require(gatePhase == 1 && monster.LungePhaseOnServer == LungePhase.Ready, "a lunge in the middle of the lift is refused: " + monster.LungePhaseOnServer);
                        }
                    }
                    if (now - gateDone < 0.5) return true;
                    if (slot == monsterSlot && gatePhase == 1)
                    {
                        Require(local.AttackFeedbackCount == gateFeedback, "a swing in the middle of the lift is refused: feedback " + gateFeedback + "->" + local.AttackFeedbackCount);
                        // Away from the survivors: the swing itself is what counts.
                        gatePhase = 2; local.SendTestRawAttack(toMinus, 0, Run.Stamp);
                    }
                    if (now - gateDone < 1.2) return true;
                    if (slot == monsterSlot) Require(local.AttackFeedbackCount == gateFeedback + 1, "the monster swings again after it let go: feedback " + local.AttackFeedbackCount);
                    Require(victim.Life.Condition == SurvivorCondition.Injured, "the refused swing or the swing away changed the survivor: " + victim.Life.Condition);
                    RequireGates(floor, TestGate);
                    RequireGateSounds("the monster lifts a gate");      // quietly (decision 136)
                    break;
                }
                case "gate-holder-moved":
                {
                    // A survivor pulls the gate down and lifts it again. In the middle of the lift the host moves them away, as a
                    // capture does: the gate is let go and falls, though E is still held.
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (!acted) { acted = true; gatePhase = 0; gateMark = -1; }
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (gatePhase == 0)
                    {
                        // The tug, then E let go while the gate falls.
                        if (slot == Lifter && Elapsed > 0.3 && Run.GateOpen(TestGate)) local.HoldTestGate(TestGate);
                        if (Run.GateLift(TestGate) > 0) return true;
                        gatePhase = 1; gateMark = now;
                        return true;
                    }
                    if (gatePhase == 1)
                    {
                        if (slot == Lifter && now - gateMark > 0.4) local.HoldTestGate(TestGate);
                        if (Run.GateLift(TestGate) < 0.2f) return true;
                        gatePhase = 2; gateMark = now;
                        if (slot == 0)
                        {
                            Require(lifter.HoldingGate == TestGate, "the lifter holds the gate");
                            Require(floor.TryGetEntry(Run.Lobby, ids[Lifter], out var away), "the lifter's entry");
                            lifter.ResetForRunOnServer(away);
                        }
                        return true;
                    }
                    // E stays held for a second from far away.
                    if (slot == Lifter && now - gateMark < 1.0) local.HoldTestGate(TestGate);
                    if (slot == 0 && now - gateMark > 0.2) Require(lifter.HoldingGate < 0, "a lifter who was moved away keeps the gate");
                    Require(!Run.GateOpen(TestGate), "the gate of a lifter who was moved away latches");
                    if (now - gateMark < 2.0) return true;
                    gatePhase = 3;
                    if (slot == Lifter) Require(local.TestGateHold.Gate < 0 && Mathf.Abs(local.TestGateHold.Dip) < 0.01f, "the moved lifter's hands and eye are free again");
                    RequireGates(floor, -1);
                    break;
                }
                case "gate-leave-open":
                    // The monster lifts the gate once more and leaves it open for the survivor who comes back later.
                    local.SubmitTestInput(Vector2.zero, facing);
                    if (slot == monsterSlot && Elapsed > 0.3 && !Run.GateOpen(TestGate)) local.HoldTestGate(TestGate);
                    if (!Run.GateOpen(TestGate) || Elapsed < 2.0) return true;
                    RequireGates(floor, TestGate);
                    break;
                default: throw new InvalidOperationException("unknown gate command " + command);
            }
            Ack();
            return true;
        }
#endif
    }
}
