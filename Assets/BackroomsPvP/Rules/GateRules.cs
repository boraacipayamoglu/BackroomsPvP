using System;

namespace BackroomsPvP
{
    // Iron-bar gates (decisions 102 to 108, 131 and 136). A player lifts a gate by the body: down to grab the lower bar, then
    // the pull comes up with the legs, slow at first and faster as they straighten, then on over the head into a latch. A gate
    // let go before the latch falls by its weight. A survivor tugs an open gate's latch free; the monster cannot pull a gate
    // down. A locked gate opens to a survivor with a gate key, and the monster punches it open. First numbers from the test
    // floor, all here. The test floor's walker and the game read them.
    public static class GateRules
    {
        public const float Reach = 1.5f;                 // hold E within this many metres of a gate, looking at it
        public const float Height = 2.4f;                // the bars; the wall piece above closes the opening up to the ceiling
        public const float BarThickness = 0.03f;         // each bar, and the line of bars across the opening
        public const float StandEye = 1.65f, CrouchEye = 0.9f;   // the eye over the feet, standing and down at the lower bar
        // A survivor pulls with both hands.
        public const float SurvivorGrabSeconds = 0.35f;      // going down to the crouch; nothing lifts yet
        public const float SurvivorStandUpSeconds = 0.8f;    // the legs straighten: eye from the crouch to standing ...
        public const float SurvivorStandUpLift = 0.45f;      // ... and the gate up this share with it (its lower edge at 1.08 m)
        public const float SurvivorLegsSpeedUp = 0.75f;      // 0: an even rise, 1: from a standstill
        public const float SurvivorOverheadSeconds = 0.25f;  // then on over the head to the top, still speeding up
        public const float SurvivorLatchSeconds = 1.5f;      // latched after this long in all
        // The monster lifts with one hand (decision 107): the same motion, a bit faster and more even.
        public const float MonsterGrabSeconds = 0.25f, MonsterStandUpSeconds = 0.55f, MonsterStandUpLift = 0.7f,
            MonsterLegsSpeedUp = 0.25f, MonsterOverheadSeconds = 0.2f, MonsterLatchSeconds = 1.1f;
        public const float LatchOvershoot = 0.03f;       // over the top into the latch, and back
        public const float FallGravity = 9.81f;          // let go before the latch, the gate falls by its weight
        public const float TugSeconds = 0.3f;            // a survivor's short tug on an open gate frees the latch; then it falls
        public const float TugDip = 0.02f;               // the tug pulls the gate this share down against the latch
        public const float LiftMoveSpeed = 1.5f;         // the most a player moves while going down and pulling; no sprint
        // A gate never comes lower over a body in its opening than the body's head, its step, its skin and this margin.
        public const float Headroom = 0.07f;
        // A crouched survivor holds a gate low: its lower edge this high, clear of a crouched body, and ducks under it.
        public const float DuckHeight = BodyRules.CrouchHeight + BodyRules.StepOffset + BodyRules.Skin + Headroom, DuckLift = DuckHeight / Height;
        public const int MaxGates = 32;                  // as many as the game's gate board holds
        // A locked gate. A survivor's hand turns a gate key in the lock box; then the box falls off and the key is used up.
        public const int Keys = 4;                       // in a round, for the six locked gates
        public const float UnlockSeconds = 1.0f;
        // The monster only punches: the bars bend at each punch, and after the last one they give.
        public const int Punches = 3;
        public const float FirstPunchSeconds = 1.0f, PunchEverySeconds = 1.2f, BreakSeconds = 4.0f;
        public const float ShakeSeconds = 0.15f, ShakeMetres = 0.01f;   // each punch shakes the bars (0.03 m until 2026-12-19)
        // Who hears a gate (decision 136): the latch and a gate that falls shut, and the punches at a locked one.
        public const float HeardMetres = 12f, BreakHeardMetres = 25f;
        // A wedge in the rail of a closed gate (decision 137): the hand pushes it in, and the fist knocks on it three times. Nobody lifts the
        // gate until a survivor has pulled the wedge out, or the monster has broken it with the punches of a locked gate.
        public const float WedgeSeconds = 1.5f, WedgeOutSeconds = 1.0f;
        public const int Blows = 3;
        public static float BlowAt(int blow) => blow < 1 ? 0 : 0.35f + blow * 0.35f;     // 0.7, 1.05 and 1.4 s
        public const float BangSpeed = 1.0f;             // a falling gate bangs at the floor from this speed on, about 6 cm of fall

        // One lift's numbers: the survivor's two-handed pull or the monster's one-handed lift.
        public readonly struct Shape
        {
            public readonly float Grab, StandUp, StandUpLift, SpeedUp, Overhead, Latch;
            public float PullEnd => Grab + StandUp + Overhead;   // the top, before the latch's overshoot
            public Shape(float grab, float standUp, float standUpLift, float speedUp, float overhead, float latch)
            { Grab = grab; StandUp = standUp; StandUpLift = standUpLift; SpeedUp = speedUp; Overhead = overhead; Latch = latch; }
        }

