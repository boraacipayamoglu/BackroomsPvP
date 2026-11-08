using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class SecurityAccessAssets
    {
        private const float WallThickness = 0.45f;
        private const float DoorWidth = 2.2f;
        private const float DoorHeight = 2.4f;

        [MenuItem("BackroomsPvP/Layout Trial/Apply Security Access")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before authoring security access.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var facility = run.Session.Rooms.Level.Facility;
            var geometry = facility.transform.Find("Continuous labyrinth partitions");
            var mounts = facility.transform.Find(LevelPresentationAssets.RootName);
            if (!facility.IsLabyrinth || geometry == null || mounts == null) throw new InvalidOperationException("Prepare the labyrinth and mounted cameras first.");
            if (run.Security != null) { CheckWiring(); return; }

            foreach (Transform wall in geometry)
            {
                var size = wall.localScale;
                if (!Mathf.Approximately(size.y, 3) || wall.name.Contains("backing", StringComparison.OrdinalIgnoreCase)) continue;
                if (size.x < size.z) size.x = WallThickness;
                else size.z = WallThickness;
                wall.localScale = size;
            }

            for (int i = 0; i < 3; i++)
            {
                string name = "SECTOR " + (char)('A' + i);
                Transform sign = mounts.Find(name);
                Vector3 offset = -sign.forward * ((WallThickness - 0.25f) / 2);
                sign.position += offset;
                mounts.Find(name + " plate").position += offset;
            }

            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_ServiceMetal.mat");
            var trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_Trim.mat");
            var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Room3Floor.mat");
            var root = new GameObject("Security card and shortcuts").AddComponent<SecurityAccessLayout>();
            root.transform.SetParent(run.transform, false);
            run.Security = root;
            root.Doors = new BoxCollider[SecurityAccessLayout.DoorCount];
            var slots = new[] { (wall: "Offset ribbon 18", x: -11.5f), (wall: "Offset ribbon 24", x: 26f), (wall: "Offset ribbon 26", x: -38f) };
            for (int i = 0; i < slots.Length; i++)
            {
                Transform wall = geometry.Find(slots[i].wall);
                Vector3 center = wall.position;
                var material = wall.GetComponent<Renderer>().sharedMaterial;
                float x = slots[i].x, left = center.x - wall.localScale.x / 2, right = center.x + wall.localScale.x / 2;
                float gapLeft = x - DoorWidth / 2, gapRight = x + DoorWidth / 2;
                if (gapLeft <= left || gapRight >= right) throw new InvalidOperationException("Security door must fit inside its wall.");
                wall.position = new Vector3((left + gapLeft) / 2, center.y, center.z);
                wall.localScale = new Vector3(gapLeft - left, 3, WallThickness);
                Box(slots[i].wall + " extension", geometry, new Vector3((gapRight + right) / 2, center.y, center.z),
                    new Vector3(right - gapRight, 3, WallThickness), material);
                Box("Security door " + (i + 1) + " header", geometry, new Vector3(x, (DoorHeight + 3) / 2, center.z),
                    new Vector3(DoorWidth, 3 - DoorHeight, WallThickness), trim);
                root.Doors[i] = Box("Security door " + (i + 1), root.transform, new Vector3(x, DoorHeight / 2, center.z),
                    new Vector3(DoorWidth, DoorHeight, WallThickness), metal).GetComponent<BoxCollider>();
                for (int side = -1; side <= 1; side += 2)
                    Label(run, root.transform, "SECURITY DOOR " + (i + 1), new Vector3(x, 2.58f, center.z + side * 0.255f), side > 0 ? 180 : 0);
            }

            var cardPosition = new Vector3(-39, 0.93f, 78.25f);
            Box("Security card stand", root.transform, new Vector3(cardPosition.x, 0.425f, cardPosition.z),
                new Vector3(0.68f, 0.85f, 0.58f), metal);
            root.Card = Box("Security card", root.transform, cardPosition, new Vector3(0.29f, 0.08f, 0.19f), gold).GetComponent<BoxCollider>();
            Label(run, root.transform, "SECURITY CARD", cardPosition + new Vector3(0, 0.3f, -0.08f), 0);

            Physics.SyncTransforms();
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                var mount = mounts.Find("Camera " + (i + 1).ToString("00") + " mount");
                if (!run.TryGetCctvPose(i, out var eye, out _) ||
                    !Physics.Raycast(mount.position + mount.forward * 0.3f, -mount.forward, out var wall, 0.45f))
                    throw new InvalidOperationException("Camera wall support could not be found for feed " + (i + 1));
                mount.position = wall.point;
                foreach (Transform oldPart in mount.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(oldPart.gameObject);
                float reach = Vector3.Dot(eye - mount.position, mount.forward) - 0.05f;
                var bracket = Box("Compact ceiling bracket", mount, mount.position + mount.forward * (reach / 2) - Vector3.up * 0.1f,
                    new Vector3(0.13f, 0.25f, reach), trim);
                bracket.transform.rotation = mount.rotation;
                UnityEngine.Object.DestroyImmediate(bracket.GetComponent<BoxCollider>());
            }

            LabyrinthLevelAssets.RefreshMap(run, facility.SecurityMap);
            EditorUtility.SetDirty(run);
            CheckWiring();
            LevelPresentationChecks.Run();
            CctvCameraAssets.CheckWiring();
            SecurityMapChecks.Run();
            LevelBlockoutChecks.Run();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null || run.Security == null || !run.Security.HasBindings(run)) throw new InvalidOperationException("Missing authored security card or doors.");
            Physics.SyncTransforms();
            Vector3 card = run.Security.Card.transform.position;
            Vector3 feet = new Vector3(card.x, 0.1f, card.z - 1.55f);
            if (Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.65f, 0.35f) ||
                !Physics.Linecast(feet + Vector3.up * 1.65f, card, out var pickup) || pickup.collider != run.Security.Card)
                throw new InvalidOperationException("The security card needs a clear standing position and an unobstructed interaction.");
            foreach (var door in run.Security.Doors)
            {
                var bounds = door.bounds;
                if (!door.enabled || Mathf.Abs(bounds.size.x - DoorWidth) > 0.001f || Mathf.Abs(bounds.size.z - WallThickness) > 0.001f)
                    throw new InvalidOperationException("Security door must start closed and block its shortcut: " + door.name);
                try
                {
                    door.enabled = false;
                    if (Physics.CheckBox(new Vector3(bounds.center.x, 1.1f, bounds.center.z), new Vector3(0.5f, 0.85f, 0.4f), Quaternion.identity))
                        throw new InvalidOperationException("Opened shortcut must be passable: " + door.name);
                }
                finally { door.enabled = true; }
            }
            Debug.Log("[BPVP-SECURITY-ACCESS] PASS authored card and three blocked/passable shortcuts.");
        }

        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void Label(RoomTestRun run, Transform parent, string text, Vector3 position, float yaw)
        {
            var label = UnityEngine.Object.Instantiate(run.Panel.Label, parent);
            label.name = text + " label";
            label.text = text;
            label.characterSize = 0.028f;
            label.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        }
    }
}
