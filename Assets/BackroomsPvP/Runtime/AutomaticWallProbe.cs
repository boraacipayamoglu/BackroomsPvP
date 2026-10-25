using System;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private ShiftingWallState autoBefore, autoRetained;
        private int autoPuzzle;
        private bool StepAutomaticWall()
        {
            if (!command.StartsWith("auto-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            bool place = command.StartsWith("auto-place-", StringComparison.Ordinal);
            bool walk = command.StartsWith("auto-walk-", StringComparison.Ordinal) || command.StartsWith("auto-hold-", StringComparison.Ordinal) ||
                command == "auto-monster-walk" || command == "auto-clear-client";
            int actor = command.Contains("host") ? 0 : command.Contains("monster") ? monsterSlot : 1;
            bool back = command.Contains("back") || command.Contains("cooldown");
            if (!acted)
            {
                acted = true; autoBefore = Run.Wall; autoPuzzle = Run.Terminal.PuzzleId;
                if (slot == 0 && place)
                {
                    for (int i = 0; i < 4; i++) Player(i).ResetForRunOnServer(new Vector3(-12 + i, 0.1f, -3));
                    bool closeApproach = command == "auto-place-hold" || command == "auto-place-host-back";
                    Player(actor).ResetForRunOnServer(new Vector3(back ? (closeApproach ? -4.3f : -3.5f) : (closeApproach ? -5.7f : -6.5f), 0.1f,
                        ShiftingWallState.PassageCenter(Run.Wall.Layout)));
                }
                if (slot == 0 && command.StartsWith("auto-teleport-", StringComparison.Ordinal))
                    Player(1).ResetForRunOnServer(new Vector3(command.EndsWith("left", StringComparison.Ordinal) ? -6.5f : -3.5f,
                        0.1f, ShiftingWallState.PassageCenter(Run.Wall.Layout)));
            }
            if (walk)
            {
                bool hold = command.StartsWith("auto-hold-", StringComparison.Ordinal);
                float stop = command == "auto-hold-client" ? -4.7f : command == "auto-hold-host-back" ? -5.3f : back ? -6.5f : -3.5f;
                if (slot == actor && Elapsed > 0.4 && Elapsed < (hold ? 4.5 : 1.8))
                {
                    float x = local.transform.position.x;
                    // Approach slowly enough to stop inside the thin occupancy band despite client interpolation.
                    local.SubmitTestInput((back ? x > stop : x < stop) ? Vector2.up * (hold ? 0.08f : 1) : Vector2.zero, back ? 270 : 90);
                }
                if (Elapsed < (hold ? 5 : 2.3)) return true;
                float actual = Player(actor).transform.position.x;
                Require(back ? actual < stop + 0.2f : actual > stop - 0.2f, "owner did not reach crossing/hold point");
                bool ignored = command == "auto-walk-cooldown" || command == "auto-monster-walk";
                if (hold) Require(Run.Wall.Pending && Run.Wall.Layout == autoBefore.Layout &&
                    Run.Wall.Epoch == autoBefore.Epoch + 1, "crossing in occupied sweep must wait exactly once; x=" + actual +
                    " layout=" + Run.Wall.Layout + " pending=" + Run.Wall.Pending + " epoch=" + Run.Wall.Epoch);
                else if (ignored) Require(Run.Wall.Equals(autoBefore), "monster/cooldown crossing changed wall");
                else Require(!Run.Wall.Pending && Run.Wall.Layout == 1 - autoBefore.Layout &&
                    Run.Wall.Epoch == autoBefore.Epoch + (autoBefore.Pending ? 1 : 2) && Run.Wall.AutoReadyAt > 0,
                    "clear crossing did not apply exactly one automatic shift");
            }
            if (command == "auto-idle" || command == "auto-ready")
            {
                if (Elapsed < 5.4) return true;
                Require(Run.Wall.Equals(autoBefore) && !Run.Wall.Pending && manager.ServerTime.Time > Run.Wall.AutoReadyAt,
                    "ignored crossing replayed after cooldown");
            }
            if (command == "auto-still-wait")
            {
                if (Elapsed < 2) return true;
                Require(Run.Wall.Equals(autoBefore) && Run.Wall.Pending, "occupied wait moved or duplicated");
            }
            if (Elapsed < 0.9) return true;
            if (place || command.StartsWith("auto-teleport-", StringComparison.Ordinal))
                Require(Run.Wall.Equals(autoBefore), "placement teleport activated wall");
            if (command == "auto-reset") Require(Run.Wall.Layout == 0 && !Run.Wall.Pending && Run.Wall.AutoReadyAt == 0,
                "new round/rehost did not reset A, queue and cooldown");
            if (command == "auto-lobby-snapshot")
            {
                Require(!Run.PvpRunning && !Run.Wall.Pending, "round end kept automatic queue");
                autoRetained = Run.Wall;
            }
            if (command == "auto-store") autoRetained = Run.Wall;
            if (command == "auto-retained") Require(!Run.PvpRunning && Run.Wall.Equals(autoRetained), "rejoin changed retained layout/cooldown");
            Require(Run.Terminal.PuzzleId == autoPuzzle && !Run.Terminal.IsSolved, "automatic wall altered puzzle");
            var geometry = GameObject.Find("Shifting wall Room 1-2");
            Require(geometry != null && Vector3.Distance(geometry.transform.position, ShiftingWallState.Position(Run.Wall.Layout)) < 0.001f &&
                geometry.GetComponent<Collider>().enabled, "automatic wall geometry not replicated");
            Debug.Log("[BPVP-AUTO-WALL-TEST] slot=" + slot + " " + command + " layout=" + Run.Wall.Layout +
                " pending=" + Run.Wall.Pending + " epoch=" + Run.Wall.Epoch + " readyAt=" + Run.Wall.AutoReadyAt.ToString("F4"));
            Ack(); return true;
        }
#endif
    }
}
