using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The host's choice of the monster's speed (decision 137), in the tests of the finds and of the layout choice.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool speedChosen;                        // what the test has chosen last, on every computer
        private int speedStage, speedSteps; private readonly Vector3[] speedAt = new Vector3[4]; private float speedFixed; private Vector3 speedFirstStep, speedLastStep;
        private bool speedTold;

        private bool StepNewFloorSpeed()
        {
            if (command == null || !command.StartsWith("speed-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            float t = (float)Elapsed; bool first = !acted; acted = true;
            if (first) { speedStage = 0; speedSteps = -1; speedFixed = 0; speedTold = false; }
            switch (command)
            {
                case "speed-choice":
                case "speed-back":
                    // In the lobby. A client that asks for it changes nothing; then the host chooses, and every computer reads it.
                    Require(!Run.PvpRunning && Run.PvpEnabled, "the speed is chosen in the lobby");
                    if (first) speedChosen = command == "speed-choice";
                    // A client can begin this step some tenths of a second after the host.
                    if (slot != 0 && t < 0.4f) { Require(!Run.TryChooseFastMonster(speedChosen) && Run.Lobby.FastMonster != speedChosen, "a client chooses the monster's speed"); return true; }
                    if (t < 1.2f) return true;
                    if (slot == 0 && !speedTold) { speedTold = true; Require(Run.TryChooseFastMonster(speedChosen), "the host chooses the monster's speed"); }
                    if (Run.Lobby.FastMonster != speedChosen || t < 2) return true;
                    Require(Run.TestMonsterSpeedLine == "Monster speed: " + (speedChosen ? "5.0" : "4.8") + " m/s" && Run.Lobby.Count == 4, "the lobby reads: " + Run.TestMonsterSpeedLine);
                    Ack();
                    return true;
                case "speed-second-floor":
                    // The choice goes along to the second floor of a journey.
                    if (t < 0.4f) return true;
                    Require(Run.PvpRunning && Run.Lobby.Floor == 2 && Run.Lobby.FastMonster && Run.MonsterWalk == 5, "the monster's speed on the second floor: " + Run.Lobby.Floor + ", " + Run.MonsterWalk);
                    Ack();
                    return true;
                case "speed-new-session":
                    // The last session ended with 5.0 m/s. A new one begins with 4.8.
                    if (t < 0.4f) return true;
                    Require(!Run.PvpRunning && Run.PvpEnabled && !Run.Lobby.FastMonster && Run.TestMonsterSpeedLine == "Monster speed: 4.8 m/s", "a new session begins with: " + Run.TestMonsterSpeedLine);
                    Ack();
                    return true;
                default:
                    break;
            }
            // The monster and a survivor walk side by side, forward and then backwards. The host divides by the physics time between two samples.
            // On the new floor there is room for enough steps to measure the monster's stride on every other computer.
            Require(Run.PvpRunning && Run.Lobby.FastMonster == speedChosen, "the round keeps the host's choice: " + Run.Lobby.FastMonster);
            bool here = Run.Lobby.Layout == FloorLayouts.NewFloorOne; float forward = here ? 4 : 1.2f, walk = speedChosen ? 5 : 4.8f;
            int hunter = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster), runner = hunter == 2 ? 1 : 2; var monster = Player(hunter);
            if (first && slot == 0)
            {
                Require(!Run.TryChooseFastMonster(!speedChosen) && Run.Lobby.FastMonster == speedChosen, "the speed changes in the middle of a round");
                for (int i = 0, others = 0; i < 4; i++)
                    Player(i).ResetForRunOnServer(i == hunter || i == runner ? here ? new Vector3(13, 0.1f, i == hunter ? 73 : 75) : new Vector3(-11, 0.1f, i == hunter ? 0 : -1.5f) :
                        here ? InRow(24 + 1.5f * others++) : new Vector3(-9 + i, 0.1f, -3));
            }
            if (local.Life.IsFree) local.SubmitTestInput(slot != hunter && slot != runner ? Vector2.zero : t > 1 && t < 1 + forward ? Vector2.up : t > 1.4f + forward && t < 2.6f + forward ? Vector2.down : Vector2.zero, 90);
            if (slot == 0)
            {
                float[] at = { 1.5f, 0.8f + forward, 1.9f + forward, 2.4f + forward };
                if (speedStage < at.Length && t >= at[speedStage])
                {
                    int k = speedStage++;
                    if (k % 2 == 1)
                    {
                        float seconds = Time.fixedTime - speedFixed, hunts = Flat(speedAt[0], monster.transform.position) / seconds, walks = Flat(speedAt[1], Player(runner).transform.position) / seconds, back = k == 3 ? 0.6f : 1;
                        Debug.Log($"[BPVP-NEW-FLOOR-FINDS] {command}: {(k == 3 ? "backwards" : "forward")} monster {hunts:0.000}, survivor {walks:0.000} m/s");
                        Require(Mathf.Abs(hunts - walk * back) < 0.05f && Mathf.Abs(walks - 4 * back) < 0.05f, (k == 3 ? "backwards" : "forward") + " the monster walks " + hunts + " m/s and the survivor " + walks);
                    }
                    speedFixed = Time.fixedTime; speedAt[0] = monster.transform.position; speedAt[1] = Player(runner).transform.position;
                }
            }
            if (here && slot != hunter && t < 0.9f + forward)
            {
                int steps = monster.FootstepsHeard;
                if (speedSteps < 0) { speedSteps = steps; speedStage = 0; }
                else if (steps > speedSteps) { speedSteps = steps; speedLastStep = monster.transform.position; if (speedStage++ == 0) speedFirstStep = speedLastStep; }
            }
            if (t < 3 + forward) return true;
            if (here && slot != hunter)
            {
                float stride = Flat(speedFirstStep, speedLastStep) / Mathf.Max(1, speedStage - 1);
                Require(speedStage >= 7 && Mathf.Abs(stride - 1.6f * walk / 4) < 0.035f, "this computer hears a step of the monster every " + stride + " m, " + speedStage + " steps");
            }
            Ack();
            return true;
        }
#endif
    }
}
