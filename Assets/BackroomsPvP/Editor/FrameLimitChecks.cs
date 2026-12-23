using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FrameLimitChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run FPS Limit Checks")]
        public static void Run()
        {
            int checks = 0, before = Application.targetFrameRate;
            void Check(bool value, string label) { checks++; if (!value) throw new InvalidOperationException("FPS limit: " + label); }
            // A window that starts: no limit yet, then its first look at the switch.
            void Start(string at) { Application.targetFrameRate = -1; LocalFrameLimit.Begin(); LocalFrameLimit.Look(at); }
            bool Limited() => LocalFrameLimit.On && Application.targetFrameRate == LocalFrameLimit.Rate;
            bool Free() => !LocalFrameLimit.On && Application.targetFrameRate == -1;
            string folder = Path.Combine(Path.GetTempPath(), "bpvp-fps-limit-" + Guid.NewGuid().ToString("N")), file = Path.Combine(folder, "on.txt");
            try
            {
                Directory.CreateDirectory(folder);
                Start(file);
                Check(Free(), "there is no limit before the first click");
                LocalFrameLimit.Write(file, true); LocalFrameLimit.Look(file);
                Check(Limited(), "a click holds the window at 120");
                Start(file);
                Check(Limited(), "a window that starts later is limited too");
                File.Delete(file); LocalFrameLimit.Look(file);
                Check(Free(), "a click in another window takes the limit away here too");
                LocalFrameLimit.Write(file, false); LocalFrameLimit.Look(file);
                Check(Free(), "switching off twice does no harm");
                foreach (bool on in new[] { true, false, true })
                {
                    Application.targetFrameRate = 30; // as a test probe does
                    LocalFrameLimit.Write(file, on); LocalFrameLimit.Look(file);
                    Check(Application.targetFrameRate == 30, "a test probe keeps its own rate, switch " + (on ? "on" : "off"));
                }
                string gone = Path.Combine(folder, "gone", "on.txt");
                Start(gone); LocalFrameLimit.Write(gone, true); LocalFrameLimit.Look(gone);
                Check(Free(), "a switch that cannot be saved stays off");
            }
            finally
            {
                Application.targetFrameRate = before; LocalFrameLimit.Begin();
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            Debug.Log("[BPVP-FPS-LIMIT] PASS checks=" + checks + "; off at first, one switch for every window, remembered, a test probe's own rate stays.");
        }
    }
}
