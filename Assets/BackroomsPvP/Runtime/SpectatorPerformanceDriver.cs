using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool StepSpectatorPerformance()
        {
            if (!command.StartsWith("perf-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            int target = command.Contains("monster") ? 1 : 2;
            if (!acted)
            {
                acted = true; PerformanceStart = 0;
                File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".armed"), "ready");
            }
            if (!selected)
            {
                for (int i = 0; i < 4; i++) if (!File.Exists(Path.Combine(folder, sequence + "-" + i + ".armed"))) return true;
                string startFile = Path.Combine(folder, sequence + ".start");
                if (slot == 0 && !File.Exists(startFile))
                {
                    for (int i = 1; i < 4; i++) if (Player(i).Life.IsFree)
                        Player(i).ResetForRunOnServer(new Vector3(i == target ? -10 : -7, 0.1f, i == target ? -2 : 2));
                    File.WriteAllText(startFile, (manager.ServerTime.Time + 0.5).ToString("R", CultureInfo.InvariantCulture));
                }
                if (!File.Exists(startFile) || !double.TryParse(File.ReadAllText(startFile), NumberStyles.Float, CultureInfo.InvariantCulture, out double start)) return true;
                PerformanceStart = start; selected = true;
                if (local.SpectatingAllowed) Require(local.SelectSpectatorTarget(ids[target]), "performance target selection");
            }
            double time = manager.ServerTime.Time - PerformanceStart;
            float yaw = 0, pitch = 0; Vector2 axes = Vector2.zero;
            if (time >= 0 && slot == target)
            {
                if (command.EndsWith("walk", StringComparison.Ordinal)) axes.y = (int)time % 2 == 0 ? 1 : -1;
                if (command.EndsWith("pitch", StringComparison.Ordinal)) pitch = (float)(Math.Sin(time * Math.PI / 2) * 35);
                if (command.EndsWith("yaw", StringComparison.Ordinal)) yaw = (float)(time * 60 % 360);
            }
            local.SubmitTestInput(axes, yaw, pitch);
            if (time >= 5.8 && GetComponent<SpectatorPerformanceProbe>().CompletedCommand == command) Ack();
            return true;
        }
#endif
    }
}
