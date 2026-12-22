using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // The iron-bar gates of a saved floor that players lift and pull down (GateRules), in the drawing's order. Each gate has
    // its bars as a picture and, beside them, what stops a body and a ray. The host moves the stops in its physics step;
    // every computer moves the picture. The floor's builder fills this in; nothing here decides a rule.
    public sealed class FloorGateSet : MonoBehaviour
    {
        [Serializable]
        public struct Gate
        {
            public string Name;
            public Transform Bars, Stops;      // the picture, and the colliders: one per bar for bodies and one box across for rays
            public Vector3 Centre, Size;       // the opening, in this object's own space
        }

        public Gate[] Gates = new Gate[0];
        private Collider[][] stops;

        public int Count => Gates != null ? Gates.Length : 0;

        public bool IsValid
        {
            get
            {
                if (Count < 1 || Count > GateRules.MaxGates) return false;
                foreach (var gate in Gates)
                    if (gate.Bars == null || gate.Stops == null || gate.Bars == gate.Stops || !Owns(gate.Bars) || !Owns(gate.Stops) ||
                        !(gate.Size.x > 0.1f) || !(gate.Size.z > 0.1f) || Mathf.Abs(gate.Size.y - GateRules.Height) > 0.001f ||
                        gate.Stops.GetComponentInChildren<Collider>(true) == null) return false;
                return true;
            }
        }

        private bool Owns(Transform part) => part != transform && part.IsChildOf(transform);

        // The opening in the world. The floor stands unturned, so its box lies along the world's axes.
        public Bounds Opening(int gate) => new Bounds(transform.TransformPoint(Gates[gate].Centre), Gates[gate].Size);

        public float BarsLift(int gate) => Gates[gate].Bars.localPosition.y / GateRules.Height;
        public float StopsLift(int gate) => Gates[gate].Stops.localPosition.y / GateRules.Height;

        // Moves what stops bodies and rays. It stops them until the gate is fully up. The caller syncs the physics.
        public void Apply(int gate, float lift)
        {
            lift = GateRules.ClampLift(lift);
            Gates[gate].Stops.localPosition = Vector3.up * (lift * GateRules.Height);
            bool solid = lift < 1 - 0.0001f;
            foreach (var stop in Stops(gate)) if (stop.enabled != solid) stop.enabled = solid;
        }

        // Moves the bars one sees.
        public void Show(int gate, float lift) =>
            Gates[gate].Bars.localPosition = Vector3.up * (GateRules.ClampLift(lift) * GateRules.Height);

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
        // (HoldDistance): nobody takes hold of a gate through a wall.
        public bool Clear(int gate, Vector3 eye, Vector3 look, float distance) =>
            distance <= 0 || !Physics.Raycast(eye, look, out var hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            hit.collider.transform.IsChildOf(Gates[gate].Stops);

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
                top = Mathf.Max(top, head + body.stepOffset + body.skinWidth + GateRules.Headroom);
            }
            return top / GateRules.Height;
        }
    }
}
