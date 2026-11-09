using System;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class CodeTerminalAssets
    {
        private const string SurfacePath = "Assets/BackroomsPvP/Materials/Code Terminal Panel.mat";

        public static void EnsureTerminal()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before preparing the terminal.");
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox first.");
            var surface = AssetDatabase.LoadAssetAtPath<Material>(SurfacePath);
            if (surface == null)
            {
                var panelShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/CodeTerminalPanel.shader");
                if (panelShader == null) throw new InvalidOperationException("Code terminal window shader missing.");
                surface = new Material(panelShader);
                AssetDatabase.CreateAsset(surface, SurfacePath);
            }
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            if (terminal != null)
            {
                if (terminal.Label == null) throw new InvalidOperationException("Code terminal label missing.");
                if (terminal.WindowSurface != surface || terminal.Label.text != RoomCodeTerminal.AwaitingLabel)
                {
                    terminal.WindowSurface = surface;
                    terminal.Label.text = RoomCodeTerminal.AwaitingLabel;
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    AssetDatabase.SaveAssets();
                }
                return;
            }
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            if (shader == null) throw new InvalidOperationException("World label shader missing.");
            var root = new GameObject("Room 3 code terminal");
            root.transform.position = new Vector3(10, 1.55f, -4.75f);
            root.AddComponent<NetworkObject>();
            terminal = root.AddComponent<RoomCodeTerminal>();
            terminal.WindowSurface = surface;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Terminal body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(3.2f, 2, 0.2f);
            body.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/PuzzleClueBoard.mat");
            var indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
            indicator.name = "Terminal status";
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = new Vector3(0, -0.8f, 0.12f);
            indicator.transform.localScale = new Vector3(2, 0.12f, 0.03f);
            UnityEngine.Object.DestroyImmediate(indicator.GetComponent<Collider>());
            terminal.Indicator = indicator.GetComponent<Renderer>();
            terminal.Indicator.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/InteractionIndicator.mat");
            var label = new GameObject("Code terminal label").AddComponent<TextMesh>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0, 0.1f, 0.13f);
            label.transform.localRotation = Quaternion.Euler(0, 180, 0);
            label.text = RoomCodeTerminal.AwaitingLabel;
            label.fontSize = 64; label.characterSize = 0.04f;
            label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = Color.white;
            label.gameObject.AddComponent<WorldLabel>().DepthShader = shader;
            terminal.Label = label;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-CODE] Added Room 3 code terminal.");
        }

        public static void CheckTerminal()
        {
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            if (terminal == null || terminal.Label == null || terminal.Indicator == null ||
                terminal.GetComponent<NetworkObject>() == null)
                throw new InvalidOperationException("Code terminal wiring incomplete.");
            var panelShader = terminal.WindowSurface != null ? terminal.WindowSurface.shader : null;
            if (panelShader == null || panelShader.name != "BackroomsPvP/CodeTerminalPanel")
                throw new InvalidOperationException("Code terminal window material is missing or has the wrong shader.");
            if (ShaderUtil.ShaderHasError(panelShader))
            {
                foreach (var message in ShaderUtil.GetShaderMessages(panelShader)) Debug.LogError(message.message);
                throw new InvalidOperationException("Code terminal window shader failed to compile.");
            }
            Physics.SyncTransforms();
            if (!Physics.Raycast(terminal.transform.position + Vector3.forward * 2, Vector3.back, out var hit,
                    LanPlayer.InteractionReach) || hit.collider.GetComponentInParent<RoomCodeTerminal>() != terminal)
                throw new InvalidOperationException("Terminal front must be reachable.");
            if (!Physics.Raycast(terminal.transform.position - Vector3.forward, Vector3.forward, out hit,
                    LanPlayer.InteractionReach) || hit.collider.GetComponentInParent<RoomCodeTerminal>() == terminal)
                throw new InvalidOperationException("South wall must block the back of the terminal.");
            Debug.Log("[BPVP-CODE-CHECKS] PASS: wiring, panel shader, front reach, south-wall obstruction.");
        }
    }
}
