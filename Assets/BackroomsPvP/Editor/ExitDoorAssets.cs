using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class ExitDoorAssets
    {
        public static void EnsureExit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before preparing the exit.");
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox first.");
            var existing = UnityEngine.Object.FindAnyObjectByType<RoomExitDoor>();
            if (existing != null) { EnsureLanding(existing); return; }
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            var wall = GameObject.Find("End wall 15.15");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            if (terminal == null || shader == null || wall == null ||
                Vector3.Distance(wall.transform.position, new Vector3(15.15f, 1.5f, 0)) > 0.01f ||
                Vector3.Distance(wall.transform.localScale, new Vector3(0.3f, 3, 10)) > 0.01f ||
                Quaternion.Angle(wall.transform.rotation, Quaternion.identity) > 0.1f)
                throw new InvalidOperationException("Exit setup expects the original east end wall and code terminal. Preserve custom edits and adapt the exit manually if needed.");
            var wallMaterial = wall.GetComponent<Renderer>().sharedMaterial;
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Room3Floor.mat");
            var doorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/InteractionPanel.mat");
            var root = new GameObject("Room 3 exit");
            var exit = root.AddComponent<RoomExitDoor>();
            exit.Terminal = terminal;
            // Keep the original wall object as an inactive reference instead of discarding it.
            wall.SetActive(false);
            foreach (float z in new[] { -3.25f, 3.25f })
                Box(root.transform, "Exit frame side", new Vector3(15.15f, 1.5f, z), new Vector3(0.3f, 3, 3.5f), wallMaterial);
            Box(root.transform, "Exit lintel", new Vector3(15.15f, 2.75f, 0), new Vector3(0.3f, 0.5f, 3), wallMaterial);
            exit.DoorLeaf = Box(root.transform, "Exit blocking leaf", new Vector3(15.15f, 1.25f, 0),
                new Vector3(0.3f, 2.5f, 3), doorMaterial);
            Box(root.transform, "Exit landing floor", new Vector3(17.15f, -0.25f, 0), new Vector3(4.3f, 0.5f, 3), floorMaterial);
            foreach (float z in new[] { -1.65f, 1.65f })
                Box(root.transform, "Exit landing side", new Vector3(17.3f, 1.5f, z), new Vector3(4.6f, 3, 0.3f), wallMaterial);
            Box(root.transform, "Exit landing end", new Vector3(19.45f, 1.5f, 0), new Vector3(0.3f, 3, 3.6f), wallMaterial);
            var lamp = Box(root.transform, "Exit status light", new Vector3(14.96f, 2.91f, 0),
                new Vector3(0.04f, 0.12f, 2.5f), doorMaterial);
            UnityEngine.Object.DestroyImmediate(lamp.GetComponent<Collider>());
            exit.Indicator = lamp.GetComponent<Renderer>();
            exit.Label = Label(root.transform, shader, "Exit label", new Vector3(14.97f, 2.66f, 0),
                "EXIT - LOCKED", 90, 0.042f);
            Label(root.transform, shader, "Landing label", new Vector3(19.27f, 1.75f, 0),
                "EXIT TEST AREA\n\nNo match result yet", 90, 0.035f);
            EnsureLanding(exit);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-EXIT] Added terminal-linked exit and bounded landing; preserved the old wall inactive.");
        }

        private static void EnsureLanding(RoomExitDoor exit)
        {
            if (exit.Landing != null)
            {
                if (!exit.HasValidLanding) throw new InvalidOperationException("Exit landing binding is invalid. Preserve its authored values and repair the reference/bounds.");
                return;
            }
            var volume = exit.GetComponent<ExitLandingVolume>();
            if (volume == null)
            {
                var floor = exit.transform.Find("Exit landing floor");
                if (floor == null || Vector3.Distance(floor.localPosition, new Vector3(17.15f, -0.25f, 0)) > 0.001f ||
                    Vector3.Distance(floor.localScale, new Vector3(4.3f, 0.5f, 3)) > 0.001f ||
                    Quaternion.Angle(floor.localRotation, Quaternion.identity) > 0.01f)
                    throw new InvalidOperationException("Custom exit geometry: author an ExitLandingVolume and bind it instead of guessing its bounds.");
                volume = exit.gameObject.AddComponent<ExitLandingVolume>();
            }
            exit.Landing = volume;
            if (!exit.HasValidLanding) throw new InvalidOperationException("Exit landing transform/bounds are invalid.");
            EditorUtility.SetDirty(exit);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-LEVEL] Bound authored exit landing; existing geometry and placement preserved.");
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name; box.transform.SetParent(parent, false);
            box.transform.position = position; box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static TextMesh Label(Transform parent, Shader shader, string name, Vector3 position,
            string content, float yaw, float size)
        {
            var text = new GameObject(name).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false); text.transform.position = position;
            text.transform.rotation = Quaternion.Euler(0, yaw, 0);
            text.text = content; text.fontSize = 64; text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = Color.white;
            text.gameObject.AddComponent<WorldLabel>().DepthShader = shader;
            return text;
        }

        public static void CheckExit()
        {
            var exit = UnityEngine.Object.FindAnyObjectByType<RoomExitDoor>();
            if (exit == null || exit.Terminal == null || exit.DoorLeaf == null || exit.Label == null || exit.Indicator == null || !exit.HasValidLanding)
                throw new InvalidOperationException("Exit wiring incomplete.");
            Vector3 World(Vector3 local) => exit.transform.TransformPoint(local);
            Physics.SyncTransforms();
            if (!Physics.Linecast(World(new Vector3(14, 1, 0)), World(new Vector3(17, 1, 0)), out var hit) ||
                hit.collider.gameObject != exit.DoorLeaf) throw new InvalidOperationException("Closed exit must block the route.");
            try
            {
                exit.DoorLeaf.SetActive(false); Physics.SyncTransforms();
                if (Physics.Linecast(World(new Vector3(14, 1, 0)), World(new Vector3(18, 1, 0))))
                    throw new InvalidOperationException("Open exit route is obstructed.");
                foreach (var point in new[] { new Vector3(15.1f, 1, 0), new Vector3(17, 1, 0), new Vector3(19, 1, 0) })
                    if (!Physics.Linecast(World(point), World(point + Vector3.down * 1.2f))) throw new InvalidOperationException("Landing floor gap.");
                if (!Physics.Linecast(World(new Vector3(18, 1, 0)), World(new Vector3(20, 1, 0))) ||
                    !Physics.Linecast(World(new Vector3(17, 1, 0)), World(new Vector3(17, 1, 2))) ||
                    !Physics.Linecast(World(new Vector3(17, 1, 0)), World(new Vector3(17, 1, -2))))
                    throw new InvalidOperationException("Landing must have an end wall and two side walls.");
            }
            finally { exit.DoorLeaf.SetActive(true); Physics.SyncTransforms(); }
            Debug.Log("[BPVP-EXIT-CHECKS] PASS: wiring, closed obstruction, clear open route, floor continuity, bounded landing.");
        }
    }
}
