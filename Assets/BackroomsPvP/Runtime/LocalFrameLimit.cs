using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    // The FPS limit button: holds the frame rate near 120, so that test windows do not take all of this computer's power.
    // One click reaches every game window on this computer, the Editor's Game view included. A small file says that the
    // limit is on, and every window looks for it once a second. PlayerPrefs cannot do that: a running window does not see
    // what another one saved, and on Windows the Editor and the built game keep separate ones.
    public static class LocalFrameLimit
    {
        public const int Rate = 120;
        private const double LookSeconds = 1;
        private static int applied = -1; // -1 is Unity's "no limit".
        private static double nextLook;
        public static bool On { get; private set; }
        private static string SwitchFile => Path.Combine(Application.persistentDataPath, "fps-limit-on.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Begin() { On = false; applied = Application.targetFrameRate; nextLook = 0; }

        // Every game window calls this each frame. Automated runs (-batchmode) never look, so the button cannot change a test.
        public static void Follow()
        {
            if (Application.isBatchMode || Time.realtimeSinceStartupAsDouble < nextLook) return;
            Look(SwitchFile);
        }

        public static void Toggle() { Write(SwitchFile, !On); Look(SwitchFile); }

        public static void Look(string file)
        {
            nextLook = Time.realtimeSinceStartupAsDouble + LookSeconds;
            On = File.Exists(file);
            int wanted = On ? Rate : -1;
            // A test probe sets a rate of its own. That one stays.
            if (wanted == applied || Application.targetFrameRate != applied) return;
            Application.targetFrameRate = applied = wanted;
            Debug.Log("[BPVP] FPS limit " + (On ? "on: " + Rate : "off"));
        }

        public static void Write(string file, bool on)
        {
            try
            {
                if (on) File.WriteAllText(file, "This file turns on the game's 120 FPS limit. Delete it to turn the limit off.\n");
                else File.Delete(file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { Debug.LogWarning("[BPVP] The FPS limit could not be switched: " + e.Message); }
        }
    }
}
