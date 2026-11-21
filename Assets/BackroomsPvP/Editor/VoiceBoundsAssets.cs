using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class VoiceBoundsAssets
    {
        public static void Migrate()
        {
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath); Ensure(); VoiceBoundsChecks.Run(); CheckWiring();
        }

        [MenuItem("BackroomsPvP/Layout Trial/Validate Current Voice Areas")]
        public static void ValidateCurrentAreas()
        {
            CheckWiring();
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if (!rooms.HasValidCommunication)
                throw new InvalidOperationException("The current voice areas must cover the room/area pairs in the floor communication asset.");
            Debug.Log("[BPVP-VOICE-AREAS] PASS current scene volume geometry, ownership, and communication labels.");
        }

        [MenuItem("BackroomsPvP/Layout Trial/Convert Voice Bounds to Authored Areas")]
        public static void MigrateRegions()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before authoring voice areas.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            Ensure();
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            var bounds = rooms.VoiceBounds;
            if (bounds.HasAuthoredRegions) return;
            if (!rooms.TryGetCommunication(out var definition) ||
                !definition.TryGetSingleAcousticArea(1, out int first) || !definition.TryGetSingleAcousticArea(2, out int second) ||
                !definition.TryGetSingleAcousticArea(3, out int third))
                throw new InvalidOperationException("Bind the current communication definition before converting its footprint.");
            var min = bounds.LocalMin;
            var max = bounds.LocalMax;
            bounds.ConfigureRegions(new[]
            {
                new RoomVoiceBounds.Region(1, first, min, new Vector3(bounds.FirstBoundary, max.y, max.z)),
                new RoomVoiceBounds.Region(2, second, new Vector3(bounds.FirstBoundary, min.y, min.z),
                    new Vector3(bounds.SecondBoundary, max.y, max.z)),
                new RoomVoiceBounds.Region(3, third, new Vector3(bounds.SecondBoundary, min.y, min.z), max)
            });
            CheckWiring();
            if (!rooms.HasValidCommunication) throw new InvalidOperationException("Converted acoustic regions do not match the communication definition.");
            EditorUtility.SetDirty(bounds);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BPVP-VOICE-AREAS] Saved three explicit volumes with the original sector faces and acoustic IDs.");
        }

        public static void CheckWiring()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if (rooms == null || !rooms.HasValidVoiceBounds)
                throw new InvalidOperationException("Expected an explicitly bound base communication footprint.");
            var bounds=rooms.VoiceBounds;var position=bounds.transform.position;string name=bounds.name;
            int expectedCount = rooms.FloorTwoVoiceBounds == null ? 1 : 2;
            if (rooms.GetComponentsInChildren<RoomVoiceBounds>(true).Length != expectedCount)
                throw new InvalidOperationException("Unexpected unbound communication footprint.");
            string serialized = JsonUtility.ToJson(bounds);
            try
            {
                bounds.name="Renamed authored voice check";bounds.transform.position+=Vector3.right;
                Ensure();
                if(rooms.VoiceBounds!=bounds || bounds.transform.position!=position+Vector3.right ||
                    JsonUtility.ToJson(bounds) != serialized ||
                    rooms.GetComponentsInChildren<RoomVoiceBounds>(true).Length!=expectedCount)
                    throw new InvalidOperationException("Editor setup overwrote authored communication data.");
            }
            finally { bounds.name=name;bounds.transform.position=position; }
            Debug.Log("[BPVP-VOICE-BOUNDS] Repeated setup preserved renamed/transformed authored data.");
        }
        public static void Ensure()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding voice bounds.");
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if (rooms == null) throw new InvalidOperationException("Room layout missing.");
            if (rooms.VoiceBounds != null)
            {
                if (!rooms.HasValidVoiceBounds) throw new InvalidOperationException("Repair existing voice bounds; authored data will not be replaced.");
                return;
            }
            if (rooms.GetComponentInChildren<RoomVoiceBounds>(true) != null)
                throw new InvalidOperationException("Bind the existing voice bounds explicitly; do not create a duplicate.");
            var matrix = rooms.transform.localToWorldMatrix;
            for (int i = 0; i < 16; i++) if (Mathf.Abs(matrix[i] - Matrix4x4.identity[i]) > 0.0001f)
                throw new InvalidOperationException("Custom layout transform: author voice bounds explicitly.");
            for (int room = 1; room <= 3; room++)
            {
                var floor = GameObject.Find("Room " + room + " floor");
                if (floor == null || Vector3.Distance(floor.transform.position, new Vector3((room-2)*10,-0.25f,0)) > 0.001f ||
                    Vector3.Distance(floor.transform.lossyScale, new Vector3(10,0.5f,10)) > 0.001f ||
                    Quaternion.Angle(floor.transform.rotation,Quaternion.identity) > 0.01f)
                    throw new InvalidOperationException("Custom geometry: author voice bounds explicitly.");
            }
            var root = new GameObject("Voice room bounds"); root.transform.SetParent(rooms.transform,false);
            var bounds = root.AddComponent<RoomVoiceBounds>();
            bounds.LocalMin = new Vector3(-15,-1,-5); bounds.LocalMax = new Vector3(15,4,5);
            bounds.FirstBoundary = -5; bounds.SecondBoundary = 5; rooms.VoiceBounds = bounds;
            if (!rooms.HasValidVoiceBounds) throw new InvalidOperationException("Voice bounds migration invalid.");
            EditorUtility.SetDirty(rooms); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-VOICE-BOUNDS] Saved original communication footprint; no physical geometry changed.");
        }
    }
}
