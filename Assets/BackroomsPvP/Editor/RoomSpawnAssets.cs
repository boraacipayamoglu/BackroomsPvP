using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class RoomSpawnAssets
    {
        public static void EnsureSpawns()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding spawns.");
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if (rooms == null) throw new InvalidOperationException("Room layout is missing.");
            if (rooms.Spawns != null)
            {
                if (!rooms.TryGetSpawnPosition(0, out _)) throw new InvalidOperationException("Repair the existing authored spawn references; they will not be overwritten.");
                return;
            }
            if (rooms.GetComponentInChildren<RoomSpawnSet>(true) != null)
                throw new InvalidOperationException("Bind the existing spawn set explicitly; do not create a duplicate.");
            var floor = GameObject.Find("Room 1 floor");
            if (floor == null || Vector3.Distance(floor.transform.position, new Vector3(-10,-0.25f,0)) > 0.001f ||
                Vector3.Distance(floor.transform.lossyScale, new Vector3(10,0.5f,10)) > 0.001f ||
                Quaternion.Angle(floor.transform.rotation, Quaternion.identity) > 0.01f)
                throw new InvalidOperationException("Custom room geometry: author and bind four spawn anchors explicitly.");
            var root = new GameObject("Player spawns"); root.transform.SetParent(rooms.transform, false);
            var set = root.AddComponent<RoomSpawnSet>();
            var anchors = new Transform[4];
            for (int i = 0; i < anchors.Length; i++)
            {
                anchors[i] = new GameObject("Slot " + i).transform;
                anchors[i].SetParent(root.transform, false);
                anchors[i].position = new Vector3(i % 2 == 0 ? -12 : -9, 0.1f, i < 2 ? -2 : 2);
            }
            set.Slot0 = anchors[0]; set.Slot1 = anchors[1]; set.Slot2 = anchors[2]; set.Slot3 = anchors[3];
            rooms.Spawns = set; EditorUtility.SetDirty(rooms);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-SPAWNS] Bound four authored anchors; legacy positions and east-facing heading preserved.");
        }
    }
}
