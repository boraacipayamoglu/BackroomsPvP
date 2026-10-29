using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 bindingOriginalPosition;
        private Quaternion bindingOriginalRotation;
        private ExitLandingVolume bindingVolume;
        private double bindingResultObserved = -1;
        private readonly Vector3 bindingShift = new Vector3(0, 0, 8);
        private bool StepExitBinding()
        {
            if (command == null || !command.StartsWith("binding-", StringComparison.Ordinal)) return false;
            var local = Local; var exit = Run != null ? Run.Exit : null;
            Require(local != null && exit != null && exit.HasValidLanding, "landing fixture binding");
            local.SubmitTestInput(Vector2.zero, command == "binding-code" ? 180 : 90);
            if (!acted)
            {
                acted = true;
                if (command == "binding-walk") bindingResultObserved = -1;
                switch (command)
                {
                    case "binding-invalid":
                        bindingOriginalPosition = exit.transform.position; bindingOriginalRotation = exit.transform.rotation;
                        bindingVolume = exit.Landing;
                        uint stamp = Run.Stamp; uint round = Run.Lobby.Round;
                        exit.Landing = null;
                        Require(!exit.ContainsLanding(new Vector3(17.3f,0.1f,0)), "missing binding accepted old coordinates");
                        if (slot == 0) Require(!Run.TryStartPvpRound() && Run.Stamp == stamp && Run.Lobby.Round == round,
                            "missing binding changed/started the round");
                        exit.Landing = bindingVolume;
                        break;
                    case "binding-shift":
                        // Identical authored placement on every peer, not a replicated moving-exit feature.
                        exit.transform.SetPositionAndRotation(bindingOriginalPosition + bindingShift, bindingOriginalRotation);
                        Physics.SyncTransforms();
                        break;
                    case "binding-locked": case "binding-code-place": case "binding-old": case "binding-approach":
                        if (slot == 0)
                        {
                            for (int i = 0; i < 4; i++)
                            {
                                Vector3 point = new Vector3(-9 + i,0.1f,-3);
                                if (i != 0)
                                {
                                    if (command == "binding-locked") point = new Vector3(17.3f,0.1f,8 + (i-2)*0.8f);
                                    if (command == "binding-code-place" && i == 1) point = Run.Terminal.StandingFeet;
                                    if (command == "binding-old") point = new Vector3(17.3f,0.1f,(i-2)*0.8f);
                                    if (command == "binding-approach") point = new Vector3(16.1f,0.1f,8 + (i-2)*0.8f);
                                }
                                Player(i).ResetForRunOnServer(point);
                            }
                            Run.CheckPvpOutcome();
                            Require(Run.PvpRunning, "locked/old/outside landing incorrectly won");
                            if (command == "binding-old")
                            {
                                // Evaluate immediately before gravity, then return to safe floor.
                                for (int i = 1; i < 4; i++)
                                {
                                    Require(!exit.ContainsLanding(Player(i).transform.position), "old world landing retained");
                                    Player(i).ResetForRunOnServer(new Vector3(-9+i,0.1f,-3));
                                }
                            }
                        }
                        break;
                    case "binding-restore":
                        exit.transform.SetPositionAndRotation(bindingOriginalPosition, bindingOriginalRotation);
                        Physics.SyncTransforms();
                        break;
                }
            }
            if (command == "binding-code" && slot == 1 && Elapsed > 0.3 && !selected)
            {
                selected = true;
                Require(local.SendTestCode(Run.Terminal.NetworkObject, PuzzleMapping.Answer(Run.Terminal.PuzzleId),180), "owner code request");
            }
            if (command == "binding-walk" && slot != 0 && Run.PvpRunning)
                local.SubmitTestInput(Vector2.up,90);
            if (Elapsed < 0.8) return true;
            switch (command)
            {
                case "binding-shift": case "binding-retained":
                    Require(Vector3.Distance(exit.transform.position, bindingOriginalPosition + bindingShift) < 0.001f &&
                        exit.ContainsLanding(new Vector3(17.3f,0.1f,8)) && !exit.ContainsLanding(new Vector3(17.3f,0.1f,0)), "shifted/retained definition");
                    var lamps = GameObject.Find("Escape warning lamps");
                    Require(lamps != null && lamps.transform.IsChildOf(exit.transform), "exit warnings did not follow placement");
                    if (command == "binding-retained") Require(!Run.Terminal.IsSolved && !Run.Finale.Started, "round reset retained puzzle/timer");
                    break;
                case "binding-locked": Require(Run.PvpRunning && !exit.IsOpen && !Run.Terminal.IsSolved, "locked landing won"); break;
                case "binding-code":
                    if (!Run.Terminal.IsSolved || !exit.IsOpen || !Run.Finale.Started) return true;
                    Require(Run.PvpRunning, "code alone won"); break;
                case "binding-walk":
                    if (Run.PvpRunning) return true;
                    Require(Run.Lobby.Reason == PvpStopReason.SurvivorsWon, "shifted landing result");
                    if (bindingResultObserved < 0) bindingResultObserved = Elapsed;
                    string posesPath = Path.Combine(folder, sequence + ".winner-poses");
                    if (slot == 0 && !sampled)
                    {
                        sampled = true; var poses = new string[3];
                        for (int i=1;i<4;i++)
                        {
                            var point = Player(i).transform.position;
                            Require(exit.ContainsLanding(point), "authoritative survivor outside shifted landing");
                            poses[i-1] = point.x.ToString("R",CultureInfo.InvariantCulture) + "|" +
                                point.y.ToString("R",CultureInfo.InvariantCulture) + "|" + point.z.ToString("R",CultureInfo.InvariantCulture);
                        }
                        File.WriteAllLines(posesPath + ".tmp",poses); File.Move(posesPath + ".tmp",posesPath);
                    }
                    if (!File.Exists(posesPath)) return true;
                    var receivedPoses = File.ReadAllLines(posesPath);
                    Require(receivedPoses.Length == 3, "winner pose record");
                    for (int i=1;i<4;i++)
                    {
                        var numbers = receivedPoses[i-1].Split('|');
                        var expected = new Vector3(float.Parse(numbers[0],CultureInfo.InvariantCulture),
                            float.Parse(numbers[1],CultureInfo.InvariantCulture),float.Parse(numbers[2],CultureInfo.InvariantCulture));
                        Require(exit.ContainsLanding(expected), "peer landing definition differs from server");
                        // Interpolation may approach an exact boundary asymptotically. Authority stays exact;
                        // verify the displayed replica converges within 1 cm of the authoritative pose instead.
                        if (Vector3.Distance(Player(i).transform.position,expected) > 0.01f)
                        {
                            if (slot != 0 && Elapsed < bindingResultObserved + 3) return true;
                            Require(false, "replicated winner pose did not settle: " + i + " " + Player(i).transform.position);
                        }
                    }
                    break;
                case "binding-default": case "binding-restore":
                    Require(Vector3.Distance(exit.transform.position,bindingOriginalPosition) < 0.001f &&
                        exit.ContainsLanding(new Vector3(17.3f,0.1f,0)) && !exit.ContainsLanding(new Vector3(17.3f,0.1f,8)), "default placement/rehost");
                    break;
            }
            Ack(); return true;
        }
#endif
    }
}
