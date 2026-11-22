using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class LevelPresentationChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run World Sign and Camera Mount Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("World presentation: " + why); }
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>(); var rooms = run.Session.Rooms;
            if (!rooms.Level.Facility.IsLabyrinth) return;
            var root = rooms.Level.Facility.transform.Find(LevelPresentationAssets.RootName);
            Check(root != null && root.GetComponentsInChildren<Collider>(true).Length == 0, "presentation cannot add collision or alter routes");
            Physics.SyncTransforms();
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>())
            {
                var b = label.GetComponent<Renderer>().bounds;
                Check(!Physics.CheckBox(b.center, b.extents + Vector3.one * 0.008f, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "text intersects geometry: " + label.name);
                Check(label.GetComponent<WorldLabel>()?.DepthShader != null, "world text must remain depth-tested: " + label.name);
            }
            for (int i = 0; i < 3; i++)
            {
                string name = "SECTOR " + (char)('A' + i); var sign = root.GetComponentsInChildren<TextMesh>().Single(t => t.name == name);
                var b = sign.GetComponent<Renderer>().bounds; var plate = root.Find(name + " plate").GetComponent<Renderer>().bounds;
                Check(b.size.y < plate.size.y && b.size.magnitude < plate.size.magnitude, "sector text fits its backing plate");
                var corners = new[] { b.center, new Vector3(b.min.x, b.min.y, b.min.z), new Vector3(b.max.x, b.max.y, b.max.z) };
                foreach (var p in corners) Check(Physics.Raycast(p, sign.transform.forward, 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "full text footprint has a supporting wall");
            }
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                Check(run.TryGetCctvPose(i, out var eye, out var rotation), "valid feed " + i);
                var mount = root.Find("Camera " + (i + 1).ToString("00") + " mount");
                Check(mount != null && Physics.Raycast(mount.position + mount.forward * 0.04f, -mount.forward, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "mount touches wall " + i);
                Check(Physics.Raycast(eye, Vector3.up, out var roof, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && roof.collider.bounds.min.y >= 2.99f, "near ceiling, clear of lights " + i);
                Check(!Physics.CheckBox(eye - rotation * Vector3.forward * CctvRules.HousingBackOffset, CctvRules.HousingSize / 2,
                    rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "housing not buried in a wall " + i);
                Check(LevelPresentationAssets.CanSee(eye, rotation, CctvCameraAssets.Subjects[i] + Vector3.up) && LevelPresentationAssets.CanSee(eye, rotation, rooms.CctvCameras.Signal(i).position), "subject and warning visible " + i);
            }
            Debug.Log("[BPVP-WORLD-PRESENTATION-CHECKS] PASS checks=" + checks + "; all world text clear/depth-tested, backed sector signs, ten supported wall-ceiling lenses/housings and retained coverage.");
        }
    }
}
