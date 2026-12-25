using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The jump on the new Floor 1 (Docs/NewFloorMovingBuildPlan.md, part 3; decision 136), in the test of the locked gates
    // (Scripts/NewFloorMovingFixtureCommands.txt). The host is the monster and tries its hits at whoever is in the air or on top of
    // something. Client 2 jumps and climbs, client 1 is the friend, client 3 is caught in the air. Two of the steps run on other
    // rounds (Scripts/LayoutChoiceFixtureCommands.txt).
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        // The jumps and falls of one body, as this computer sees and hears them.
        private int airPhase, airCount, airHeard, airSounds;     // on the ground, in the air or just down; so many times up; what is heard from the take-off on
        private int airLast; private float airOver;              // what was heard until the frame before, and how far the picture is over the floor
        private int airLandings;                                // how many of the sounds were landings when the body went up
        private float airRest, airPeak;                          // the height at which the body last lay still, and how far it is over it since
        private float airTop, airSeconds, airSpeed;              // of the last one: how high, how long, and how fast over the floor
        private double airBegan, airFirst;
        private Vector3 airStart, airWas, airFrom;
        private bool airTucked;
        private uint replayFrom; private int replayPresses;

        private void FollowAir(LanPlayer body)
        {
            var at = body.transform.position; bool air = body.InAir; double now = Time.timeAsDouble, moved = slot == 0 ? Time.fixedTimeAsDouble : now;
            // On a client the picture can rise before the news of the jump comes, and be past the top by then: the height counts from where the body lay still.
            airPeak = Mathf.Max(airPeak, at.y - airRest);
            if (airPhase == 0 && !air && Mathf.Abs(at.y - airWas.y) < 0.0005f && Horizontal(at, airWas) < 1) { airRest = at.y; airPeak = 0; }
            if (airPhase == 0 && air) { airPhase = 1; airCount++; airTop = airPeak; airHeard = body.FootstepsHeard; airLandings = body.TestLandingsSounded; airBegan = now; airStart = airWas; airStart.y = airRest; airFrom = at; airFirst = moved; }
            airOver = RoomTestRun.FloorUnder(at, out var floor) ? at.y - floor.y - BodyRules.Skin : 0;
            if (airPhase > 0 && body.FootstepsHeard > airLast) Require(airOver < 0.6f, "the landing sounds while the picture is " + airOver + " m over the floor");
            airLast = body.FootstepsHeard;
            if (airPhase == 1)
            {
                airTop = Mathf.Max(airTop, at.y - airStart.y);
                // A client's picture comes down a moment late: the landing of before can sound when the body is already off the ground again.
                if (air && body.TestLandingsSounded == airLandings + 1) { airLandings++; airHeard++; }
                if (air) { Require(body.FootstepsHeard == airHeard, "a body in the air makes a step"); if (moved - airFirst > 0.2) airSpeed = Horizontal(at, airFrom) / (float)(moved - airFirst); }
                else if (Mathf.Abs(at.y - airWas.y) < 0.002f && airOver < 0.1f) { airPhase = 2; airSeconds = (float)(now - airBegan); airBegan = now; if (slot == 0) Debug.Log("[BPVP-JUMP] " + command + " " + airCount + ": from " + airStart.ToString("F2") + " to " + at.ToString("F2") + ", " + airTop.ToString("F2") + " m up, " + airSeconds.ToString("F2") + " s"); }
            }
            else if (airPhase == 2 && (air || now - airBegan > 0.15)) { airSounds = body.FootstepsHeard - airHeard; airPhase = 0; }
            airWas = at;
        }

        // With simulated loss the news of a jump or a fall can come to a client in one packet with the news of its end: it never sees that one.
        private bool Missed(int count) => slot != 0 && airCount < count && airPhase == 0 && Simulated;
        private static bool Simulated => Array.IndexOf(Environment.GetCommandLineArgs(), "-lanSim") >= 0;

        // What this computer has seen and heard of the last of so many jumps. heard: the landing is within this computer's hearing.
        private void RequireJump(int count, float high, bool heard, string what)
        {
            if (Missed(count)) return;
            Require(airCount == count && airPhase == 0, what + ": this computer saw " + airCount + " jumps, not " + count + ", and the last one is " + (airPhase == 0 ? "over" : "not over"));
            // The host moves the body. A client's picture is smoothed: it goes 0.8 to 0.9 m up, and on a busy computer now and then only half as high.
            Require(airTop < high + 0.03f && airTop > high * (slot == 0 ? 0.97f : 0.35f), what + ": the body goes " + airTop + " m up, not " + high);
            Require(airSounds == (heard ? 1 : 0), what + ": this computer hears " + airSounds + " sounds of the landing");
        }

        // Host: this player stands on top of something, which is as high there as the test says.
        private void PutOn(int player, float x, float top, float z, string what)
        {
            var feet = new Vector3(x, top + BodyRules.Skin, z);
            Require(Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var hit, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - top) < 0.03f, what + " is not " + top + " m high there: " + hit.point);
            Require(!Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "a body does not fit on " + what);
            Player(player).ResetForRunOnServer(feet);
        }

        // Every computer: this player stands there, on something this high.
        private void RequireOn(int player, Rect place, float top, string what)
        {
            var body = Player(player); var at = body.transform.position;
            Require(!body.InAir && Mathf.Abs(at.y - top - BodyRules.Skin) < 0.04f && at.x > place.xMin - 0.2f && at.x < place.xMax + 0.2f && at.z > place.yMin - 0.2f && at.z < place.yMax + 0.2f,
                "client " + player + " does not stand on " + what + ": " + at + (body.InAir ? ", in the air" : ""));
        }

        // Host: from the floor the monster's hit reaches this survivor as far as on its own level, 2.0 m, and they see it or not. way: from them to the monster.
        private void RequireReach(int player, Vector3 way, bool sees, string what, params float[] distances)
        {
            var from = Player(0).transform.position; var body = Player(player).transform.position;
            foreach (float metres in distances)
            {
                Put(0, new Vector3(body.x, 0.1f, body.z) + way * metres, "the monster " + metres + " m from " + what);
                bool reached = Reaches(player, out bool seen, out _);
                Require(reached == metres < 2, "the monster " + (reached ? "reaches " : "does not reach ") + what + " from " + metres + " m away");
                if (reached) Require(seen == sees, what + (seen ? " sees" : " does not see") + " the hit from " + metres + " m away");
            }
            Player(0).ResetForRunOnServer(from);
        }

        private bool StepNewFloorJump()
        {
            if (!command.StartsWith("jump-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            float t = (float)Elapsed;
            bool first = !acted;
            acted = true;
            if (first)
            {
                bodyStage = 0; bodyAt = 0; bodyMark = -1; bodyMost = 0; bodyLeast = 99; keyMark = keyOpen = -1;
                airPhase = airCount = airSounds = 0; airTop = airSpeed = 0; airTucked = false;
                for (int i = 0; i < 4; i++) bodyHigh[i] = -1;
                MarkGateSounds();
            }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the test: " + stoneError);
            Require(Run.PvpRunning, "a round runs");
            float yaw = 90, pitch = 0; Vector2 axes = Vector2.zero; bool crouch = false, sprint = false, done = false;
            bool Once(int stage, float at) { if (bodyStage != stage || t < at) return false; bodyStage++; bodyAt = t; return true; }
            float since = t - (float)bodyAt;
            var worker = Player(Worker); var searcher = Player(Searcher); var carrier = Player(Carrier); var monster = Player(monsterSlot);
            bool Down(float from, float to) => t >= from && t < to;
            // This player has the feet on the floor all the time.
            void RequireDown(int player, string what)
            {
                var body = Player(player); float high = body.transform.position.y;
                if (bodyHigh[player] < 0) bodyHigh[player] = high;
                Require(!body.InAir && Mathf.Abs(high - bodyHigh[player]) < 0.03f, what + " jumps: " + (high - bodyHigh[player]) + " m");
            }

            if (command == "jump-old")
            {
                // Today's floors have no jump: Space does nothing there.
                Require(Run.GateSet == null, "the floor has no gates");
                if (Down(0.8f, 1.8f)) local.PressTestJump();
                if (t > 0.6f) for (int i = 0; i < 4; i++) RequireDown(i, "player " + i + " on a floor without gates");
                done = t > 2.4f;
                if (local.Life.IsFree && !local.RejoinedSpectator) local.SubmitTestInput(axes, yaw, pitch, sprint, crouch);
                if (done) Ack();
                return true;
            }
            var floor = session.Rooms.NewFloorLayout; var set = Run.GateSet;
            Require(floor != null && set != null && set == floor.Gates, "the new floor shows its gates");
            var opening = set.Opening(TestGate); float toPlus = GateYaw(opening), toMinus = toPlus + 180, lift = Run.GateLift(TestGate);
            var hold = local.TestGateHold; var board = Run.Stones; var keys = Run.GateKeys;
            void Look(Vector3 at) => LookAt(local.PhysicalEye, at, out yaw, out pitch);
            void PutBeside(int player, Vector3 thing, string what) { Require(Beside(thing, out var feet), "a free place beside " + what + " at " + thing); Player(player).ResetForRunOnServer(feet); }
            void OutOfTheWay(int player, float metres) => Put(player, AwayFrom(opening.center, metres, "the test gate"), "a place " + metres + " m from the test gate");

            switch (command)
            {
                case "jump-press":
                    // Client 2 presses Space: the body goes 1.0 m up and is down again after 0.63 s. A second press at the top does nothing. In the
                    // air nobody steps, and the landing sounds like one step, 12 m far. With the crouch key pressed in the air the body tucks up; it
                    // lands crouched, and that is heard 6 m far, also when it stands up at once: the pictures on the other computers land later.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(20), "the near listener"); Put(Carrier, InRow(13), "the listener 11 m away"); Put(0, InRow(36.6f), "the monster 12.6 m away"); }
                    if (slot == Worker)
                    {
                        if (Once(0, 1.2f) || Once(1, 1.5f) || Once(3, 4)) local.PressTestJump();
                        crouch = Down(4.15f, 6.4f) && (airCount < 2 || worker.InAir);
                    }
                    FollowAir(worker);
                    if (worker.InAir && worker.Crouched && worker.transform.position.y - airStart.y > 0.4f) airTucked = true;
                    if (Once(slot == Worker ? 2 : 0, 3.5f))
                    {
                        RequireJump(1, 1, slot == Searcher || slot == Carrier, "two presses");
                        if (slot == 0) Require(airSeconds > 0.55f && airSeconds < 0.75f, "a jump lasts " + airSeconds + " s");
                    }
                    if (Once(slot == Worker ? 4 : 1, 6.4f)) { RequireJump(2, 1, slot == Searcher, "a jump with the crouch key"); Require(airTucked || Simulated && slot != 0, "the body tucks up in the air"); RequireBody(Worker, false, "after a crouched landing"); }
                    if (t < 8) break;
                    RequireBody(Worker, false, "after the jumps"); Require(airCount == 2 || Missed(2), "client 2 jumps on: " + airCount);
                    done = true;
                    break;
                case "jump-run":
                    // Out of a sprint and out of a walk: over the floor the body keeps its speed, 5.5 and 4 m/s. The landing sounds as a step would at
                    // that moment: after the sprint 18 m far, after the walk 12 m.
                    if (first && slot == 0) { Put(Worker, InRow(12.5f), "the start of the run"); Put(Searcher, InRow(23.6f), "a near listener"); Put(Carrier, InRow(24.8f), "a near listener"); Put(0, InRow(35), "the monster's place"); }
                    if (slot == Worker)
                    {
                        if (Down(1, 2.35f)) { axes.y = 1; sprint = true; }      // until just after the landing: no step follows it
                        if (Down(4.5f, 5.85f)) { axes.y = 1; yaw = 270; }
                        if (Once(0, 1.6f) || Once(2, 5.1f)) local.PressTestJump();
                    }
                    FollowAir(worker);
                    if (Once(slot == Worker ? 1 : 0, 3.6f)) { RequireJump(1, 1, slot != Worker, "a jump out of a sprint"); if (slot == 0) Require(Mathf.Abs(airSpeed - 5.5f) < 0.15f, "a sprinting jump goes " + airSpeed + " m/s over the floor"); }
                    if (Once(slot == Worker ? 3 : 1, 7.3f)) { RequireJump(2, 1, slot == Searcher || slot == Carrier, "a jump out of a walk"); if (slot == 0) Require(Mathf.Abs(airSpeed - 4) < 0.12f, "a walking jump goes " + airSpeed + " m/s over the floor"); }
                    done = t > 7.6f;
                    break;
                case "jump-replay":
                    // Client 2 sends its packets by hand. The same press in four packets is one jump, one that comes too late is none, three presses in
                    // one packet are one, and the count goes round from 127 to 0. After a placement the first packet only says how the count stands.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(20), "a place in Cell Row"); Put(Carrier, InRow(17), "a place in Cell Row"); Put(0, InRow(34), "a place in Cell Row"); }
                    if (slot == Worker)
                    {
                        void Send(uint number, int presses) => local.SendTestSequencedInput(unchecked(replayFrom + number), Vector2.zero, 90, 0, Run.Stamp, local.Life.Epoch, body: (byte)(presses & 0x7F));
                        if (Once(0, 1)) { local.SuspendTestInputSending = true; replayFrom = local.ReserveTestInputSequences(10); replayPresses = local.TestJumpPresses; }
                        if (Once(1, 1.2f)) { for (int i = 0; i < 3; i++) Send(1, replayPresses + 1); Send(2, replayPresses + 1); }
                        if (Once(2, 2.7f)) { Send(0, replayPresses + 5); Send(3, replayPresses + 1); }
                        if (Once(3, 4.1f)) Send(4, replayPresses + 4);
                        if (Once(4, 5.6f)) Send(5, 0x7F);
                        if (Once(5, 7.1f)) Send(6, 0);
                        if (Once(6, 9.5f)) Send(7, 0x33);
                        if (Once(7, 10.8f)) { local.TestJumpPresses = 0x33; local.SuspendTestInputSending = false; }
                        if (Once(8, 12)) local.PressTestJump();
                    }
                    if (slot == 0)
                    {
                        FollowAir(worker);
                        var wanted = new[] { (2.5f, 1, "the same press four times"), (3.9f, 1, "a packet that comes too late, and the same press again"), (5.4f, 2, "three presses in one packet"), (6.9f, 3, "the count at 127"), (8.4f, 4, "the count from 127 to 0"),
                            (10.5f, 4, "the first packet after a placement"), (11.8f, 4, "the same count again"), (13.4f, 5, "a press after that") };
                        for (int i = 0; i < wanted.Length; i++)
                            if (Once(i, wanted[i].Item1)) { Require(airCount == wanted[i].Item2, wanted[i].Item3 + ": " + airCount + " jumps in all, not " + wanted[i].Item2); if (i == 4) Put(Worker, InRow(24), "the place in Cell Row again"); }
                    }
                    done = t > 13.6f;
                    break;
                case "jump-cannot":
                {
                    // Space does nothing for the monster, for a crouched survivor, for one with the hands at a gate and for one in the Security seat, and no
                    // press of these is kept for later. Nobody gets the seat in the middle of a jump.
                    const float top = 0.95f;      // client 1 is this high 0.25 s after the press
                    if (first && slot == 0) { Put(Worker, GatePlace(opening, 0, 0.9f), "the place at the test gate"); searcher.ResetForRunOnServer(Run.CctvStationUsePosition); OutOfTheWay(Carrier, 5); OutOfTheWay(0, 7); }
                    if (slot == 0 && (Once(0, 1.2f) || Once(1, 2.2f) || Once(2, 3.2f))) local.PressTestJump();
                    if (slot == Worker)
                    {
                        yaw = toMinus; crouch = Down(0.7f, 2.4f);
                        if (Down(3.2f, 5.4f) || t > 6 && Run.GateOpen(TestGate)) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (Once(0, 1.4f) || Once(1, 1.9f) || Once(2, 3.9f) || Once(3, 4.2f)) local.PressTestJump();
                        if (Down(3.95f, 4.45f)) Require(hold.Gate == TestGate && hold.Action == GateAction.Lift, "client 2's hands stay at the gate: " + hold.Gate + ", " + hold.Action);
                    }
                    if (slot == Searcher)
                    {
                        if (t < 2) LookAt(Run.CctvStationUsePosition + Vector3.up * (top + BodyRules.StandEye), Run.CctvStationPosition, out yaw, out pitch); else Look(Run.CctvStationPosition);
                        if (Once(0, 1)) local.PressTestJump();
                        if (Once(1, 1.25f)) Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 1 asks for the seat in the air");
                        if (Once(2, 2.7f)) Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 1 asks for the seat on the ground");
                        if (Once(3, 4.1f) || Once(4, 4.6f)) local.PressTestJump();
                        if (Once(5, 5.4f)) Require(local.TryLeaveCctvStation(), "client 1 leaves the seat");
                    }
                    FollowAir(searcher);
                    if (Down(2.1f, 2.6f)) Require(!Run.Station.Occupied && (airCount == 1 || Missed(1)) && (slot != 0 || airTop > 0.95f), "somebody in the air gets the seat, or client 1 does not jump: " + Run.Station.Occupied + ", " + airCount);
                    if (Down(3.8f, 5.3f)) Require(Run.Station.Occupied && Run.Station.Operator == ids[Searcher], "client 1 has the seat, asked for on the ground");
                    if (t > 0.6f) { RequireDown(0, "the monster"); RequireDown(Worker, t < 3 ? "a crouched survivor" : "a survivor with the hands at a gate"); }
                    if (t > 3.6f) RequireDown(Searcher, "a survivor in the Security seat, or just out of it,");
                    if (t < 8.4f) break;
                    Require(!Run.Station.Occupied, "the seat is free again"); RequireGates(floor, -1);
                    done = true;
                    break;
                }
                case "jump-climb":
                    // In the Offices client 2 jumps onto a desk of 0.8 m and in a sprint onto the next one: under a ceiling of 3.6 m the head ends the
                    // second rise early, and a walk would not carry that far. The monster's hit reaches them there from the floor. Then down again: no
                    // harm, and one step's sound. Put with the side of the feet on a desk's edge, they do not hang there but slip off. In the Laundry client 1 jumps at a block of 1.1 m and stays on the floor.
                    if (first && slot == 0) { Put(Worker, new Vector3(-54.5f, 0.1f, 88.9f), "the place before the desk"); Put(Searcher, new Vector3(31.75f, 0.1f, 59.2f), "the place before the block"); Put(Carrier, new Vector3(-49.5f, 0.1f, 88.5f), "the listener's place"); Put(0, new Vector3(-50.5f, 0.1f, 87.8f), "the monster's place"); }
                    if (slot == Worker)
                    {
                        axes.y = Down(1, 1.4f) || Down(3.6f, 4.05f) || Down(6.6f, 6.95f) ? 1 : 0; sprint = Down(3.6f, 4.05f); yaw = t < 6 ? 0 : 90;
                        if (Once(0, 1) || Once(1, 3.6f)) local.PressTestJump();
                    }
                    if (slot == Searcher)
                    {
                        yaw = 0; if (Down(1, 5)) axes.y = 1;
                        if (bodyStage < 5 && t > 1 + bodyStage * 0.8f) { bodyStage++; local.PressTestJump(); }
                    }
                    FollowAir(worker);
                    if (Down(2.6f, 3.4f)) RequireOn(Worker, new Rect(-55, 90, 1, 1), 0.8f, "the desk");
                    if (Down(5.2f, 6.4f)) RequireOn(Worker, new Rect(-55, 92.5f, 1, 1), 0.8f, "the next desk");
                    if (slot == 0 && Once(0, 2.8f)) RequireReach(Worker, Vector3.back, false, "client 2 on the desk", 1.2f, 1.6f, 1.95f, 2.05f);
                    if (t < (slot == 0 ? 9.6f : 8.6f)) break;           // the others judge before the host places the body
                    if (bodyMost == 0)
                    {
                        bodyMost = 1;
                        Require(Missed(3) || airCount == 3 && airSounds == (slot == Carrier || slot == 0 ? 1 : 0), "client 2 was " + airCount + " times in the air, not 3, and this computer hears " + airSounds + " sounds of the last landing");
                        if (slot == 0) worker.ResetForRunOnServer(new Vector3(-53.75f, 0.75f, 93));
                    }
                    if (t < 11.6f) break;
                    RequireOn(Worker, new Rect(-54, 92.4f, 1.5f, 1.2f), 0, "the floor again"); Require(worker.Life.Condition == SurvivorCondition.Healthy, "a fall hurts: " + worker.Life.Condition);
                    RequireOn(Searcher, new Rect(29.5f, 59, 4.5f, 0.55f), 0, "the floor before the block of 1.1 m");
                    done = true;
                    break;
                case "jump-top":
                    // The highest place that a jump gets onto is the wash partition of 2.0 m: from the counter of 1.0 m, tucked up in the air, and only
                    // with luck, so the host puts client 2 there. Nobody can stand up under the ceiling. The monster's hit reaches it from the floor, the voice has its sector, and the fall of 2 m
                    // does no harm. Landed crouched, it is heard 6 m far.
                    if (first && slot == 0) { worker.PlaceTestCrouched(new Vector3(24, 2 + BodyRules.Skin, 5.3f)); Put(Searcher, new Vector3(31.75f, 0.1f, 59.2f), "a place far away"); Put(Carrier, new Vector3(19.5f, 0.1f, 5.25f), "the listener's place"); Put(0, new Vector3(18.4f, 0.1f, 5.25f), "the monster's place"); }
                    if (slot == Worker)
                    {
                        yaw = t < 2.6f ? 0 : 270; if (Down(3.4f, 4.6f)) axes.y = 1;
                        crouch = !Down(1.8f, 2.4f);
                    }
                    FollowAir(worker);
                    if (Down(0.8f, 3.3f))
                    {
                        RequireOn(Worker, new Rect(24, 4.5f, 0.5f, 2), 2, "the wash partition"); RequireBody(Worker, true, "under the ceiling");
                        Require(session.Rooms.TryGetVoiceProfile(worker.transform.position, FloorLayouts.NewFloorOne, out int sector, out _) && sector > 0, "a voice from the top of the partition has a sector");
                    }
                    if (slot == 0 && Once(0, 1.2f)) RequireReach(Worker, Vector3.left, false, "client 2 on the partition", 1.2f, 1.95f, 2.05f);
                    if (t < 7.4f) break;
                    RequireOn(Worker, new Rect(21.5f, 4.6f, 2.3f, 1.9f), 0, "the floor beside the partition"); Require(worker.Life.Condition == SurvivorCondition.Healthy, "a fall of 2 m hurts: " + worker.Life.Condition);
                    Require(Missed(1) || airCount == 1 && airSounds == (slot == Carrier || slot == 0 ? 1 : 0), "client 2 was " + airCount + " times in the air, not 1, and this computer hears " + airSounds + " sounds of the last landing");
                    done = true;
                    break;
                case "jump-gate":
                {
                    // Client 1 hops in the opening of an open gate that client 2 tugs at, each hop out of the landing before: every landing is heard. The
                    // gate comes down on nobody, and shuts when client 1 is out. Client 3 hops
                    // against a locked gate, at its lock, and gets neither through nor onto anything there.
                    var locked = set.Opening(FirstLock); float along = Along(locked, set.LockAt(FirstLock)), side = FreeSide(locked, along), bars = lift * GateRules.Height;
                    if (first && slot == 0) { Put(Worker, GatePlace(opening, -0.6f, 0.9f), "the place at the test gate"); OutOfTheWay(Searcher, 3); Put(Carrier, GatePlace(locked, along, side * 0.9f), "the place before the lock"); OutOfTheWay(0, 7); }
                    if (slot == Worker) { yaw = toMinus; if (Down(1, 5) && !Run.GateOpen(TestGate) || t > 6.4f && Run.GateOpen(TestGate)) local.HoldTestGate(TestGate); }
                    if (slot == Searcher) { yaw = toPlus; if (Down(5.8f, 8.6f)) local.PressTestJump(); if (Down(9.4f, 10.2f)) axes.y = 1; }
                    if (slot == Carrier) { yaw = GateYaw(locked) + (side > 0 ? 180 : 0); if (Down(1, 6)) { axes.y = 1; local.PressTestJump(); } }
                    if (slot == 0)
                    {
                        if (Once(0, 5.2f)) { Require(Run.GateOpen(TestGate), "client 2 has the gate open: " + lift); Put(Searcher, GatePlace(opening, 0.5f, 0), "the place under the open gate"); }
                        float head = searcher.transform.position.y + BodyRules.StandHeight; bodyMost = Mathf.Max(bodyMost, head);
                        if (Down(5.8f, 9)) Require(bars > head - 0.03f, "the bars at " + bars + " m go into a head at " + head + " m");
                    }
                    if (Once(slot == 0 ? 1 : 0, 5.6f)) bodyFrom.x = searcher.FootstepsHeard;
                    if (Down(1, 8))
                    {
                        float across = Across(locked, carrier.transform.position) * side, high = carrier.transform.position.y;
                        Require(across > 0.25f && Run.Gates.Locked(FirstLock), "client 3 hops through a locked gate: " + across);
                        Require(high < 1.12f && (slot != 0 || carrier.InAir || high < 0.15f), "client 3 stands on something at a locked gate, " + high + " m high");
                    }
                    if (Down(7.6f, 9)) Require(bars > 2, "the gate comes down over client 1: " + bars);
                    if (t < 11.8f) break;
                    if (slot == 0) Require(bodyMost > 2.3f, "client 1 hops under the gate, the head up to " + bodyMost + " m");
                    float landed = searcher.FootstepsHeard - bodyFrom.x;
                    if (slot == 0 || slot == Worker) Require(landed >= (slot == 0 ? 12 : 8) && landed <= 16, "this computer hears " + landed + " landings of client 1, who hops for 2.8 s without a stop");
                    RequireGates(floor, -1);
                    if (slot == Carrier) RequireGateSounds("client 3 is 16 m away from the test gate");
                    else RequireGateSounds("the latch, and the gate that falls shut behind client 1", (GateSound.Latch, 1), (GateSound.Shut, 1));
                    done = true;
                    break;
                }
                case "jump-friend":
                    // Nobody stands on a friend. Client 2 comes down on client 1, who crouches: first on the middle of the head, then a little beside it, with
                    // Space pressed all the time. The body slides off to the floor and gets no jump up there. The friend stays in place.
                    if (first && slot == 0) { Put(Worker, InRow(24), "a place in Cell Row"); Put(Searcher, InRow(20), "the friend's place in Cell Row"); Put(Carrier, InRow(14), "a place in Cell Row"); Put(0, InRow(30), "a place in Cell Row"); }
                    if (slot == Searcher) crouch = t > 0.7f && t < 6.4f;
                    if (slot == Worker && (Down(1, 1.8f) || Down(3.5f, 4.3f))) local.PressTestJump();
                    if (slot == 0)
                    {
                        void Drop(float aside) { Require(searcher.Crouched, "the friend crouches"); bodyFrom = searcher.transform.position; worker.ResetForRunOnServer(bodyFrom + new Vector3(aside, 1.42f, 0)); bodyLeast = 99; keyMark = 0; }
                        if (Once(0, 1.5f)) Drop(0);
                        if (Once(1, 4)) Drop(0.25f);
                        float high = worker.transform.position.y;
                        float fall = t - (float)bodyAt;
                        if (keyMark == 0 && fall > 0)
                        {
                            Require(high < bodyLeast + 0.01f, "client 2 jumps off a friend's head, at " + high + " m");
                            Require(worker.InAir || high < 0.15f || fall < 0.1f, "client 2 stands on a friend at " + high + " m");
                            Require(fall < 1.1f, "client 2 stays up on a friend, at " + high + " m");
                            bodyLeast = Mathf.Min(bodyLeast, high); if (high < 0.15f) keyMark = 1;
                        }
                        if (bodyStage > 0) Require(Horizontal(searcher.transform.position, bodyFrom) < 0.05f, "the friend is pushed away");
                    }
                    if (Down(3.1f, 3.4f) || Down(5.8f, 6.2f)) Require(!worker.InAir && worker.transform.position.y < 0.15f && Horizontal(worker.transform.position, searcher.transform.position) > 0.6f, "client 2 is beside the friend, on the floor: " + worker.transform.position);
                    done = t > 7;
                    break;
                case "jump-seen":
                    // Client 2 stands on a desk of 0.8 m. The hit from the floor is a seen one when a part of the monster's body is in the 100 degrees of their
                    // view, below their own eye. A look away sees nothing, and neither does one up to the ceiling.
                    if (first && slot == 0) { PutOn(Worker, -54.5f, 0.8f, 90.5f, "the desk"); Put(0, new Vector3(-54.5f, 0.1f, 87.8f), "the monster's place"); }
                    if (slot == Worker) (yaw, pitch) = t < 2.4f ? (180f, 0f) : t < 3.8f ? (180f, -65f) : t < 5.2f ? (0f, 0f) : (110f, 0f);
                    if (slot == 0)
                    {
                        yaw = 0;
                        var views = new[] { (2f, 180f, 0f, true), (3.4f, 180f, -65f, false), (4.8f, 0f, 0f, false), (6.2f, 110f, 0f, false) };
                        for (int i = 0; i < views.Length; i++)
                        {
                            var (at, turn, down, sees) = views[i];
                            if (!Once(i, at)) continue;
                            Require(Vector3.Angle(worker.ServerView.direction, Quaternion.Euler(down, turn, 0) * Vector3.forward) < 1, "client 2 looks where the test says: " + worker.ServerView.direction);
                            RequireReach(Worker, Vector3.back, sees, "client 2 on the desk, who looks to " + turn + " degrees and " + down + " down,", 0.97f, 1.3f, 1.95f);
                        }
                    }
                    if (t > 1) RequireOn(Worker, new Rect(-55, 90, 1, 1), 0.8f, "the desk");
                    done = t > 6.8f;
                    break;
                case "jump-hit":
                    // Client 2 hops without a stop. In the air too the monster's hit reaches 2.0 m across the floor, seen or unseen by where they look. A hit in
                    // the air injures, and the body comes down and goes on.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(17), "a place in Cell Row"); Put(Carrier, InRow(14), "a place in Cell Row"); Put(0, InRow(25.9f), "the monster's place"); }
                    if (slot == 0) yaw = 270;
                    if (slot == Worker) { if (Down(0.8f, 6.8f)) local.PressTestJump(); yaw = Down(2.6f, 4) ? 270 : 90; }
                    if (slot == 0)
                    {
                        bool up = worker.InAir && worker.transform.position.y > 0.75f, top = worker.InAir && worker.transform.position.y > BodyRules.JumpApex + 0.05f;   // at the very top the eye is highest over the monster
                        if (top && Once(0, 1.6f)) RequireReach(Worker, Vector3.right, true, "client 2 in the air, who looks at it,", 0.8f, 1.3f, 1.95f, 2.05f);
                        if (up && Once(1, 3.4f)) RequireReach(Worker, Vector3.right, false, "client 2 in the air, who looks away,", 0.8f, 1.3f, 1.95f, 2.05f);
                        if (up && Once(2, 5)) { gateFeedback = local.AttackFeedbackCount; LookAt(monster.PhysicalEye, worker.transform.position + Vector3.up, out yaw, out pitch); Require(local.SendTestAttack(yaw, pitch), "the monster swings at client 2 in the air"); }
                        if (bodyMark < 0 && worker.Life.Condition == SurvivorCondition.Injured) { bodyMark = 1; Require(worker.InAir, "client 2 is hit in the air"); }
                    }
                    if (Down(6.4f, 7)) Require(worker.Life.Condition == SurvivorCondition.Injured, "the hit in the air injures client 2: " + worker.Life.Condition);
                    if (t < 8) break;
                    RequireBody(Worker, false, "after the hit in the air"); RequireOn(Worker, new Rect(23.5f, 73.5f, 1, 1), 0, "the floor");
                    if (slot == 0) Require(bodyStage == 3 && bodyMark > 0 && local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.HitSeen, "the monster's hit in the air: " + local.LastAttackResult);
                    done = true;
                    break;
                case "jump-lunge":
                    // The lunge hits a survivor in the air, and one on the wash counter, 1.0 m high. Both see it.
                    if (first && slot == 0) { Put(Searcher, InRow(24), "the place in Cell Row"); Put(0, InRow(28), "the monster's place"); Put(Worker, InRow(17), "a place in Cell Row"); PutOn(Carrier, 15.2f, 1, 3.75f, "the wash counter"); }
                    if (slot == Searcher && Down(0.8f, 5)) local.PressTestJump();
                    if (slot == Carrier) yaw = 0;
                    if (slot == 0)
                    {
                        yaw = t < 5 ? 270 : 180;
                        if (Once(0, 1.8f)) { gateFeedback = local.AttackFeedbackCount; Require(local.SendTestLunge(Run.Stamp), "the first lunge"); }
                        if (Once(1, 5)) Put(0, new Vector3(15.2f, 0.1f, 7.6f), "the monster's place before the wash counter");
                        if (Once(2, 6)) Require(local.SendTestLunge(Run.Stamp), "the second lunge");
                        if (bodyMark < 0 && searcher.Life.Condition == SurvivorCondition.Injured) { bodyMark = 1; Require(searcher.InAir, "the lunge hits client 1 in the air"); }
                    }
                    if (Down(4.4f, 4.9f)) Require(searcher.Life.Condition == SurvivorCondition.Injured && carrier.Life.Condition == SurvivorCondition.Healthy, "the lunge injures a survivor in the air: " + searcher.Life.Condition);
                    if (t > 1 && t < 9) RequireOn(Carrier, new Rect(14, 3, 10.5f, 1.5f), 1, "the wash counter");
                    if (t < 9) break;
                    Require(carrier.Life.Condition == SurvivorCondition.Injured, "the lunge injures a survivor on the wash counter: " + carrier.Life.Condition);
                    if (slot == 0) Require(bodyMark > 0 && local.AttackFeedbackCount == gateFeedback + 2 && local.LastAttackResult == AttackTestResult.HitSeen, "both lunges hit: " + (local.AttackFeedbackCount - gateFeedback) + ", " + local.LastAttackResult);
                    done = true;
                    break;
                case "jump-drop":
                {
                    // Client 3 takes the rolled sheet, a gate key and the paper map, and is caught in the middle of a jump: all three lie on the floor below. A
                    // prisoner does not jump. Client 2 hops along with a cursed hand, and the marks lie on the floor as well.
                    var shelf = floor.MapHome.position + floor.MapHome.forward * 1.1f; shelf.y = 0.1f;
                    if (first && slot == 0)
                    {
                        Require(keys.Lies(0) && board.Lies(StoneThing.Sheet) && Run.MapPickup.gameObject.activeSelf, "gate key 0, the rolled sheet and the paper map lie there");
                        PutBeside(Carrier, board.SheetAt, "the rolled sheet"); Put(Worker, InRow(28), "a place in Cell Row"); Put(Searcher, InRow(17), "a place in Cell Row"); OutOfTheWay(0, 7);
                    }
                    if (slot == Carrier)
                    {
                        if (t < 2) { if (board.SheetCarrier == StoneBoard.Nobody) Look(board.SheetAt + Vector3.up * 0.05f); }
                        else if (t < 4) { if (keys.Lies(0)) Look(keys[0].At + Vector3.up * FloorGateSet.KeyLift); }
                        else if (t < 6) { if (!Run.HasFloorMap(ids[Carrier])) Look(Run.MapPickup.transform.position); }
                        else yaw = 270;
                        if (Once(0, 1.2f) || Once(1, 3.2f)) { Require(local.TestStoneLine != null, "the look at the thing offers it"); local.PressTestKnock(); }
                        if (Once(2, 5.2f)) Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 3 presses E on the paper map");
                        if (Down(6.6f, 11.5f)) local.PressTestJump();
                    }
                    if (slot == Worker && Down(6.6f, 8.4f)) { axes.y = 1; local.PressTestJump(); }
                    if (slot == 0)
                    {
                        yaw = 270;
                        if (Once(0, 2)) { Require(board.SheetCarrier == ids[Carrier], "client 3 has the rolled sheet"); PutBeside(Carrier, keys[0].At, "gate key 0"); }
                        if (Once(1, 4)) { Require(keys[0].Carrier == ids[Carrier], "client 3 has gate key 0"); Put(Carrier, shelf, "the place before the paper map"); }
                        if (Once(2, 6)) { Require(Run.HasFloorMap(ids[Carrier]), "client 3 has the paper map"); Put(Carrier, InRow(24), "the place in Cell Row"); Put(0, InRow(25.2f), "the monster behind client 3"); worker.CurseOnServer(Run.NetworkManager.ServerTime.Time + 3); }
                        if (carrier.InAir && carrier.transform.position.y > 0.85f && Once(3, 7.2f)) { bodyFrom = carrier.transform.position; local.SendTestRawAttack(270, 0, Run.Stamp); }
                        if (Once(4, 8.6f)) { int marks = Run.TrailMarks; float high = Run.TestStoneView.HighestMark(Time.timeAsDouble); Require(marks >= 4 && high < BodyRules.Skin + 0.02f, "client 2's hand leaves " + marks + " marks, the highest at " + high + " m"); }
                    }
                    if (Down(9.4f, 10))
                    {
                        Vector3 sheet = board.SheetAt, key = keys[0].At, map = Run.MapPickup.transform.position, stood = InRow(24);
                        Require(carrier.Life.Condition == SurvivorCondition.Imprisoned, "client 3 is caught in the air: " + carrier.Life.Condition);
                        Require(board.Lies(StoneThing.Sheet) && Horizontal(sheet, stood) < 0.5f && Mathf.Abs(sheet.y) < 0.03f, "the rolled sheet lies on the floor below: " + sheet);
                        Require(keys.Lies(0) && Horizontal(key, stood) < 0.6f && Mathf.Abs(key.y) < 0.03f, "the gate key lies on the floor below: " + key);
                        Require(Run.MapPickup.gameObject.activeSelf && Horizontal(map, stood) < 1 && map.y > 0 && map.y < 0.15f, "the paper map lies on the floor below: " + map);
                        RequireKeys("client 3 is caught in the air");
                    }
                    if (t > 9.6f) RequireDown(Carrier, "a prisoner");
                    if (t < 11.5f) break;
                    if (slot == 0) Require(bodyStage == 5, "client 3 was hit in the air");
                    done = true;
                    break;
                }
                case "jump-client-monster":
                {
                    // Another round, in which a client is the monster and the host a survivor, whose presses reach the host's own steps at once. One at the top of
                    // a jump does nothing, one just before the landing is the next jump. The client's lunge hits the host in the air.
                    int hunter = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster); var host = Player(0);
                    Require(hunter > 0, "a client is the monster: " + hunter);
                    if (first && slot == 0) { Put(0, InRow(24), "the host's place in Cell Row"); Put(hunter, InRow(28), "the monster's place in Cell Row"); }
                    if (slot == hunter) { yaw = 270; if (Once(0, 5.6f)) Require(local.SendTestLunge(Run.Stamp), "the client's lunge"); }
                    if (slot == 0)
                    {
                        float high = host.transform.position.y - BodyRules.Skin; bool falls = high < bodyLeast; bodyLeast = high;
                        FollowAir(host);
                        if (Once(0, 1)) local.PressTestJump();
                        if (high > 0.9f && Once(1, 1)) local.PressTestJump();
                        if (Once(2, 2.4f)) { Require(airCount == 1 && airTop > 0.97f && !host.InAir, "a press at the top of the jump is no second one: " + airCount); local.PressTestJump(); }
                        if (falls && host.InAir && high < 0.45f && Once(3, 2.7f)) { local.PressTestJump(); bodyMost = 0; }
                        if (bodyStage == 4 && since > 0.12f) bodyMost = Mathf.Max(bodyMost, high);
                        if (Once(4, 4.2f)) Require(bodyMost > 0.9f && !host.InAir, "a press just before the landing is the next jump: " + bodyMost);
                        if (Down(4.6f, 8.4f)) local.PressTestJump();
                        if (bodyMark < 0 && host.Life.Condition == SurvivorCondition.Injured) { bodyMark = 1; Require(host.InAir, "the client's lunge hits the host in the air"); }
                    }
                    if (Down(8, 8.4f)) Require(host.Life.Condition == SurvivorCondition.Injured, "the client's lunge injures the host in the air: " + host.Life.Condition);
                    if (t < 9.4f) break;
                    RequireBody(0, false, "the host after the jumps"); if (slot == 0) Require(bodyStage == 5 && bodyMark > 0, "the host's jumps: " + bodyStage);
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown jump step " + command);
                    break;
            }
            if (local.Life.IsFree && !local.RejoinedSpectator && !local.UsingCctvStation) local.SubmitTestInput(axes, yaw, pitch, sprint, crouch);
            if (done) Ack();
            return true;
        }
#endif
    }
}
