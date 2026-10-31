using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    // Explicit saved-scene operation. No placement search or geometry generation runs in a player.
    public static class LevelPresentationAssets
    {
        public const string RootName = "Wall signs and CCTV mounts";
        public static bool CanSee(Vector3 eye, Quaternion rotation, Vector3 point)
        {
            var p = Quaternion.Inverse(rotation) * (point - eye);
            float height = Mathf.Tan(CctvRules.FieldOfView * Mathf.Deg2Rad / 2) * p.z;
            return p.z > CctvRules.NearClip && p.z < CctvRules.FarClip && Mathf.Abs(p.y) < height &&
                Mathf.Abs(p.x) < height * 1.6f && !Physics.Linecast(eye, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        [MenuItem("BackroomsPvP/Layout Trial/Mount Signs and CCTV")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before editing the saved scene.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            FloorProgressAssets.Ensure();
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>(); var rooms = run.Session.Rooms;
            var facility = rooms.Level.Facility;
            if (!facility.IsLabyrinth) throw new InvalidOperationException("This operation targets the continuous labyrinth only.");
            if (facility.transform.Find(RootName) != null) { LevelPresentationChecks.Run(); return; }
            var root = new GameObject(RootName).transform; root.SetParent(facility.transform, false);
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_Trim.mat");
            GameObject Part(string name, Transform parent, Vector3 p, Vector3 size, Quaternion rotation)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name; box.transform.SetParent(parent, false);
                box.transform.SetPositionAndRotation(p, rotation); box.transform.localScale = size;
                box.GetComponent<Renderer>().sharedMaterial = dark;
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>()); return box;
            }
            // Move the labels away from perpendicular fins, then contain them on small physical plates.
            var signPoints = new[] { new Vector3(-35, 2.25f, 31.815f), new Vector3(0.815f, 2.25f, 0), new Vector3(36, 2.25f, 31.815f) };
            for (int i = 0; i < 3; i++)
            {
                string name = "SECTOR " + (char)('A' + i);
                var text = facility.GetComponentsInChildren<TextMesh>().Single(t => t.name == name);
                var q = Quaternion.Euler(0, i == 1 ? 90 : 0, 0);
                text.transform.SetParent(root, true); text.transform.SetPositionAndRotation(signPoints[i], q);
                text.characterSize = 0.032f; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
                text.color = new Color(0.94f, 0.95f, 0.88f);
                Part(name + " plate", root, signPoints[i] + q * Vector3.forward * 0.022f, new Vector3(1.5f, 0.42f, 0.035f), q);
                EditorUtility.SetDirty(text);
            }
            Physics.SyncTransforms();
            var walls = rooms.Level.GetComponentsInChildren<BoxCollider>().Where(c => c.enabled && !c.isTrigger &&
                c.bounds.size.y > 2.9f && c.bounds.max.y < 3.01f && Mathf.Min(c.bounds.size.x, c.bounds.size.z) < 0.3f).ToArray();
            var notes = new List<string>();
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                var feed = rooms.CctvCameras.Feeds[i]; var old = feed.Pose.position;
                float best = float.PositiveInfinity; Vector3 chosen = default, normal = default; Quaternion look = default; string wallName = null;
                foreach (var wall in walls)
                {
                    var b = wall.bounds; bool alongX = b.size.x > b.size.z;
                    float low = (alongX ? b.min.x : b.min.z) + 0.65f, high = (alongX ? b.max.x : b.max.z) - 0.65f;
                    if (low > high) continue;
                    for (int side = -1; side <= 1; side += 2) for (int n = -1; n <= 20; n++)
                    {
                        float along = n < 0 ? Mathf.Clamp(alongX ? old.x : old.z, low, high) : Mathf.Lerp(low, high, n / 20f);
                        var outward = alongX ? new Vector3(0, 0, side) : new Vector3(side, 0, 0);
                        var mount = alongX ? new Vector3(along, 2.98f, side < 0 ? b.min.z : b.max.z) :
                            new Vector3(side < 0 ? b.min.x : b.max.x, 2.98f, along);
                        var eye = mount + outward * 0.45f - Vector3.up * 0.23f;
                        var rotation = Quaternion.LookRotation(CctvCameraAssets.Subjects[i] + Vector3.up * 1.1f - eye, Vector3.up);
                        if (!rooms.TryGetVoiceRoom(eye, out int sector) || sector != feed.Sector || Vector3.Dot(rotation * Vector3.forward, outward) < 0.3f ||
                            Physics.CheckSphere(eye, 0.16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                            !Physics.Raycast(eye, Vector3.up, out var roof, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || roof.collider.bounds.min.y < 2.99f ||
                            !CanSee(eye, rotation, CctvCameraAssets.Subjects[i] + Vector3.up) || !CanSee(eye, rotation, feed.Signal.position)) continue;
                        float cost = (eye - old).sqrMagnitude;
                        if (cost >= best) continue;
                        best = cost; chosen = mount; normal = outward; look = rotation; wallName = wall.name;
                    }
                }
                if (wallName == null) throw new InvalidOperationException("No supported, unobstructed wall-ceiling mount for camera " + (i + 1));
                var lens = chosen + normal * 0.45f - Vector3.up * 0.23f; feed.Pose.SetPositionAndRotation(lens, look);
                var mountRoot = new GameObject("Camera " + (i + 1).ToString("00") + " mount").transform;
                mountRoot.SetParent(root, false); mountRoot.SetPositionAndRotation(chosen, Quaternion.LookRotation(normal, Vector3.up));
                Part("Wall plate", mountRoot, chosen - Vector3.up * 0.17f + normal * 0.018f, new Vector3(0.18f, 0.22f, 0.035f), mountRoot.rotation);
                var pivot = lens - look * Vector3.forward * 0.2f + Vector3.up * 0.07f;
                var start = chosen - Vector3.up * 0.16f + normal * 0.03f;
                Part("Support arm", mountRoot, (start + pivot) / 2, new Vector3(0.055f, 0.055f, Vector3.Distance(start, pivot)), Quaternion.LookRotation(pivot - start));
                Part("Ceiling plate", mountRoot, new Vector3(pivot.x, 2.975f, pivot.z), new Vector3(0.16f, 0.05f, 0.16f), Quaternion.identity);
                Part("Ceiling stem", mountRoot, new Vector3(pivot.x, (pivot.y + 2.95f) / 2, pivot.z), new Vector3(0.045f, 2.95f - pivot.y, 0.045f), Quaternion.identity);
                notes.Add("Camera " + (i + 1).ToString("00") + " wall=" + wallName + " lens=" + lens.ToString("F3"));
            }
            EditorUtility.SetDirty(rooms.CctvCameras);
            LevelPresentationChecks.Run(); CctvCameraAssets.CheckWiring(); FloorPuzzleSlotChecks.Run();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("TestResults"); File.WriteAllLines("TestResults/slots49-mounts.txt", notes);
            Debug.Log("[BPVP-PRESENTATION] Saved compact signs and ten supported wall-ceiling CCTV placements.");
        }
    }
}
