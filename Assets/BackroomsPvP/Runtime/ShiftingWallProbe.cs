using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private ShiftingWallState wallBefore;
        private bool StepShiftingWall()
        {
            if (!command.StartsWith("wall-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            if (!acted)
            {
                acted = true; wallBefore = Run.Wall;
                if (command == "wall-denied") Require(!Run.TryShiftWall(), "lobby accepted shift");
                if (command == "wall-queue")
                {
                    Require(Run.TryShiftWall() == (slot == 0), "host-only queue");
                    if (slot == 0) Require(!Run.TryShiftWall(), "duplicate queued shift accepted");
                }
                if (slot == 0)
                {
                    if (command == "wall-reset") Require(Run.Wall.Layout == 0 && !Run.Wall.Pending, "round retained wall state");
                    if (command == "wall-clear") Player(1).ResetForRunOnServer(new Vector3(-3, 0.1f, 0));
                    if (command == "wall-occupy" || command == "wall-host-occupy" || command == "wall-apply" || command == "wall-return")
                    {
                        for (int i = 0; i < 4; i++) Player(i).ResetForRunOnServer(new Vector3(-12 + i, 0.1f, -3));
                        if (command.Contains("occupy")) Player(command == "wall-host-occupy" ? 0 : 1).ResetForRunOnServer(
                            new Vector3(-5, 0.1f, ShiftingWallState.PassageCenter(Run.Wall.Layout)));
                        else Require(Run.TryShiftWall(), "clear shift request");
                    }
                    if (command.Contains("walk-") || command.Contains("block-"))
                    {
                        float z = ShiftingWallState.PassageCenter(Run.Wall.Layout) * (command.Contains("block-") ? -1 : 1);
                        Player(1).ResetForRunOnServer(new Vector3(-6.5f, 0.1f, z));
                    }
                }
            }
            if (command.Contains("walk-") || command.Contains("block-"))
            {
                if (slot == 1 && Elapsed > 0.4 && Elapsed < 1.5)
                    local.SubmitTestInput(Player(1).transform.position.x < -3.2f ? Vector2.up : Vector2.zero, 90);
                if (Elapsed < 2) return true;
                float x = Player(1).transform.position.x;
                Require(command.Contains("walk-") ? x > -4 : x < -5.4f && x > -6.5f, "wall collision/open passage walk");
            }
            if (Elapsed < 0.9) return true;
            if (command == "wall-queue") Require(Run.Wall.Pending && Run.Wall.Layout == wallBefore.Layout, "occupied area did not postpone");
            if (command == "wall-denied") Require(Run.Wall.Equals(wallBefore), "denied shift changed state");
            if (command == "wall-clear" || command == "wall-apply" || command == "wall-return")
                Require(!Run.Wall.Pending && Run.Wall.Layout == (command == "wall-return" ? 0 : 1), "clear area did not apply queued layout");
            if (command == "wall-cancelled") Require(!Run.Wall.Pending && Run.Wall.Layout == 0, "round end moved pending wall");
            if (command == "wall-snapshot-b") Require(!Run.Wall.Pending && Run.Wall.Layout == 1, "rejoined client lost current wall snapshot");
            var geometry = GameObject.Find("Shifting wall Room 1-2");
            Require(geometry != null && Vector3.Distance(geometry.transform.position, ShiftingWallState.Position(Run.Wall.Layout)) < 0.001f &&
                geometry.GetComponent<Collider>().enabled, "replicated wall pose/collider");
            Ack(); return true;
        }
#endif
    }
}
