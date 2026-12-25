using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The crouch on the new Floor 1 (Docs/NewFloorMovingBuildPlan.md, part 2; decision 136), in the test of the locked gates
    // (Scripts/NewFloorMovingFixtureCommands.txt). The host is the monster. Client 2 crouches and holds gates low, client 1 ducks
    // under them, client 3 listens and watches. Two of the steps run on other rounds (Scripts/LayoutChoiceFixtureCommands.txt).
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private int bodyStage;               // how far this computer is in a step
        private double bodyAt, bodyMark;     // when that stage began; on the host the moment from which it measures
        private Vector3 bodyFrom;
        private float bodyMost, bodyLeast;   // the highest and the lowest of what a step follows
        private readonly int[] bodySteps = new int[4];
        private readonly float[] bodyHigh = new float[4];

        // Cell Row, a bright and empty road, 30 x 3 m.
        private static Vector3 InRow(float x) => new Vector3(x, 0.1f, 74);

        // This computer has this player's body down or standing, all of it: what the rules know, what a view line meets, the
        // picture, and the eye of its own camera.
        private void RequireBody(int player, bool crouched, string what)
        {
            var body = Player(player); float height = crouched ? 1.1f : 2, eye = crouched ? 0.9f : 1.65f;
            string name = what + ": player " + player + (crouched ? " crouched" : " standing");
            Require(body.Crouched == crouched, name + (body.Crouched ? ", but is crouched" : ", but stands"));
            Require(Mathf.Abs(body.TestBodyHeight - height) < 0.001f, name + " is " + body.TestBodyHeight + " m high");
            Require(Mathf.Abs(body.PhysicalEye.y - body.transform.position.y - eye) < 0.001f, name + " has the eye at " + (body.PhysicalEye.y - body.transform.position.y));
            Require(Mathf.Abs(body.TestShownEye - eye) < 0.001f, name + " shows the eye at " + body.TestShownEye);
            var picture = body.BodyRenderer.bounds;
            Require(Mathf.Abs(picture.size.y - height) < 0.02f && Mathf.Abs(picture.min.y - body.transform.position.y) < 0.02f, name + " shows a body from " + (picture.min.y - body.transform.position.y) + " m on, " + picture.size.y + " m high");
            Require(Mathf.Abs(body.MouthShown.y - body.transform.position.y - eye + 0.15f) < 0.001f, name + " speaks from " + (body.MouthShown.y - body.transform.position.y));
            var lamp = body.TestFlashlight.transform; float held = lamp.position.y - (lamp.rotation * new Vector3(0.18f, -0.12f, 0.5f)).y - body.transform.position.y;
            Require(Mathf.Abs(held - eye) < 0.02f, name + " holds the lamp at an eye " + held + " m high");
            if (body == Local && !body.UsingCctvStation) Require(Mathf.Abs(OwnEye - eye) < 0.02f, name + " looks from " + OwnEye);
        }

        // How high this computer's own camera is over its own feet.
        private float OwnEye => Local.LocalCamera.transform.position.y - Local.transform.position.y;

        // Host: whether the monster's strike reaches this survivor from where both stand, with the best aim there is: every pitch,
        // to the sides as well. window: over how many degrees up and down it does. seen: whether they would see it.
        private bool Reaches(int player, out bool seen, out int window, bool low = false)
        {
            var monster = Player(monsterSlot); var target = Player(player);
            LookAt(monster.PhysicalEye, target.transform.position + Vector3.up * 0.55f, out float yaw, out _);
            seen = false; window = 0; bool reached = false;
            for (int turn = -20; turn <= 20; turn += 5)
                for (int pitch = low ? 0 : -30; pitch <= (low ? 0 : 85); pitch++)
                {
                    var struck = monster.TestStruck(yaw + turn, pitch, out bool sees, low);
                    if (struck == null) continue;
                    Require(struck == target, "the strike at player " + player + " meets another one");
                    if (reached) Require(sees == seen, "whether player " + player + " sees the strike depends on the monster's aim");
                    reached = true; seen = sees;
                    if (turn == 0) window++;
                }
            return reached;
        }

        private bool StepNewFloorCrouch()
        {
            if (!command.StartsWith("crouch-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            float t = (float)Elapsed;
            bool first = !acted;
            acted = true;
            if (first)
            {
                bodyStage = 0; bodyAt = 0; bodyMark = -1; bodyMost = 0; bodyLeast = 99; keyMark = keyOpen = -1;
                for (int i = 0; i < 4; i++) { bodySteps[i] = -1; bodyHigh[i] = -1; }
                MarkGateSounds();
            }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the test: " + stoneError);
            Require(Run.PvpRunning, "a round runs");
            float yaw = 90, pitch = 0; Vector2 axes = Vector2.zero; bool crouch = false, sprint = false, done = false, sends = true;
            bool Once(int stage, float at) { if (bodyStage != stage || t < at) return false; bodyStage++; bodyAt = t; return true; }
            float since = t - (float)bodyAt;
            var worker = Player(Worker); var searcher = Player(Searcher); var carrier = Player(Carrier); var monster = Player(monsterSlot);
            bool Down(float from, float to) => t >= from && t < to;

            if (command == "crouch-old")
            {
                // Today's floors have no crouch: a survivor who holds the key there stays standing and walks and sprints as before.
                Require(Run.GateSet == null, "the floor has no gates");
                crouch = t > 0.4f && t < 2;
                if (Down(1.2f, 1.6f)) for (int i = 0; i < 4; i++) RequireBody(i, false, "a floor without gates");
                done = t > 2.6f;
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
            // Host: how fast this player moves, over 0.4 seconds of its own clock, once it is on its way. -1: not known yet.
            float Speed(LanPlayer body)
            {
                double now = Time.fixedTimeAsDouble;
                if (keyMark < 0) { if (bodyMark < 0) { bodyMark = now; bodyFrom = body.transform.position; } if (Vector3.Distance(body.transform.position, bodyFrom) > 0.1f) { keyMark = now; bodyFrom = body.transform.position; } return -1; }
                if (now - keyMark < 0.39) return -1;
                float speed = Vector3.Distance(body.transform.position, bodyFrom) / (float)(now - keyMark);
                keyMark = bodyMark = -1;
                return speed;
            }

            void RequireVoiceAt(float high)
            {
                var at = voice.TestPlaybackAt(ids[Worker], VoiceChannel.Proximity);
                Require(at.HasValue && Vector3.Distance(at.Value, worker.transform.position + Vector3.up * high) < 0.05f, "client 2's voice comes from " + high + " m over the feet: " + at + " against " + worker.transform.position);
            }

            switch (command)
            {
                case "crouch-down":
                    // Client 2 holds the key: the body goes down on every computer. It walks at 2.0 m/s, backwards at 1.2, and Shift adds
                    // nothing. Without news of the key the body stays as it is. Let go, it stands up. The monster holds the key for nothing.
                    // Client 2 talks all the time, and the voice comes from the mouth, down and up again.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(20), "a place in Cell Row"); Put(Carrier, InRow(17), "a place in Cell Row"); Put(0, InRow(34), "a place in Cell Row"); }
                    if (slot == 0) { yaw = 270; crouch = t > 1; }
                    Require(!monster.Crouched && !worker.Sprinting, "the monster crouches or a crouched survivor sprints");
                    if (slot == Worker)
                    {
                        crouch = Down(1, 7); sprint = Down(2, 3.4f);
                        axes.y = Down(2.2f, 3.4f) ? 1 : Down(4, 5) ? -1 : 0;
                        local.SuspendTestInputSending = Down(5.4f, 6.2f);
                        if (TalkTurn()) voice.SendTestFrame(VoiceChannel.Proximity, pipePcm);
                        Require(local.StaminaFraction == 1, "crouching uses up the stamina: " + local.StaminaFraction);
                    }
                    if (Once(0, 0.8f)) for (int i = 0; i < 4; i++) RequireBody(i, false, "before the crouch");
                    if (Once(1, 1.9f)) { for (int i = 0; i < 4; i++) RequireBody(i, i == Worker, "the key is down"); if (slot == Searcher) RequireVoiceAt(0.75f); }
                    if (slot == 0 && t > 2 && bodyStage < 4)
                    {
                        float speed = Speed(worker);
                        if (speed > 0) { bool back = bodyStage == 3; Require(Mathf.Abs(speed - (back ? 1.2f : 2)) < 0.12f, "a crouched survivor walks " + (back ? "backwards " : "") + "at " + speed + " m/s"); bodyStage++; bodyFrom = worker.transform.position; }
                        else if (bodyStage == 3 && t < 3.9f) keyMark = bodyMark = -1;
                    }
                    if (slot == 0) Require(t < 5.3f || bodyStage >= 4, "both speeds were measured");
                    if (Down(6f, 6.15f)) { RequireBody(Worker, true, "no news of the key"); }
                    if (Once(slot == 0 ? 4 : 2, 7.8f)) { for (int i = 0; i < 4; i++) RequireBody(i, false, "the key is up"); if (slot == Searcher) RequireVoiceAt(1.5f); }
                    done = t > 8;
                    break;
                case "crouch-steps":
                {
                    // Client 2 goes up and down Cell Row crouched, then the same way upright. Client 1 is 2.5 to 5 m away and hears both; client 3 and
                    // the monster are 8.5 to 11 m away and hear only the upright steps.
                    if (first && slot == 0) { Put(Worker, InRow(26.5f), "the start of the walk"); Put(Searcher, InRow(21.5f), "the near listener"); Put(Carrier, InRow(15.5f), "the far listener"); Put(0, InRow(35), "the monster's place"); }
                    const float leg = 1.25f, low = 1.8f, up = low + 4 * leg + 1.2f;
                    if (slot == Worker)
                    {
                        crouch = Down(0.7f, up - 0.5f);
                        if (Down(low, low + 4 * leg)) { axes.y = 1; yaw = (int)((t - low) / leg) % 2 == 0 ? 270 : 90; }
                        if (Down(up, up + 2 * leg)) { axes.y = 1; yaw = (int)((t - up) / (leg / 2)) % 2 == 0 ? 270 : 90; }
                    }
                    if (bodySteps[0] < 0 && t > low - 0.2f) { bodySteps[0] = worker.FootstepsHeard; Require(worker.Crouched, "client 2 is down before the walk"); }
                    if (bodySteps[1] < 0 && t > up - 0.4f) bodySteps[1] = worker.FootstepsHeard;
                    if (t < up + 2 * leg + 1) break;
                    int crouched = bodySteps[1] - bodySteps[0], upright = worker.FootstepsHeard - bodySteps[1]; float away = Vector3.Distance(local.transform.position, worker.transform.position);
                    Debug.Log("[BPVP-CROUCH] steps slot=" + slot + ": crouched " + crouched + ", upright " + upright + ", now " + away.ToString("0.0") + " m away");
                    if (slot == Searcher) Require(crouched >= 4 && upright >= 4, "a listener within 6 m hears " + crouched + " crouched steps and " + upright + " upright ones");
                    if (slot == Carrier || slot == 0) Require(crouched == 0 && upright >= 4, "a listener more than 6 m away hears " + crouched + " crouched steps and " + upright + " upright ones");
                    done = true;
                    break;
                }
                case "crouch-low":
                    // Client 2 holds a gate with the crouch key down: it stops at 1.55 m and stays there, quietly. The own eye stays down all the
                    // time, and it looks so far up that only a crouched eye meets the opening: the own computer finds the gate by that look, and the
                    // host agrees. The key let go, the body stands up and the pull goes on to the latch. Then the tug: the gate falls, stops over
                    // client 1, who crouches under it, and shuts when client 1 is out.
                    if (first && slot == 0) { Put(Worker, GatePlace(opening, 0, 0.9f), "the place at the test gate"); OutOfTheWay(Searcher, 3); OutOfTheWay(Carrier, 5); OutOfTheWay(0, 7); }
                    if (slot == Worker)
                    {
                        yaw = toMinus; pitch = Down(1, 4.6f) ? -50 : 0; crouch = Down(0.7f, 4.8f);
                        if (Down(1.2f, 5.8f) || t > 7.2f && Run.GateOpen(TestGate)) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (Down(1.4f, 4.8f)) { bodyMost = Mathf.Max(bodyMost, OwnEye); bodyLeast = Mathf.Min(bodyLeast, OwnEye); }
                        if (hold.Gate == TestGate && hold.Action == GateAction.Lift) keyOpen = t;
                        if (Down(3.4f, 4.6f)) Require(keyOpen > 0, "the crouched hands pulled at the gate: " + hold.Gate + ", " + hold.Action);
                        if (Down(3.4f, 4.6f)) Require(hold.Action == GateAction.Low && local.TestGateLine == "Holding it low: duck under.\nLet go of crouch and you pull it on to the latch", "the hands hold it low: " + hold.Action + ", " + (local.TestGateLine ?? "no line"));
                    }
                    if (t < 4.7f) Require(lift < GateRules.DuckLift + 0.01f && !Run.GateOpen(TestGate), "a crouched pull brings the gate to " + lift);
                    if (Down(3.4f, 4.6f)) { Require(Mathf.Abs(lift - GateRules.DuckLift) < 0.01f, "the gate is held low at " + lift); RequireGateSounds("a gate held low"); }
                    if (Once(0, 4.4f)) RequireBody(Worker, true, "a gate held low");
                    if (Once(1, 5.9f))
                    {
                        RequireBody(Worker, false, "after the pull"); RequireGates(floor, TestGate); RequireGateSounds("the latch", (GateSound.Latch, 1));
                        if (slot == Worker) Require(bodyMost < 0.92f && bodyLeast > 0.88f, "the own eye is between " + bodyLeast + " and " + bodyMost + " m during a crouched pull");
                    }
                    if (slot == 0 && bodyStage == 2 && t > 6.1f) { bodyStage = 3; Put(Searcher, GatePlace(opening, 0.6f, 0), "the place under the open gate"); }
                    if (slot == Searcher) { yaw = toPlus; crouch = Down(6, 10.6f); if (Down(9.7f, 10.5f)) axes.y = 1; }
                    if (Down(8.8f, 9.6f))
                    {
                        Require(searcher.Crouched && Mathf.Abs(Across(opening, searcher.transform.position)) < 0.05f, "client 1 crouches under the gate");
                        Require(Mathf.Abs(lift * GateRules.Height - 1.63f) < 0.02f, "a gate that falls onto a crouched body stops at " + lift * GateRules.Height + " m"); RequireGateSounds("a gate over a body", (GateSound.Latch, 1));
                    }
                    if (t < 11.8f) break;
                    RequireBody(Searcher, false, "out from under the gate");
                    RequireGates(floor, -1); RequireGateSounds("the latch and the fall", (GateSound.Latch, 1), (GateSound.Shut, 1));
                    done = true;
                    break;
                case "crouch-under":
                {
                    // Client 2 holds the gate low and looks across the opening; client 1 ducks through its middle, across that look. Client 3 stands
                    // and does not fit. On the way back client 1 stops under the bars and lets the key go: no room to stand up. Client 2 lets the gate
                    // go: it stays over the body, and shuts behind it. Out from under the bars the body stands up by itself. The way back begins
                    // at a set place: a slow network lets the first walk go further than client 1 sees.
                    float across = Across(opening, searcher.transform.position), other = Across(opening, carrier.transform.position);
                    if (first && slot == 0)
                    {
                        Put(Worker, GatePlace(opening, -0.75f, 0.9f), "the holder's place"); Put(Searcher, GatePlace(opening, 0.1f, 0.9f), "the place beside the holder");
                        Put(Carrier, GatePlace(opening, 0.85f, 1.5f), "the place of the standing friend"); OutOfTheWay(0, 7);
                    }
                    if (slot == Worker) { Look(GatePlace(opening, 0.5f, 0) + Vector3.up * 0.8f); crouch = t > 0.7f; if (Down(1.2f, 9.6f)) local.HoldTestGate(TestGate); }
                    if (slot == Searcher)
                    {
                        yaw = t < 5.9f ? toMinus : toPlus;
                        crouch = Down(0.7f, 5) || Down(5.9f, 8.5f);
                        if (t > 3.5f && across > -1 && bodyStage == 0) axes.y = 1;
                        if (Once(0, 5.1f)) Require(across < -0.8f, "client 1 is through: " + across);
                        if (Once(1, 5.85f)) RequireBody(Searcher, false, "through the gate");
                        if (bodyStage == 2 && t > 6.5f) { if (across < -0.28f) axes.y = 0.35f; else bodyStage = 3; }
                        if (Once(3, 9.6f)) Require(Mathf.Abs(across) < 0.3f && local.NoRoomToStand, "client 1 is stuck under the bars and reads so: " + across + ", " + local.NoRoomToStand);
                        Require(!local.NoRoomToStand || voice.TestTalkLineTop >= LanPlayer.BodyPrompt.yMax, "the line about the voice covers the one about the room");
                        if (bodyStage == 4 && t > 10.7f && across < 1.2f) axes.y = 1;
                        if (t < 8.4f) Require(!local.NoRoomToStand, "client 1 is told of no room at " + t);
                    }
                    if (slot == Carrier)
                    {
                        yaw = toMinus;
                        axes.y = Down(4.4f, 5.2f) ? 1 : Down(5.2f, 6) ? -1 : 0;
                    }
                    Require(t < 2 || other > 0.3f, "a standing body passes under a gate held low: " + other);
                    if (slot == 0 && t > 3)
                    {
                        // The way through the opening on the host's clock: 1.2 m without a stop.
                        double now = Time.fixedTimeAsDouble;
                        if (bodyMark < 0 && across < 0.6f) { bodyMark = now; bodyFrom = searcher.transform.position; }
                        if (bodyMark > 0 && keyOpen < 0 && across < -0.6f)
                        {
                            keyOpen = now - bodyMark; float speed = Vector3.Distance(searcher.transform.position, bodyFrom) / (float)keyOpen;
                            Require(speed > 1.85f && speed < 2.15f, "client 1 ducks through at " + speed + " m/s");
                        }
                        if (Once(0, 6.05f)) Put(Searcher, GatePlace(opening, 0.1f, -0.9f), "the beginning of the way back");
                        if (Down(10.1f, 10.6f)) Require(worker.HoldingGate < 0 && searcher.Crouched, "the gate is let go over client 1, who cannot stand up");
                    }
                    if (Down(3.5f, 10.6f)) { Require(Mathf.Abs(lift - GateRules.DuckLift) < 0.01f, "the gate is at " + lift + " while client 1 is under it"); RequireGateSounds("while client 1 is under the gate"); }
                    if (Down(9.3f, 10.6f)) RequireBody(Searcher, true, "under the bars without the key");
                    if (t < 12.9f) break;
                    if (slot == 0) Require(keyOpen > 0, "client 1's way was measured");
                    RequireBody(Searcher, false, "out from under the bars"); RequireGates(floor, -1); RequireGateSounds("the gate falls shut behind client 1", (GateSound.Shut, 1));
                    done = true;
                    break;
                }
                case "crouch-alone":
                {
                    // Client 2 alone: holds the gate low and walks through under it with E and the crouch key down. It comes down behind the body.
                    float across = Across(opening, worker.transform.position);
                    if (first && slot == 0) { Put(Worker, GatePlace(opening, 0, 0.9f), "the place at the test gate"); OutOfTheWay(Searcher, 3); OutOfTheWay(Carrier, 5); OutOfTheWay(0, 7); }
                    if (slot == Worker)
                    {
                        yaw = toMinus; crouch = Down(0.7f, 5.4f);
                        if (t > 1.2f && t < 5) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (t > 3.2f && across > -1.3f) axes.y = 1;
                    }
                    if (slot == 0 && t > 3)
                    {
                        double now = Time.fixedTimeAsDouble;
                        if (bodyMark < 0 && across < 0.6f) { bodyMark = now; bodyFrom = worker.transform.position; }
                        if (bodyMark > 0 && keyOpen < 0 && across < -0.6f)
                        {
                            keyOpen = now - bodyMark; float speed = Vector3.Distance(worker.transform.position, bodyFrom) / (float)keyOpen;
                            Require(speed > 1.85f && speed < 2.15f, "client 2 ducks through alone at " + speed + " m/s");
                        }
                        if (Mathf.Abs(across) < 0.3f) Require(lift > GateRules.DuckLift - 0.01f, "the gate comes down on client 2: " + lift + " at " + across);
                    }
                    if (t < 6.4f) break;
                    Require(across < -0.8f && (slot != 0 || keyOpen > 0), "client 2 is through alone: " + across);
                    RequireBody(Worker, false, "through the gate alone"); RequireGates(floor, -1); RequireGateSounds("the gate falls shut behind client 2", (GateSound.Shut, 1));
                    done = true;
                    break;
                }
                case "crouch-low-monster":
                    // Client 2 holds the gate low. The monster on the other side holds E: its hand takes the gate over and has it in the latch in a
                    // third of a second. Client 2's hands are off it, and their E does nothing until it is let go.
                    if (first && slot == 0) { Put(Worker, GatePlace(opening, -0.5f, 1.2f), "the holder's place"); Put(0, GatePlace(opening, 0.5f, -0.9f), "the monster's place"); OutOfTheWay(Searcher, 3); OutOfTheWay(Carrier, 5); }
                    if (slot == Worker)
                    {
                        yaw = toMinus; crouch = t > 0.7f && t < 5.2f;
                        if (t > 1.2f && t < 5 || t > 5.8f && Run.GateOpen(TestGate)) local.HoldTestGate(TestGate);
                        if (Down(4.6f, 4.9f)) Require(hold.Gate < 0 && hold.Action == GateAction.None, "client 2's hands are still at the gate: " + hold.Action);
                    }
                    if (slot == 0)
                    {
                        yaw = toPlus;
                        if (Down(3.5f, 3.7f)) Require(local.TestGateLine == "A gate.\nHold E: lift it with one hand", "the monster's line at a gate held low: " + (local.TestGateLine ?? "none"));
                        if (t > 3.7f && t < 5) local.HoldTestGate(TestGate);
                        if (monster.HoldingGate == TestGate && bodyMark < 0) { bodyMark = Time.fixedTimeAsDouble; Require(worker.HoldingGate < 0, "two hold the gate"); }
                        if (bodyMark > 0 && keyOpen < 0 && Run.GateOpen(TestGate)) { keyOpen = Time.fixedTimeAsDouble - bodyMark; Require(keyOpen < 0.45, "the monster has the gate in the latch after " + keyOpen + " s"); }
                    }
                    if (Down(3.2f, 3.6f)) Require(Mathf.Abs(lift - GateRules.DuckLift) < 0.01f, "the gate is held low at " + lift);
                    if (Down(4.7f, 5.7f)) { Require(Run.GateOpen(TestGate) && lift == 1, "the monster has the gate open: " + lift); RequireGateSounds("the monster's hand is quiet"); }
                    if (t < 8.2f) break;
                    if (slot == 0) Require(keyOpen > 0, "the monster took the gate over");
                    RequireGates(floor, -1); RequireGateSounds("client 2 pulls the gate down again", (GateSound.Shut, 1));
                    done = true;
                    break;
                case "crouch-hit":
                    // The monster reaches a crouched survivor as far across the floor as a standing one, 2.0 m, when it aims down at them. A level swing
                    // passes over, and the lunge's low line finds only a crouched one. At 1.9 m the hit is a seen one: client 2 is injured and stays
                    // down.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(17), "a place in Cell Row"); Put(Carrier, InRow(14), "a place in Cell Row"); Put(0, InRow(28), "the monster's place"); }
                    if (slot == 0) yaw = 270;
                    if (slot == Worker) crouch = t > 1.2f && t < 5;
                    if (slot == 0 && bodyMark < 0 && t > 0.9f)
                    {
                        bodyMark = 0;
                        foreach (float metres in new[] { 0.8f, 1.6f, 1.98f, 2.02f, 2.3f })
                        {
                            Put(0, InRow(worker.transform.position.x + metres), "the monster " + metres + " m away");
                            Require(Reaches(Worker, out bool seen, out _) == metres < 2 && !Reaches(Worker, out _, out _, true) && (metres > 2 || seen && monster.TestStruck(270, 0, out _) == worker), "the monster's reach to a standing survivor " + metres + " m away, or the low line finds them");
                        }
                        Put(0, InRow(28), "the monster's place");
                    }
                    if (slot == 0 && Once(0, 1.9f))
                    {
                        foreach (float metres in new[] { 0.8f, 1.2f, 1.6f, 1.9f, 1.98f, 2.02f, 2.3f })
                        {
                            Put(0, InRow(worker.transform.position.x + metres), "the monster " + metres + " m away");
                            bool reached = Reaches(Worker, out bool seen, out int window);
                            Require(reached == metres < 2, "the monster " + (reached ? "reaches" : "does not reach") + " a crouched survivor " + metres + " m away");
                            if (reached) Require(seen && window >= 14 && monster.TestStruck(270, 0, out _) == null, metres + " m away the hit is " + (seen ? "seen" : "unseen") + " over " + window + " degrees, or a level swing meets the body");
                        }
                        Put(0, InRow(worker.transform.position.x + 1.9f), "the monster 1.9 m away");
                    }
                    if (slot == 0 && Once(1, 2.8f)) { Require(worker.Life.Condition == SurvivorCondition.Healthy, "client 2 is healthy before the hit"); gateFeedback = local.AttackFeedbackCount; Require(local.SendTestAttack(270, 32), "the monster swings down at client 2"); }
                    if (Down(4.2f, 4.8f))
                    {
                        Require(worker.Life.Condition == SurvivorCondition.Injured, "a seen hit injures the crouched survivor: " + worker.Life.Condition);
                        RequireBody(Worker, true, "injured with the key down");
                        if (slot == 0) Require(local.AttackFeedbackCount == gateFeedback + 1 && local.LastAttackResult == AttackTestResult.HitSeen, "the monster's hit at client 2: " + local.LastAttackResult);
                    }
                    done = t > 6;
                    break;
                case "crouch-seen":
                    // Whether a crouched survivor sees the hit: any part of the monster's body in the 100 degrees of their view counts, not only its eye,
                    // which is high over them at arm's length. A look away sees nothing.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(0, InRow(26.5f), "the monster's place"); }
                    if (slot == 0) yaw = 270;
                    if (slot == Worker) { crouch = t < 7; (yaw, pitch) = t < 2.4f ? (90f, 0f) : t < 3.8f ? (90f, 30f) : t < 5.2f ? (270f, 0f) : (150f, 0f); }
                    if (slot == 0)
                    {
                        var views = new[] { (2f, 90f, 0f, true), (3.4f, 90f, 30f, true), (4.8f, 270f, 0f, false), (6.2f, 150f, 0f, false) };
                        for (int i = 0; i < views.Length; i++)
                        {
                            var (at, turn, down, sees) = views[i];
                            if (!Once(i, at)) continue;
                            Require(Vector3.Angle(worker.ServerView.direction, Quaternion.Euler(down, turn, 0) * Vector3.forward) < 1 && worker.Crouched, "client 2 looks where the test says: " + worker.ServerView.direction);
                            foreach (float metres in new[] { 0.8f, 1f, 1.5f, 1.9f })
                            {
                                Put(0, InRow(worker.transform.position.x + metres), "the monster " + metres + " m away");
                                Require(Reaches(Worker, out bool seen, out _) && seen == sees, "a crouched survivor who looks " + down + " degrees down at yaw " + turn + " sees the monster " + metres + " m away: " + seen);
                            }
                            Put(0, InRow(26.5f), "the monster's place");
                        }
                    }
                    done = t > 7.6f;
                    break;
                case "crouch-behind":
                {
                    // No hit reaches a crouched survivor behind a 1.4 m partition or behind a closed gate. A standing one is hit over the partition.
                    var wall = new Rect(-46, 95, 2.5f, 0.5f);      // in the Offices
                    if (first && slot == 0)
                    {
                        Require(Physics.Raycast(new Vector3(wall.center.x, 3, wall.center.y), Vector3.down, out var top, 3, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(top.point.y - 1.4f) < 0.02f, "a partition of 1.4 m stands in the Offices");
                        Put(Worker, new Vector3(wall.center.x, 0.1f, wall.yMax + 0.46f), "the place behind the partition"); Put(0, new Vector3(wall.center.x, 0.1f, wall.yMin - 0.46f), "the place before the partition");
                    }
                    if (slot == Worker) { yaw = 180; crouch = t > 1.8f && t < 6; if (t > 3.4f) yaw = toMinus; }
                    if (slot == 0)
                    {
                        yaw = t < 3.4f ? 0 : toPlus;
                        if (Once(0, 1.4f)) Require(Reaches(Worker, out _, out _), "a standing survivor behind the partition is in reach");
                        if (Once(1, 3)) { Require(worker.Crouched && !Reaches(Worker, out _, out _) && !Reaches(Worker, out _, out _, true), "the monster reaches a crouched survivor behind the partition"); Put(Worker, GatePlace(opening, 0, 0.6f), "the place behind the closed gate"); Put(0, GatePlace(opening, 0, -0.6f), "the place before the closed gate"); }
                        if (Once(2, 4.8f)) Require(worker.Crouched && !Reaches(Worker, out _, out _) && !Reaches(Worker, out _, out _, true), "the monster reaches a crouched survivor through a closed gate");
                    }
                    done = t > 6.6f;
                    break;
                }
                case "crouch-lunge":
                    // The lunge hits a crouched survivor on open floor, and one who sits behind a gate that a friend holds low: its second line is as
                    // high as a crouched body's chest and passes under the bars. Both see it.
                    if (first && slot == 0) { Put(Searcher, InRow(24), "the place in Cell Row"); Put(0, InRow(28), "the monster's place"); Put(Worker, GatePlace(opening, -0.75f, 1), "the holder's place"); Put(Carrier, GatePlace(opening, 0.4f, 0.9f), "the place behind the gate"); }
                    if (slot == Searcher) crouch = t > 0.7f && t < 5;
                    if (slot == Worker) { yaw = toMinus; crouch = Down(0.7f, 10); if (Down(3.5f, 9.6f)) local.HoldTestGate(TestGate); }
                    if (slot == Carrier) { yaw = toMinus; crouch = Down(0.7f, 10); }
                    if (slot == 0)
                    {
                        yaw = t < 5 ? 270 : toPlus;
                        if (Once(0, 1.6f)) { gateFeedback = local.AttackFeedbackCount; Require(local.SendTestLunge(Run.Stamp), "the first lunge"); }
                        if (Once(1, 5)) Put(0, GatePlace(opening, 0.4f, -3), "the monster's place before the gate");
                        if (Once(2, 6)) { Require(Mathf.Abs(lift - GateRules.DuckLift) < 0.01f, "the gate is held low: " + lift); Require(local.SendTestLunge(Run.Stamp), "the second lunge"); }
                    }
                    if (Down(4.2f, 4.8f)) Require(searcher.Life.Condition == SurvivorCondition.Injured && carrier.Life.Condition == SurvivorCondition.Healthy, "the lunge injures a crouched survivor on open floor: " + searcher.Life.Condition);
                    if (Down(8.8f, 9.4f)) Require(carrier.Life.Condition == SurvivorCondition.Injured, "the lunge injures a crouched survivor behind a gate held low: " + carrier.Life.Condition);
                    if (t < 11) break;
                    if (slot == 0) Require(local.AttackFeedbackCount == gateFeedback + 2 && local.LastAttackResult == AttackTestResult.HitSeen, "both lunges hit: " + (local.AttackFeedbackCount - gateFeedback) + ", " + local.LastAttackResult);
                    RequireGates(floor, -1);
                    done = true;
                    break;
                case "crouch-caught":
                    // A hit that a crouched survivor does not see catches them. In Holding nobody crouches, although the key is still down.
                    if (first && slot == 0) { Put(Searcher, InRow(24), "the place in Cell Row"); Put(0, InRow(25.2f), "the monster's place"); Put(Worker, InRow(17), "a place in Cell Row"); Put(Carrier, InRow(14), "a place in Cell Row"); }
                    if (slot == 0) yaw = 270;
                    if (slot == Searcher) { yaw = 270; crouch = true; }
                    if (Down(1.4f, 1.7f)) RequireBody(Searcher, true, "before the hit");
                    if (slot == 0 && Once(0, 1.9f)) Require(local.SendTestAttack(270, 45), "the monster swings down from behind");
                    if (t < 4) break;
                    Require(searcher.Life.Condition == SurvivorCondition.Imprisoned, "client 1 is caught: " + searcher.Life.Condition);
                    RequireBody(Searcher, false, "in Holding");
                    done = true;
                    break;
                case "crouch-seat":
                    // Client 2 crouches at the Security seat, with the key down all the time: in the seat the body stands, and after it, it is down again.
                    if (first && slot == 0) worker.ResetForRunOnServer(Run.CctvStationUsePosition);
                    if (slot == Worker)
                    {
                        crouch = t < 6; Look(Run.CctvStationPosition);
                        if (Once(0, 1.8f)) Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 2 asks for the seat from a crouch");
                        if (Once(1, 4.2f)) Require(local.TryLeaveCctvStation(), "client 2 leaves the seat");
                    }
                    if (Down(1.3f, 1.7f)) RequireBody(Worker, true, "before the seat");
                    if (Down(3.2f, 3.9f)) { Require(Run.Station.Occupied && Run.Station.Operator == ids[Worker], "client 2 has the seat"); RequireBody(Worker, false, "in the seat"); }
                    if (Down(5.4f, 5.9f)) { Require(!Run.Station.Occupied, "the seat is free"); RequireBody(Worker, true, "after the seat"); }
                    if (t < 7) break;
                    RequireBody(Worker, false, "at the end");
                    done = true;
                    break;
                case "crouch-carry":
                {
                    // Client 2 takes a gate key, then the glasses, and client 3 the rolled sheet, all from a crouch. What they carry goes down and comes
                    // up with their bodies on every other computer. G puts it down. Client 1 searches a stone wall from a crouch, high up.
                    var searched = floor.Stones.Places[0];
                    var rooms = Run.TestStoneRooms; var gatesView = Run.TestGateView; var stones = Run.TestStoneView;
                    if (first && slot == 0)
                    {
                        Require(keys.Lies(0) && board.Lies(StoneThing.Sheet) && board.Lies(StoneThing.Glasses), "gate key 0, the rolled sheet and the glasses lie on the floor");
                        PutBeside(Worker, keys[0].At, "gate key 0"); PutBeside(Carrier, board.SheetAt, "the rolled sheet");
                        Put(Searcher, Stand(searched, 0, 0.9f), "the place at a stone wall");
                    }
                    if (slot == Searcher)
                    {
                        crouch = Down(0.7f, 4); Look(searched.TransformPoint(0, 2.3f, 0));
                        if (Down(1.4f, 2.9f)) { local.HoldTestStone(StoneAct.Search, 0); if (local.Crouched && local.TestStoneHold.Act == StoneAct.Search) keyOpen = t; }
                        if (Down(3.7f, 3.95f)) Require(keyOpen > 0 && local.TestStoneHold.Act == StoneAct.None, "client 1 searches the wall from a crouch: " + local.TestStoneHold.Act);
                    }
                    if (slot == Worker || slot == Carrier) crouch = Down(0.7f, 5) || Down(6.7f, 8.5f);
                    if (slot == Worker)
                    {
                        if (t < 2.6f) { if (keys.Lies(0)) Look(keys[0].At + Vector3.up * FloorGateSet.KeyLift); }
                        else if (board.GlassesCarrier == StoneBoard.Nobody && t < 6) Look(board.GlassesAt + Vector3.up * 0.05f);
                        if (Once(0, 1.6f)) { Require(local.Crouched && local.TestStoneLine == TakeKeyLine, "a crouched look at the key offers it: " + (local.TestStoneLine ?? "nothing")); local.PressTestKnock(); }
                        if (Once(1, 3.6f)) { Require(local.Crouched && local.TestStoneLine != null, "a crouched look at the glasses offers them: " + (local.TestStoneLine ?? "nothing")); local.PressTestKnock(); }
                    }
                    if (slot == Carrier)
                    {
                        if (board.SheetCarrier == StoneBoard.Nobody && t < 6) Look(board.SheetAt + Vector3.up * 0.05f);
                        if (Once(0, 1.6f)) { Require(local.Crouched && local.TestStoneLine != null, "a crouched look at the rolled sheet offers it: " + (local.TestStoneLine ?? "nothing")); local.PressTestKnock(); }
                    }
                    if (slot == 0 && t > 2.6f && keyMark < 0) { keyMark = 0; Require(keys[0].Carrier == ids[Worker], "client 2 has gate key 0: " + keys[0].Carrier); PutBeside(Worker, board.GlassesAt, "the glasses"); }
                    // How high each thing is over its carrier's feet: down, standing, and down again.
                    void High(int round, bool crouched)
                    {
                        Require(board.GlassesCarrier == ids[Worker] && board.SheetCarrier == ids[Carrier] && keys[0].Carrier == ids[Worker], "client 2 has the glasses and a key, client 3 the sheet");
                        RequireBody(Worker, crouched, "client 2 carries"); RequireBody(Carrier, crouched, "client 3 carries");
                        foreach (var (at, shown, who, what) in new[] { (rooms.GlassesAt, rooms.GlassesShown, Worker, "the glasses"), (gatesView.KeyAt(0), gatesView.KeyShown(0), Worker, "the key"), (stones.RollAt, stones.RollShown, Carrier, "the sheet") })
                        {
                            if (slot == who) continue;
                            float high = at.y - Player(who).transform.position.y; int index = what == "the key" ? 1 : what == "the sheet" ? 2 : 0;
                            Require(shown && high > 0.2f && high < (crouched ? 1.1f : 2), what + " shows " + high + " m over the feet");
                            if (round == 0) bodyHigh[index] = high; else if (!crouched) Require(Mathf.Abs(bodyHigh[index] / high - 0.55f) < 0.04f, what + " is " + bodyHigh[index] + " m high at a crouched body and " + high + " m at a standing one");
                            else Require(Mathf.Abs(bodyHigh[index] - high) < 0.03f, what + " goes down again: " + high);
                        }
                    }
                    int part = slot == Worker ? 2 : slot == Carrier ? 1 : 0;
                    if (Once(part, 4.7f)) High(0, true);
                    if (Once(part + 1, 6.4f)) High(1, false);
                    if (Once(part + 2, 8.1f)) High(2, true);
                    if (Once(part + 3, 9.1f) && (slot == Worker || slot == Carrier)) local.SendTestStonePut();
                    if (t < 10.6f) break;
                    Require(board.Lies(StoneThing.Glasses) && board.Lies(StoneThing.Sheet), "G puts both down");
                    RequireKeys("after the crouch");
                    done = true;
                    break;
                }
                case "crouch-watch":
                    // Client 3 is back as a spectator and watches client 2: the picture goes down with them.
                    if (first && slot == 0) Put(Worker, InRow(24), "the place in Cell Row");
                    if (slot == Worker) crouch = Down(1, 3.4f);
                    sends = !local.RejoinedSpectator;
                    if (slot == Carrier)
                    {
                        if (Once(0, 0.4f)) Require(local.RejoinedSpectator && local.SelectSpectatorTarget(ids[Worker]), "client 3 is back and watches client 2");
                        float eye = local.LocalCamera.transform.position.y - worker.transform.position.y;
                        if (Down(2.2f, 3.2f)) Require(Mathf.Abs(eye - 0.9f) < 0.03f, "the spectator looks from " + eye + " m over a crouched survivor's feet");
                        if (Down(4.6f, 5)) Require(Mathf.Abs(eye - 1.65f) < 0.03f, "the spectator looks from " + eye + " m over a standing survivor's feet");
                    }
                    if (Down(2.2f, 3.2f)) RequireBody(Worker, true, "watched");
                    if (t < 5) break;
                    RequireBody(Worker, false, "watched");
                    done = true;
                    break;
                case "crouch-client-monster":
                {
                    // Another round, in which a client is the monster and the host a survivor. The host crouches, its own picture goes down, and the
                    // client's lunge hits it.
                    int hunter = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster);
                    Require(hunter > 0, "a client is the monster: " + hunter);
                    if (first && slot == 0) { Put(0, InRow(24), "the host's place in Cell Row"); Put(hunter, InRow(28), "the monster's place in Cell Row"); }
                    if (slot == 0) crouch = t > 0.7f && t < 5;
                    if (slot == hunter) { yaw = 270; if (Once(0, 2.4f)) Require(local.SendTestLunge(Run.Stamp), "the client's lunge"); }
                    if (Down(1.6f, 2.2f)) { RequireBody(0, true, "the host crouches"); Require(Player(0).Life.Condition == SurvivorCondition.Healthy, "the host is healthy before the lunge"); }
                    if (Down(4.2f, 4.8f)) { RequireBody(0, true, "the host is hit"); Require(Player(0).Life.Condition == SurvivorCondition.Injured, "the client's lunge injures the crouched host: " + Player(0).Life.Condition); }
                    if (t < 6.4f) break;
                    RequireBody(0, false, "the host stands up");
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown crouch step " + command);
                    break;
            }
            if (sends && local.Life.IsFree && !local.RejoinedSpectator && !local.UsingCctvStation) local.SubmitTestInput(axes, yaw, pitch, sprint, crouch);
            else if (sends && slot == Searcher && command == "crouch-caught") local.SubmitTestInput(Vector2.zero, yaw, pitch, false, true);
            if (done) Ack();
            return true;
        }
#endif
    }
}
