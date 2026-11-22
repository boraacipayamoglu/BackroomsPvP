using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    // Keep the physical boards; only the host-selected translation changes between runs.
    public static class PuzzleClueAssets
    {
        private const string RootName = "Puzzle clue prototype";

        public static void EnsureClues()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode before preparing puzzle clues.");
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox first.");
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if(run!=null && run.PrivateClues!=null)
            {
                if(!CctvPrivacy.Gather(run,out _))throw new InvalidOperationException("Repair the existing private-clue binding; no replacement will be created.");
                return;
            }
            if (GameObject.Find(RootName) != null) return; // One-time legacy preparation; authored references take precedence.
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            if (shader == null) throw new InvalidOperationException("World label shader missing.");
            var root = new GameObject(RootName);
            AddBoard(root.transform, shader, "Room 1 symbol clue", -10,
                PuzzleMapping.SymbolText);
            AddBoard(root.transform, shader, "Room 2 translation key", 0,
                PuzzleMapping.WaitingText);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CLUES] Added Room 1 clue and Room 2 translation board.");
        }

        public static void BindTerminal()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode first.");
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            if (terminal == null) throw new InvalidOperationException("Code terminal is required for puzzle clues.");
            if (terminal.TranslationLabel != null) return;
            var labelObject = GameObject.Find("Room 2 translation key text");
            if (labelObject == null || !labelObject.TryGetComponent<TextMesh>(out var label))
                throw new InvalidOperationException("Room 2 translation text is missing.");
            terminal.TranslationLabel = label;
            label.text = PuzzleMapping.WaitingText;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-PUZZLE] Bound the existing Room 2 board to the terminal puzzle state.");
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
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var root = run!=null && run.PrivateClues!=null?run.PrivateClues.gameObject:null;
            if (root == null || root.GetComponentsInChildren<TextMesh>().Length != 2)
                throw new InvalidOperationException("Expected two clue boards.");
            EnsureClues();
            if (root.GetComponentsInChildren<TextMesh>().Length != 2)
                throw new InvalidOperationException("Clue setup must be idempotent.");
            InteractionAssets.CheckPanel();
            PuzzleMappingChecks.Run();
            PuzzleMappingChecks.CheckWiring();
            Debug.Log("[BPVP-CLUES] PASS: two clue boards, repeat setup, mapping and existing panel checks.");
        }
    }
}
