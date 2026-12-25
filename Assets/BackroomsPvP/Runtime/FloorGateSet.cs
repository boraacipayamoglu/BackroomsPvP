using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // The iron-bar gates of a saved floor (GateRules): first the ones that players lift and pull down, then the locked ones,
    // each in the drawing's order. A gate has its bars as a picture and, beside them, what stops a body and a ray. The host
    // moves the stops in its physics step; every computer moves the picture. A locked gate also has a lock box on both sides,
    // its bars after each of the monster's punches and its bars broken open. The set also holds the round's gate keys and
    // which item places they may lie in. The floor's builder fills this in; nothing here decides a rule.
    public sealed class FloorGateSet : MonoBehaviour
    {
        [Serializable]
        public struct Gate
        {
            public string Name;
            public Transform Bars, Stops;      // the picture, and the colliders: one per bar for bodies and one box across for rays
            public Vector3 Centre, Size;       // the opening, in this object's own space
            public bool Locked;                // at the start of a round. Only such a gate has the three below:
            public Transform Locks, Bent;      // the lock boxes, in front (the gate's own z) and behind; the bars broken open
            public Transform[] Bends;          // the bars after each punch, inside Bars. They bow to the gate's front
        }

        // A lock box hangs this far from the end of the bars and this high, on both sides.
        public const float LockFromEnd = 0.3f, LockHeight = 1.1f;

        public Gate[] Gates = new Gate[0];
        public Transform[] Keys = new Transform[0];     // the round's gate keys, hidden until they lie somewhere
        public byte[] KeySectors = new byte[0];         // for each item place (StoneSet.Spots): its sector, or 0 where no key lies
        private Collider[][] stops;

        public int Count => Gates != null ? Gates.Length : 0;

        public bool IsValid
        {
            get
            {
                if (Count < 1 || Count > GateRules.MaxGates) return false;
                bool locks = false;
                foreach (var gate in Gates)
                {
                    if (gate.Bars == null || gate.Stops == null || gate.Bars == gate.Stops || !Owns(gate.Bars) || !Owns(gate.Stops) ||
                        !(gate.Size.x > 0.1f) || !(gate.Size.z > 0.1f) || Mathf.Abs(gate.Size.y - GateRules.Height) > 0.001f ||
                        gate.Bars.GetComponent<Renderer>() == null || gate.Stops.GetComponentInChildren<Collider>(true) == null) return false;
                    if (!gate.Locked) continue;
                    locks = true;
                    if (!Owns(gate.Locks) || gate.Locks.childCount != 2 || !Owns(gate.Bent) || gate.Bends == null || gate.Bends.Length != GateRules.Punches) return false;
                    foreach (var bend in gate.Bends) if (bend == null || bend.parent != gate.Bars) return false;
                }
                // A floor with locks has its keys and enough places for them. Whether the places are the stone puzzle's item
                // places, the floor's layout looks (JourneyFloorLayout.HasBindings).
                if (!locks) return true;
                if (Keys == null || Keys.Length != GateRules.Keys || !GateKeyDeal.Fits(KeySectors)) return false;
                foreach (var key in Keys) if (!Owns(key)) return false;
                return true;
            }
        }

        private bool Owns(Transform part) => part != null && part != transform && part.IsChildOf(transform);

        // The opening in the world. The floor stands unturned, so its box lies along the world's axes.
        public Bounds Opening(int gate) => new Bounds(transform.TransformPoint(Gates[gate].Centre), Gates[gate].Size);

        public float BarsLift(int gate) => Gates[gate].Bars.localPosition.y / GateRules.Height;
        public float StopsLift(int gate) => Gates[gate].Stops.localPosition.y / GateRules.Height;

        // A gate key that lies at this place, under the view line and within reach; the distance along the line, or -1.
        public const float KeyLift = 0.03f;
        public static float SeesKey(Vector3 at, Ray view, Vector3 feet, float slack) =>
            StoneSet.Under(new Bounds(at + Vector3.up * KeyLift, Vector3.one * 0.32f), view, feet, slack);

        // Moves what stops bodies and rays. It stops them until the gate is fully up; a broken gate stops nothing. The caller
        // syncs the physics.
        public void Apply(int gate, float lift, bool broken = false)
        {
            lift = GateRules.ClampLift(lift);
            Gates[gate].Stops.localPosition = Vector3.up * (lift * GateRules.Height);
            bool solid = !broken && lift < 1 - 0.0001f;
            foreach (var stop in Stops(gate)) if (stop.enabled != solid) stop.enabled = solid;
        }

        // Moves the bars one sees and shows how far they are bent. toFront: the bars bow to the gate's front, away from a
        // monster behind it. shake: the bars tremble from a punch.
        public void Show(int gate, float lift, int bend = 0, bool broken = false, bool toFront = true, Vector3 shake = default)
        {
            var g = Gates[gate];
            lift = GateRules.ClampLift(lift);
            g.Bars.localPosition = Vector3.up * (lift * GateRules.Height) + shake;
            if (!g.Locked) return;
            var turn = toFront ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            bool straight = bend <= 0 && !broken;
            var bars = g.Bars.GetComponent<Renderer>();
            if (bars.enabled != straight) bars.enabled = straight;
            for (int k = 0; k < g.Bends.Length; k++)
            {
                bool show = !broken && k == bend - 1;
                if (g.Bends[k].gameObject.activeSelf != show) g.Bends[k].gameObject.SetActive(show);
                // The wall piece presses the bowed bars flat enough to take them in.
                if (show) { g.Bends[k].localRotation = turn; g.Bends[k].localScale = new Vector3(1, 1, Mathf.Lerp(1, BendInWall, lift)); }
            }
            if (g.Bent.gameObject.activeSelf != broken) g.Bent.gameObject.SetActive(broken);
            g.Bent.localRotation = turn;
        }
        private const float BendInWall = 0.6f;

        private Collider[] Stops(int gate)
        {
            if (stops == null || stops.Length != Count) stops = new Collider[Count][];
            return stops[gate] ??= Gates[gate].Stops.GetComponentsInChildren<Collider>(true);
        }

        // A player takes hold of a gate within reach of the body when the view line passes through its opening. The distance
        // along the view line to the opening, or -1.
        public float HoldDistance(int gate, Vector3 feet, Vector3 eye, Vector3 look)
        {
            if (gate < 0 || gate >= Count) return -1;
            var opening = Opening(gate);
            var flat = new Vector3(feet.x, opening.center.y, feet.z);
            if (Vector3.Distance(opening.ClosestPoint(flat), flat) > GateRules.Reach) return -1;
            return opening.IntersectRay(new Ray(eye, look), out float distance) && distance <= GateRules.Reach + 1 ? Mathf.Max(distance, 0) : -1;
        }

        // Nothing but the gate itself stands on the view line between the eye and the opening, `distance` away
        // (HoldDistance): nobody takes hold of a gate through a wall. held: the hands are at it already, and a player who walks
        // between does not take them off.
        public bool Clear(int gate, Vector3 eye, Vector3 look, float distance, bool held)
        {
            if (distance <= 0 || !Physics.Raycast(eye, look, out var first, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            if (first.collider.transform.IsChildOf(Gates[gate].Stops)) return true;
            if (!held || first.collider.GetComponentInParent<LanPlayer>() == null) return false;
            foreach (var hit in Physics.RaycastAll(eye, look, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(Gates[gate].Stops) && hit.collider.GetComponentInParent<LanPlayer>() == null) return false;
            return true;
        }

        // Whether a body there stands before the gate's front, its own +z.
        public bool InFront(int gate, Vector3 at) => Gates[gate].Bars.parent.InverseTransformPoint(at).z > 0;

        // Where the lock boxes hang, in the middle between the two.
        public Vector3 LockAt(int gate) =>
            Gates[gate].Bars.parent.TransformPoint(Mathf.Max(Gates[gate].Size.x, Gates[gate].Size.z) / 2 - LockFromEnd, LockHeight, 0);

        // The hand of a body there reaches the lock box of this gate.
        public bool LockInReach(int gate, Vector3 feet)
        {
            if (gate < 0 || gate >= Count || !Gates[gate].Locked) return false;
            var away = LockAt(gate) - feet;
            return new Vector2(away.x, away.z).magnitude <= GateRules.Reach;
        }

        // The wedge (decision 137) goes between the last bar and the post, at the end where a lock box would hang, and sticks out on both
        // sides. In the gate's own space.
        public const float WedgeFromEnd = 0.06f, WedgeHeight = 1.05f;
        private Vector3 WedgeHome(int gate) => new Vector3(Mathf.Max(Gates[gate].Size.x, Gates[gate].Size.z) / 2 - WedgeFromEnd, WedgeHeight, 0);
        public Vector3 WedgeAt(int gate) => Gates[gate].Bars.parent.TransformPoint(WedgeHome(gate));
        // front: its thick end is before the gate's front. out: how far it still sticks out there. It trembles with the bars.
        public Pose WedgePose(int gate, bool front, float outward)
        {
            var root = Gates[gate].Bars.parent; float side = front ? 1 : -1;
            return new Pose(root.TransformPoint(WedgeHome(gate) + Vector3.forward * (side * outward) + Gates[gate].Bars.localPosition), Quaternion.LookRotation(root.forward * -side, root.right * -1));
        }
        // The hand of a body there reaches the wedge's place, on either side of the gate.
        public bool WedgeInReach(int gate, Vector3 feet)
        {
            if (gate < 0 || gate >= Count) return false;
            var away = WedgeAt(gate) - feet;
            return new Vector2(away.x, away.z).magnitude <= GateRules.Reach;
        }

        // Whether the collider is one of a gate's stops: a bar that stops bodies or the box across that stops rays.
        public bool Holds(Collider part)
        {
            if (part == null) return false;
            var at = part.transform;
            foreach (var gate in Gates) if (gate.Stops != null && (at == gate.Stops || at.parent == gate.Stops)) return true;
            return false;
        }

        // The nearest gate that the player can take hold of. -1: none.
        public int Aimed(Vector3 feet, Vector3 eye, Vector3 look)
        {
            int best = -1; float bestDistance = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float distance = HoldDistance(i, feet, eye, look);
                if (distance >= 0 && distance < bestDistance) { best = i; bestDistance = distance; }
            }
            return best;
        }

        // The lowest the bars may come: over the head of the highest body under them, clear of the body's step, its skin
        // and a margin; 0 when no body is under them. A body is under the bars when it reaches into their line across the
        // opening. One that only stands close, as a lifter does, is not: the gate falls beside it. (The test floor counts
        // every body in the half-metre opening, so a gate let go there hangs while someone stands close. In the game a
        // monster could hit under such a gate, against decision 131.) Bodies are read from their transforms, not from
        // physics queries, which see a moved body only after the next physics step.
        public float RestOnBody(int gate, List<CharacterController> bodies)
        {
            var opening = Opening(gate);
            bool alongX = opening.size.x > opening.size.z;
            float half = GateRules.BarThickness / 2;
            Vector3 min = opening.min, max = opening.max;
            if (alongX) { min.z = opening.center.z - half; max.z = opening.center.z + half; }
            else { min.x = opening.center.x - half; max.x = opening.center.x + half; }
            float top = 0;
            foreach (var body in bodies)
            {
                if (body == null || !body.enabled) continue;
                var p = body.transform.position;
                float bottom = p.y + body.center.y - body.height / 2, head = bottom + body.height;
                var flat = new Vector3(Mathf.Clamp(p.x, min.x, max.x), 0, Mathf.Clamp(p.z, min.z, max.z));
                // A body that walked up to closed bars stands a whole skin width off them, so half a skin width tells the two apart.
                if (Vector3.Distance(flat, new Vector3(p.x, 0, p.z)) >= body.radius + body.skinWidth / 2 ||
                    head <= opening.min.y || bottom >= opening.max.y) continue;
                top = Mathf.Max(top, head + BodyRules.StepOffset + BodyRules.Skin + GateRules.Headroom);
            }
            return top / GateRules.Height;
        }
    }
}
