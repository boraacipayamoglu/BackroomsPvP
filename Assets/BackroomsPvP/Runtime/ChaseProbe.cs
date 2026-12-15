#if UNITY_EDITOR || DEBUG
using System;

namespace BackroomsPvP
{
    // Four-player chase checks (decision 097). The command list is Scripts/ChaseFixtureCommands.txt.
    public sealed partial class CctvLifecycleProbe
    {
        private bool StepChase()
        {
            if (!command.StartsWith("chase-", StringComparison.Ordinal)) return false;
            switch (command)
            {
                case "chase-baseline":
                    if (Local == null || Run == null || !Run.PvpRunning || Elapsed < 0.5) return true;
                    int players = 0;
                    foreach (var p in FindObjectsByType<LanPlayer>()) if (p.IsSpawned) players++;
                    Require(players == 4 && Run.HasChaseSettings, "four players and the chase settings");
                    Ack(); return true;
                default: throw new InvalidOperationException("unknown chase command " + command);
            }
        }
    }
}
#endif
