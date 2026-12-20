#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace BackroomsPvP
{
    // The player of the new Floor 1 test floor (Docs/FloorOneBuildPlan.md), for the Editor only and without networking.
    // It moves like the game's host does: ChaseStamina and ChaseRules give the speed, one CharacterController.Move per step,
    // gravity -20 (-2 on the ground). Keys and a test Route both go through Move. It also animates the pillar ring's landmarks.
    public sealed class FloorDraftWalker : MonoBehaviour
    {
        // Iron-bar gates, keys, jump and crouch (Bora 2026-12-18); the survivor's lift by the body, the monster's one-handed
        // lift and its punches at a locked gate (Bora 2026-12-19). First numbers, all here.
        public const float GateReach = 1.5f;             // hold E within this many metres of a gate, looking at it
        public const float GateHeight = 2.4f;            // the bars; the wall piece above closes the opening up to the ceiling
        public const float JumpApex = 1.0f;              // the feet rise this high: onto 0.9 m things, not onto 1.1 m ones
        public const float Gravity = 20f;
        public const float StandHeight = 2.0f, StandEye = 1.65f, CrouchHeight = 1.1f, CrouchEye = 0.9f, CrouchSpeed = 2.0f, StepOffset = 0.3f;
        public const float BodySkin = 0.08f;             // the body's skin width (FloorOneDraft builds it so)
        // A survivor's lift is done by the body, seen as the eye height: down to the crouch to grab the lower bar, then the pull
        // comes up with the eye, slow at first and faster as the legs straighten, then on over the head into the latch.
        public const float GrabSeconds = 0.35f;          // going down to the crouch; nothing lifts yet
        public const float StandUpSeconds = 0.8f;        // the legs straighten: eye from the crouch to standing ...
        public const float StandUpLift = 0.45f;          // ... and the gate up this share with it (its lower edge at 1.08 m)
        public const float LegsSpeedUp = 0.75f;          // 0: an even rise, 1: from a standstill
        public const float OverheadSeconds = 0.25f;      // then on over the head to the top, still speeding up
        public const float LatchOvershoot = 0.03f;       // over the top into the latch, and back ...
        public const float CursedLift = 0.5f;            // a survivor with a cursed hand lifts this much slower
        public const float LatchSeconds = 1.5f;          // ... latched after this long in all; it stays open until someone pulls it down
        public const float EyeSpeed = (StandEye - CrouchEye) / GrabSeconds;   // the eye goes down (and back up after a lift) this fast
        public const float LiftMoveSpeed = 1.5f;         // the most a survivor moves while going down and pulling; no sprint, no jump
        // Keep crouching while pulling and the gate stops where a crouched body passes with real clearance: over the crouched
        // body, the controller's step (it sweeps up to 0.3 m higher when it moves), its skin and a margin. A gate never falls lower
        // than this over a body in its opening.
        public const float Headroom = 0.07f;
        public const float DuckHeight = CrouchHeight + StepOffset + BodySkin + Headroom;   // 1.55 m
        public const float DuckLift = DuckHeight / GateHeight;
        public const float FallGravity = 9.81f;          // let go before the latch, the gate falls by its weight
        public const float TugSeconds = 0.3f;            // a survivor's short tug on an open gate frees the latch; then it falls by its weight
        // The monster lifts an unlocked gate with one hand (Bora 2026-12-19, replacing the punch): the survivor's motion, a bit
        // faster and with less struggle, its rise more even. Quiet: nobody hears it and the gate is not damaged.
        public const float MonsterGrabSeconds = 0.25f;     // going down to the crouch; nothing lifts yet
        public const float MonsterStandUpSeconds = 0.55f;  // the legs straighten ...
        public const float MonsterStandUpLift = 0.7f;      // ... and one hand brings the gate this share with them (lower edge at 1.68 m)
        public const float MonsterLegsSpeedUp = 0.25f;     // 0: an even rise, 1: from a standstill (the survivor: 0.75)
        public const float MonsterOverheadSeconds = 0.2f;  // then the arm pushes it on over the head to the top
        public const float MonsterLatchSeconds = 1.1f;     // latched after this long in all (the survivor: 1.5)
        public const float MonsterEyeSpeed = (StandEye - CrouchEye) / MonsterGrabSeconds;
        public static string[] PartNames(bool monster) => monster ? new[] { "grabbing", "lifting with one hand", "latched" } : new[] { "grabbing", "pulling", "latched" };
        // A locked gate the monster only punches through: it gives at the third punch.
        public const float MonsterBreakSeconds = 4.0f;   // the monster breaks through a locked gate ...
        public const int BreakJolts = 3;                 // ... in this many punches, the bars bending at each ...
        public static readonly float[] BreakJoltTimes = { 1.0f, 2.2f, 3.4f };   // ... at these seconds, before they give
        public const float JoltShakeSeconds = 0.15f, JoltShakeMetres = 0.01f;   // each punch shakes the bars (0.03 m until 2026-12-19)
        public const float BreakHeardMetres = 25f;       // everyone this near hears a punch (no sound on the test floor)

        public const float PullEnd = GrabSeconds + StandUpSeconds + OverheadSeconds;   // the top, before the latch's overshoot
        public const float MonsterPullEnd = MonsterGrabSeconds + MonsterStandUpSeconds + MonsterOverheadSeconds;

        // One lift's numbers: the survivor's two-handed pull or the monster's one-handed lift.
        private readonly struct Shape
        {
            public readonly float Grab, StandUp, StandUpLift, SpeedUp, Overhead, Latch;
            public float PullEnd => Grab + StandUp + Overhead;
            public Shape(float grab, float standUp, float standUpLift, float speedUp, float overhead, float latch)
            { Grab = grab; StandUp = standUp; StandUpLift = standUpLift; SpeedUp = speedUp; Overhead = overhead; Latch = latch; }
        }
        private static readonly Shape SurvivorShape = new Shape(GrabSeconds, StandUpSeconds, StandUpLift, LegsSpeedUp, OverheadSeconds, LatchSeconds);
        private static readonly Shape MonsterShape = new Shape(MonsterGrabSeconds, MonsterStandUpSeconds, MonsterStandUpLift, MonsterLegsSpeedUp, MonsterOverheadSeconds, MonsterLatchSeconds);

        // The legs' share of the stand-up from 0 to 1 over its time share x: slow at first, faster as they straighten.
        private static float Legs(in Shape s, float x) { x = Mathf.Clamp01(x); return (1 - s.SpeedUp) * x + s.SpeedUp * x * x; }
        // Over the head: from StandUpLift to the top, starting as fast as the legs ended and speeding up if it must.
        private static float Overhead(in Shape s, float y)
        {
            y = Mathf.Clamp01(y);
            float start = s.StandUpLift * (1 + s.SpeedUp) / s.StandUp;   // the legs' lift speed at the end
            float a = Mathf.Clamp01(start * s.Overhead / (1 - s.StandUpLift));
            return a * y + (1 - a) * y * y;
        }
        // How high the gate stands at this time of holding E: 0 while grabbing, then the pull, then the latch.
        private static float LiftAt(in Shape s, float t)
        {
            if (t <= s.Grab) return 0;
            if (t <= s.Grab + s.StandUp) return s.StandUpLift * Legs(s, (t - s.Grab) / s.StandUp);
            if (t <= s.PullEnd) return s.StandUpLift + (1 - s.StandUpLift) * Overhead(s, (t - s.Grab - s.StandUp) / s.Overhead);
            return 1 + LatchOvershoot * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - s.PullEnd) / (s.Latch - s.PullEnd)));
        }
        // Where the eye goes at this time of a lift: down to the crouch while grabbing (see Body), up with the legs, standing after.
        private static float EyeAt(in Shape s, float t) => t <= s.Grab ? CrouchEye : CrouchEye + (StandEye - CrouchEye) * Legs(s, (t - s.Grab) / s.StandUp);
        public static float SurvivorLift(float t) => LiftAt(SurvivorShape, t);
        public static float SurvivorEye(float t) => EyeAt(SurvivorShape, t);
        public static float MonsterLift(float t) => LiftAt(MonsterShape, t);
        public static float MonsterEye(float t) => EyeAt(MonsterShape, t);
        // The time on a rising curve at which it stands at this lift: a lift goes on from where a half-lifted or falling gate is.
        private static float TimeAt(Func<float, float> curve, float lift, float end)
        {
            if (lift <= 0) return 0;
            float lo = 0, hi = end;
            for (int k = 0; k < 30; k++) { float m = (lo + hi) / 2; if (curve(m) < lift) lo = m; else hi = m; }
            return hi;
        }

        // A gate as the test floor builds it: the bars move up into the wall piece; at the monster's jolts a bent copy of the
        // bars (Bends, inside Bars) shows instead; Bent replaces them when it breaks.
        [Serializable] public sealed class Gate
        {
            public string Name; public bool LockedAtStart; public Bounds Opening; public Transform Bars, Bent, Locks; public Transform[] Bends = new Transform[0];
            public bool Locked, Open, Broken; public float Lift;   // Lift: 0 down, 1 fully up in the wall piece (a little more in the latch); Open: latched
            public int Jolts;                                     // how far the monster has bent the bars of a locked gate
            public bool Falling; public float Speed;              // falling by its weight

            // The bars at this lift, shaken by an offset; their colliders stop bodies until the gate is fully up.
            public void Set(float lift, Vector3 shake = default)
            {
                Lift = Mathf.Clamp(lift, 0, 1 + LatchOvershoot);
                Bars.localPosition = Vector3.up * Lift * GateHeight + shake;
                foreach (var c in Bars.GetComponents<BoxCollider>()) c.enabled = !Broken && Lift < 1 - 0.0001f;
                Physics.SyncTransforms();   // bodies meet the bars where they are now, also within one frame
            }

            // The bars bent by this many jolts: the matching bent copy instead of the straight bars (the colliders stay).
            public void Bend(int jolts)
            {
                Jolts = jolts;
                var straight = Bars.GetComponent<Renderer>(); if (straight != null) straight.enabled = jolts == 0;
                for (int k = 0; k < Bends.Length; k++) Bends[k].gameObject.SetActive(k == jolts - 1);
            }

            // Bent open for good: the bent bars instead of the straight ones, nothing stops a body, the lock is gone.
            public void Break()
            {
                Broken = true; Open = true; Locked = false; Falling = false; Bend(0); Set(0);
                Bars.gameObject.SetActive(false); Bent.gameObject.SetActive(true); Locks.gameObject.SetActive(false);
                Physics.SyncTransforms();
            }

            public void Reset()
            {
                Broken = false; Open = false; Locked = LockedAtStart; Falling = false; Speed = 0;
                Bars.gameObject.SetActive(true); Bend(0); Bent.gameObject.SetActive(false); Locks.gameObject.SetActive(Locked);
                Set(0);
            }

            // One step of a gate nobody holds: a released gate falls by its weight and stays over the highest body in its
            // opening until the opening is free.
            public void Tick(float dt)
            {
                if (!Falling) return;
                Speed += FallGravity / GateHeight * dt;
                float next = Lift - Speed * dt, rest = Mathf.Min(Lift, RestOnBody());
                if (next <= rest) { next = rest; Speed = 0; }
                Set(next);
                if (Lift <= 0) Falling = false;
            }

            // The lowest the bars may come: over the head of the highest body in the opening (or under its edge), clear of the
            // controller's step sweep, its skin and a margin, so it walks out at full speed (a crouched body: DuckHeight); 0 when
            // the opening is free. Bodies are read from their transforms, not from physics queries, which see a moved controller
            // only after the next physics step.
            public float RestOnBody()
            {
                float top = 0;
                foreach (var body in UnityEngine.Object.FindObjectsByType<CharacterController>())
                {
                    if (!body.enabled) continue;
                    var p = body.transform.position; float bottom = p.y + body.center.y - body.height / 2, head = bottom + body.height;
                    var flat = new Vector3(Mathf.Clamp(p.x, Opening.min.x, Opening.max.x), 0, Mathf.Clamp(p.z, Opening.min.z, Opening.max.z));
                    if (Vector3.Distance(flat, new Vector3(p.x, 0, p.z)) >= body.radius + body.skinWidth || head <= Opening.min.y || bottom >= Opening.max.y) continue;
                    top = Mathf.Max(top, head + StepOffset + body.skinWidth + Headroom);
                }
                return top / GateHeight;
            }
        }

        [Serializable] public sealed class Area { public string Name; public Rect Rect; }
        public ChaseTuning Tuning; public Vector3 SurvivorStart, MonsterStart; public Area[] Areas;      // filled by FloorOneDraft; the last area wins
        public Transform Things, CardDoors, Landmarks, Signs; public string MapFile; public Vector3 MapPlace;   // MapPlace: x0, y0, k of the picture
        public Camera Eye; public Light Flashlight; public FloorDraftPuzzle Puzzle;
        public bool Monster, HasCard; public int ItemsFound; public float Seconds, Metres;
        public Vector3[] Route; public bool RouteDone; public int RouteIndex;
        public Gate[] Gates = new Gate[0]; public int Keys, GatesOpened; public float HoldSeconds;
        public bool Crouching { get; private set; }
        public string GateText { get; private set; } = "";
        public float GateProgress { get; private set; }
        public int GatePart { get; private set; }        // a survivor's lift: 1 grabbing, 2 pulling, 3 latched or holding; 0 otherwise
        public bool Holding => holdGate != null && holdAction == "hold";   // a survivor keeping a gate at the duck height
        public float EyeHeight => eyeNow;                // the eye over the feet; the body's height follows it (BodyHeight)
        // Going down to grab a gate and lifting it, survivor or monster: slow, no sprint, no jump. Not while holding it at the duck height.
        public bool Lifting => holdGate != null && holdAction == "lift";
        // On the ground: the controller touches something below and the middle of the body stands on it. A body hanging with its
        // rounded bottom on the edge of something higher than its feet is not on the ground: it cannot jump again or step up there.
        public bool Grounded => controller != null && controller.isGrounded && Supported();
        private bool Supported()
        {
            float r = controller.radius * 0.5f;
            var origin = transform.position + Vector3.up * (r + 0.05f);
            foreach (var hit in Physics.SphereCastAll(origin, r, Vector3.down, 0.05f + controller.skinWidth + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != controller && hit.distance > 0) return true;
            return false;
        }
        public string Note { get; private set; } = "";   // a refused stand-up

        // The view line from the eye.
        public Ray Look => new Ray(transform.position + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward);

        // The gate looked at: within GateReach of the body and the view line passes through its opening.
        public Gate Aimed()
        {
            Vector3 eye = transform.position + Vector3.up * EyeHeight, look = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            Gate best = null; float bestDistance = float.MaxValue;
            foreach (var g in Gates)
            {
                var flat = new Vector3(transform.position.x, g.Opening.center.y, transform.position.z);
                if (Vector3.Distance(g.Opening.ClosestPoint(flat), flat) > GateReach) continue;
                if (!g.Opening.IntersectRay(new Ray(eye, look), out float d) || d > GateReach + 1) continue;
                if (d < bestDistance) { best = g; bestDistance = d; }
            }
            return best;
        }

        private Gate holdGate;
        private string holdAction = "";
        private float holdTime, joltAt = -1;
        private bool waitRelease;   // a finished action needs E released before the next one
        private float eyeNow = StandEye, liftEye = -1;   // the eye now, and where a survivor's lift takes it (-1: no lift)
        private bool eyeGlide;      // the eye glides (GlideSpeed): during a lift and until it is back after one

        // Hold E: as a survivor, lift by going down and pulling (crouch held: stop at the duck height and hold it there), tug
        // an open gate's latch free, unlock with a key; as the monster, lift with one hand or punch through a locked gate. One call per
        // step with the state of the key; it also moves every gate nobody holds (falling) and the body's height during a lift.
        public void Interact(bool holding, float dt)
        {
            var aimed = Aimed();
            if (holdGate != null && (!holding || aimed != holdGate)) LetGo();
            if (!holding) { waitRelease = false; GatePart = 0; }
            if (holding && !waitRelease && aimed != null && holdGate == null) { holdGate = aimed; holdAction = Begin(aimed); }
            foreach (var other in Gates) if (other != holdGate || holdAction == "") other.Tick(dt);
            var g = holdGate;
            liftEye = -1;
            if (g == null) { if (!waitRelease) { GateProgress = 0; GateText = aimed == null ? "" : Describe(aimed); } }
            else
            {
                // Crouch held while holding at the duck height; let go of it and the pull goes on to the latch, once the body is
                // out from under the bars (it cannot stand up under them).
                if (holdAction == "hold" && !Crouching && g.RestOnBody() <= 0) { holdTime = TimeAt(SurvivorLift, g.Lift, PullEnd); holdAction = "lift"; }
                switch (holdAction)
                {
                    case "lift":
                    {
                        // The survivor pulls with both hands; the monster lifts with one, faster and more evenly. The same motion.
                        holdTime += Puzzle != null && Puzzle.Cursed ? dt * CursedLift : dt; HoldSeconds += dt;
                        var shape = Monster ? MonsterShape : SurvivorShape;
                        float lift = LiftAt(shape, holdTime);
                        liftEye = EyeAt(shape, holdTime); eyeGlide = true;
                        bool grabbing = holdTime < shape.Grab;
                        GatePart = grabbing ? 1 : 2;
                        GateProgress = holdTime / shape.Latch;
                        GateText = grabbing ? "Grabbing the lower bar" : Monster ? "Lifting it with one hand" : "Pulling the gate up";
                        if (Monster)
                        {
                            // The monster does not duck under: the crouch key does not stop its lift.
                            g.Set(lift);
                            if (holdTime >= shape.Latch - 0.0001f) { g.Set(1); g.Open = true; GatesOpened++; liftEye = -1; Done("Latched. The gate stays open until a survivor pulls it down."); GatePart = 3; }
                            break;
                        }
                        if (Crouching && lift >= DuckLift)
                        {
                            // Crouch held: the gate stops at the duck height (or where it is, if it is already higher).
                            g.Set(Mathf.Max(g.Lift, DuckLift)); holdAction = "hold"; GatePart = 3;
                            GateText = "Holding it low: duck under, or let go of crouch to pull it all the way";
                            break;
                        }
                        g.Set(lift);
                        if (holdTime >= LatchSeconds - 0.0001f) { g.Set(1); g.Open = true; GatesOpened++; liftEye = -1; Done("Latched. The gate stays open until someone pulls it down."); GatePart = 3; }
                        break;
                    }
                    case "hold":
                        GatePart = 3; GateProgress = TimeAt(SurvivorLift, DuckLift, PullEnd) / LatchSeconds;
                        GateText = "Holding it low: duck under, or let go of crouch to pull it all the way";
                        break;
                    case "tug":
                        holdTime += dt;
                        g.Set(1 - 0.02f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(holdTime / TugSeconds)));   // a little pull down against the latch
                        GateProgress = holdTime / TugSeconds; GateText = "Tugging the latch free";
                        if (holdTime >= TugSeconds - 0.0001f) { g.Set(1); g.Open = false; g.Falling = true; g.Speed = 0; Done("The latch lets go. The gate falls by its weight."); }
                        break;
                    case "break":
                    {
                        holdTime += dt; GateProgress = holdTime / MonsterBreakSeconds;
                        while (g.Jolts < BreakJolts && holdTime >= BreakJoltTimes[g.Jolts] - 0.0001f) { g.Bend(g.Jolts + 1); joltAt = holdTime; }
                        float since = holdTime - joltAt;
                        g.Set(0, joltAt >= 0 && since < JoltShakeSeconds ? Shudder(holdTime, JoltShakeMetres * (1 - since / JoltShakeSeconds)) : default);
                        GateText = g.Jolts == 0 ? "Winding up a punch at the locked gate" :
                            $"Punch {g.Jolts} of {BreakJolts} at the locked gate. Everyone within {BreakHeardMetres:0} m hears it.";
                        if (holdTime >= MonsterBreakSeconds - 0.0001f) { g.Break(); Done($"The gate is broken open. Everyone within {BreakHeardMetres:0} m heard it."); }
                        break;
                    }
                    default:
                        GateProgress = 0; GateText = Describe(g);
                        break;
                }
            }
            Body(dt);
        }

        // A shake of the bars along their width and up and down, from the time.
        private static Vector3 Shudder(float t, float size) => new Vector3(Mathf.Sin(t * 97f) * size, Mathf.Sin(t * 131f + 1f) * size * 0.5f, Mathf.Sin(t * 61f + 2f) * size * 0.5f);

        private string Begin(Gate g)
        {
            holdTime = 0; joltAt = -1;
            if (g.Broken) return "";
            if (g.Open) return Monster ? "" : "tug";   // the monster cannot pull a gate down
            if (g.Locked)
            {
                if (Monster) { holdTime = g.Jolts > 0 ? BreakJoltTimes[g.Jolts - 1] : 0; return "break"; }   // bends already made stay
                if (Keys <= 0) return "";
                Keys--; g.Locked = false; g.Locks.gameObject.SetActive(false);   // the key is used up; the gate stays unlocked
            }
            g.Falling = false; g.Speed = 0;
            if (!Monster && Crouching && g.Lift >= DuckLift - 0.0001f) { g.Set(g.Lift); return "hold"; }
            // A closed gate: grab it first. A gate that is not down is caught where it is.
            holdTime = g.Lift > 0 ? (Monster ? TimeAt(MonsterLift, g.Lift, MonsterPullEnd) : TimeAt(SurvivorLift, g.Lift, PullEnd)) : 0;
            return "lift";
        }

        private string Describe(Gate g) =>
            g.Broken ? "A broken gate. It cannot be pulled down." :
            g.Open ? (Monster ? "An open gate. The monster cannot pull it down." : "An open gate, latched. Hold E to tug the latch free; it falls by its weight.") :
            !g.Locked ? (Monster ? "A gate. Hold E to lift it with one hand." :"A heavy gate. Hold E to grab and pull it up; keep crouching to hold it low and duck under.") :
            Monster ? "A locked gate. Hold E to punch through it." :
            Keys > 0 ? "A locked gate. Hold E to open it with a key." : "Locked. A key from the floor opens it.";

        private void Done(string text) { GateText = text; GateProgress = 1; waitRelease = true; holdGate = null; holdAction = ""; }

        // Let go: a gate lifted short of the latch or held low falls by its weight (never onto a body in its opening), a tug
        // that has not freed the latch is undone, a break stops (its bends stay). The body goes back
        // to its own height.
        private void LetGo()
        {
            var g = holdGate;
            if (g != null && (holdAction == "lift" || holdAction == "hold") && !g.Open) { g.Set(g.Lift); g.Falling = g.Lift > 0; g.Speed = 0; }
            if (g != null && holdAction == "tug" && g.Open) g.Set(1);
            if (g != null && holdAction == "break" && !g.Broken) g.Set(0);
            holdGate = null; holdAction = ""; holdTime = 0; GatePart = 0; liftEye = -1;
        }

        // The eye: the player's pitch only; nothing tilts or shakes it.
        private void ApplyView() { if (Eye != null) Eye.transform.localRotation = Quaternion.Euler(pitch, 0, 0); }

        // Space: only from the ground, standing and not lifting a gate.
        public bool Jump()
        {
            if (!Grounded || Crouching || Lifting || eyeNow < StandEye - 0.001f) return false;
            verticalVelocity = Mathf.Sqrt(2 * Gravity * JumpApex);
            return true;
        }

        // Hold Ctrl or C. Standing up is refused while something is above the crouched body. True when the wanted state holds.
        public bool SetCrouch(bool want)
        {
            if (want == Crouching) { if (!want) Note = ""; return true; }
            float r = controller.radius;
            if (!want)
            {
                Vector3 p = transform.position;
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * (CrouchHeight - r), p + Vector3.up * (StandHeight - r), r - 0.03f, ~0, QueryTriggerInteraction.Ignore))
                    if (c != controller) { Note = "No room to stand up here"; return false; }
            }
            Crouching = want; Note = "";
            if (!eyeGlide) SetEye(EyeTarget);   // a plain crouch or stand-up is at once, as before; during a lift the eye glides
            return true;
        }

        // Where the eye goes: crouched with the key, else where a lift takes it, else standing.
        private float EyeTarget => Crouching ? CrouchEye : liftEye >= 0 ? liftEye : StandEye;
        public static float BodyHeight(float eye) => Mathf.Lerp(CrouchHeight, StandHeight, Mathf.InverseLerp(CrouchEye, StandEye, eye));

        // One step of the body's height during and after a lift: the eye moves toward its target at most GlideSpeed, and the
        // controller grows with it only where there is room above (it never pops through the bars or anything else).
        private float GlideSpeed => Monster ? MonsterEyeSpeed : EyeSpeed;
        private void Body(float dt)
        {
            if (!eyeGlide) return;
            float target = EyeTarget, next = Mathf.MoveTowards(eyeNow, target, GlideSpeed * dt);
            if (next > eyeNow + 1e-6f)
            {
                float r = controller.radius, h = BodyHeight(next);
                Vector3 p = transform.position;
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * r, p + Vector3.up * (h - r), r - 0.03f, ~0, QueryTriggerInteraction.Ignore))
                    if (c != controller) { next = eyeNow; break; }
            }
            SetEye(next);
            if (liftEye < 0 && Mathf.Abs(eyeNow - target) < 1e-5f) eyeGlide = false;
        }

        private void SetEye(float eye)
        {
            eyeNow = eye;
            float h = BodyHeight(eye);
            controller.height = h; controller.center = new Vector3(0, h / 2, 0);
            if (Eye != null) Eye.transform.localPosition = new Vector3(0, eye, 0);
        }   // when Route is set, the walker follows it with the key movement code
        public bool Sprinting { get; private set; }
        public bool FlashlightOn => Flashlight != null && Flashlight.enabled;
        public bool DarkSight { get; private set; }

        private const float LookSensitivity = 0.12f, PitchLimit = 85, TakeRange = 1.2f, DoorRange = 1.5f, Chest = 1.2f, RouteReach = 0.3f;
        private static readonly Color DarkSightAmbient = new Color(0.45f, 0.45f, 0.5f);
        private CharacterController controller;
        private ChaseStamina stamina;
        private float verticalVelocity, yaw, pitch;
        private bool hideText, showMap;
        private Color normalAmbient;
        private Texture2D mapPicture, mapShown;   // the drawing as loaded, and scaled to the pixels it fills on screen
        // Animated landmarks by name: one light and glowing material each, or a drop.
        private sealed class Glowing { public Light Light; public Material Material; public Color Glow; }
        private readonly List<Glowing> tubes = new List<Glowing>(), redLamps = new List<Glowing>(), warningLamps = new List<Glowing>();
        private readonly List<Transform> drops = new List<Transform>();
        public float DropFrom = 2.95f;   // where a water drop starts: just under the ceiling; the builder sets it
        public int WarningLamps => warningLamps.Count;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            normalAmbient = RenderSettings.ambientLight;
            yaw = transform.eulerAngles.y;
            if (Things != null) RestoreGlow(Things.parent);
            if (Landmarks != null)
                foreach (Transform mark in Landmarks)
                {
                    if (mark.name == "flickering tube") Add(tubes, mark, "Tube");
                    if (mark.name == "slow red lamp") Add(redLamps, mark, "Lamp");
                    if (mark.name == "warning lamp") Add(warningLamps, mark, "Lamp");
                    if (mark.name == "dripping water" && mark.Find("Drop") != null) drops.Add(mark.Find("Drop"));
                }
            Restart(false);
        }

        private static void Add(List<Glowing> list, Transform mark, string part)
        {
            var renderer = mark.Find(part)?.GetComponent<Renderer>();
            if (renderer == null) return;
            var material = renderer.material;   // its own copy, so each one can be animated
            list.Add(new Glowing { Light = mark.GetComponentInChildren<Light>(), Material = material, Glow = material.GetColor("_EmissionColor") });
        }

        // The materials of the test floor live in the unsaved scene. Entering Play mode reloads the scene and keeps their
        // emission colour but drops the _EMISSION keyword, so every lit area would go dark. Turn it on again where there is glow.
        private static void RestoreGlow(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.HasProperty("_EmissionColor") && material.GetColor("_EmissionColor").maxColorComponent > 0)
                        material.EnableKeyword("_EMISSION");
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(MapFile) && File.Exists(MapFile))
            {
                mapPicture = new Texture2D(2, 2);
                if (!mapPicture.LoadImage(File.ReadAllBytes(MapFile))) { Destroy(mapPicture); mapPicture = null; }
                else if (!Application.isBatchMode) MapFor(Screen.width, Screen.height, out _);   // scale it now, not on the first M
            }
            // The first soft-shadowed flashlight would show the cyan placeholder while its shaders compile.
            if (!Application.isBatchMode && Eye != null && Flashlight != null) FlashlightShaderWarmup.Warm(Eye, Flashlight);
        }

        private void OnDestroy()
        {
            RenderSettings.ambientLight = normalAmbient;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (mapPicture != null) Destroy(mapPicture);
            if (mapShown != null) Destroy(mapShown);
        }

        public void Restart(bool monster)
        {
            Monster = monster; HasCard = false; ItemsFound = 0; Seconds = Metres = 0; Keys = 0; GatesOpened = 0; HoldSeconds = 0;
            LetGo(); waitRelease = false; GateText = ""; GateProgress = 0;
            foreach (var g in Gates) g.Reset();
            Crouching = false; eyeGlide = false; liftEye = -1; SetEye(StandEye);
            Note = "";
            Route = null; RouteDone = false; RouteIndex = 0;
            if (Things != null)
            {
                foreach (Transform thing in Things) thing.gameObject.SetActive(true);
                ShowOne("Stun gun spot"); ShowOne("Card spot");
            }
            if (CardDoors != null) foreach (Transform door in CardDoors) door.gameObject.SetActive(true);
            if (Flashlight != null) Flashlight.enabled = false;
            SetDarkSight(monster);   // the monster starts with dark sight on (Bora 2026-12-19)
            PlaceAt(monster ? MonsterStart : SurvivorStart, 0);
            if (Puzzle != null) Puzzle.NewGame(Random.Range(int.MinValue, int.MaxValue));
        }

        // One random place of this kind stays; the others are hidden for the round.
        private void ShowOne(string name)
        {
            int count = 0;
            foreach (Transform thing in Things) if (thing.name == name) count++;
            int keep = Random.Range(0, count);
            foreach (Transform thing in Things) if (thing.name == name) thing.gameObject.SetActive(keep-- == 0);
        }

        // To another place at once, standing and looking at a point; a gate in the hands is let go.
        public void JumpTo(Vector3 feet, Vector3 look)
        {
            waitRelease |= holdGate != null; LetGo(); GateText = ""; GateProgress = 0;
            Crouching = false; eyeGlide = false; SetEye(StandEye); Note = "";
            var way = look - (feet + Vector3.up * StandEye);
            PlaceAt(feet, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -PitchLimit, PitchLimit);
        }

        // 3 to 9 and 0, in the order of FloorDraftPuzzle.Shortcut.
        private static readonly Key[] JumpKeys = { Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };

        public void PlaceAt(Vector3 point, float yaw)
        {
            controller.enabled = false;
            this.yaw = yaw; pitch = 0;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            controller.enabled = true;
            verticalVelocity = 0; Sprinting = false;
            stamina = ChaseStamina.Full(Tuning);
        }

        public void Move(Vector2 axes, bool sprint, float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            axes = Vector2.ClampMagnitude(axes, 1);
            bool lifting = Lifting;
            Sprinting = stamina.Step(Tuning, !Monster && !Crouching && !lifting && sprint && axes.y > 0, dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            float speed = Crouching ? CrouchSpeed * (axes.y < 0 ? Tuning.BackwardFactor : 1) : ChaseRules.MoveSpeed(Tuning, Monster, axes.y, Sprinting);
            if (lifting) speed = Mathf.Min(speed, LiftMoveSpeed);
            Vector3 velocity = transform.TransformDirection(new Vector3(axes.x, 0, axes.y)) * speed;
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            // The mean speed over the step, so a jump peaks at JumpApex whatever the frame time.
            float before_ = verticalVelocity;
            verticalVelocity += -Gravity * dt;
            velocity.y = (before_ + verticalVelocity) / 2;
            // No stepping up while in the air: a jump must clear a thing by itself.
            bool grounded = Grounded;
            controller.stepOffset = grounded ? Mathf.Min(StepOffset, controller.height / 2) : 0;

            Vector3 before = transform.position;
            Vector3 step = velocity * dt;
            if (!grounded) { var flat = AirSlide(new Vector3(step.x, 0, step.z)); step = new Vector3(flat.x, step.y, flat.z); }
            controller.Move(step);
            Vector3 moved = transform.position - before; moved.y = 0;
            Metres += moved.magnitude; Seconds += dt;
            TakeThings();
            OpenCardDoors();
        }

        // In the air the body does not push sideways into anything whose top is above its feet; it slides along it. Without this
        // the rounded bottom of the capsule rides up an edge up to 0.35 m above the feet, and a 1.0 m jump gets onto 1.1 m things.
        private Vector3 AirSlide(Vector3 horizontal)
        {
            float feet = transform.position.y - controller.skinWidth;   // the body rests one skin width above what it stands on
            for (int k = 0; k < 2; k++)
            {
                float length = horizontal.magnitude;
                if (length < 1e-5f) break;
                Vector3 centre = transform.position + controller.center, half = Vector3.up * (controller.height / 2 - controller.radius);
                bool found = false; Vector3 normal = Vector3.zero; float nearest = float.MaxValue;
                foreach (var hit in Physics.CapsuleCastAll(centre + half, centre - half, controller.radius, horizontal / length, length + controller.skinWidth, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == controller || hit.collider.bounds.max.y <= feet + 0.02f) continue;
                    var n = new Vector3(hit.normal.x, 0, hit.normal.z);
                    if (n.sqrMagnitude < 0.01f || hit.distance >= nearest) continue;
                    found = true; nearest = hit.distance; normal = n.normalized;
                }
                if (!found) break;
                float into = Vector3.Dot(horizontal, normal);
                if (into >= 0) break;
                horizontal -= normal * into;
            }
            return horizontal;
        }

        // Within 1.2 m on the floor and nothing between the chest and the thing.
        public bool CanTake(Transform thing)
        {
            Vector3 flat = thing.position - transform.position; flat.y = 0;
            if (flat.magnitude > TakeRange) return false;
            Vector3 chest = transform.position + Vector3.up * Chest, to = thing.position - chest;
            foreach (var hit in Physics.RaycastAll(chest, to.normalized, to.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != controller && !hit.transform.IsChildOf(thing)) return false;
            return true;
        }

        private void TakeThings()
        {
            if (Monster || Things == null || (Puzzle != null && Puzzle.Cursed)) return;
            foreach (Transform thing in Things)
            {
                if (!thing.gameObject.activeSelf || (thing.name != "Item" && thing.name != "Stun gun spot" && thing.name != "Card spot" && thing.name != "Key") || !CanTake(thing)) continue;
                thing.gameObject.SetActive(false);
                if (thing.name == "Item") ItemsFound++;
                if (thing.name == "Key") Keys++;
                if (thing.name == "Card spot") HasCard = true;
            }
        }

        // As in the game: a survivor with the card opens a card door by walking up to it, and it stays open.
        private void OpenCardDoors()
        {
            if (Monster || !HasCard || CardDoors == null) return;
            foreach (Transform door in CardDoors)
            {
                if (!door.gameObject.activeSelf) continue;
                var box = door.GetComponent<Collider>().bounds;
                Vector3 at = new Vector3(transform.position.x, box.center.y, transform.position.z);
                if (Vector3.Distance(box.ClosestPoint(at), at) <= DoorRange) door.gameObject.SetActive(false);
            }
        }

        public bool ToggleFlashlight()
        {
            if (Flashlight == null) return false;
            if (Monster) { Flashlight.enabled = false; return false; }
            Flashlight.enabled = !Flashlight.enabled;
            return true;
        }

        // The monster's dark sight: ambient light raised so dark areas show. On when the monster starts (Bora 2026-12-19); N turns it off and on.
        public bool SetDarkSight(bool on)
        {
            DarkSight = on && Monster;
            RenderSettings.ambientLight = DarkSight ? DarkSightAmbient : normalAmbient;
            return DarkSight;
        }

        private void Update()
        {
            AnimateLandmarks(Time.time);
            if (Route != null && !RouteDone) { FollowRoute(Time.deltaTime); return; }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Application.isFocused) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = LocalLookSettings.ScaleDelta(mouse.delta.ReadValue(), LookSensitivity);
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -PitchLimit, PitchLimit);
            }
            Vector2 axes = Vector2.zero;
            bool sprint = false;
            showMap = false;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Restart(false);
                if (keyboard.digit2Key.wasPressedThisFrame) Restart(true);
                if (Puzzle != null)
                    for (int i = 0; i < JumpKeys.Length; i++) if (keyboard[JumpKeys[i]].wasPressedThisFrame) Puzzle.GoTo((FloorDraftPuzzle.Shortcut)i);
                if (keyboard.fKey.wasPressedThisFrame) ToggleFlashlight();
                if (keyboard.hKey.wasPressedThisFrame) hideText = !hideText;
                if (keyboard.nKey.wasPressedThisFrame) SetDarkSight(!DarkSight);
                showMap = keyboard.mKey.isPressed && MayShowMap;
                if (keyboard.pKey.wasPressedThisFrame && Puzzle != null) Puzzle.ShowAnswer = !Puzzle.ShowAnswer;
                if (keyboard.tKey.wasPressedThisFrame && Puzzle != null) Puzzle.ShowTrail = !Puzzle.ShowTrail;
                axes = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                    (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                Step(new Controls { Axes = axes, Sprint = sprint, Crouch = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed,
                    Jump = keyboard.spaceKey.wasPressedThisFrame, Use = keyboard.eKey.isPressed, PutDown = keyboard.gKey.wasPressedThisFrame }, Time.deltaTime);
            }
            else Move(axes, sprint, Time.deltaTime);
        }

        // What a player holds in one frame. Step is the one path from the keys to the body, also for the checks.
        public struct Controls { public Vector2 Axes; public bool Sprint, Crouch, Jump, Use, PutDown; public float Turn, LookUp; }
        public void Step(Controls c, float dt)
        {
            yaw += c.Turn;
            pitch = Mathf.Clamp(pitch - c.LookUp, -PitchLimit, PitchLimit);
            SetCrouch(c.Crouch);
            if (c.Jump) Jump();
            // The puzzle asks for E first, but never while a gate is in the hands or until E is let go after a gate.
            bool taken = Puzzle != null && Puzzle.Use(c.Use && holdGate == null && !waitRelease, dt);
            if (c.PutDown && Puzzle != null) Puzzle.PutDown();
            Interact(c.Use && !taken, dt);
            Move(c.Axes, c.Sprint, dt);
        }

        private void FollowRoute(float dt)
        {
            while (RouteIndex < Route.Length)
            {
                Vector3 gap = Route[RouteIndex] - transform.position; gap.y = 0;
                if (gap.magnitude > RouteReach) break;
                RouteIndex++;
            }
            if (RouteIndex >= Route.Length) { RouteDone = true; return; }
            Vector3 to = Route[RouteIndex] - transform.position;
            yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; pitch = 0;
            // A closed gate ahead that the way goes through: hold E, as a player does, and wait.
            var gate = Aimed();
            bool onWay = false;
            for (int i = RouteIndex; gate != null && i < Mathf.Min(Route.Length, RouteIndex + 4) && !onWay; i++)
                onWay = gate.Opening.Contains(new Vector3(Route[i].x, gate.Opening.center.y, Route[i].z));
            if (onWay && !gate.Open)
            {
                Interact(true, dt);
                Move(Vector2.zero, false, dt);
                return;
            }
            Interact(false, dt);
            Move(Vector2.up, false, dt);
        }

        private void LateUpdate()
        {
            ApplyView();
            if (Puzzle != null) Puzzle.HoldHand();
            if (Signs == null || Eye == null) return;
            foreach (Transform sign in Signs)
            {
                Vector3 away = sign.position - Eye.transform.position; away.y = 0;
                if (away.sqrMagnitude > 0.01f) sign.rotation = Quaternion.LookRotation(away);
            }
        }

        // The tube flickers, the red lamp swells and fades in 4 s, a drop falls every 1.5 s, the warning lamps blink slowly
        // (1.4 s on, 1.4 s off; glow only, they have no light).
        public void AnimateLandmarks(float t)
        {
            bool on = Mathf.PerlinNoise(t * 6, 0.3f) > 0.35f && Mathf.PerlinNoise(t * 31, 2.7f) > 0.2f;
            foreach (var tube in tubes)
            {
                if (tube.Light != null) tube.Light.intensity = on ? 2 : 0.1f;
                tube.Material.SetColor("_EmissionColor", tube.Glow * (on ? 1 : 0.05f));
            }
            float swell = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2 / 4);
            foreach (var lamp in redLamps)
            {
                if (lamp.Light != null) lamp.Light.intensity = 2 * swell;
                lamp.Material.SetColor("_EmissionColor", lamp.Glow * (0.1f + 0.9f * swell));
            }
            bool blink = t % 2.8f < 1.4f;
            foreach (var lamp in warningLamps) lamp.Material.SetColor("_EmissionColor", lamp.Glow * (blink ? 1 : 0.04f));
            float fall = t % 1.5f, y = DropFrom - 0.5f * 9.81f * fall * fall;
            foreach (var drop in drops)
            {
                drop.gameObject.SetActive(y > 0);
                drop.localPosition = new Vector3(0, Mathf.Max(y, 0), 0);
            }
        }

        // Glow of the first warning lamp, red lamp and tube now; for the test walk.
        public float WarningGlow => warningLamps.Count > 0 ? warningLamps[0].Material.GetColor("_EmissionColor").maxColorComponent : 0;
        public float RedLampLight => redLamps.Count > 0 && redLamps[0].Light != null ? redLamps[0].Light.intensity : 0;

        private void OnGUI()
        {
            if (Puzzle != null && Puzzle.Carrying == Carried.Glasses && !Monster)
            {
                // The worn glasses tint the view a little.
                var plain = GUI.color; GUI.color = new Color(0.7f, 0.4f, 0.85f, 0.09f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = plain;
            }
            if (showMap && mapPicture != null) DrawMap();
            if (hideText) return;
            string area = AreaAt(transform.position);
            int found = 0;
            if (Things != null) foreach (Transform thing in Things) if (thing.name == "Item") found++;
            if (Puzzle != null) found -= Puzzle.PlacesUsed;
            string text = $"{(Monster ? "Monster" : "Survivor")}   {area}   {(int)Seconds / 60}:{(int)Seconds % 60:00}   {Metres:0} m   " +
                $"items {ItemsFound} of {found}   card: {(HasCard ? "yes" : "no")}" + (Monster ? $"   dark sight: {(DarkSight ? "on" : "off")}" : $"   keys: {Keys}") +
                (Crouching ? "   crouching" : "") +
                "\nWASD walk, mouse look, Shift sprint, Space jump, Ctrl or C crouch, E use, G put down, F flashlight, hold M map, 1 survivor, 2 monster, N dark sight (monster), P answer, T trail, H hide, Esc mouse" +
                "\nJump to: 3 fire, 4 colours, 5 stones, 6 sheet, 7 glasses, 8 paper map, 9 exit, 0 start";
            if (Puzzle != null && !Monster)
                text += "\ncarrying: " + FloorDraftPuzzle.NameOf(Puzzle.Carrying) + (Puzzle.HasMap ? "   paper map: yes" : "   paper map: no") +
                    (Puzzle.Cursed ? $"   your hand is cursed: {Math.Ceiling(Puzzle.CurseLeft):0} s" : "") + (Puzzle.ShowAnswer ? "\n" + Puzzle.Answer() : "");
            // Readable on a sharp screen: the text grows with the Game view.
            float scale = Mathf.Max(1, Screen.height / 600f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.Label(new Rect(10, 8, Screen.width / scale - 20, 200), text);
            // The gate in view: what holding E does, and how far along it is.
            // Or the puzzle's line, unless a gate is in the hands.
            bool puzzleLine = Puzzle != null && Puzzle.Line != "" && holdGate == null;
            string line = !string.IsNullOrEmpty(Note) ? Note : puzzleLine ? Puzzle.Line : GateText;
            float progress = puzzleLine ? Puzzle.Progress : GateProgress;
            if (!string.IsNullOrEmpty(line))
            {
                float w = Screen.width / scale, h = Screen.height / scale;
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, h * 0.62f, w, 24), line, style);
                bool gateParts = GatePart > 0 && !puzzleLine;
                if (gateParts || (progress > 0 && progress < 1))
                {
                    var bar = new Rect(w / 2 - 100, h * 0.62f + 26, 200, 8);
                    GUI.Box(bar, GUIContent.none);
                    GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * Mathf.Clamp01(progress), bar.height - 2), Texture2D.whiteTexture);
                    if (gateParts)
                    {
                        // A lift in its three parts: marks on the bar where they change, the names below, the current one bright.
                        var previousColour = GUI.color;
                        float[] ends = Monster ? new[] { MonsterGrabSeconds / MonsterLatchSeconds, MonsterPullEnd / MonsterLatchSeconds, 1 } : new[] { GrabSeconds / LatchSeconds, PullEnd / LatchSeconds, 1 };
                        string[] parts = PartNames(Monster);
                        if (Holding) parts[2] = "holding";
                        GUI.color = new Color(0.1f, 0.1f, 0.1f);
                        for (int i = 0; i < 2; i++) GUI.DrawTexture(new Rect(bar.x + bar.width * ends[i] - 1, bar.y, 2, bar.height), Texture2D.whiteTexture);
                        var small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.Max(9, GUI.skin.label.fontSize - 2) };
                        for (int i = 0; i < 3; i++)
                        {
                            GUI.color = i + 1 == GatePart ? Color.white : new Color(1, 1, 1, 0.4f);
                            GUI.Label(new Rect(bar.x - 40 + i * 100, bar.y + 10, 120, 20), parts[i], small);
                        }
                        GUI.color = previousColour;
                    }
                }
            }
            if (Monster) return;
            var frame = new Rect(10, Screen.height / scale - 24, 160, 10);
            GUI.Box(frame, GUIContent.none);
            float fill = stamina.Fraction(Tuning);
            var previous = GUI.color;
            GUI.color = fill < 0.34f ? new Color(0.9f, 0.35f, 0.2f) : new Color(0.85f, 0.85f, 0.8f);
            GUI.DrawTexture(new Rect(frame.x + 1, frame.y + 1, (frame.width - 2) * Mathf.Clamp01(fill), frame.height - 2), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // The drawing with a red dot at the walker and a short line in the view direction. The picture is scaled once to
        // the whole pixels it fills (90% of the view's height, or of its width when that is smaller) and drawn 1:1, so a large
        // picture stays sharp; it is scaled again when the view changes size.
        private void DrawMap()
        {
            GUI.matrix = Matrix4x4.identity;
            if (!MapFor(Screen.width, Screen.height, out var frame)) return;
            GUI.DrawTexture(frame, mapShown);
            // The stone place: a blue ring of short strokes, once the paper map at Security is taken.
            if (Puzzle != null && Puzzle.Mark(out var stones))
            {
                var middle = MapDot(frame, stones); float unit = Mathf.Max(1, Screen.height / 600f);
                var was = GUI.color; GUI.color = new Color(0.1f, 0.3f, 1f);
                for (int i = 0; i < 24; i++)
                {
                    GUI.matrix = Matrix4x4.identity; GUIUtility.RotateAroundPivot(i * 15, middle);
                    GUI.DrawTexture(new Rect(middle.x - 2.2f * unit, middle.y - 15 * unit, 4.4f * unit, 3.5f * unit), Texture2D.whiteTexture);
                }
                GUI.matrix = Matrix4x4.identity; GUI.color = was;
            }
            var dot = MapDot(frame, transform.position);
            float size = Mathf.Max(1, Screen.height / 600f);
            var previous = GUI.color;
            GUI.color = Color.red;
            GUIUtility.RotateAroundPivot(yaw, dot);
            GUI.DrawTexture(new Rect(dot.x - 1.5f * size, dot.y - 22 * size, 3 * size, 22 * size), Texture2D.whiteTexture);
            GUI.matrix = Matrix4x4.identity;
            GUI.DrawTexture(new Rect(dot.x - 6 * size, dot.y - 6 * size, 12 * size, 12 * size), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // The name of the room at this point; the last drawn one wins.
        public string AreaAt(Vector3 at)
        {
            if (Areas != null)
                for (int i = Areas.Length - 1; i >= 0; i--)
                    if (Areas[i].Rect.Contains(new Vector2(at.x, at.z))) return Areas[i].Name;
            return "-";
        }

        // A cursed hand cannot hold the map.
        public bool MayShowMap => Puzzle == null || !Puzzle.Cursed;

        public Texture2D MapShown => mapShown;

        // The frame of the map in a view of this size, with the scaled picture ready in MapShown; false without a picture.
        public bool MapFor(int viewWidth, int viewHeight, out Rect frame)
        {
            frame = default;
            if (mapPicture == null || viewWidth <= 0 || viewHeight <= 0) return false;
            float scale = Mathf.Min(viewHeight * 0.9f / mapPicture.height, viewWidth * 0.9f / mapPicture.width);
            int width = Mathf.Max(1, Mathf.RoundToInt(mapPicture.width * scale)), height = Mathf.Max(1, Mathf.RoundToInt(mapPicture.height * scale));
            frame = new Rect(Mathf.Round((viewWidth - width) / 2f), Mathf.Round((viewHeight - height) / 2f), width, height);
            if (mapShown == null || mapShown.width != width || mapShown.height != height)
            {
                if (mapShown != null) Destroy(mapShown);
                mapShown = Shrink(mapPicture, width, height);
            }
            return true;
        }

        // Where a world point lies on the map frame: the drawing's pixel (x0 + x * k, y0 - z * k), scaled to the frame.
        public Vector2 MapDot(Rect frame, Vector3 world)
        {
            float sx = frame.width / mapPicture.width, sy = frame.height / mapPicture.height;
            return new Vector2(frame.x + (MapPlace.x + world.x * MapPlace.z) * sx, frame.y + (MapPlace.y - world.z * MapPlace.z) * sy);
        }

        // Area average: every new pixel is the mean of the source pixels it covers, with partial pixels weighted.
        private static Texture2D Shrink(Texture2D source, int width, int height)
        {
            var from = source.GetPixels32();
            int sw = source.width, sh = source.height;
            var result = new Color32[width * height];
            float fx = (float)sw / width, fy = (float)sh / height;
            var row = new Vector4[width];
            for (int y = 0; y < height; y++)
            {
                Array.Clear(row, 0, width);
                float y0 = y * fy, y1 = y0 + fy;
                for (int sy = (int)y0; sy < Mathf.Min(sh, Mathf.CeilToInt(y1)); sy++)
                {
                    float wy = Mathf.Min(y1, sy + 1) - Mathf.Max(y0, sy);
                    if (wy <= 0) continue;
                    int line = sy * sw;
                    for (int x = 0; x < width; x++)
                    {
                        float x0 = x * fx, x1 = x0 + fx;
                        var sum = row[x];
                        for (int sx = (int)x0; sx < Mathf.Min(sw, Mathf.CeilToInt(x1)); sx++)
                        {
                            float w = (Mathf.Min(x1, sx + 1) - Mathf.Max(x0, sx)) * wy;
                            var c = from[line + sx];
                            sum += new Vector4(c.r, c.g, c.b, c.a) * w;
                        }
                        row[x] = sum;
                    }
                }
                float area = fx * fy;
                for (int x = 0; x < width; x++)
                {
                    var c = row[x] / area;
                    result[y * width + x] = new Color32((byte)Mathf.Clamp(c.x + 0.5f, 0, 255), (byte)Mathf.Clamp(c.y + 0.5f, 0, 255),
                        (byte)Mathf.Clamp(c.z + 0.5f, 0, 255), (byte)Mathf.Clamp(c.w + 0.5f, 0, 255));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(result);
            texture.Apply(false);
            return texture;
        }
    }
}
#endif
