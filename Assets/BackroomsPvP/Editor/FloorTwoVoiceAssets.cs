using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorTwoVoiceAssets
    {
        private const string AssetPath = "Assets/BackroomsPvP/Settings/FloorTwoCommunication.asset";
        private const float Junction = 44;
        private const string DefinitionJson = "{\"roomIds\":[1,2,3,4],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3},{\"room\":4,\"area\":4}],\"radioLinks\":[{\"first\":1,\"second\":1},{\"first\":2,\"second\":2},{\"first\":3,\"second\":3},{\"first\":4,\"second\":4}]}";

        public static void Author()
        {
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            var facility = rooms.Level.Facility;
            if (!facility.IsLabyrinth) throw new InvalidOperationException("The Floor 2 trial requires the continuous labyrinth.");
            if (rooms.FloorTwoCommunication != null || rooms.FloorTwoVoiceBounds != null || rooms.FloorTwoSigns != null)
            {
                CheckWiring();
                return;
            }
            var asset = AssetDatabase.LoadAssetAtPath<FloorCommunicationAsset>(AssetPath);
            if (asset == null)
            {
                if (!FloorCommunicationAssets.CanCreateAtPath(AssetPath))
                    throw new InvalidOperationException("The Floor 2 communication asset path is occupied.");
                asset = ScriptableObject.CreateInstance<FloorCommunicationAsset>();
                JsonUtility.FromJsonOverwrite(DefinitionJson, asset);
                asset.OnAfterDeserialize();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            rooms.FloorTwoCommunication = asset;

            var bounds = UnityEngine.Object.Instantiate(rooms.VoiceBounds, rooms.transform);
            bounds.name = "Floor 2 voice bounds";
            bounds.ConfigureRegions(new[]
            {
                new RoomVoiceBounds.Region(1, 1, new Vector3(-45, -1, -5), new Vector3(-5, 4, 85)),
                new RoomVoiceBounds.Region(2, 2, new Vector3(-5, -1, -5), new Vector3(5, 4, 85)),
                new RoomVoiceBounds.Region(3, 3, new Vector3(5, -1, -5), new Vector3(45, 4, Junction)),
                new RoomVoiceBounds.Region(4, 4, new Vector3(5, -1, Junction), new Vector3(45, 4, 85))
            });
            rooms.FloorTwoVoiceBounds = bounds;

            var presentation = facility.transform.Find(LevelPresentationAssets.RootName);
            var root = new GameObject("Floor 2 junction signs");
            root.transform.SetParent(presentation, false);
            rooms.FloorTwoSigns = root;
            var textTemplate = presentation.Find("SECTOR C").GetComponent<TextMesh>();
            var plateTemplate = presentation.Find("SECTOR C plate");
            Physics.SyncTransforms();
            var wall = facility.GetComponentsInChildren<BoxCollider>()
                .Single(c => c.name == "Offset ribbon 15").bounds;
            foreach (float x in new[] { 24.2f, 33.8f })
            {
                AddSign("SECTOR C", x, wall.min.z, -1);
                AddSign("SECTOR D", x, wall.max.z, 1);
            }
            root.SetActive(false);
            facility.SecurityMap.Title.text = "LABYRINTH MAP    N ^";
            facility.SecurityMap.Note.text = facility.SecurityMap.Note.text
                .Replace("A GREEN / B BLUE / C RED: RADIO SECTORS", "RADIO COLORS: FLOOR 1 ONLY");
            CheckWiring();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            void AddSign(string label, float x, float face, int side)
            {
                var center = new Vector3(x, 2.25f, face);
                var rotation = Quaternion.Euler(0, side == -1 ? 0 : 180, 0);
                var plate = UnityEngine.Object.Instantiate(plateTemplate, root.transform);
                plate.name = label + " plate";
                plate.SetPositionAndRotation(center + Vector3.forward * (side * 0.017f), rotation);
                var text = UnityEngine.Object.Instantiate(textTemplate, root.transform);
                text.name = label;
                text.text = label;
                text.transform.SetPositionAndRotation(center + Vector3.forward * (side * 0.039f), rotation);
            }
        }

        public static void CheckWiring()
        {
            var rooms = UnityEngine.Object.FindAnyObjectByType<RoomLayout>();
            if (rooms.FloorTwoLayout != null)
            {
                VentilationFloorAssets.CheckWiring();
                return;
            }
            var signs = rooms.FloorTwoSigns;
            if (signs == null || signs.activeSelf || !signs.transform.IsChildOf(rooms.Level.Facility.transform) ||
                !EditorUtility.IsPersistent(rooms.FloorTwoCommunication) ||
                !rooms.TryGetCommunication(FloorLayouts.Base, out var first) || first.RoomCount != 3 ||
                !rooms.TryGetCommunication(2, out var second) || second.RoomCount != 4)
                throw new InvalidOperationException("Expected authored three- and four-sector footprints and inactive Floor 2 signs.");

            try
            {
                signs.SetActive(true);
                Physics.SyncTransforms();
                var labels = signs.GetComponentsInChildren<TextMesh>();
                if (labels.Length != 4 || labels.Count(label => label.text == "SECTOR D") != 2)
                    throw new InvalidOperationException("Expected two marked C–D junctions.");
                foreach (var label in labels)
                {
                    Vector3 front = -label.transform.forward;
                    Vector3 face = label.transform.position;
                    Vector3 eye = face + front * 2.5f - Vector3.up * 0.6f;
                    int expected = label.text == "SECTOR D" ? 4 : 3;
                    if (!rooms.TryGetVoiceProfile(eye, 2, out int sector, out _) || sector != expected ||
                        Physics.Linecast(eye, face, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        !Physics.Raycast(face, -front, out var support, 0.09f, Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore) || support.collider.name != "Offset ribbon 15")
                        throw new InvalidOperationException("Junction sign is blocked, unsupported or faces the wrong sector: " + label.name);
                }
            }
            finally { signs.SetActive(false); }
            Debug.Log("[BPVP-FLOOR-TWO-VOICE] PASS authored volumes and four supported, visible junction signs.");
        }
    }
}
