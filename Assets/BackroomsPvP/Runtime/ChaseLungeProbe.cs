#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Four-player lunge checks (decision 097). The host (slot 0) is the monster, so its own clock times every phase.
    // The monster lunges east from x = -15 along z = 0 in the start room. Bystanders stand at z = -3.
    public sealed partial class CctvLifecycleProbe
    {
        private static readonly Vector3 LungeStart = new Vector3(-15, 0.1f, 0), LungeAhead = new Vector3(-11.5f, 0.1f, 0);
        private readonly double[] lungeAt = new double[4];
        private LungePhase lungeLast;
        private int lungeSequence = -1, lungeCount;
        private double lungeMark;
        private float lungeMinX;

        private bool StepLunge()
        {
            switch (command)
            {
                case "chase-lunge-miss": BeginLungeStep(); ChaseLungeMiss(); return true;
                case "chase-lunge-wall": BeginLungeStep(); ChaseLungeWall(); return true;
                case "chase-defense": BeginLungeStep(); ChaseDefense(); return true;
                case "chase-lunge-denied": BeginLungeStep(); ChaseLungeDenied(); return true;
                case "chase-lunge-seen": BeginLungeStep(); ChaseLungeSeen(); return true;
                case "chase-lunge-hit": BeginLungeStep(); ChaseLungeHit(); return true;
                case "chase-lunge-protected": BeginLungeStep(); ChaseLungeProtected(); return true;
                case "chase-lunge-reset": BeginLungeStep(); ChaseLungeReset(); return true;
                default: return false;
            }
        }

        private void BeginLungeStep()
        {
            Require(monsterSlot == 0, "lunge steps expect the host as the monster");
            if (lungeSequence == sequence) return;
            lungeSequence = sequence; lungeLast = LungePhase.Ready; lungeCount = -1; lungeMark = -1; lungeMinX = float.MaxValue;
            for (int i = 0; i < 4; i++) lungeAt[i] = -1;
        }

        // Host: when the monster's lunge first enters each phase. Ready counts only on re-entry.
        // Dash lengths come from the host's own count, because a frame can hold more than one physics step.
        private void TrackLunge()
        {
            var monster = Player(0);
            lungeMinX = Mathf.Min(lungeMinX, monster.transform.position.x);
            var phase = monster.LungePhaseOnServer;
            if (phase == lungeLast) return;
            lungeLast = phase;
            if (lungeAt[(int)phase] < 0) lungeAt[(int)phase] = Elapsed;
        }

        private double At(LungePhase phase) => lungeAt[(int)phase];

        // Places the monster and one survivor. Other free survivors stand at z = -3; imprisoned ones stay in Holding.
        private void PlaceLunge(Vector3 monster, int survivorSlot, Vector3 survivor)
        {
            for (int i = 0; i < 4; i++)
            {
                if (i != 0 && !Player(i).Life.IsFree) continue;
                Player(i).ResetForRunOnServer(i == 0 ? monster : i == survivorSlot ? survivor : new Vector3(-9 + i, 0.1f, -3));
            }
        }

        // The full dash in the open, from the saved numbers.
        private float FullDash => Run.Chase.Tuning.LungeDashSpeed * Run.Chase.Tuning.LungeDashSeconds;

        // No target: the dash covers its full length, then the monster stands 1.5 s although it holds walk input, and cannot swing.
        private void ChaseLungeMiss()
        {
            if (slot != 0) { if (Elapsed > 1) Ack(); return; }
            if (!acted) { acted = true; PlaceLunge(LungeStart, -1, default); }
            var monster = Local; double t = Elapsed, recover = At(LungePhase.Recover);
            TrackLunge();
            monster.SubmitTestInput(recover >= 0 && t >= recover + 0.05 ? Vector2.up : Vector2.zero, 90);
            if (t >= 0.5 && !selected) { selected = true; lungeMark = t; Require(monster.SendTestLunge(Run.Stamp), "lunge request"); }
            if (recover < 0) { Require(t < 3, "the lunge did not end in a miss"); return; }
            if (t >= recover + 0.1 && lungeCount < 0)
            {
                lungeCount = monster.AttackFeedbackCount; chaseSamples[0] = monster.transform.position;
                monster.SendTestRawAttack(90, 0, Run.Stamp);
            }
            if (t < recover + 1.4) return;
            float dash = monster.LastDashDistanceOnServer, still = Flat(chaseSamples[0], monster.transform.position);
            Debug.Log($"[BPVP-CHASE] lunge miss: warning {At(LungePhase.Dash) - lungeMark:0.00} s, dash {dash:0.00} m in {recover - At(LungePhase.Dash):0.00} s, then {still:0.000} m while stopped");
            Require(Mathf.Abs(dash - FullDash) <= 0.3f, "the dash covered " + dash + " m, expected " + FullDash);
            Require(still < 0.1f, "the monster walked " + still + " m during the miss stop");
            Require(monster.AttackFeedbackCount == lungeCount, "a swing during the miss stop was not refused");
            Ack();
        }

        // Facing the west wall 1.3 m away: the dash stops at the wall, never passes it, and the monster stands 1.5 s.
        private void ChaseLungeWall()
        {
            if (slot != 0) { if (Elapsed > 1) Ack(); return; }
            if (!acted) { acted = true; PlaceLunge(new Vector3(-15.6f, 0.1f, 0), -1, default); }
            var monster = Local; double t = Elapsed, recover = At(LungePhase.Recover);
            TrackLunge();
            // Walk input points back east, away from the wall, so a stop that fails would show.
            monster.SubmitTestInput(recover >= 0 && t >= recover + 0.05 ? Vector2.down : Vector2.zero, 270);
            if (t >= 0.5 && !selected) { selected = true; Require(monster.SendTestLunge(Run.Stamp), "lunge request"); }
            if (recover < 0) { Require(t < 3, "the lunge into the wall did not end in a miss"); return; }
            if (t >= recover + 0.1 && chaseSamples[0] == Vector3.zero) chaseSamples[0] = monster.transform.position;
            if (t >= recover + 1.4 && chaseSamples[1] == Vector3.zero) chaseSamples[1] = monster.transform.position;
            double ready = At(LungePhase.Ready);
            if (ready < 0) { Require(t < recover + 2.5, "the monster never left the miss stop"); return; }
            float dash = monster.LastDashDistanceOnServer, still = Flat(chaseSamples[0], chaseSamples[1]);
            Debug.Log($"[BPVP-CHASE] lunge wall: dash {dash:0.00} m, nearest x {lungeMinX:0.00} (wall face -17.29), stood {ready - recover:0.00} s, moved {still:0.000} m");
            Require(dash < 1.6f && lungeMinX > -17.29f, "the dash passed the wall face");
            Require(ready - recover >= 1.4 && ready - recover <= 1.7, "the miss stop lasted " + (ready - recover) + " s");
            Require(still < 0.1f, "the monster walked " + still + " m during the miss stop");
            Ack();
        }

        // Inside the active electrical zone the monster walks at half speed and dashes half as far.
        private void ChaseDefense()
        {
            if (slot != 0) { if (Elapsed > 1) Ack(); return; }
            var view = Run.GetComponentInChildren<DefensePresentation>(true);
            Require(view != null && view.IsBoundTo(Run), "defense zone");
            var area = view.Area; var frame = area.transform;
            Vector3 centre = (area.LocalMin + area.LocalMax) * 0.5f;
            Vector3 right = frame.TransformDirection(Vector3.right); right.y = 0; right.Normalize();
            float east = Mathf.Atan2(right.x, right.z) * Mathf.Rad2Deg;
            if (!acted)
            {
                acted = true;
                PlaceLunge(frame.TransformPoint(new Vector3(centre.x, 0.1f, centre.z)) - right * 1.2f, -1, default);
                Require(Run.ActivateDefenseOnServer(), "defense activation");
            }
            var monster = Local; double t = Elapsed;
            TrackLunge();
            monster.SubmitTestInput(t >= 0.8 && t < 1.8 ? Vector2.up : Vector2.zero, t < 2.0 ? east : east + 180);
            if (t >= 1.1 && chaseIndex == 0) { chaseIndex = 1; chaseSamples[0] = monster.transform.position; chaseSpeeds[0] = Time.fixedTime; }
            if (t >= 1.6 && chaseIndex == 1)
            {
                chaseIndex = 2;
                chaseSpeeds[1] = Flat(chaseSamples[0], monster.transform.position) / (Time.fixedTime - chaseSpeeds[0]);
            }
            if (t >= 2.2 && !selected) { selected = true; Require(monster.SendTestLunge(Run.Stamp), "lunge request"); }
            double recover = At(LungePhase.Recover);
            if (recover < 0) { Require(t < 4, "the lunge in the zone did not end"); return; }
            float dash = monster.LastDashDistanceOnServer;
            Debug.Log($"[BPVP-CHASE] defense zone: monster walks {chaseSpeeds[1]:0.00} m/s, dash {dash:0.00} m");
            Require(Run.DefenseActive && area.ContainsFeet(monster.transform.position), "the monster left the active zone");
            Require(Mathf.Abs(chaseSpeeds[1] - 2.4f) <= 0.3f, "the monster walked " + chaseSpeeds[1] + " m/s in the zone, expected 2.4");
            Require(Mathf.Abs(dash - FullDash / 2) <= 0.3f, "the dash in the zone covered " + dash + " m, expected " + FullDash / 2);
            Ack();
        }

        // A survivor's lunge request and a monster request with an old round stamp do nothing.
        private void ChaseLungeDenied()
        {
            double t = Elapsed;
            if (slot == 1)
            {
                if (t >= 0.5 && !selected) { selected = true; Require(Local.SendTestLunge(Run.Stamp), "survivor lunge request"); }
                if (t > 1.5) Ack();
                return;
            }
            if (slot != 0) { if (t > 1) Ack(); return; }
            if (!acted) { acted = true; PlaceLunge(LungeStart, -1, default); lungeCount = Player(0).GrowlsHeard; }
            Local.SubmitTestInput(Vector2.zero, 90);
            if (t >= 0.5 && !selected) { selected = true; Require(Local.SendTestLunge(unchecked(Run.Stamp - 1)), "stale lunge request"); }
            Require(Player(0).LungePhaseOnServer == LungePhase.Ready && Player(1).LungePhaseOnServer == LungePhase.Ready,
                "a survivor or a stale request started a lunge");
            if (t < 1.8) return;
            Require(Player(0).GrowlsHeard == lungeCount, "a refused lunge growled");
            Debug.Log("[BPVP-CHASE] lunge denied: survivor and stale requests started nothing");
            Ack();
        }

        // A survivor facing the monster sees the lunge: Injured, then the monster stands for 2 s.
        private void ChaseLungeSeen()
        {
            var target = Player(2);
            if (slot == 2) { Local.SubmitTestInput(Vector2.zero, 270); if (target.Life.Condition == SurvivorCondition.Injured && Elapsed > 1.2) Ack(); return; }
            if (slot != 0) { if (Elapsed > 1.2) Ack(); return; }
            if (!acted) { acted = true; PlaceLunge(LungeStart, 2, LungeAhead); }
            var monster = Local;
            TrackLunge();
            if (chaseHitAt < 0)
            {
                monster.SubmitTestInput(Vector2.zero, 90);
                if (Elapsed >= 0.9 && !selected) { selected = true; lungeMark = Elapsed; Require(monster.SendTestLunge(Run.Stamp), "lunge request"); }
                if (target.Life.Condition == SurvivorCondition.Injured) chaseHitAt = Elapsed;
                else Require(Elapsed < 3, "the lunge did not injure the facing survivor (" + target.Life.Condition + ")");
                return;
            }
            double since = Elapsed - chaseHitAt;
            monster.SubmitTestInput(since >= 0.2 && since < 1.8 ? Vector2.down : Vector2.zero, 90);
            if (since >= 0.2 && chaseSamples[0] == Vector3.zero)
            {
                chaseSamples[0] = monster.transform.position;
                Require(monster.LungePhaseOnServer == LungePhase.Ready && monster.MonsterStopped, "a seen lunge hit must end the lunge and stop the monster");
            }
            if (since < 1.8) return;
            float moved = Flat(chaseSamples[0], monster.transform.position);
            Debug.Log($"[BPVP-CHASE] lunge seen: hit {chaseHitAt - lungeMark:0.00} s after the request, result {monster.LastAttackResult}, moved {moved:0.000} m while stopped");
            Require(monster.LastAttackResult == AttackTestResult.HitSeen, "the lunge result was " + monster.LastAttackResult);
            Require(moved < 0.1f, "the monster moved " + moved + " m during the injury stop");
            Ack();
        }

        // A survivor facing away is captured. The growl reaches the target and a survivor 8 m away, not one far away.
        // A second lunge is refused for the 8 s cooldown, while a normal attack works after its own 1 s.
        private void ChaseLungeHit()
        {
            var target = Player(3);
            if (slot != 0)
            {
                if (lungeCount < 0) lungeCount = Player(0).GrowlsHeard; // Growls from earlier steps do not count.
                if (slot == 3 && target.Life.IsFree) Local.SubmitTestInput(Vector2.zero, 90);
                if (Elapsed < 3.5) return;
                int heard = Player(0).GrowlsHeard, expected = slot == 1 ? 0 : 1;
                Require(heard == lungeCount + expected, $"slot {slot} heard {heard - lungeCount} growls, expected {expected}");
                Ack(); return;
            }
            if (!acted)
            {
                acted = true;
                PlaceLunge(LungeStart, 3, LungeAhead);
                Player(1).ResetForRunOnServer(Run.HoldingPosition(ids[1]));
            }
            var monster = Local;
            TrackLunge();
            if (chaseHitAt < 0)
            {
                monster.SubmitTestInput(Vector2.zero, 90);
                if (Elapsed >= 0.9 && !selected)
                {
                    selected = true; lungeMark = Elapsed;
                    float near = Flat(Player(2).transform.position, monster.transform.position), far = Flat(Player(1).transform.position, monster.transform.position);
                    Debug.Log($"[BPVP-CHASE] lunge hit: listeners at {near:0.0} m and {far:0.0} m");
                    Require(near >= 6 && near < 11 && far >= 13, "the growl listeners are not at the planned distances");
                    Require(monster.SendTestLunge(Run.Stamp), "lunge request");
                }
                if (target.Life.Condition == SurvivorCondition.Imprisoned) chaseHitAt = Elapsed;
                else Require(Elapsed < 3, "the lunge did not capture the survivor facing away (" + target.Life.Condition + ")");
                return;
            }
            double since = Elapsed - chaseHitAt;
            monster.SubmitTestInput(Vector2.zero, 90);
            if (since >= 1.5 && lungeCount < 0)
            {
                lungeCount = monster.AttackFeedbackCount;
                monster.SendTestLunge(Run.Stamp); monster.SendTestRawAttack(90, 0, Run.Stamp);
            }
            if (lungeCount >= 0) Require(monster.LungePhaseOnServer == LungePhase.Ready, "a second lunge started inside the cooldown");
            if (since < 2.0) return;
            double left = monster.LungeReadyAt - NetworkManagerTime();
            Debug.Log($"[BPVP-CHASE] lunge hit: captured {chaseHitAt - lungeMark:0.00} s after the request, cooldown left {left:0.0} s, attack feedback {lungeCount}->{monster.AttackFeedbackCount}");
            Require(chaseHitAt - lungeMark <= 0.9, "the capture took " + (chaseHitAt - lungeMark) + " s");
            Require(left > 5 && left < 6.5, "the lunge cooldown has " + left + " s left, expected about 6");
            Require(monster.AttackFeedbackCount == lungeCount + 1, "a normal attack did not work after its own cooldown");
            Ack();
        }

        // A just-rescued survivor is protected: the lunge strikes Protected, which counts as a miss.
        private void ChaseLungeProtected()
        {
            var target = Player(3);
            if (slot == 2)
            {
                // A rescue needs the rescuer to aim at the prisoner.
                Vector3 toward = target.transform.position - Local.transform.position;
                Local.SubmitTestInput(Vector2.zero, Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg);
                if (Elapsed >= 0.4 && !target.Life.IsFree) Local.HoldTestRescue(target);
                if (Elapsed > 6) Ack();
                return;
            }
            if (slot == 3) { if (target.Life.IsFree) Local.SubmitTestInput(Vector2.zero, 90); if (Elapsed > 6) Ack(); return; }
            if (slot != 0) { if (Elapsed > 1) Ack(); return; }
            if (!acted)
            {
                acted = true;
                Require(!target.Life.IsFree, "the lunge-hit target should still be in Holding");
                Player(0).ResetForRunOnServer(LungeStart);
                Player(2).ResetForRunOnServer(Run.HoldingPosition(ids[3]) + Vector3.back * 1.5f);
            }
            var monster = Local;
            monster.SubmitTestInput(Vector2.zero, 90);
            TrackLunge();
            if (lungeMark < 0)
            {
                if (target.Life.IsFree && target.IsProtected)
                {
                    lungeMark = Elapsed;
                    target.ResetForRunOnServer(LungeAhead); Player(2).ResetForRunOnServer(new Vector3(-7, 0.1f, -3));
                }
                else Require(Elapsed < 5, "the rescue did not free the survivor");
                return;
            }
            if (Elapsed >= lungeMark + 0.2 && !selected) { selected = true; Require(monster.SendTestLunge(Run.Stamp), "lunge request"); }
            double recover = At(LungePhase.Recover);
            if (recover < 0) { Require(Elapsed < lungeMark + 2, "the lunge at a protected survivor did not end in a miss"); return; }
            if (Elapsed < recover + 0.2) return;
            Debug.Log($"[BPVP-CHASE] lunge protected: result {monster.LastAttackResult}, target {target.Life.Condition} captures {target.Life.Captures}");
            Require(monster.LastAttackResult == AttackTestResult.Protected, "the lunge result was " + monster.LastAttackResult);
            Require(target.Life.IsFree && target.Life.Captures == 1, "the protected survivor was hit");
            Ack();
        }

        // A round that ends mid-lunge leaves nothing behind: the next round starts with a ready lunge and nobody stopped.
        private void ChaseLungeReset()
        {
            if (slot != 0) { if (Elapsed > 4 && Run.PvpRunning && Local.Life.Captures == 0) Ack(); return; }
            if (!acted) { acted = true; PlaceLunge(LungeStart, -1, default); }
            Local.SubmitTestInput(Vector2.zero, 90);
            if (Elapsed >= 0.5 && !selected) { selected = true; Require(Local.SendTestLunge(Run.Stamp), "lunge request"); }
            if (selected && !sampled && Player(0).LungePhaseOnServer != LungePhase.Ready)
            { sampled = true; lungeCount = (int)Player(0).LungePhaseOnServer; Require(Run.TryEndPvpRound(), "end the round mid-lunge"); }
            if (sampled && lungeMark < 0 && !Run.PvpRunning)
            {
                int index = -1;
                for (int i = 0; i < 4; i++) if (Run.Lobby.PlayerAt(i) == ids[0]) index = i;
                Require(Run.StartTestPvpRound(index), "restart the round"); lungeMark = Elapsed;
            }
            if (lungeMark < 0 || !Run.PvpRunning || Elapsed < lungeMark + 1) return;
            var monster = Player(0);
            Require(monster.LungePhaseOnServer == LungePhase.Ready && monster.LungeReadyAt <= NetworkManagerTime() && !monster.MonsterStopped,
                "the new round kept the lunge or the stop");
            for (int i = 1; i < 4; i++)
                Require(Player(i).Life.IsFree && Player(i).Life.Captures == 0 && Player(i).StaminaFraction >= 0.99f, "survivor " + i + " was not reset");
            Debug.Log($"[BPVP-CHASE] lunge reset: the round ended in phase {(LungePhase)lungeCount}; the new round starts ready");
            Ack();
        }

        private double NetworkManagerTime() => manager.ServerTime.Time;
    }
}
#endif
