#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
        private bool StepNavigationTrial()
        {
            if (!command.StartsWith("trial-", StringComparison.Ordinal)) return false;
            bool fans = command.Contains("fan");
            bool alternate = command.Contains("alternate");
            int monsterIndex = command.Contains("swap") ? 1 : 0;
            if (!acted)
            {
                acted = true;
                Require(Run.StartNavigationTrial(fans, alternate, monsterIndex) == (slot == 0), "trial host permission or setup");
            }
            if (!Run.PvpRunning || Elapsed < 1 || Local.InputStamp != Run.Stamp) return true;
            Require(Run.Lobby.Floor == (fans ? 2 : 1) && Run.Lobby.Monster == Run.Lobby.PlayerAt(monsterIndex) &&
                session.Rooms.FloorTwoLayout.Showing == fans && !Run.Terminal.IsSolved, "trial floor or monster");
            for (int i = 0; i < 4; i++)
            {
                var player = Player(i);
                ulong id = player.OwnerClientId;
                bool monster = id == Run.Lobby.Monster;
                int survivor = -1;
                if (!monster) Require(CaptureAssignment.TryIndex(Run.Lobby, id, out survivor), "missing trial survivor");
                bool prisoner = !fans && survivor == 1;
                Vector3 expected;
                if (prisoner) expected = Run.HoldingPosition(id);
                else if (monster) expected = fans ? new Vector3(0,0,44) : new Vector3(alternate ? -28 : -35,0,50);
                else if (!fans) expected = new Vector3(-30 + survivor,0,40);
                else if (survivor == 0) expected = alternate ? new Vector3(-1.5f,0,60) : new Vector3(-12,0,18);
                else expected = alternate ? new Vector3(-12 - 2*survivor,0,18) : new Vector3(-1.5f - 2*survivor,0,60);
                Require(Vector3.Distance(player.transform.position, expected) < 0.45f &&
                    player.Life.Captures == (prisoner ? 1 : 0) &&
                    player.Life.IsFree != prisoner, $"trial placement or life {id}: {player.transform.position} expected {expected}");
            }
            Ack();
            return true;
        }
    }
}
#endif
