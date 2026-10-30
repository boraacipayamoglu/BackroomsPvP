using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class RoomLayoutChecks
    {
        [MenuItem("BackroomsPvP/Run Room Layout Checks")]
        public static void Run()
        {
            int passed = 0;
            foreach (var pair in new[] { (-15f, 1), (-5.001f, 1), (-5f, 2), (-4.999f, 2),
                         (4.999f, 2), (5f, 3), (5.001f, 3), (15f, 3), (-15.01f, 0), (15.01f, 0) })
                Check(RoomLayout.RoomAt(new Vector3(pair.Item1, 0, 0)) == pair.Item2, "boundary " + pair.Item1, ref passed);
            foreach (var point in new[] { new Vector3(0, 0, 5.01f), new Vector3(0, 0, -5.01f),
                         new Vector3(0, -1.01f, 0), new Vector3(0, 4.01f, 0), new Vector3(float.NaN, 0, 0),
                         new Vector3(0, float.PositiveInfinity, 0), new Vector3(0, 0, float.NegativeInfinity) })
                Check(RoomLayout.RoomAt(point) == 0, "invalid/outside " + point, ref passed);
            for (int room = 1; room <= 3; room++)
                Check(RoomLayout.AreaForRoom(room) == room, "room acoustic area " + room, ref passed);
            Check(RoomLayout.AreaForRoom(0) == -1 && RoomLayout.AreaForRoom(4) == -1, "unknown areas fail closed", ref passed);
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open the Room Greybox scene before running its geometry checks.");
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            for (int slot = 0; slot < LanSession.PlayerLimit; slot++)
                Check(rooms != null && rooms.TryGetSpawnPosition(slot, out var point) && RoomLayout.RoomAt(point) == 1,
                    "authored spawn room " + slot, ref passed);
            Physics.SyncTransforms();
            if(rooms.Level==null)
                Check(!Physics.Linecast(new Vector3(-14,1,0),new Vector3(14,1,0)),"legacy open door route",ref passed);
            else
                Check(Physics.Linecast(new Vector3(-14,1,0),new Vector3(14,1,0)),"designed level breaks old sight axis; capsule routes checked separately",ref passed);
            if(rooms.Level!=null && rooms.Level.Facility!=null && rooms.Level.Facility.IsLabyrinth)
            {
                var floor=rooms.Level.Facility.transform.Find("Continuous labyrinth partitions/One continuous 90m carpet");
                var roof=rooms.Level.Facility.transform.Find("Continuous labyrinth partitions/One continuous ceiling");
                Check(floor!=null && floor.GetComponent<BoxCollider>().bounds.size==new Vector3(90,0.5f,90),"one continuous 90m floor",ref passed);
                Check(roof!=null && roof.gameObject.layer==PrototypeLevelLayout.RoofLayer && roof.localScale==new Vector3(90,0.2f,90),"continuous ceiling and cutaway",ref passed);
                Check(Physics.Linecast(new Vector3(-6,1,3),new Vector3(-4,1,3)),"shifting junction retains side baffle",ref passed);
                Check(!Physics.Linecast(new Vector3(4,1,3),new Vector3(6,1,3)),"obsolete second room partition removed",ref passed);
            }
            else foreach (float x in new[] { -5f, 5f })
            {
                Check(Physics.Linecast(new Vector3(x - 1, 1, 3), new Vector3(x + 1, 1, 3)), "partition blocks " + x, ref passed);
                Check(Physics.Linecast(new Vector3(x - 1, 2.8f, 0), new Vector3(x + 1, 2.8f, 0)), "lintel exists " + x, ref passed);
            }
            for (int slot = 0; slot < LanSession.PlayerLimit; slot++)
            {
                if (!rooms.TryGetSpawnPosition(slot, out var spawn)) throw new InvalidOperationException("Spawn definition invalid.");
                Check(!Physics.CheckCapsule(spawn + Vector3.up * 0.35f, spawn + Vector3.up * 1.65f, 0.35f),
                    "spawn capsule clear " + slot, ref passed);
                Check(Physics.Raycast(spawn + Vector3.up * 0.01f, Vector3.down,0.62f,~0,QueryTriggerInteraction.Ignore),
                    "spawn has supporting floor " + slot, ref passed);
            }
            Debug.Log("[BPVP-ROOM-CHECKS] PASS checks=" + passed + "; boundaries, invalid positions, spawn clearance and door geometry.");
        }

        private static void Check(bool condition, string name, ref int passed)
        {
            if (!condition) throw new InvalidOperationException("[BPVP-ROOM-CHECKS] FAIL " + name);
            passed++;
        }
    }
}