        public static readonly Shape Survivor = new Shape(SurvivorGrabSeconds, SurvivorStandUpSeconds, SurvivorStandUpLift,
            SurvivorLegsSpeedUp, SurvivorOverheadSeconds, SurvivorLatchSeconds);
        public static readonly Shape Monster = new Shape(MonsterGrabSeconds, MonsterStandUpSeconds, MonsterStandUpLift,
            MonsterLegsSpeedUp, MonsterOverheadSeconds, MonsterLatchSeconds);
        public static Shape For(bool monster) => monster ? Monster : Survivor;

        private static float Clamp01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        public static float ClampLift(float lift) => lift < 0 ? 0 : lift > 1 + LatchOvershoot ? 1 + LatchOvershoot : lift;
        private static float Sin(float x) => (float)Math.Sin(x);
        private const float Pi = (float)Math.PI;

        // The legs' share of the stand-up from 0 to 1 over its time share x: slow at first, faster as they straighten.
        private static float Legs(in Shape s, float x) { x = Clamp01(x); return (1 - s.SpeedUp) * x + s.SpeedUp * x * x; }

        // Over the head: from StandUpLift to the top, starting as fast as the legs ended and speeding up if it must.
        private static float Overhead(in Shape s, float y)
        {
            y = Clamp01(y);
            float start = s.StandUpLift * (1 + s.SpeedUp) / s.StandUp;   // the legs' lift speed at the end
            float a = Clamp01(start * s.Overhead / (1 - s.StandUpLift));
            return a * y + (1 - a) * y * y;
        }

        // How high the gate stands at this time of holding E: 0 while grabbing, then the pull, then the latch.
        public static float LiftAt(in Shape s, float t)
        {
            if (t <= s.Grab) return 0;
            if (t <= s.Grab + s.StandUp) return s.StandUpLift * Legs(s, (t - s.Grab) / s.StandUp);
            if (t <= s.PullEnd) return s.StandUpLift + (1 - s.StandUpLift) * Overhead(s, (t - s.Grab - s.StandUp) / s.Overhead);
            return 1 + LatchOvershoot * Sin(Pi * Clamp01((t - s.PullEnd) / (s.Latch - s.PullEnd)));
        }

        // Where the eye goes at this time of a lift: down at the lower bar while grabbing, up with the legs, standing after.
        public static float EyeAt(in Shape s, float t) =>
            t <= s.Grab ? CrouchEye : CrouchEye + (StandEye - CrouchEye) * Legs(s, (t - s.Grab) / s.StandUp);

        // The eye goes down (and back up after a lift) this fast.
        public static float EyeSpeed(in Shape s) => (StandEye - CrouchEye) / s.Grab;

        // The time on the rising curve at which the gate stands at this lift: a lift goes on from where a half-lifted or
        // falling gate is.
        public static float TimeAt(in Shape s, float lift)
        {
            if (lift <= 0) return 0;
            float lo = 0, hi = s.PullEnd;
            for (int k = 0; k < 30; k++) { float m = (lo + hi) / 2; if (LiftAt(s, m) < lift) lo = m; else hi = m; }
            return hi;
        }

        // The time of a break at which this punch lands: 1, 2, 3. 0: before the first.
        public static float PunchAt(int punch) => punch < 1 ? 0 : FirstPunchSeconds + (punch - 1) * PunchEverySeconds;

        // The little pull down against the latch at this time of a tug.
        public static float TugLift(float t) => 1 - TugDip * Sin(Pi * Clamp01(t / TugSeconds));
    }

    // Fall: the monster's hand is still on a gate that it let go before the latch, until the gate is down (decision 132).
    // Unlock: a survivor turns a gate key in the lock. Break: the monster punches a locked gate. Low: a crouched survivor holds
    // a gate low. WedgeIn, WedgeOut: a survivor knocks a wedge into the rail or pulls it out. WedgeBreak: the monster punches the wedge.
    public enum GateAction : byte { None, Lift, Tug, Fall, Unlock, Break, Low, WedgeIn, WedgeOut, WedgeBreak }

    // One gate's motion in the game. Lift: 0 down, 1 fully up in the wall piece (a little more in the latch). Open: latched.
    // Locked: nobody lifts it. Punches: how far its bars are bent. Broken: it stands bent open for good. Banged: in the last
    // step it fell shut, hard enough to hear. Wedged: a wedge in its rail holds it down; WedgeHits: the punches in that wedge;
    // WedgeBlows: how often the fist has hit the wedge that goes in.
    public struct GateMotion
    {
        public float Lift, Speed;
        public bool Open, Falling, Locked, Broken, Banged, Wedged;
        public byte Punches, WedgeHits, WedgeBlows;

