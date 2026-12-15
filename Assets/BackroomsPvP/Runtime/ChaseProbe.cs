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
        private double chaseMoveAt, chaseStopAt;
        private float chaseFraction;
        private readonly float[] chaseFixedTimes = new float[6];
        private readonly Vector3[] chaseSamples = new Vector3[12];
        private readonly float[] chaseSpeeds = new float[6];

        private bool StepChase()
        {
            if (!command.StartsWith("chase-", StringComparison.Ordinal)) return false;
            if (chaseSequence != sequence) { chaseSequence = sequence; chaseHitAt = -1; chaseFeedback = -1; chaseIndex = 0; Array.Clear(chaseSpeeds, 0, chaseSpeeds.Length); chaseMoveAt = chaseStopAt = -1; chaseFraction = -1; chasePath = 0; Array.Clear(chaseSamples, 0, chaseSamples.Length); }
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
                case "chase-sprint": ChaseSprint(); return true;
                case "chase-sprint-timeout": ChaseSprintTimeout(); return true;
                case "chase-sprint-denied": ChaseSprintDenied(); return true;
                default:
                    if (StepLunge()) return true;
                    if (StepFootsteps()) return true;
                    throw new InvalidOperationException("unknown chase command " + command);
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
        // The host times each speed over the middle 0.5 s of each 1.2 s walk, so input latency does not count, and divides
        // by the physics time between the samples.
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
                    chaseFixedTimes[k] = Time.fixedTime; // Positions change only on physics steps.
                    chaseSamples[k * 2] = Player(monsterSlot).transform.position;
                    chaseSamples[k * 2 + 1] = Player(targetSlot).transform.position;
                    if (k % 2 == 1)
                    {
                        int walk = k / 2;
                        float seconds = chaseFixedTimes[k] - chaseFixedTimes[k - 1];
                        chaseSpeeds[walk * 2] = Flat(chaseSamples[k * 2 - 2], chaseSamples[k * 2]) / seconds;
                        chaseSpeeds[walk * 2 + 1] = Flat(chaseSamples[k * 2 - 1], chaseSamples[k * 2 + 1]) / seconds;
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

        // The sprinter starts in the south of the start room, clear of everyone else. The shifting wall crosses the room's
        // south strip at x = -5.6, so a long sprint runs in a circle and the host adds up the path.
        private static readonly Vector3 SprintStart = new Vector3(-11.5f, 0.1f, -3.2f);
        private const float CircleDegreesPerSecond = 120;
        private float chasePath;
        private void PlaceForSprint()
        {
            PlaceForChase(new Vector3(-16, 0.1f, 2.5f), SprintStart);
            Player(2).ResetForRunOnServer(Run.CctvStationUsePosition);
            Player(3).ResetForRunOnServer(new Vector3(-16, 0.1f, 0.5f));
        }

        // Records on the host when the sprinter first moves and the last moment it moved. The host renders faster
        // than physics, so a frame without movement does not mean a stop.
        private void TrackSprinter()
        {
            Vector3 now = Player(targetSlot).transform.position;
            if (chaseMoveAt < 0 && Flat(now, SprintStart) > 0.05f) { chaseMoveAt = Elapsed; chaseSamples[0] = now; }
            if (chaseMoveAt >= 0 && Flat(now, chaseSamples[1]) > 0.001f) chaseStopAt = Elapsed;
            if (chaseMoveAt >= 0 && chaseSamples[1] != Vector3.zero) chasePath += Flat(now, chaseSamples[1]);
            chaseSamples[1] = now;
        }

        // Shift held while standing does not drain, and the station does not drain either. Then a 4.5 s sprint:
        // 3 s at sprint speed, then walking while Shift stays held, because an empty bar needs 1 s back first.
        // After 13 s of rest the bar is full again.
        private void ChaseSprint()
        {
            Require(monsterSlot == 0 && targetSlot == 1, "chase steps expect the host as the monster");
            if (slot == 0 && !acted) { acted = true; PlaceForSprint(); }
            double t = Elapsed;
            if (slot == targetSlot)
            {
                bool still = t >= 1.0 && t < 3.0, run = t >= 3.0 && t < 7.5;
                float yaw = run ? 90 - CircleDegreesPerSecond * (float)(t - 3.0) : 90;
                if (still || run) Local.SubmitTestInput(run ? Vector2.up : Vector2.zero, yaw, 0, true);
                if (t >= 2.9 && chaseFraction < 0)
                {
                    chaseFraction = Local.StaminaFraction;
                    Require(chaseFraction >= 0.99f, "Shift held while standing drained stamina to " + chaseFraction);
                }
                if (t >= 6.2 && !sampled)
                {
                    sampled = true;
                    Require(Local.StaminaFraction <= 0.01f && !Local.Sprinting, "stamina is not empty 3.2 s into the sprint: " + Local.StaminaFraction);
                }
                if (t < 20.5) return;
                Debug.Log($"[BPVP-CHASE] sprint: stamina {Local.StaminaFraction:0.00} after 13 s of rest");
                Require(Local.StaminaFraction >= 0.99f, "stamina is not full after 13 s of rest: " + Local.StaminaFraction);
                Ack(); return;
            }
            if (slot == 2)
            {
                if (t >= 0.9 && !selected) { selected = true; Require(Local.SendTestInteraction(Run.NetworkObject, Run.CctvStationFacingYaw), "station entry"); }
                if (t >= 1.2 && t < 3.0) Local.SubmitTestInput(Vector2.up, Run.CctvStationFacingYaw, 0, true);
                if (t >= 2.9 && !sampled)
                {
                    sampled = true;
                    Require(Local.UsingCctvStation && Local.StaminaFraction >= 0.99f, "Shift at the CCTV station drained stamina to " + Local.StaminaFraction);
                    Require(Local.TryLeaveCctvStation(), "station exit");
                }
                if (t >= 3.5 && !Local.UsingCctvStation) Ack();
                return;
            }
            if (slot != 0) { if (t > 1) Ack(); return; }
            TrackSprinter();
            if (chaseMoveAt >= 0 && Elapsed - chaseMoveAt >= 3.0 && chaseSpeeds[0] == 0) chaseSpeeds[0] = chasePath;
            if (chaseMoveAt >= 0 && Elapsed - chaseMoveAt >= 4.5 && chaseSamples[3] == Vector3.zero)
            {
                chaseSamples[3] = Player(targetSlot).transform.position;
                float sprint = chaseSpeeds[0], after = chasePath - chaseSpeeds[0];
                Debug.Log($"[BPVP-CHASE] sprint: {sprint:0.00} m in the first 3 s, {after:0.00} m in the next 1.5 s with Shift held");
                Vector3 end = Player(targetSlot).transform.position + Vector3.up;
                if (Physics.Raycast(end, Player(targetSlot).transform.forward, out var block, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    Debug.Log($"[BPVP-CHASE] sprint lane blocked at {end} by {block.collider.name} ({block.collider.transform.parent?.name}); station at {Run.CctvStationUsePosition}");
                Require(Mathf.Abs(sprint - 16.5f) <= 0.8f, "the first 3 s of sprint covered " + sprint + " m, expected 16.5");
                Require(Mathf.Abs(after - 6f) <= 0.5f, "after the bar ran out the survivor covered " + after + " m in 1.5 s, expected 6");
            }
            if (t >= 20.5 && chaseSamples[3] != Vector3.zero) Ack();
        }

        // The client stops sending input mid-sprint (alt-tab, freeze). The host stops the sprint after the 0.25 s
        // input timeout, and stamina refills after the delay.
        private void ChaseSprintTimeout()
        {
            Require(monsterSlot == 0 && targetSlot == 1, "chase steps expect the host as the monster");
            if (slot == 0 && !acted) { acted = true; PlaceForSprint(); }
            double t = Elapsed;
            if (slot == targetSlot)
            {
                if (t >= 1.0 && t < 2.0) Local.SubmitTestInput(Vector2.up, 90 - CircleDegreesPerSecond * (float)(t - 1.0), 0, true);
                Local.SuspendTestInputSending = t >= 2.0 && t < 3.0;
                if (t >= 3.0 && chaseFraction < 0)
                {
                    chaseFraction = Local.StaminaFraction;
                    Require(!Local.Sprinting && chaseFraction < 0.75f, "the sprint did not stop or did not drain: " + chaseFraction);
                }
                if (t < 5.0) return;
                Debug.Log($"[BPVP-CHASE] sprint timeout: stamina {chaseFraction:0.00} at the stop, {Local.StaminaFraction:0.00} two seconds later");
                Require(Local.StaminaFraction > chaseFraction + 0.05f, "stamina did not refill after the input stopped");
                Ack(); return;
            }
            if (slot != 0) { if (t > 1) Ack(); return; }
            TrackSprinter();
            if (t < 5.0 || chaseMoveAt < 0) return;
            double ran = chaseStopAt - chaseMoveAt;
            Debug.Log($"[BPVP-CHASE] sprint timeout: the survivor moved for {ran:0.00} s after 1.0 s of input");
            Require(ran >= 0.9 && ran <= 1.4, "the host kept the sprint " + ran + " s after 1 s of input");
            Ack();
        }

        // Shift does nothing for the monster, and a backward sprint is a backward walk that does not drain.
        private void ChaseSprintDenied()
        {
            Require(monsterSlot == 0 && targetSlot == 1, "chase steps expect the host as the monster");
            if (slot == 0 && !acted) { acted = true; PlaceForSprint(); }
            double t = Elapsed;
            if (slot == monsterSlot || slot == targetSlot)
            {
                bool walk = t >= 1.0 && t < 2.2;
                Local.SubmitTestInput(walk ? (slot == targetSlot ? Vector2.down : Vector2.up) : Vector2.zero, slot == targetSlot ? 270 : 90, 0, walk);
            }
            if (slot == targetSlot)
            {
                if (t < 2.5) return;
                Require(Local.StaminaFraction >= 0.99f, "a backward sprint drained stamina to " + Local.StaminaFraction);
                Ack(); return;
            }
            if (slot != 0) { if (t > 1) Ack(); return; }
            if (t >= 1.5 && chaseIndex == 0) { chaseIndex = 1; chaseFixedTimes[0] = Time.fixedTime; chaseSamples[0] = Player(monsterSlot).transform.position; chaseSamples[1] = Player(targetSlot).transform.position; }
            if (t >= 2.0 && chaseIndex == 1)
            {
                chaseIndex = 2;
                float seconds = Time.fixedTime - chaseFixedTimes[0];
                float monster = Flat(chaseSamples[0], Player(monsterSlot).transform.position) / seconds;
                float survivor = Flat(chaseSamples[1], Player(targetSlot).transform.position) / seconds;
                Debug.Log($"[BPVP-CHASE] sprint denied: monster {monster:0.00} m/s with Shift, survivor backwards {survivor:0.00} m/s with Shift");
                Require(Mathf.Abs(monster - 4.8f) <= 0.3f, "the monster sprinted: " + monster + " m/s");
                Require(Mathf.Abs(survivor - 2.4f) <= 0.25f, "a backward sprint was faster than walking: " + survivor + " m/s");
            }
            if (t >= 2.5 && chaseIndex == 2) Ack();
        }
    }
}
#endif
