using UnityEngine;

namespace BackroomsPvP
{
    // The open ends of the two pipes that carry a voice between the puzzle's rooms (decisions 114 and 135). What is spoken into
    // Fire comes out of In, and what is spoken into Out comes out of Stone, the end at the stone wall.
    public enum PipeMouth : byte { None, Fire, In, Out, Stone }

    public sealed partial class StoneSet
    {
        private const float MouthOut = 0.295f;      // how far an opening stands out of its wall
        // Around the whole end of a pipe, as wide as its rim: a look in here is on the metal.
        private static readonly Bounds Metal = new Bounds(new Vector3(0, 0, -0.15f), new Vector3(0.2f, 0.2f, 0.32f));

        // The end where a voice comes out; None for the ends that only listen.
        public static PipeMouth ComesOut(PipeMouth into) =>
            into == PipeMouth.Fire ? PipeMouth.In : into == PipeMouth.Out ? PipeMouth.Stone : PipeMouth.None;
        public static PipeMouth OtherEnd(PipeMouth end) =>
            end == PipeMouth.In ? PipeMouth.Fire : end == PipeMouth.Stone ? PipeMouth.Out : ComesOut(end);

        // The metal of an end, with z into its wall; null for no end, and for the stone wall's while it is still in the wall.
        public Transform PipeOf(in StoneBoard board, PipeMouth end) => !board.Active ? null :
            end == PipeMouth.Fire ? Fire.Find("Pipe") : end == PipeMouth.In ? Colours.Find("Pipe in") : end == PipeMouth.Out ? Colours.Find("Pipe out") :
            end == PipeMouth.Stone && board.Pipe > 0 && board.Pipe <= Places.Length ? Places[board.Pipe - 1].Find("Pipe") : null;

        // The middle of an end's opening.
        public bool MouthAt(in StoneBoard board, PipeMouth end, out Vector3 at)
        {
            var pipe = PipeOf(board, end);
            at = pipe != null ? pipe.TransformPoint(0, 0, -MouthOut) : default;
            return pipe != null;
        }

        // The end that a survivor at this place speaks into: next to its opening, on the open side of its wall. Nobody has to
        // look at it. now: the end the survivor is at already; there they may step back a little.
        public PipeMouth TalksInto(Vector3 feet, PipeMouth now) =>
            Near(Fire.Find("Pipe"), feet, now == PipeMouth.Fire ? StoneRules.PipeTalkStay : StoneRules.PipeTalk) ? PipeMouth.Fire :
            Near(Colours.Find("Pipe out"), feet, now == PipeMouth.Out ? StoneRules.PipeTalkStay : StoneRules.PipeTalk) ? PipeMouth.Out : PipeMouth.None;

        // The end beside this place where a voice only comes out. The own computer asks, for a line on the screen.
        public PipeMouth ListensAt(in StoneBoard board, Vector3 feet)
        {
            Transform colours = PipeOf(board, PipeMouth.In), stone = PipeOf(board, PipeMouth.Stone);
            return colours != null && Near(colours, feet, StoneRules.PipeTalkStay) ? PipeMouth.In :
                stone != null && Near(stone, feet, StoneRules.PipeTalkStay) ? PipeMouth.Stone : PipeMouth.None;
        }

        private static bool Near(Transform pipe, Vector3 feet, float reach)
        {
            var b = pipe.InverseTransformPoint(feet);
            return b.z < 0 && new Vector2(b.x, b.z + MouthOut).magnitude <= reach;
        }

        // An end under the view line and within reach, for a knock: the distance along the line, or -1. The host asks with a
        // little slack, as for every other act.
        public float Knocks(in StoneBoard board, PipeMouth end, Ray view, Vector3 feet, float slack)
        {
            var pipe = PipeOf(board, end);
            if (pipe == null || !Near(pipe, feet, StoneRules.Reach + slack)) return -1;
            var wide = Metal; wide.Expand(slack * 2);
            var look = new Ray(pipe.InverseTransformPoint(view.origin), pipe.InverseTransformDirection(view.direction));
            return wide.IntersectRay(look, out float distance) && Clear(view.origin, pipe.TransformPoint(0, 0, -MouthOut)) ? Mathf.Max(0, distance) : -1;
        }

        // What E offers for a look at the end of a pipe: a knock, for a survivor and for the monster.
        public StoneAim PipeAim(in StoneBoard board, Ray view, Vector3 feet, bool survivor) => PipeAim(board, view, feet, survivor, out _);

        private StoneAim PipeAim(in StoneBoard board, Ray view, Vector3 feet, bool survivor, out float nearest)
        {
            var best = PipeMouth.None; nearest = float.MaxValue;
            for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++)
            {
                float distance = Knocks(board, end, view, feet, 0);
                if (distance >= 0 && distance < nearest) { nearest = distance; best = end; }
            }
            if (best == PipeMouth.None) return default;
            string line = "Press E to knock on the pipe";
            if (ComesOut(best) == PipeMouth.None) line += "\nVoices come out here.";
            // Right beside the pipe the line about talking says it (VoicePanelText).
            else if (survivor && best == PipeMouth.Out && board.Pipe == 0 && TalksInto(feet, PipeMouth.None) != PipeMouth.Out) line += "\nIts other end is still in the wall.";
            return new StoneAim { Knock = best, Line = line };
        }
    }
}
