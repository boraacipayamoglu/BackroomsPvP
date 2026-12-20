#if UNITY_EDITOR
using UnityEngine;

namespace BackroomsPvP
{
    // Test keys that jump to the parts of the puzzle, so that nobody has to walk there every time (Bora 2026-12-20). Not part of the game.
    public sealed partial class FloorDraftPuzzle
    {
        // In the order of the keys 3, 4, 5, 6, 7, 8, 9 and 0.
        public enum Shortcut { Fire, Colours, Stones, Sheet, Glasses, PaperMap, Exit, Start }
        private const float JumpAway = 1.3f;

        // False: there is no way to go, because the thing is in the hands.
        public bool GoTo(Shortcut to)
        {
            switch (to)
            {
                case Shortcut.Fire: return Before(fire, FireX, PaperHome(5));
                case Shortcut.Colours: return Before(colours, 0, new Vector3(0, 1.5f, 0));
                case Shortcut.Stones: return Before(place, 0, new Vector3(0, 1.4f, 0));
                case Shortcut.Exit: return Before(exitDoor, 0, new Vector3(0, 1.3f, 0));
                case Shortcut.Sheet:
                    return Wall.Sheet != SheetState.Away ? GoTo(Shortcut.Stones) : Beside(Carried.Sheet, roll, 0.4f);
                case Shortcut.Glasses: return Beside(Carried.Glasses, glasses, 0.17f);
                case Shortcut.PaperMap: return paperMap != null && Beside(Carried.None, paperMap, 0);
                default:
                    var start = Walker.Monster ? Walker.MonsterStart : Walker.SurvivorStart;
                    return Land(start, start + new Vector3(0, FloorDraftWalker.StandEye, 1));
            }
        }

        private bool Before(Transform wall, float x, Vector3 look) => Land(wall.TransformPoint(x, 0, -JumpAway), wall.TransformPoint(look));

        // The nearest free place around a thing with a clear view of it; where somebody put it down there is always at least their own place.
        private bool Beside(Carried thing, Transform t, float middle)
        {
            if (thing != Carried.None && Carrying == thing) { Say("You carry " + NameOf(thing) + "."); return false; }
            var look = t.position + Vector3.up * middle;
            foreach (float away in new[] { 0.8f, 1f, 0.6f, 1.2f })
                for (int i = 0; i < 16; i++)
                {
                    var beside = t.position + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.back * away;
                    if (!Ground(beside, out var feet) || !Room(feet) || !Clear(feet + Vector3.up * FloorDraftWalker.StandEye, look)) continue;
                    return Land(feet, look);
                }
            return Land(FloorBelow(t.position), look);
        }

        private bool Ground(Vector3 at, out Vector3 feet)
        {
            feet = FloorBelow(at);
            return Physics.Raycast(feet + Vector3.up * 0.1f, Vector3.down, 0.2f, ~0, QueryTriggerInteraction.Ignore);
        }

        private bool Room(Vector3 feet)
        {
            const float radius = 0.4f;
            foreach (var hit in Physics.OverlapCapsule(feet + Vector3.up * (radius + 0.05f), feet + Vector3.up * (FloorDraftWalker.StandHeight - radius), radius, ~0, QueryTriggerInteraction.Ignore))
                if (hit.gameObject != Walker.gameObject) return false;
            return true;
        }

        // What E was doing ends here, and a held E does nothing at the new place until it is let go.
        private bool Land(Vector3 feet, Vector3 look)
        {
            held = default; heldFor = 0; Progress = 0; waitRelease = wasHolding; note = ""; reach = 0; taken = 1;
            Walker.JumpTo(feet, look);
            lastBody = feet;                     // a jump leaves no trail
            return true;
        }
    }
}
#endif
