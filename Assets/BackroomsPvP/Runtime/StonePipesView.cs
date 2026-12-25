using UnityEngine;

namespace BackroomsPvP
{
    // The ends of the two pipes on one computer (decision 135): the own left fist that knocks on one, the ring of a knock, and
    // metal that trembles while it rings or while a voice comes out of it. Only looks and sounds: the host decides who hears what
    // (RoomStonePipes.cs, LanVoicePipes.cs). No saved look and no saved place changes.
    public sealed class StonePipesView
    {
        // A knock: the fist is at the metal after Hit seconds, rests on it for a moment and is back after StoneRules.KnockSeconds.
        private const float Hit = 0.4f * StoneRules.KnockSeconds, Rest = 0.03f, FistReach = 2.5f;
        private const float RingSeconds = 0.5f, RingMove = 0.006f, VoiceSeconds = 0.15f, VoiceMove = 0.0015f;
        private const float RingFull = 3;       // metres of full loudness; nothing at StoneRules.PipeHears
        private const float RimAt = -0.265f, RimRadius = 0.095f;
        // The fist comes from below the picture, at half its size and distance like the hand of StoneRoomsView.
        private static readonly Vector3 InView = new Vector3(-0.34f, -0.5f, 0.5f); private const float ViewSize = 0.5f;
        internal static readonly Color BeastSkin = new Color(0.1f, 0.085f, 0.08f), BeastSleeve = new Color(0.05f, 0.045f, 0.045f);

        private sealed class End
        {
            public PipeMouth Name;
            public Transform Pipe; public Transform[] Parts; public Vector3[] Homes;
            public float Rang = 99, Spoke = 99;      // seconds since a ring began and since a voice came out
            public bool Moved;
            public AudioSource Source;
        }

        private readonly StoneSet set;
        private readonly End[] ends = new End[4];
        private readonly Renderer skin, sleeve;
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private PipeMouth knocked; private float since;      // the own knock and its seconds
        private bool ringWaits;                              // its ring came before the fist is at the metal
        private bool beast; private float clock;

        public StonePipesView(StoneSet set)
        {
            this.set = set;
            for (int i = 0; i < ends.Length; i++) ends[i] = new End { Name = (PipeMouth)(i + 1) };
            skin = set.Fist.Find("Skin").GetComponent<Renderer>(); sleeve = set.Fist.Find("Sleeve").GetComponent<Renderer>();
        }

        // The sound source of a ring: its loudness goes down in a straight line and is over where a pipe is not heard any more.
        public static AudioSource RingSource(Transform parent, Vector3 at)
        {
            var source = new GameObject("Pipe ring").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false); source.transform.position = at;
            source.playOnAwake = false; source.spatialBlend = 1; source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = RingFull; source.maxDistance = StoneRules.PipeHears;
            return source;
        }

        // The own fist goes to this end.
        public void Knock(PipeMouth end) { knocked = end; since = 0; ringWaits = false; }

        // This end rings. The ring of the own knock waits until the fist is there.
        public void Ring(PipeMouth end)
        {
            if (end == knocked && since < Hit) ringWaits = true; else Sound(ends[end - PipeMouth.Fire]);
        }

        // A voice comes out of this end now.
        public void Speak(PipeMouth end) => ends[end - PipeMouth.Fire].Spoke = 0;

        private void Sound(End end)
        {
            end.Rang = 0;
            if (ChaseSounds.Silent || end.Pipe == null) return;
            if (end.Source == null) end.Source = RingSource(set.transform, default);
            end.Source.transform.position = end.Pipe.TransformPoint(0, 0, RimAt);
            end.Source.PlayOneShot(ChaseSounds.Knock, 0.8f);
        }

        // Every frame, after the camera has its place. view: the own eyes; ownHands: the picture shows them, with no map before them.
        public void Show(in StoneBoard board, float dt, Pose view, bool ownHands, bool monster)
        {
            clock += dt;
            foreach (var end in ends)
            {
                var pipe = set.PipeOf(board, end.Name);
                if (pipe != end.Pipe) Take(end, pipe);
            }
            MoveFist(dt, view, ownHands, monster);
            foreach (var end in ends) if (end.Pipe != null) Tremble(end, dt);
        }

