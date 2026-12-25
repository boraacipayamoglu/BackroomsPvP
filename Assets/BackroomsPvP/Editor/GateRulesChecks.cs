using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Rule checks for the iron-bar gates (decisions 102 to 108, 131 and 136): the lift curves, the latch, letting go, the tug,
    // the fall and its bang, the key in a lock, the monster's punches and a gate held low by a crouched survivor. The
    // four-player tests on the new Floor 1 check the same rules with real players.
    public static class GateRulesChecks
    {
        private const float Step = 0.02f; // The game's 50 Hz physics step.

        [MenuItem("BackroomsPvP/Checks/Run Gate Rule Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Gates: " + name); checks++; }
            bool Near(float a, float b, float tolerance = 0.0001f) => Mathf.Abs(a - b) <= tolerance;
            var survivor = GateRules.Survivor; var monster = GateRules.Monster;

            // The curves at their corners.
            Check(GateRules.LiftAt(survivor, 0) == 0 && GateRules.LiftAt(survivor, 0.35f) == 0, "nothing lifts while a survivor grabs");
            Check(Near(GateRules.LiftAt(survivor, 1.15f), 0.45f), "a survivor's legs bring the gate to 0.45: " + GateRules.LiftAt(survivor, 1.15f));
            Check(Near(GateRules.LiftAt(survivor, 1.4f), 1), "a survivor has the gate at the top after 1.4 s: " + GateRules.LiftAt(survivor, 1.4f));
            Check(GateRules.LiftAt(monster, 0.25f) == 0 && Near(GateRules.LiftAt(monster, 0.8f), 0.7f), "the monster's legs bring the gate to 0.7");
            Check(Near(GateRules.LiftAt(monster, 1.0f), 1), "the monster has the gate at the top after 1.0 s");
            Check(Near(GateRules.LiftAt(survivor, 1.5f), 1) && Near(GateRules.LiftAt(monster, 1.1f), 1), "the latch's overshoot comes back to the top");
            Check(GateRules.LiftAt(survivor, 1.45f) > 1 && GateRules.LiftAt(survivor, 1.45f) <= 1 + GateRules.LatchOvershoot + 0.0001f, "the gate goes over the top into the latch");
            float last = 0;
            for (float t = 0; t <= survivor.PullEnd; t += 0.01f) { float lift = GateRules.LiftAt(survivor, t); Check(lift >= last - 0.00001f, "a survivor's pull never sinks at " + t); last = lift; }
            last = 0;
            for (float t = 0; t <= monster.PullEnd; t += 0.01f) { float lift = GateRules.LiftAt(monster, t); Check(lift >= last - 0.00001f, "the monster's lift never sinks at " + t); last = lift; }
            Check(GateRules.EyeAt(survivor, 0.1f) == GateRules.CrouchEye && Near(GateRules.EyeAt(survivor, 1.15f), GateRules.StandEye) &&
                Near(GateRules.EyeAt(survivor, 1.5f), GateRules.StandEye), "a survivor's eye is down at the bar while grabbing and standing after the legs");
            Check(GateRules.EyeAt(monster, 0.1f) == GateRules.CrouchEye && Near(GateRules.EyeAt(monster, 0.8f), GateRules.StandEye), "the monster's eye goes the same way");
            Check(Near(GateRules.EyeSpeed(survivor), 0.75f / 0.35f) && Near(GateRules.EyeSpeed(monster), 0.75f / 0.25f), "the eye reaches the bar within the grab");
            for (int k = 1; k <= 10; k++)
            {
                float lift = k / 10f;
                Check(Near(GateRules.LiftAt(survivor, GateRules.TimeAt(survivor, lift)), lift, 0.001f), "a survivor's pull goes on from lift " + lift);
                Check(Near(GateRules.LiftAt(monster, GateRules.TimeAt(monster, lift)), lift, 0.001f), "the monster's lift goes on from lift " + lift);
            }
            Check(GateRules.TimeAt(survivor, 0) == 0, "a gate that is down is grabbed first");

            // A whole lift at the game's physics step.
            int Latch(bool asMonster, out GateMotion gate)
            {
                gate = default;
                var action = gate.Begin(asMonster, false, out float hold);
                Check(action == GateAction.Lift && hold == 0, "a closed gate is lifted from the start");
                int steps = 1;
                while (!gate.Hold(ref action, asMonster, ref hold, Step) && steps < 1000) steps++;
                return steps;
            }
            int survivorSteps = Latch(false, out var open);
            Check(survivorSteps == 75, "a survivor latches a gate after 1.5 s: " + survivorSteps + " steps");
            Check(open.Open && open.Lift == 1 && !open.Falling, "a latched gate is open at the top");
            int monsterSteps = Latch(true, out var lifted);
            Check(monsterSteps == 55 && lifted.Open && lifted.Lift == 1, "the monster latches a gate after 1.1 s: " + monsterSteps + " steps");
            open.Tick(0, 1);
            Check(open.Open && open.Lift == 1, "a latched gate stays up");

            // Let go before the latch: it falls by its weight.
            var early = new GateMotion();
            var pull = early.Begin(false, false, out float held);
            for (int i = 0; i < 45; i++) Check(!early.Hold(ref pull, false, ref held, Step), "0.9 s do not latch a gate");
            float reached = early.Lift;
            Check(reached > 0.2f && reached < 1, "a survivor has the gate part way up after 0.9 s: " + reached);
            early.LetGo(pull);
            Check(early.Falling && !early.Open, "a gate let go before the latch falls");
            float top = early.Lift; int fall = 0;
            while (early.Falling && fall < 1000) { early.Tick(0, Step); Check(early.Lift <= top + 0.00001f, "a falling gate never rises"); top = early.Lift; fall++; }
            Check(early.Lift == 0 && fall * Step < 1, "it is down in less than a second: " + fall * Step);

            // A falling gate is caught where it is, and the pull goes on from there.
            var caught = new GateMotion { Lift = 0.6f, Falling = true, Speed = 1 };
            var again = caught.Begin(false, false, out float from);
            Check(again == GateAction.Lift && !caught.Falling && caught.Speed == 0 && from > survivor.Grab, "a falling gate is caught");
            caught.Hold(ref again, false, ref from, Step);
            Check(caught.Lift >= 0.6f - 0.001f && caught.Lift < 0.7f, "the pull goes on from where the gate is: " + caught.Lift);
            var grabbed = new GateMotion();
            var grab = grabbed.Begin(false, false, out float grabTime);
            for (int i = 0; i < 10; i++) grabbed.Hold(ref grab, false, ref grabTime, Step);
            grabbed.LetGo(grab);
            Check(grabbed.Lift == 0 && !grabbed.Falling, "a gate let go while grabbing stays down");

            // The tug.
            var tugged = open;
            var tug = tugged.Begin(false, false, out float tugTime);
            Check(tug == GateAction.Tug && tugTime == 0, "a survivor tugs an open gate");
            int tugSteps = 1;
            while (!tugged.Hold(ref tug, false, ref tugTime, Step) && tugSteps < 1000) { Check(tugged.Open && tugged.Lift > 0.97f && tugged.Lift <= 1, "the tug pulls a little against the latch"); tugSteps++; }
            Check(tugSteps == 15 && !tugged.Open && tugged.Falling && tugged.Lift == 1, "the latch is free after 0.3 s: " + tugSteps + " steps");
            var half = open;
            var halfTug = half.Begin(false, false, out float halfTime);
            for (int i = 0; i < 7; i++) half.Hold(ref halfTug, false, ref halfTime, Step);
            half.LetGo(halfTug);
            Check(half.Open && half.Lift == 1 && !half.Falling, "a tug let go early leaves the gate latched");
            var guarded = open;
            Check(guarded.Begin(true, false, out _) == GateAction.None && guarded.Open && guarded.Lift == 1, "the monster cannot pull a gate down");

            // A body in the opening: the gate stays over it and falls on when the opening is free.
            var over = tugged;
            for (int i = 0; i < 100; i++) { over.Tick(0.9f, Step); Check(over.Lift >= 0.9f - 0.00001f, "a gate never comes lower than a body allows"); }
            Check(Near(over.Lift, 0.9f) && over.Falling && over.Speed == 0, "it rests over the body");
            for (int i = 0; i < 100; i++) over.Tick(0, Step);
            Check(over.Lift == 0 && !over.Falling, "it falls on when the opening is free");
            var high = new GateMotion { Lift = 0.5f, Falling = true };
            high.Tick(0.8f, Step);
            Check(high.Lift <= 0.5f, "a body under a gate does not push it up");
            var kept = new GateMotion { Lift = 1, Falling = true };
            for (int i = 0; i < 50; i++) kept.Tick(1.02f, Step);
            Check(kept.Lift == 1 && kept.Falling, "a standing body keeps a freed gate at the top");
            var lifter = kept;
            var on = lifter.Begin(true, false, out float onTime);
            Check(on == GateAction.Lift && Near(onTime, monster.PullEnd, 0.001f), "a freed gate at the top is latched again from the top");

            // A locked gate (decision 136): a survivor's key turns in the lock box and is used up, then the gate is like any other.
            var locked = new GateMotion { Locked = true };
            var without = locked;
            Check(without.Begin(false, false, out _) == GateAction.None && without.Locked, "a survivor without a key begins nothing at a locked gate");
            var turned = locked;
            var turn = turned.Begin(false, true, out float turnTime);
            Check(turn == GateAction.Unlock && turnTime == 0, "a survivor with a key turns it in the lock");
            for (int i = 0; i < 49; i++) Check(!turned.Hold(ref turn, false, ref turnTime, Step) && turned.Locked && turned.Lift == 0, "0.98 s do not open a lock");
            var stopped = turned;
            stopped.LetGo(turn);
            Check(stopped.Locked && !stopped.Falling && stopped.Begin(false, true, out float anew) == GateAction.Unlock && anew == 0, "a key let go before the end starts again");
            Check(turned.Hold(ref turn, false, ref turnTime, Step) && !turned.Locked && !turned.Open && !turned.Broken && turned.Lift == 0, "the lock is open after 1 s");
            Check(turned.Begin(false, false, out float liftTime) == GateAction.Lift && liftTime == 0, "an unlocked gate is lifted like any other");

            // The monster punches a locked gate three times and it gives. A key does not help the monster.
            Check(Near(GateRules.PunchAt(1), 1) && Near(GateRules.PunchAt(2), 2.2f) && Near(GateRules.PunchAt(3), 3.4f) && GateRules.PunchAt(0) == 0, "the punches come after 1.0, 2.2 and 3.4 s");
            var punched = locked;
            var punch = punched.Begin(true, true, out float punchTime);
            Check(punch == GateAction.Break && punchTime == 0, "the monster punches a locked gate");
            var landed = new System.Collections.Generic.List<int>(); int gave = 0;
            var after = default(GateMotion);
            for (int i = 1; i <= 300 && gave == 0; i++)
            {
                int before = punched.Punches;
                if (punched.Hold(ref punch, true, ref punchTime, Step)) gave = i;
                if (punched.Punches != before) landed.Add(i);
                Check(punched.Punches <= GateRules.Punches && punched.Lift == 0 && (gave > 0 || punched.Locked && !punched.Broken), "a gate under the punches stays closed at step " + i);
                if (i == 120) after = punched;
            }
            Check(landed.Count == 3 && landed[0] == 50 && landed[1] == 110 && landed[2] == 170, "the punches land at " + string.Join(", ", landed));
            Check(gave == 200 && punched.Broken && !punched.Locked && !punched.Open && punched.Lift == 0, "the gate gives after 4 s: " + gave);
            foreach (bool asMonster in new[] { true, false })
                Check(punched.Begin(asMonster, true, out _) == GateAction.None, "nobody begins anything at a broken gate");
            after.LetGo(punch);
            Check(after.Locked && after.Punches == 2 && !after.Falling, "a gate that is left after two punches stays bent and locked");
            Check(after.Begin(true, false, out float goesOn) == GateAction.Break && Near(goesOn, 2.2f), "the monster goes on from its last punch: " + goesOn);
            Check(after.Begin(false, true, out _) == GateAction.Unlock, "a key still turns in the lock of a bent gate");
            var turnAgain = GateAction.Unlock;
            while (!after.Hold(ref turnAgain, false, ref goesOn, Step)) Check(goesOn < 10, "a key turns in a bent gate");
            Check(!after.Locked && after.Punches == 2 && !after.Broken, "its bars stay bent when it is unlocked");

            // A crouched survivor's pull ends where a crouched body fits under, and the hands hold the gate there for as long as the
            // body stays down. When it stands up, the pull goes on to the latch.
            Check(Near(GateRules.DuckHeight, 1.55f) && Near(GateRules.DuckLift, 1.55f / 2.4f), "a gate is held low at " + GateRules.DuckHeight + " m");
            Check(GateRules.DuckHeight > BodyRules.CrouchHeight + BodyRules.Skin && GateRules.DuckHeight < BodyRules.StandHeight, "a crouched body fits under a gate held low and a standing one does not");
            var low = new GateMotion();
            var hands = low.Begin(false, false, out float lowTime, true);
            Check(hands == GateAction.Lift && lowTime == 0, "a crouched survivor grabs a closed gate first");
            int lowSteps = 0;
            while (hands == GateAction.Lift && lowSteps < 1000)
            {
                Check(!low.Hold(ref hands, false, ref lowTime, Step, true) && low.Lift <= GateRules.DuckLift + 0.00001f, "a crouched pull goes higher than a crouched body needs");
                lowSteps++;
            }
            Check(hands == GateAction.Low && Near(low.Lift, GateRules.DuckLift, 0.00001f) && !low.Open && Near(lowSteps * Step, GateRules.TimeAt(survivor, GateRules.DuckLift), Step),
                "a crouched survivor has the gate low after " + lowSteps * Step + " s");
            for (int i = 0; i < 500; i++) Check(!low.Hold(ref hands, false, ref lowTime, Step, true) && hands == GateAction.Low && Near(low.Lift, GateRules.DuckLift, 0.00001f), "the hands hold it there");
            var dropped = low; dropped.LetGo(hands);
            Check(dropped.Falling && !dropped.Open, "a gate held low falls when the hands let go");
            var raised = low; var pulls = hands; float pullTime = lowTime; int pullSteps = 1; float was = raised.Lift;
            while (!raised.Hold(ref pulls, false, ref pullTime, Step) && pullSteps < 1000) { Check(pulls == GateAction.Lift && raised.Lift >= was - 0.031f, "the pull goes on when the body stands up"); was = Mathf.Max(was, raised.Lift); pullSteps++; }
            Check(raised.Open && raised.Lift == 1 && Near(pullSteps * Step, survivor.Latch - GateRules.TimeAt(survivor, GateRules.DuckLift), 1.5f * Step), "it latches " + pullSteps * Step + " s after the body stands up");
            // Down again on the way up: the hands hold the gate where it is. A pull that is nearly done stops there too.
            var stopped2 = low; var stops = hands; float stopTime = lowTime;
            for (int i = 0; i < 3; i++) stopped2.Hold(ref stops, false, ref stopTime, Step);
            float reach = stopped2.Lift;
            Check(stops == GateAction.Lift && reach > GateRules.DuckLift && !stopped2.Hold(ref stops, false, ref stopTime, Step, true) && stops == GateAction.Low && Near(stopped2.Lift, reach), "a body that goes down again holds the gate where it is");
            // A gate that is not down is caught where it is: held there when a crouched body fits under it, pulled on when not.
            foreach (float at in new[] { 0.2f, 0.6f, GateRules.DuckLift, 0.8f, 1f })
            {
                var falling = new GateMotion { Lift = at, Falling = true, Speed = 1 };
                var takes = falling.Begin(false, false, out float takeTime, true);
                Check(takes == (at < GateRules.DuckLift - 0.001f ? GateAction.Lift : GateAction.Low) && !falling.Falling && falling.Speed == 0 && Near(falling.Lift, at), "a crouched survivor catches a gate at " + at);
                for (int i = 0; i < 100; i++) falling.Hold(ref takes, false, ref takeTime, Step, true);
                Check(takes == GateAction.Low && Near(falling.Lift, Mathf.Max(at, GateRules.DuckLift), 0.00001f), "and holds it at " + falling.Lift);
            }
            // The monster never holds one low, and it takes over one that a survivor holds low: a third of a second to the latch.
            var over2 = low;
            var takesOver = over2.Begin(true, false, out float overTime, true);
            Check(takesOver == GateAction.Lift && Near(overTime, GateRules.TimeAt(monster, GateRules.DuckLift)), "the monster lifts a gate that is held low");
            int overSteps = 1;
            while (!over2.Hold(ref takesOver, true, ref overTime, Step, true) && overSteps < 1000) overSteps++;
            Check(over2.Open && overSteps * Step > 0.2f && overSteps * Step < 0.45f, "the monster has it in the latch after " + overSteps * Step + " s");
            // A crouched survivor tugs an open gate and turns a key like a standing one.
            var openLow = open;
            Check(openLow.Begin(false, false, out _, true) == GateAction.Tug, "a crouched survivor tugs an open gate");
            var lockedLow = locked;
            Check(lockedLow.Begin(false, true, out _, true) == GateAction.Unlock, "a crouched survivor turns a key");

            // A gate that falls shut bangs once, when it reaches the floor. A lower fall and one that stops over a body do not.
            int Bangs(float from, float rest, int steps)
            {
                var gate = new GateMotion { Lift = from, Falling = true }; int bangs = 0;
                for (int i = 0; i < steps; i++) { gate.Tick(rest, Step); if (gate.Banged) { bangs++; Check(gate.Lift == 0 && !gate.Falling, "a gate bangs at the floor"); } }
                return bangs;
            }
            foreach (float metres in new[] { 0.08f, 0.5f, 1.2f, 2.4f }) Check(Bangs(metres / GateRules.Height, 0, 200) == 1, "a gate that falls " + metres + " m bangs once");
            foreach (float metres in new[] { 0.005f, 0.02f, 0.04f }) Check(Bangs(metres / GateRules.Height, 0, 200) == 0, "a gate that falls " + metres + " m makes no bang");
            Check(Bangs(1, 0.8f, 200) == 0, "a gate that stops over a body makes no bang");
            var late = new GateMotion { Lift = 1, Falling = true }; int lateBangs = 0;
            for (int i = 0; i < 200; i++) { late.Tick(i < 100 ? 0.8f : 0, Step); if (late.Banged) lateBangs++; }
            Check(lateBangs == 1, "it bangs when the body is out and it falls on");

            // The board that every computer reads: a full floor of gates, each different, and none of them changes another.
            GateMotion Motion(int g) => new GateMotion { Lift = (g + 1) / 40f, Locked = g % 3 == 0, Broken = g % 7 == 1, Open = g % 5 == 2, Punches = (byte)(g % 4) };
            var board = default(GateBoard);
            for (int g = 0; g < GateRules.MaxGates; g++) board = board.With(g, Motion(g), (g + 2) / 40f).WithKey(g, g % 2 == 0).WithBow(g, g % 4 < 2);
            string Wrong(GateBoard seen, int g)
            {
                var m = Motion(g);
                return Near(seen.Lift(g), m.Locked ? 0 : m.Lift, 0.003f) && Near(seen.Turned(g), m.Locked ? (g + 2) / 40f : 0, 0.003f) && seen.Locked(g) == m.Locked && seen.Broken(g) == m.Broken &&
                    seen.Open(g) == m.Open && seen.Bend(g) == m.Punches && seen.KeyInFront(g) == (g % 2 == 0) && seen.BowsToFront(g) == (g % 4 < 2) ? null :
                    "gate " + g + " at " + seen.Lift(g) + ", turned " + seen.Turned(g) + ", locked " + seen.Locked(g) + ", broken " + seen.Broken(g) + ", open " + seen.Open(g) + ", bent " + seen.Bend(g);
            }
            for (int g = 0; g < GateRules.MaxGates; g++) Check(Wrong(board, g) == null, "the board has " + Wrong(board, g));
            foreach (int none in new[] { -1, GateRules.MaxGates })
                Check(!board.Locked(none) && !board.Broken(none) && !board.Open(none) && board.Lift(none) == 0 && board.Bend(none) == 0 && board.With(none, Motion(1)).Equals(board), "the board knows a gate " + none);
            foreach (int g in new[] { 0, 9, 18, 31 })
            {
                Check(board.With(g, new GateMotion { Lift = 0.0001f }).Lift(g) > 0 && board.With(g, new GateMotion { Lift = 0.9995f }).Lift(g) < 1 &&
                    board.With(g, new GateMotion { Lift = 1 }).Lift(g) == 1, "gate " + g + " reads as down or at the top when it is not");
                GateMotion unlocked = Motion(g), whole = Motion(g), latched = Motion(g), bent = Motion(g), higher = Motion(g);
                unlocked.Locked = !unlocked.Locked; whole.Broken = !whole.Broken; latched.Open = !latched.Open; bent.Punches ^= 1; higher.Lift += 0.1f;
                foreach (var changed in new[] { board.With(g, unlocked), board.With(g, whole), board.With(g, latched), board.With(g, bent), board.With(g, higher, 0.99f), board.WithKey(g, g % 2 != 0), board.WithBow(g, g % 4 >= 2) })
                {
                    Check(!changed.Equals(board), "a change at gate " + g + " does not reach the other computers");
                    for (int k = 0; k < GateRules.MaxGates; k++) if (k != g) Check(Wrong(changed, k) == null, "a change at gate " + g + " changes " + Wrong(changed, k));
                }
            }
            // Over the network and back.
            using (var writer = new FastBufferWriter(256, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(board);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.ReadNetworkSerializable(out GateBoard received);
                Check(received.Equals(board), "the board changes on its way to another computer");
            }

            Wedges(Check);

            // The keys' board: whose they are, which lie, and in which lock one is.
            var keys = new GateKeyBoard { Active = true };
            keys[0] = new GateKey { Carrier = 7, At = new Vector3(1, 2, 3) }; keys[1] = new GateKey { Carrier = StoneBoard.Nobody, At = new Vector3(4, 5, 6) };
            keys[2] = new GateKey { Carrier = 7, Lock = 26 }; keys[3] = new GateKey { Carrier = StoneBoard.Nobody, Lock = 21 };
            Check(keys.Of(7) == 2 && keys.Of(0) == 0 && keys.Of(StoneBoard.Nobody) == 0 && !keys.Lies(0) && keys.Lies(1) && !keys.Lies(2) && !keys.Lies(3) && !keys.Lies(4) && !keys.Lies(-1), "the keys' board says whose the keys are");
            Check(keys.Find(7, 0) == 0 && keys.Find(7, 26) == 2 && keys.Find(7, 21) == -1 && keys.Find(StoneBoard.Nobody, 21) == -1, "the keys' board finds the keys");
            Check(default(GateKeyBoard).Of(0) == 0 && default(GateKeyBoard).Find(0, 0) == -1, "without a round the host has keys");
            using (var writer = new FastBufferWriter(256, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(keys);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.ReadNetworkSerializable(out GateKeyBoard received);
                Check(received.Equals(keys), "the keys' board changes on its way to another computer");
            }
            for (int k = 0; k < GateRules.Keys; k++) { var changed = keys; changed[k] = new GateKey { Carrier = 9 }; Check(!changed.Equals(keys), "a change of key " + k + " does not reach the other computers"); }

            Debug.Log("[BPVP-GATE-RULES] PASS checks=" + checks);
        }

        private static void Wedges(Action<bool, string> Check)
        {
            bool Near(float a, float b, float tolerance = 0.0001f) => Mathf.Abs(a - b) <= tolerance;
            // The wedge (decision 137): 1.5 seconds and three blows, and only into a gate that is down.
            Check(Near(GateRules.BlowAt(0), 0) && Near(GateRules.BlowAt(1), 0.7f) && Near(GateRules.BlowAt(2), 1.05f) && Near(GateRules.BlowAt(3), 1.4f) && GateRules.BlowAt(3) < GateRules.WedgeSeconds, "the three blows come at 0.7, 1.05 and 1.4 s");
            // Holds an action to its end. Returns the seconds, and when each count of `seen` went up.
            float Work(ref GateMotion gate, GateAction action, float hold, bool asMonster, Func<GateMotion, int> seen, out System.Collections.Generic.List<float> at)
            {
                at = new System.Collections.Generic.List<float>(); var kept = action; int steps = 0;
                while (steps < 1000)
                {
                    int before = seen(gate); steps++;
                    bool over = gate.Hold(ref kept, asMonster, ref hold, Step);
                    Check(gate.Lift == 0 && !gate.Open && !gate.Falling && kept == action, "a gate moves while hands are at its wedge");
                    if (seen(gate) == before + 1) at.Add(steps * Step); else Check(seen(gate) == before || over, "two blows in one step");
                    if (over) return steps * Step;
                }
                Check(false, "the work at a wedge never ends"); return 0;
            }
            var wedged = default(GateMotion); float needed;
            Check(wedged.BeginWedge() == GateAction.WedgeIn && !wedged.Wedged, "a wedge goes into a gate that is down");
            needed = Work(ref wedged, GateAction.WedgeIn, 0, false, m => m.WedgeBlows, out var blows);
            Check(Near(needed, 1.5f, 0.021f) && wedged.Wedged && wedged.WedgeHits == 0 && blows.Count == 3 && Near(blows[0], 0.7f, 0.021f) && Near(blows[1], 1.06f, 0.021f) && Near(blows[2], 1.4f, 0.021f), "the wedge is in after " + needed + " s, with blows at " + string.Join(", ", blows));
            // Let go before the end: nothing is in the gate, and the next try begins at the first blow.
            var early = default(GateMotion); var into = early.BeginWedge(); float held = 0;
            for (int i = 0; i < 70; i++) Check(!early.Hold(ref into, false, ref held, Step), "a wedge is in after " + held + " s");
            early.LetGo(into);
            Check(!early.Wedged && !early.Falling && early.Lift == 0 && early.WedgeBlows == 3 && early.Begin(false, false, out _) == GateAction.Lift && early.BeginWedge() == GateAction.WedgeIn && early.WedgeBlows == 0, "a wedge that was let go holds the gate, or keeps its blows");
            foreach (var (gate, why) in new[] { (new GateMotion { Open = true, Lift = 1 }, "an open"), (new GateMotion { Lift = 0.4f }, "a lifted"), (new GateMotion { Lift = 0.4f, Falling = true }, "a falling"), (new GateMotion { Locked = true }, "a locked"),
                (new GateMotion { Broken = true }, "a broken"), (new GateMotion { Wedged = true }, "a wedged") })
            { var m = gate; Check(m.BeginWedge() == GateAction.None && m.Equals(gate), "a wedge goes into " + why + " gate"); }
            // Nobody lifts it: a survivor pulls the wedge out in a second, the monster punches it, with a key at the belt or without one, crouched or not.
            foreach (bool key in new[] { false, true })
                foreach (bool crouched in new[] { false, true })
                {
                    var m = wedged; Check(m.Begin(false, key, out float from, crouched) == GateAction.WedgeOut && from == 0 && m.Wedged, "a survivor at a wedged gate does something else than to pull the wedge out");
                    m = wedged; Check(m.Begin(true, key, out from, crouched) == GateAction.WedgeBreak && from == 0 && m.Wedged, "the monster at a wedged gate does something else than to punch the wedge");
                }
            var pulled = wedged; needed = Work(ref pulled, pulled.Begin(false, false, out _), 0, false, _ => 0, out _);
            Check(Near(needed, 1, 0.021f) && !pulled.Wedged && pulled.Begin(true, false, out _) == GateAction.Lift, "a wedge is out after " + needed + " s, and the gate lifts again");
            var half = wedged; var pulls = half.Begin(false, false, out held);
            for (int i = 0; i < 45; i++) half.Hold(ref pulls, false, ref held, Step);
            half.LetGo(pulls);
            Check(half.Wedged && half.Begin(false, false, out held) == GateAction.WedgeOut && held == 0, "a wedge that was let go after 0.9 s of pulling is loose");
            // The monster: punches at 1.0, 2.2 and 3.4 seconds, and after four seconds the wedge is gone. The bars of a gate that was punched before,
            // while it was locked, stay as they are, and the wedge holds its full time there too.
            foreach (byte bends in new byte[] { 0, 2 })
            {
                var m = wedged; m.Punches = bends;
                needed = Work(ref m, m.Begin(true, false, out held), held, true, g => g.WedgeHits, out var punches);
                Check(Near(needed, 4, 0.021f) && !m.Wedged && !m.Broken && m.Punches == bends && m.WedgeHits == 0 && punches.Count == 3 && Near(punches[0], 1, 0.021f) && Near(punches[1], 2.2f, 0.021f) && Near(punches[2], 3.4f, 0.021f),
                    "the wedge breaks after " + needed + " s, with punches at " + string.Join(", ", punches) + ", bars bent " + m.Punches);
                Check(m.Begin(true, false, out held) == GateAction.Lift && held == 0, "the monster lifts the gate after the wedge is broken");
            }
            // A stopped break: the punches stay in the wedge, and it goes on from the last one.
            for (byte before = 1; before <= 3; before++)
            {
                var m = wedged; m.WedgeHits = before; var hits = m.Begin(true, false, out held);
                Check(hits == GateAction.WedgeBreak && Near(held, GateRules.PunchAt(before)), "a wedge with " + before + " punches begins at " + held + " s");
                needed = Work(ref m, hits, held, true, g => g.WedgeHits, out var punches);
                Check(Near(needed, 4 - GateRules.PunchAt(before), 0.041f) && punches.Count == 3 - before && !m.Wedged, "a wedge with " + before + " punches breaks after " + needed + " s");
            }
            var stopped = wedged; var blow = stopped.Begin(true, false, out held);
            for (int i = 0; i < 100; i++) stopped.Hold(ref blow, true, ref held, Step);
            stopped.LetGo(blow);
            Check(stopped.Wedged && stopped.WedgeHits == 1, "two seconds of punching leave " + stopped.WedgeHits + " punches in the wedge");
        }
    }
}
