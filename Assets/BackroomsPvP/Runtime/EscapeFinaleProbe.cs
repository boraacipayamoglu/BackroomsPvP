using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private EscapeFinaleState finaleBefore;
        private Vector3 finaleMoveStart;
        private float finaleNormalDistance;
        private double finaleExpectedDeadline;
        private int finaleLightPhases;
        private bool StepEscapeFinale()
        {
            if (!command.StartsWith("finale-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            int codeActor = monsterSlot == 1 ? 2 : 1;
            local.SubmitTestInput(Vector2.zero, slot == codeActor ? 180 : 90);
            if (!acted)
            {
                acted = true; finaleBefore = Run.Finale; finaleLightPhases = 0;
                if (slot == 0)
                {
                    if (command == "finale-place")
                    {
                        for (int i = 0; i < 4; i++) Player(i).ResetForRunOnServer(new Vector3(-12 + i, 0.1f, -3));
                        Player(codeActor).ResetForRunOnServer(Run.Terminal.StandingFeet);
                    }
                    if (command.Contains("move-"))
                    {
                        Player(0).ResetForRunOnServer(new Vector3(-10, 0.1f, -2)); finaleMoveStart = Player(0).transform.position;
                    }
                    if (command == "finale-win")
                        for (int i = 0; i < 4; i++) if (Run.AssignedRole(ids[i]) == VoiceRole.Survivor)
                            Player(i).ResetForRunOnServer(new Vector3(17.3f, 0.1f, (i - 2) * 0.7f));
                }
            }
            if ((command == "finale-wrong" || command == "finale-solve" || command == "finale-repeat") &&
                !sampled && Elapsed > 0.4 && slot == codeActor)
            {
                sampled = true; local.SendTestStaleCode(Run.Stamp, Run.Terminal.NetworkObject,
                    command == "finale-wrong" ? "0000" : PuzzleMapping.Answer(Run.Terminal.PuzzleId), 180);
            }
            if (command.Contains("move-"))
            {
                if (slot == 0 && Elapsed > 0.3 && Elapsed < 1.1) local.SubmitTestInput(Vector2.up, 0);
                if (Elapsed < 1.5) return true;
                if (slot == 0)
                {
                    var delta = Player(0).transform.position - finaleMoveStart; delta.y = 0;
                    // 0.8 s of input at the chase monster speed (decision 097), 3.84 m with the default 4.8 m/s.
                    float expected = Run.Chase.Tuning.MonsterWalk * 0.8f;
                    Require(Mathf.Abs(delta.magnitude - expected) < 0.4f, "normal monster walking speed changed, expected " + expected);
                    if (command.EndsWith("before", StringComparison.Ordinal)) finaleNormalDistance = delta.magnitude;
                    // Input windows are quantized by render/physics frames; retain the absolute no-boost bound above.
                    else Require(Mathf.Abs(delta.magnitude - finaleNormalDistance) < 0.4f, "escape changed monster speed");
                    Debug.Log("[BPVP-FINALE] " + command + " monsterDistance=" + delta.magnitude);
                }
            }
            if (command == "finale-views")
            {
                double age = manager.ServerTime.Time - Run.Finale.StartedAt, fraction = age % 1;
                int bit = fraction > 0.15 && fraction < 0.35 ? 1 : fraction > 0.65 && fraction < 0.85 ? 2 : 0;
                if (bit != 0 && (finaleLightPhases & bit) == 0)
                {
                    CheckEscapeLights(bit == 1); finaleLightPhases |= bit;
                    if (slot == 0)
                    {
                        var camera = local.LocalCamera; var position = camera.transform.position; var rotation = camera.transform.rotation;
                        try { camera.transform.SetPositionAndRotation(new Vector3(10, 1.65f, 0), Quaternion.Euler(0, 90, 0));
                            RenderWarning(bit == 1 ? "escape-on.png" : "escape-off.png"); }
                        finally { camera.transform.SetPositionAndRotation(position, rotation); }
                    }
                }
                if (finaleLightPhases != 3) return true;
            }
            if (command == "finale-wait-timeout")
            {
                if (Run.PvpRunning) return true;
                Require(Run.Lobby.Reason == PvpStopReason.EveryoneDefeated, "timeout awarded a team win");
                if (slot == 0) Require(manager.ServerTime.Time > Run.Finale.Deadline &&
                    manager.ServerTime.Time - Run.Finale.StartedAt >= EscapeFinaleState.Duration, "timer expired early");
                Debug.Log("[BPVP-FINALE] timeout slot=" + slot + " started=" + Run.Finale.StartedAt.ToString("F4") +
                    " deadline=" + Run.Finale.Deadline.ToString("F4") + " observed=" + manager.ServerTime.Time.ToString("F4"));
            }
            if (Elapsed < 0.9) return true;
            if (command == "finale-idle" || command == "finale-reset" || command == "finale-wrong")
                Require(!Run.Finale.Started && !Run.Terminal.IsSolved, "idle/wrong/reset started clock");
            if (command == "finale-solve")
            {
                Require(Run.Finale.Started && Run.Terminal.IsSolved && Run.Exit.IsOpen &&
                    Math.Abs(Run.Finale.Deadline - Run.Finale.StartedAt - EscapeFinaleState.Duration) < 0.00001, "correct code did not start the configured 120 seconds");
                if (slot == codeActor) Require(local.LastCodeResult == CodeSubmitResult.Accepted, "correct-code owner reply missing");
                finaleExpectedDeadline = Run.Finale.Deadline;
            }
            if (command == "finale-wrong" && slot == codeActor) Require(local.LastCodeResult == CodeSubmitResult.Wrong, "wrong-code owner reply missing");
            if (command == "finale-repeat") Require(Run.Finale.Equals(finaleBefore), "repeated code extended deadline");
            if (command == "finale-repeat" && slot == codeActor) Require(local.LastCodeResult == CodeSubmitResult.AlreadySolved, "repeat-code owner reply missing");
            if (command == "finale-ended" || command == "finale-lobby-snapshot")
            {
                Require(!Run.PvpRunning && Run.Finale.Started && !local.CanAttack, "ended/lobby state");
                Require(Run.Finale.Deadline == finaleExpectedDeadline, "ended/rejoined clock snapshot changed");
                CheckEscapeLights(false);
            }
            if (command == "finale-win") Require(!Run.PvpRunning && Run.Lobby.Reason == PvpStopReason.SurvivorsWon,
                "on-time survivors did not win");
            if (command == "finale-win" || command == "finale-ended")
                Require(Run.LastResult.HasResult && Run.LastResult.Reason == Run.Lobby.Reason && Run.LastResult.Round == Run.Lobby.Round &&
                    Run.LastResult.RunStamp == unchecked(Run.Stamp-2) && Run.LastResult.Count == 4 &&
                    Run.LastResult.RoleOf(Run.LastResult.Monster) == VoiceRole.Monster,"finale immutable result context");
            if (!Run.Finale.Started) CheckEscapeLights(false);
            Ack(); return true;
        }
        private static void CheckEscapeLights(bool lit)
        {
            var root = GameObject.Find("Escape warning lamps"); Require(root != null, "escape lamps missing");
            var lights = root.GetComponentsInChildren<Light>(); var bulbs = root.GetComponentsInChildren<Renderer>();
            Require(lights.Length == 2 && bulbs.Length == 2 && root.GetComponentsInChildren<AudioSource>().Length == 0, "escape lamp count/audio");
            foreach (var light in lights) Require(light.enabled == lit && light.shadows == LightShadows.None, "escape glow phase");
            foreach (var bulb in bulbs)
            {
                Require(!bulb.GetComponent<Collider>().enabled && bulb.gameObject.layer != CctvRules.HiddenLayer, "escape bulb collision/privacy");
                var properties = new MaterialPropertyBlock(); bulb.GetPropertyBlock(properties);
                Require((properties.GetColor("_EmissionColor").maxColorComponent > 0) == lit, "escape emission phase");
            }
        }
#endif
    }
}
