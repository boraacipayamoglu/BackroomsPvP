#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Four-player chase checks (decision 097). The command list is Scripts/ChaseFixtureCommands.txt.
    // The host (slot 0) is the monster after start-client, so every timed measurement runs on the host's clock.
    public sealed partial class CctvLifecycleProbe
    {
        private int chaseSequence = -1;
        private double chaseHitAt;
        private int chaseFeedback, chaseIndex;
        private readonly Vector3[] chaseSamples = new Vector3[12];
        private readonly float[] chaseSpeeds = new float[6];

        private bool StepChase()
        {
            if (!command.StartsWith("chase-", StringComparison.Ordinal)) return false;
            if (chaseSequence != sequence) { chaseSequence = sequence; chaseHitAt = -1; chaseFeedback = -1; chaseIndex = 0; Array.Clear(chaseSamples, 0, chaseSamples.Length); }
            switch (command)
            {
                case "chase-baseline":
                    if (Local == null || Run == null || !Run.PvpRunning || Elapsed < 0.5) return true;
                    int players = 0;
                    foreach (var p in FindObjectsByType<LanPlayer>()) if (p.IsSpawned) players++;
                    Require(players == 4 && Run.HasChaseSettings, "four players and the chase settings");
                    Ack(); return true;
                case "chase-speeds": ChaseSpeeds(); return true;
                case "chase-injury-stop": ChaseInjuryStop(); return true;
                default: throw new InvalidOperationException("unknown chase command " + command);
            }
        }

        // Places every player for a chase step. The other two survivors stand out of the way at z = -3.
        private void PlaceForChase(Vector3 monster, Vector3 survivor)
        {
            for (int i = 0; i < 4; i++)
                Player(i).ResetForRunOnServer(i == monsterSlot ? monster : i == targetSlot ? survivor : new Vector3(-9 + i, 0.1f, -3));
        }

        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        // The monster and one survivor walk side by side, 1.5 m apart: forward, backwards, then diagonally backwards.
        // The host times each speed over the middle 0.5 s of each 1.2 s walk, so input latency does not count.
        private void ChaseSpeeds()
        {
            Require(monsterSlot == 0 && targetSlot == 1, "chase steps expect the host as the monster");
            if (slot == 0 && !acted) { acted = true; PlaceForChase(new Vector3(-11, 0.1f, 0), new Vector3(-11, 0.1f, -1.5f)); }
            double t = Elapsed;
            if (slot == monsterSlot || slot == targetSlot)
            {
                Vector2 axes = t >= 1.0 && t < 2.2 ? Vector2.up : t >= 2.4 && t < 3.6 ? Vector2.down :
                    t >= 3.8 && t < 5.0 ? new Vector2(-1, -1).normalized : Vector2.zero;
                Local.SubmitTestInput(axes, 90);
            }
            if (slot == 0)
            {
                double[] at = { 1.5, 2.0, 2.9, 3.4, 4.3, 4.8 };
                if (chaseIndex < at.Length && t >= at[chaseIndex])
                {
                    int k = chaseIndex++;
                    chaseSamples[k * 2] = Player(monsterSlot).transform.position;
                    chaseSamples[k * 2 + 1] = Player(targetSlot).transform.position;
                    if (k % 2 == 1)
                    {
                        int walk = k / 2;
                        chaseSpeeds[walk * 2] = Flat(chaseSamples[k * 2 - 2], chaseSamples[k * 2]) / 0.5f;
                        chaseSpeeds[walk * 2 + 1] = Flat(chaseSamples[k * 2 - 1], chaseSamples[k * 2 + 1]) / 0.5f;
                    }
                }
            }
            if (t < 5.3) return;
            if (slot == 0)
            {
                float monsterForward = chaseSpeeds[0], survivorForward = chaseSpeeds[1];
                float monsterBack = chaseSpeeds[2], survivorBack = chaseSpeeds[3];
                float monsterDiagonal = chaseSpeeds[4], survivorDiagonal = chaseSpeeds[5];
                Debug.Log($"[BPVP-CHASE] speeds monster forward={monsterForward:0.00} back={monsterBack:0.00} diagonal={monsterDiagonal:0.00}; " +
                    $"survivor forward={survivorForward:0.00} back={survivorBack:0.00} diagonal={survivorDiagonal:0.00} m/s");
                Require(Mathf.Abs(survivorForward - 4.0f) <= 0.3f, "survivor walks forward at 4.0 m/s, measured " + survivorForward);
                Require(Mathf.Abs(monsterForward - 4.8f) <= 0.3f, "monster walks forward at 4.8 m/s, measured " + monsterForward);
                Require(Mathf.Abs(survivorBack - 2.4f) <= 0.25f, "survivor walks backwards at 2.4 m/s, measured " + survivorBack);
                Require(Mathf.Abs(monsterBack - 2.88f) <= 0.25f, "monster walks backwards at 2.88 m/s, measured " + monsterBack);
                Require(Mathf.Abs(survivorDiagonal - 0.6f * survivorForward) <= 0.25f, "survivor diagonal backwards is 60%, measured " + survivorDiagonal);
                Require(Mathf.Abs(monsterDiagonal - 0.6f * monsterForward) <= 0.25f, "monster diagonal backwards is 60%, measured " + monsterDiagonal);
            }
            Ack();
        }

        // A seen hit injures the survivor and stops the monster: walk input does nothing and a second swing is refused.
        // The monster walks again after the stop ends.
        private void ChaseInjuryStop()
        {
            Require(monsterSlot == 0 && targetSlot == 1, "chase steps expect the host as the monster");
            var target = Player(targetSlot);
            if (slot == targetSlot) { Local.SubmitTestInput(Vector2.zero, 270); if (target.Life.Condition == SurvivorCondition.Injured && Elapsed > 1.2) Ack(); return; }
            if (slot != monsterSlot) { if (Elapsed > 1.2) Ack(); return; }
            if (!acted) { acted = true; PlaceForChase(new Vector3(-11, 0.1f, 0), new Vector3(-9.5f, 0.1f, 0)); }
            if (chaseHitAt < 0)
            {
                if (Elapsed >= 0.9 && !selected) { selected = true; Local.SendTestRawAttack(90, 0, Run.Stamp); }
                if (target.Life.Condition == SurvivorCondition.Injured) chaseHitAt = Elapsed;
                else if (Elapsed > 3) Require(false, "the first swing did not injure the facing survivor (" + target.Life.Condition + ")");
                return;
            }
            double since = Elapsed - chaseHitAt;
            var monster = Local;
            bool stopWindow = since >= 0.2 && since < 1.8, walkAgain = since >= 2.2 && since < 2.8;
            monster.SubmitTestInput(stopWindow || walkAgain ? Vector2.down : Vector2.zero, 90);
            if (since >= 0.2 && chaseSamples[0] == Vector3.zero) chaseSamples[0] = monster.transform.position;
            if (since >= 1.0 && chaseFeedback < 0) { chaseFeedback = monster.AttackFeedbackCount; monster.SendTestRawAttack(90, 0, Run.Stamp); }
            if (since >= 1.8 && chaseSamples[1] == Vector3.zero)
            {
                chaseSamples[1] = monster.transform.position;
                float moved = Flat(chaseSamples[0], chaseSamples[1]);
                Debug.Log($"[BPVP-CHASE] injury stop: monster moved {moved:0.000} m while stopped; feedback {chaseFeedback}->{monster.AttackFeedbackCount}");
                Require(moved < 0.1f, "the monster moved " + moved + " m during the injury stop");
                Require(monster.AttackFeedbackCount == chaseFeedback && target.Life.Condition == SurvivorCondition.Injured,
                    "a second swing during the injury stop was not refused");
            }
            if (since >= 2.3 && chaseSamples[2] == Vector3.zero) chaseSamples[2] = monster.transform.position;
            if (since < 2.75) return;
            float after = Flat(chaseSamples[2], monster.transform.position);
            Debug.Log($"[BPVP-CHASE] after the stop the monster moved {after:0.00} m in 0.45 s");
            Require(after > 0.5f, "the monster did not walk again after the injury stop (moved " + after + " m)");
            Ack();
        }
    }
}
#endif