        // What holding E starts at this gate. None: the monster at an open gate (it cannot pull a gate down), a survivor
        // without a key at a locked one, and everyone at a broken one. A gate that is not down is caught where it is, and a
        // break goes on from the last punch. crouched: a survivor whose body is down; one who catches a gate that is high
        // enough to duck under holds it there.
        public GateAction Begin(bool monster, bool hasKey, out float holdTime, bool crouched = false)
        {
            holdTime = 0;
            if (Broken) return GateAction.None;
            if (Locked)
            {
                if (!monster) return hasKey ? GateAction.Unlock : GateAction.None;
                holdTime = GateRules.PunchAt(Punches);
                return GateAction.Break;
            }
            if (Wedged)
            {
                if (!monster) return GateAction.WedgeOut;
                holdTime = GateRules.PunchAt(WedgeHits);
                return GateAction.WedgeBreak;
            }
            if (Open) return monster ? GateAction.None : GateAction.Tug;
            Falling = false; Speed = 0;
            if (crouched && !monster && Lift >= GateRules.DuckLift - 0.0001f) return GateAction.Low;
            if (Lift > 0) holdTime = GateRules.TimeAt(GateRules.For(monster), Lift);
            return GateAction.Lift;
        }

        // What holding the left mouse button with a wedge starts: only a gate that is down takes one, and a locked, a broken or a
        // wedged one takes none.
        public GateAction BeginWedge()
        {
            if (Broken || Locked || Wedged || Open || Falling || Lift > 0) return GateAction.None;
            WedgeBlows = 0;
            return GateAction.WedgeIn;
        }

        // One step of a held gate. True when the action is finished: the gate is latched, its latch is free and it falls, its
        // lock is open, or it is broken. A crouched survivor's pull ends at the height to duck under, and the hands hold the
        // gate there (Low). When the body stands up, the pull goes on.
        public bool Hold(ref GateAction action, bool monster, ref float holdTime, float dt, bool crouched = false)
        {
            Banged = false;
            if (action == GateAction.Low)
            {
                if (crouched) return false;
                action = GateAction.Lift; holdTime = GateRules.TimeAt(GateRules.For(monster), Lift);
            }
            if (action == GateAction.Lift)
            {
                var shape = GateRules.For(monster); float before = Lift;
                holdTime += dt;
                Lift = GateRules.ClampLift(GateRules.LiftAt(shape, holdTime));
                if (crouched && !monster && Lift >= GateRules.DuckLift)
                {
                    Lift = Math.Max(before, GateRules.DuckLift); action = GateAction.Low; holdTime = 0;
                    return false;
                }
                if (holdTime < shape.Latch - 0.0001f) return false;
                Lift = 1; Open = true; Falling = false; Speed = 0;
                return true;
            }
            if (action == GateAction.Tug)
            {
                holdTime += dt;
                Lift = GateRules.TugLift(holdTime);
                if (holdTime < GateRules.TugSeconds - 0.0001f) return false;
                Lift = 1; Open = false; Falling = true; Speed = 0;
                return true;
            }
            if (action == GateAction.Unlock)
            {
                holdTime += dt;
                if (holdTime < GateRules.UnlockSeconds - 0.0001f) return false;
                Locked = false;
                return true;
            }
            if (action == GateAction.Break)
            {
                holdTime += dt;
                while (Punches < GateRules.Punches && holdTime >= GateRules.PunchAt(Punches + 1) - 0.0001f) Punches++;
                if (holdTime < GateRules.BreakSeconds - 0.0001f) return false;
                Locked = false; Broken = true;
                return true;
            }
            if (action == GateAction.WedgeIn)
            {
                holdTime += dt;
                while (WedgeBlows < GateRules.Blows && holdTime >= GateRules.BlowAt(WedgeBlows + 1) - 0.0001f) WedgeBlows++;
                if (holdTime < GateRules.WedgeSeconds - 0.0001f) return false;
                Wedged = true;
                return true;
            }
            if (action == GateAction.WedgeOut)
            {
                holdTime += dt;
                if (holdTime < GateRules.WedgeOutSeconds - 0.0001f) return false;
                Wedged = false;
                return true;
            }
            if (action == GateAction.WedgeBreak)
            {
                holdTime += dt;
                while (WedgeHits < GateRules.Punches && holdTime >= GateRules.PunchAt(WedgeHits + 1) - 0.0001f) WedgeHits++;
                if (holdTime < GateRules.BreakSeconds - 0.0001f) return false;
                Wedged = false; WedgeHits = 0;
                return true;
            }
            return false;
        }

        // The holder lets go before the end: a gate lifted short of the latch falls by its weight, a tug that has not freed
        // the latch and a key that has not opened the lock are undone. Bent bars stay bent, and punches stay in a wedge.
        public void LetGo(GateAction action)
        {
            if ((action == GateAction.Lift || action == GateAction.Low) && !Open) { Falling = Lift > 0; Speed = 0; }
            if (action == GateAction.Tug && Open) Lift = 1;
        }

        // One step of a gate nobody holds: a released gate falls by its weight and stays at `rest`, the lowest lift that the
        // bodies in its opening allow, until the opening is free.
        public void Tick(float rest, float dt)
        {
            Banged = false;
            if (!Falling) return;
            Speed += GateRules.FallGravity / GateRules.Height * dt;
            float next = Lift - Speed * dt, stop = Math.Min(Lift, rest), hit = Speed * GateRules.Height;
            if (next <= stop) { next = stop; Speed = 0; }
            Lift = GateRules.ClampLift(next);
            if (Lift > 0) return;
            Falling = false; Banged = hit >= GateRules.BangSpeed;
        }
    }
}
