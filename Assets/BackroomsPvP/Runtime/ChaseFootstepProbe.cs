#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace BackroomsPvP
{
    // Four-player footstep checks (decision 097). Every client counts what its own player hears from each source.
    public sealed partial class CctvLifecycleProbe
    {
        // Survivor A (slot 1) walks east along the south wall of the start room, then sprints back west.
        // Slot 2 listens about 6 m away, the monster about 9 m away, and slot 3 about 13 m away in the corridor north
        // of the room: beyond walking range (12 m), inside sprinting range (18 m).
        private static readonly Vector3 StepWest = new Vector3(-15, 0.1f, -4.2f), FarListener = new Vector3(-12, 0.1f, 9.0f);
        private readonly int[] stepCounts = new int[8];
        private int stepSequence = -1, stepWindow;

        private bool StepFootsteps()
        {
            switch (command)
            {
                case "chase-footsteps": ChaseFootsteps(); return true;
                case "chase-footsteps-eliminated": ChaseFootstepsEliminated(); return true;
                default: return false;
            }
        }

        private void BeginStepCount()
        {
            if (stepSequence == sequence) return;
            stepSequence = sequence; stepWindow = 0;
            for (int i = 0; i < stepCounts.Length; i++) stepCounts[i] = -1;
        }

        // Records this client's counts of A's steps (slot 1) and the monster's steps at the start of each window.
        private void MarkSteps(int window, double at)
        {
            if (stepWindow != window || Elapsed < at) return;
            stepCounts[window * 2] = Player(1).FootstepsHeard; stepCounts[window * 2 + 1] = Player(0).FootstepsHeard;
            stepWindow++;
        }
        private int AHeard(int window) => stepCounts[window * 2 + 2] - stepCounts[window * 2];
        private int MonsterHeard(int window) => stepCounts[window * 2 + 3] - stepCounts[window * 2 + 1];

        // A walks 6 m (1.0-2.5 s), sprints 6 m back (3.5-4.6 s), stands 2 s, then the monster walks 7.2 m (7.6-9.1 s).
        // Both walks last 1.5 s: walking survivors and the monster must sound the same, so they make as many steps.
        // The windows leave gaps, so a step that arrives a little late still lands in its own window.
        private void ChaseFootsteps()
        {
            Require(monsterSlot == 0, "footstep steps expect the host as the monster");
            BeginStepCount();
            double t = Elapsed;
            if (slot == 0 && !acted)
            {
                acted = true;
                Require(Physics.Raycast(FarListener + Vector3.up, Vector3.down, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                    "no floor under the far listener");
                for (int i = 1; i < 4; i++) Require(Player(i).Life.IsFree, "footsteps need free survivors");
                Player(0).ResetForRunOnServer(new Vector3(-9.5f, 0.1f, 3.5f));
                Player(1).ResetForRunOnServer(StepWest);
                Player(2).ResetForRunOnServer(new Vector3(-12, 0.1f, 1.5f));
                Player(3).ResetForRunOnServer(FarListener);
            }
            if (slot == 1)
            {
                bool walk = t >= 1.0 && t < 2.5, sprint = t >= 3.5 && t < 4.6;
                // Ends facing east, so the next steps can capture A from behind.
                Local.SubmitTestInput(walk || sprint ? Vector2.up : Vector2.zero, sprint ? 270 : 90, 0, sprint);
            }
            if (slot == 0) Local.SubmitTestInput(t >= 7.6 && t < 9.1 ? Vector2.up : Vector2.zero, 270);
            // Slot 2 rescues A in the next steps from just south of Holding, so it ends looking north.
            if (slot == 2) Local.SubmitTestInput(Vector2.zero, 0);
            MarkSteps(0, 0.9); MarkSteps(1, 3.2); MarkSteps(2, 5.0); MarkSteps(3, 5.2);
            if (t < 9.8) return;
            // Windows: 0 = A walks, 1 = A sprints, 2 = gap, then A stands from 5.2 s to the end and the monster walks.
            int walkHeard = AHeard(0), sprintHeard = AHeard(1), still = Player(1).FootstepsHeard - stepCounts[6];
            int monsterHeard = Player(0).FootstepsHeard - stepCounts[7];
            Debug.Log($"[BPVP-CHASE] footsteps slot={slot}: A walking {walkHeard}, A sprinting {sprintHeard}, A standing {still}, monster walking {monsterHeard}");
            Require(still == 0, "slot " + slot + " heard " + still + " steps from a survivor standing still");
            if (slot == 0 || slot == 2) Require(walkHeard >= 3, "slot " + slot + " heard " + walkHeard + " of A's walking steps, expected 3 or more");
            if (slot == 3)
            {
                Require(walkHeard == 0, "the listener 13 m away heard " + walkHeard + " walking steps");
                Require(sprintHeard >= 2, "the listener 13 m away heard " + sprintHeard + " sprinting steps, expected 2 or more");
            }
            if (slot == 2 || slot == 3) Require(monsterHeard >= 3, "slot " + slot + " heard " + monsterHeard + " of the monster's steps");
            if (slot == 2) Require(monsterHeard == walkHeard, "the monster walking 1.5 s made " + monsterHeard + " steps, a survivor " + walkHeard + ": the rhythm tells them apart");
            if (slot == 1) Require(walkHeard == 0 && sprintHeard == 0, "a player's own steps were counted");
            Ack();
        }

        // An eliminated spectator (slot 1) hears no steps and no growl. Slot 3 stands near the same spots as a control.
        private void ChaseFootstepsEliminated()
        {
            BeginStepCount();
            double t = Elapsed;
            if (slot == 0 && !acted)
            {
                acted = true;
                Require(Player(1).Life.Condition == SurvivorCondition.Eliminated, "slot 1 should be eliminated");
                Player(1).ResetForRunOnServer(new Vector3(-13, 0.1f, 2));
                Player(0).ResetForRunOnServer(new Vector3(-15, 0.1f, 1));
                Player(2).ResetForRunOnServer(new Vector3(-15, 0.1f, -2));
                Player(3).ResetForRunOnServer(new Vector3(-11, 0.1f, 3.5f));
            }
            if (t >= 0.8 && stepCounts[0] < 0) { stepCounts[0] = Player(2).FootstepsHeard; stepCounts[1] = Player(0).GrowlsHeard; }
            if (slot == 2) Local.SubmitTestInput(t >= 1.0 && t < 2.5 ? Vector2.up : Vector2.zero, 90);
            if (slot == 0)
            {
                Local.SubmitTestInput(Vector2.zero, 90);
                if (t >= 3.0 && !selected) { selected = true; Require(Local.SendTestLunge(Run.Stamp), "lunge request"); }
            }
            if (t < 4.5) return;
            int steps = Player(2).FootstepsHeard - stepCounts[0], growls = Player(0).GrowlsHeard - stepCounts[1];
            Debug.Log($"[BPVP-CHASE] footsteps eliminated slot={slot}: steps {steps}, growls {growls}, at {Flat(Local.transform.position, Player(2).transform.position):0.0} m");
            if (slot == 1) Require(steps == 0 && growls == 0, "an eliminated spectator heard " + steps + " steps and " + growls + " growls");
            if (slot == 3) Require(steps >= 3 && growls == 1, "the control listener heard " + steps + " steps and " + growls + " growls");
            Ack();
        }
    }
}
#endif
