using UnityEngine;

namespace BackroomsPvP
{
    // The stun gun's bolt (decision 137; LanPlayerStun.cs has the hands and the look back in time).
    public sealed partial class RoomTestRun
    {
        private StunView stunView;
        private const float BodyRoom = 0.05f;

        // Host: what the bolt meets first. A wall, a closed gate and every body stop it. An aim that passes a little beside the monster
        // still counts, when the side of its body that the aim passes is in sight. at: the end in the world, or from the feet of the one who
        // took it.
        internal BoltEnd BoltOnServer(LanPlayer shooter, Ray view, ulong[] who, Vector3[] where, out LanPlayer taken, out Vector3 at)
        {
            taken = null; at = view.GetPoint(FindRules.ShotMetres);
            float wall = float.MaxValue, nearest = float.MaxValue; var end = BoltEnd.Nothing;
            foreach (var hit in Physics.RaycastAll(view, FindRules.ShotMetres + 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.distance < wall && hit.collider.GetComponentInParent<LanPlayer>() == null) wall = hit.distance;
            if (wall <= FindRules.ShotMetres) { end = BoltEnd.Wall; at = view.GetPoint(wall); }
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<LanPlayer>(out var player) || player == shooter || !player.IsSpawned || player.Life.Condition == SurvivorCondition.Eliminated || player.RejoinedSpectator) continue;
                bool monster = IsMonster(player); int seen = System.Array.IndexOf(who, client.ClientId);
                if (!player.BoltMeetsOnServer(view, seen >= 0 ? where[seen] : player.transform.position, monster ? FindRules.ShotSlack : 0, out float enters, out float along, out var side, out var from) ||
                    wall < enters || along >= nearest) continue;
                var way = side - view.origin;
                if (Blocked(view.origin, way * Mathf.Max(0.01f, 1 - BodyRoom / Mathf.Max(BodyRoom, way.magnitude)))) continue;
                nearest = along; taken = player; at = from; end = monster ? BoltEnd.Monster : BoltEnd.Friend;
            }
#if UNITY_EDITOR || DEBUG
            TestLastBolt = end;
            if (end == BoltEnd.Monster && System.Array.IndexOf(who, taken.OwnerClientId) is int shown && shown >= 0) TestLastLag = Vector3.Distance(where[shown], taken.transform.position);
#endif
            return end;
        }

        // Every computer: the bolt leaves the gun where this picture shows it.
        internal void ShowShot(int find, BoltEnd end, ulong taken, Vector3 at)
        {
            if (findView == null || stunView == null || find < 0 || find >= FindRules.Total) return;
            var body = taken != StoneBoard.Nobody ? PlayerShown(taken) : null;
            shotsShown++;
            stunView.Shoot(findView.Muzzle(find), body != null ? body.transform : null, at);
        }
        private int shotsShown;

        // Every computer, every frame: sparks on a monster that the gun holds. Its own computer shows them on the screen instead, and who
        // watches through its eyes sees none: they would flash right before the picture.
        private void ShowStun(float dt, ulong eyes)
        {
            if (stunView == null) return;
            Transform body = null; float left = 0;
            if (PvpRunning)
                foreach (var player in PlayersShown)
                    if (player != null && player.IsSpawned && player.StunLeft > 0 && player.OwnerClientId != NetworkManager.LocalClientId && player.OwnerClientId != eyes) { body = player.BodyFrame; left = player.StunLeft; }
            stunView.Show(dt, body, left);
        }

#if UNITY_EDITOR || DEBUG
        internal BoltEnd TestLastBolt { get; private set; }
        internal float TestLastLag { get; private set; }      // how far the monster was from its place in the shooter's picture
        internal int TestShotsShown => shotsShown;
        internal StunView TestStunView => stunView;
#endif
    }
}
