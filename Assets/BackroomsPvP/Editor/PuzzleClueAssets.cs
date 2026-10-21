using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    // Fixed teaching fixture. Round generation and code entry are later slices.
    public static class PuzzleClueAssets
    {
        private const string RootName = "Puzzle clue prototype";

        public static void EnsureClues()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode before preparing puzzle clues.");
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox first.");
            if (GameObject.Find(RootName) != null) return; // Preserve scene edits.
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            if (shader == null) throw new InvalidOperationException("World label shader missing.");
            var root = new GameObject(RootName);
            AddBoard(root.transform, shader, "Room 1 symbol clue", -10,
                "SYMBOL SEQUENCE\n\n+    X    =    +\n\nRead left to right.\nAsk Room 2 for the digits.");
            AddBoard(root.transform, shader, "Room 2 translation key", 0,
                "TRANSLATION KEY\n\n= means 2\n+ means 7\nX means 4\n\nKeep the symbol order.");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CLUES] Added fixed Room 1 clue and Room 2 translation key.");
        }

        private static void AddBoard(Transform parent, Shader shader, string name, float x, string content)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = name;
            board.transform.SetParent(parent, false);
            board.transform.position = new Vector3(x, 1.55f, -4.8f);
            board.transform.localScale = new Vector3(3.8f, 2.3f, 0.12f);
            board.GetComponent<Renderer>().sharedMaterial =
                LanPrototypeBuilder.MaterialAsset("PuzzleClueBoard", new Color(0.06f, 0.09f, 0.14f));
            var label = new GameObject(name + " text").AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.position = new Vector3(x, 1.55f, -4.72f);
            label.transform.rotation = Quaternion.Euler(0, 180, 0);
            label.text = content;
            label.fontSize = 64;
            label.characterSize = 0.045f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            label.gameObject.AddComponent<WorldLabel>().DepthShader = shader;
        }

        // Editor-only preparation, without building a standalone player.
        public static void PrepareAndCheck()
        {
            RoomPrototypeBuilder.OpenScene();
            var root = GameObject.Find(RootName);
            if (root == null || root.GetComponentsInChildren<TextMesh>().Length != 2)
                throw new InvalidOperationException("Expected two clue boards.");
            EnsureClues();
            if (root.GetComponentsInChildren<TextMesh>().Length != 2)
                throw new InvalidOperationException("Clue setup must be idempotent.");
            InteractionAssets.CheckPanel();
            Debug.Log("[BPVP-CLUES] PASS: two static clues, repeat setup, existing panel checks.");
        }
    }
}
