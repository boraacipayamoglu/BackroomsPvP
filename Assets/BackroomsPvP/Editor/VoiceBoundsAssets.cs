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
        public static void CheckWiring()
        {
            var rooms=UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if(rooms==null || !rooms.HasValidVoiceBounds || rooms.GetComponentsInChildren<RoomVoiceBounds>(true).Length!=1)
                throw new InvalidOperationException("Expected one explicitly bound communication footprint.");
            var bounds=rooms.VoiceBounds;var position=bounds.transform.position;string name=bounds.name;
            var min=bounds.LocalMin;var max=bounds.LocalMax;float first=bounds.FirstBoundary,second=bounds.SecondBoundary;
            try
            {
                bounds.name="Renamed authored voice check";bounds.transform.position+=Vector3.right;
                Ensure();
                if(rooms.VoiceBounds!=bounds || bounds.transform.position!=position+Vector3.right ||
                    bounds.LocalMin!=min || bounds.LocalMax!=max || bounds.FirstBoundary!=first || bounds.SecondBoundary!=second ||
                    rooms.GetComponentsInChildren<RoomVoiceBounds>(true).Length!=1)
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
