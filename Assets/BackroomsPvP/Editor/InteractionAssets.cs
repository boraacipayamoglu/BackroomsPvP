using System;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class InteractionAssets
    {
        // Idempotent addition to the existing room scene; keep existing geometry and panel edits.
        public static void EnsurePanel()
        {
            if (SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox before adding its test panel.");
            if (UnityEngine.Object.FindAnyObjectByType<RoomSwitch>() != null) { EnsureWorldLabels(); return; }
            var root = new GameObject("Room 1 test panel");
            root.transform.position = new Vector3(-5.38f, 1.5f, 3);
            root.AddComponent<NetworkObject>();
            var panel = root.AddComponent<RoomSwitch>();
            var material = LanPrototypeBuilder.MaterialAsset("InteractionPanel", new Color(0.08f, 0.18f, 0.4f));
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Panel body";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(0.2f, 1.2f, 1.4f);
            plate.GetComponent<Renderer>().sharedMaterial = material;
            var indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
            indicator.name = "State indicator";
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = new Vector3(-0.12f, -0.32f, 0);
            indicator.transform.localScale = new Vector3(0.03f, 0.2f, 0.7f);
            UnityEngine.Object.DestroyImmediate(indicator.GetComponent<Collider>());
            panel.Indicator = indicator.GetComponent<Renderer>();
            panel.Indicator.sharedMaterial = LanPrototypeBuilder.MaterialAsset("InteractionIndicator", new Color(0.55f, 0.12f, 0.08f));
            var label = new GameObject("Panel label").AddComponent<TextMesh>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(-0.13f, 0.16f, 0);
            label.transform.localRotation = Quaternion.Euler(0, 90, 0);
            label.text = "TEST PANEL\nOFF"; label.fontSize = 64; label.characterSize = 0.028f;
            label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = Color.white;
            panel.Label = label;
            EnsureWorldLabels();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[BPVP-INTERACTION] Added Room 1 wall panel without replacing room geometry.");
        }

        private static void EnsureWorldLabels()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            if (shader == null) throw new InvalidOperationException("World label shader missing.");
            bool changed = false;
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>())
            {
                if (label.GetComponent<WorldLabel>() != null) continue;
                label.gameObject.AddComponent<WorldLabel>().DepthShader = shader;
                changed = true;
            }
            if (changed) EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        public static void CheckPanel()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<RoomSwitch>();
            if (panel == null || panel.GetComponent<NetworkObject>() == null || panel.Label == null || panel.Indicator == null)
                throw new InvalidOperationException("Interaction panel wiring incomplete.");
            Physics.SyncTransforms();
            Vector3 point = panel.transform.position;
            if (!Physics.Raycast(point - Vector3.right * 2, Vector3.right, out var hit, LanPlayer.InteractionReach) ||
                hit.collider.GetComponentInParent<RoomSwitch>() != panel)
                throw new InvalidOperationException("Panel front is not reachable.");
            if (!Physics.Raycast(point + Vector3.right, Vector3.left, out hit, LanPlayer.InteractionReach) ||
                hit.collider.GetComponentInParent<RoomSwitch>() == panel)
                throw new InvalidOperationException("Partition must block interaction from Room 2.");
            Debug.Log("[BPVP-INTERACTION-CHECKS] PASS: panel wiring, front reach and partition obstruction.");
        }
    }
}