        // The stone wall's end is another pipe in every round, and none before it is out of its wall.
        private static void Take(End end, Transform pipe)
        {
            if (end.Moved) for (int i = 0; i < end.Parts.Length; i++) end.Parts[i].localPosition = end.Homes[i];
            if (end.Source != null) end.Source.Stop();
            end.Pipe = pipe; end.Moved = false; end.Rang = end.Spoke = 99;
            if (pipe == null) return;
            end.Parts = new[] { pipe.Find("Tube"), pipe.Find("Rim"), pipe.Find("Opening") };
            end.Homes = System.Array.ConvertAll(end.Parts, part => part.localPosition);
        }

        private void MoveFist(float dt, Pose view, bool ownHands, bool monster)
        {
            bool shows = false;
            if (knocked != PipeMouth.None)
            {
                since += dt;
                var end = ends[knocked - PipeMouth.Fire]; var pipe = end.Pipe;
                shows = ownHands && pipe != null && since < StoneRules.KnockSeconds && Vector3.Distance(pipe.TransformPoint(0, 0, RimAt), view.position) < FistReach;
                if (shows)
                {
                    // To the side of the rim that is nearest to where the fist comes from.
                    Vector3 from = view.position + view.rotation * (InView * ViewSize), side = pipe.InverseTransformPoint(from); side.z = 0;
                    Vector3 at = pipe.TransformPoint((side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.left) * RimRadius + Vector3.forward * RimAt);
                    float back = Mathf.Clamp01((since - Hit - Rest) / (StoneRules.KnockSeconds - Hit - Rest));
                    float way = since < Hit ? since * since / (Hit * Hit) : 1 - back * back * (3 - 2 * back);
                    set.Fist.SetPositionAndRotation(Vector3.Lerp(from, at, way), Quaternion.LookRotation(at - from, view.rotation * Vector3.up));
                    set.Fist.localScale = Vector3.one * Mathf.Lerp(ViewSize, 1, way);
                    if (monster != beast) Dress(monster);
                }
                if (ringWaits && (!shows || since >= Hit)) { ringWaits = false; if (pipe != null) Sound(end); }
                if (!shows) knocked = PipeMouth.None;
            }
            if (set.Fist.gameObject.activeSelf != shows) set.Fist.gameObject.SetActive(shows);
        }

        // The monster's fist is dark.
        private void Dress(bool monster)
        {
            beast = monster;
            foreach (var (look, colour) in new[] { (skin, BeastSkin), (sleeve, BeastSleeve) })
            {
                if (!monster) { look.SetPropertyBlock(null); continue; }
                tint.SetColor("_BaseColor", colour); tint.SetColor("_EmissionColor", colour * 0.5f); look.SetPropertyBlock(tint);
            }
        }

        // The parts of the end move and not the pipe itself: its place says where the opening is.
        private void Tremble(End end, float dt)
        {
            bool rings = end.Rang < RingSeconds, speaks = end.Spoke < VoiceSeconds;
            if (!rings && !speaks && !end.Moved) return;
            var off = Vector3.zero;
            if (rings)
            {
                float left = 1 - end.Rang / RingSeconds;
                off += new Vector3(Mathf.Cos(end.Rang * 190), Mathf.Sin(end.Rang * 230 + 1), 0) * (RingMove * left * left);
            }
            if (speaks) off += new Vector3(Mathf.Sin(clock * 160), Mathf.Cos(clock * 210), 0) * (VoiceMove * (1 - end.Spoke / VoiceSeconds * 0.5f));
            end.Rang += dt; end.Spoke += dt;
            for (int i = 0; i < end.Parts.Length; i++) end.Parts[i].localPosition = end.Homes[i] + off;
            end.Moved = rings || speaks;
        }

        // Everything as the floor was saved.
        public void Dispose()
        {
            foreach (var end in ends)
            {
                Take(end, null);
                if (end.Source != null) Object.Destroy(end.Source.gameObject);
            }
            knocked = PipeMouth.None; ringWaits = false;
            if (beast) Dress(false);
            if (set.Fist != null) set.Fist.gameObject.SetActive(false);
        }
    }
}
