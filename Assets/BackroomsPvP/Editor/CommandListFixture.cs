using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Four-player fixtures whose command list lives in Scripts/<Kind>FixtureCommands.txt, so this Editor runner (Mac and
    // Windows) and Scripts/Test-CctvLifecycle.ps1 always run the same steps.
    public static class CommandListFixture
    {
        public static string[] Commands(string kind)
        {
            string path = Path.Combine(LocalPvpClients.Root, "Scripts/" + kind + "FixtureCommands.txt");
            var commands = Array.FindAll(File.ReadAllLines(path), line => line.Trim().Length > 0);
            return Array.ConvertAll(commands, line => line.Trim());
        }

        public static void Run(string kind, string tag, ushort port, params string[] extra)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before the " + kind + " test.");
            var commands = Commands(kind);
            string folder = LocalFixtureRunner.Run(kind, commands, port, extra);
            Debug.Log("[BPVP-" + tag + "-FIXTURE] PASS commands=" + commands.Length + " folder=" + Path.GetFileName(folder));
        }
    }

    // The two-floor journey (Test-CctvLifecycle.ps1 -JourneyProgression), with the session trace that script turns on.
    public static class JourneyProgressionFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run Journey Test")]
        public static void Run() => CommandListFixture.Run("JourneyProgression", "JOURNEY", 7991, "-lanTrace");
    }

    // A round on a chosen layout, its end and return (new floor plan, step 0; Test-CctvLifecycle.ps1 -LayoutChoice).
    public static class LayoutChoiceFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run Layout Choice Test")]
        public static void Run() => CommandListFixture.Run("LayoutChoice", "LAYOUT-CHOICE", 7992, "-lanTrace");
    }

    // A whole round on the new Floor 1, then one on today's floor (new floor plan, step 1c; Test-CctvLifecycle.ps1 -NewFloorRound).
    public static class NewFloorRoundFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run New Floor Round Test")]
        public static void Run() => CommandListFixture.Run("NewFloorRound", "NEW-FLOOR-ROUND", 7993, "-lanTrace");
    }

    // The locked gates, the crouch and the jump on the new Floor 1 (Docs/NewFloorMovingBuildPlan.md; Test-CctvLifecycle.ps1 -NewFloorMoving).
    public static class NewFloorMovingFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run New Floor Moving Test")]
        public static void Run() => CommandListFixture.Run("NewFloorMoving", "NEW-FLOOR-MOVING", 7994, "-lanTrace");
    }

    // The things to find on the new Floor 1 (Docs/NewFloorFindsBuildPlan.md; Test-CctvLifecycle.ps1 -NewFloorFinds).
    public static class NewFloorFindsFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run New Floor Finds Test")]
        public static void Run() => CommandListFixture.Run("NewFloorFinds", "NEW-FLOOR-FINDS", 7995, "-lanTrace");
    }

    // The survivor's bar and the thing in the hand (Docs/InventoryBuildPlan.md; Test-CctvLifecycle.ps1 -NewFloorHand).
    public static class NewFloorHandFixture
    {
        [MenuItem("BackroomsPvP/Local PvP/Run New Floor Hand Test")]
        public static void Run() => CommandListFixture.Run("NewFloorHand", "NEW-FLOOR-HAND", 7996, "-lanTrace");
    }
}
