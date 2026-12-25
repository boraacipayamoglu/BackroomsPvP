using UnityEngine;

namespace BackroomsPvP
{
    // One physics step of a body that can jump (BodyRules, decision 136): the survivors that the host moves on the new Floor 1, and
    // the test floor's walker. Beyond CharacterController.Move: a jump peaks at its height whatever the time of a step, a body in the
    // air climbs no step and no edge, one that comes down beside its middle on an edge slips off, and a head that meets something
    // ends the rise.
    public static class BodyMotion
    {
        private const float Tread = 0.02f;               // the feet are over a thing when they are at most this far under its top
        private static readonly RaycastHit[] hits = new RaycastHit[32];
        private static readonly Collider[] overHead = new Collider[16];

        // Standing, or as low as a crouched body.
        public static void SetHeight(CharacterController body, bool crouched)
        {
            float height = crouched ? BodyRules.CrouchHeight : BodyRules.StandHeight;
            if (body.height == height) return;
            body.height = height; body.center = Vector3.up * (height / 2);
        }

        // Nothing hangs over the crouched body, up to where a standing head would be.
        public static bool RoomToStand(CharacterController body)
        {
            Vector3 feet = body.transform.position; float round = body.radius;
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (BodyRules.CrouchHeight - round), feet + Vector3.up * (BodyRules.StandHeight - round),
                round - 0.03f, overHead, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!overHead[i].transform.IsChildOf(body.transform)) return false;
            return true;
        }

        // On the ground: the controller touches something below, the middle of the body is over it and it is not higher than the body's lower
        // end. A body that hangs with its rounded bottom on an edge is not on the ground: it cannot jump again or step up there.
        // Another player is no ground.
        public static bool Grounded(CharacterController body)
        {
            if (!body.isGrounded) return false;
            float round = body.radius * 0.5f, low = body.transform.position.y + 0.005f;
            int count = Physics.SphereCastNonAlloc(body.transform.position + Vector3.up * (round + 0.05f), round, Vector3.down, hits,
                0.05f + body.skinWidth + 0.1f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0 && hits[i].point.y <= low && !hits[i].transform.IsChildOf(body.transform) && hits[i].collider.GetComponentInParent<LanPlayer>() == null) return true;
            return false;
        }

        // flat: over the floor, metres a second. rising: upwards; a jump begins with BodyRules.JumpSpeed. grounded: Grounded before the step.
        public static void Step(CharacterController body, Vector3 flat, ref float rising, bool grounded, float dt)
        {
            if (body.isGrounded && rising < 0) rising = -2;
            float before = rising;
            rising -= BodyRules.Gravity * dt;
            body.stepOffset = grounded ? Mathf.Min(BodyRules.StepOffset, body.height / 2) : 0;
            Vector3 way = flat * dt;
            if (!grounded) way = AirSlide(body, body.isGrounded ? SlipOff(body, flat) * dt : way);
            way.y = (before + rising) / 2 * dt;          // the mean speed over the step
            if ((body.Move(way) & CollisionFlags.Above) != 0 && rising > 0) rising = 0;
        }

        // The body rests with the side of its rounded bottom on an edge. Without this it hangs there by its toes: it cannot jump, and no key
        // but the way back helps. It slips off, away from the edge.
        private static Vector3 SlipOff(CharacterController body, Vector3 flat)
        {
            float round = body.radius + 0.01f; Vector3 off = Vector3.zero;
            int count = Physics.SphereCastNonAlloc(body.transform.position + Vector3.up * (round + 0.05f), round, Vector3.down, hits,
                0.05f + body.skinWidth + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0 && !hits[i].transform.IsChildOf(body.transform) && hits[i].collider.GetComponentInParent<LanPlayer>() == null)
                    off += new Vector3(hits[i].normal.x, 0, hits[i].normal.z);
            return off.magnitude > 0.1f ? off.normalized * BodyRules.SlideOffSpeed : flat;
        }

        // In the air the body does not push sideways into anything whose top is over its feet; it slides along it. Without this the
        // rounded bottom of the capsule rides up an edge up to 0.35 m above the feet, and a 1.0 m jump gets onto 1.1 m things.
        private static Vector3 AirSlide(CharacterController body, Vector3 way)
        {
            float feet = body.transform.position.y - body.skinWidth;    // the body rests one skin width over what it stands on
            Vector3 centre = body.transform.position + body.center, half = Vector3.up * (body.height / 2 - body.radius);
            for (int pass = 0; pass < 2; pass++)
            {
                float length = way.magnitude;
                if (length < 1e-5f) break;
                int count = Physics.CapsuleCastNonAlloc(centre + half, centre - half, body.radius, way / length, hits, length + body.skinWidth, ~0, QueryTriggerInteraction.Ignore);
                bool found = false; Vector3 normal = Vector3.zero; float nearest = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    // One that the body already touches says nothing of a side: the controller deals with it.
                    if (hits[i].distance <= 0 || hits[i].distance >= nearest || hits[i].transform.IsChildOf(body.transform) || hits[i].collider.bounds.max.y <= feet + Tread) continue;
                    var side = new Vector3(hits[i].normal.x, 0, hits[i].normal.z);
                    if (side.sqrMagnitude < 0.01f) continue;
                    found = true; nearest = hits[i].distance; normal = side.normalized;
                }
                float into = Vector3.Dot(way, normal);
                if (!found || into >= 0) break;
                way -= normal * into;
            }
            return way;
        }
    }
}
