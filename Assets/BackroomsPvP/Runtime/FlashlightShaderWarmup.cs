using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    // All authored lights are unshadowed, so the first visible flashlight is the first soft-shadowed light.
    // It switches on URP's _SHADOWS_SOFT keyword for every lit surface at once. In the Editor, asynchronous shader
    // compilation then draws the whole view in the cyan placeholder until those variants compile; a player loads
    // them on first use. One small offscreen render of every scene material under a matching spot light, made
    // when the local player spawns, does that work out of view and before the first F press.
    public static class FlashlightShaderWarmup
    {
        private const int TargetSize = 128;
        private const float Spacing = 0.25f, Distance = 4f;
        private static readonly Vector3 Origin = new Vector3(0, -1000, 0);

        // Returns the number of materials drawn, or 0 if nothing could be rendered.
        public static int Warm(Camera template, Light flashlight) => Warm(template, flashlight, null);

        // A diagnostic can pass its own destination to inspect the warm-up image.
        public static int Warm(Camera template, Light flashlight, RenderTexture destination)
        {
            if (template == null || flashlight == null) return 0;
            var materials = new List<Material>();
            var seen = new HashSet<Material>();
            // Inactive objects too: Floor 2 and hidden devices use materials that Floor 1 may not show.
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && seen.Add(material)) materials.Add(material);
            if (materials.Count == 0) return 0;

            // Far below both floors, drawn by its own disabled camera and removed before this frame renders.
            var root = new GameObject("Flashlight shader warm-up") { hideFlags = HideFlags.HideAndDontSave };
            var target = destination != null ? destination : new RenderTexture(TargetSize, TargetSize, 24);
#if UNITY_EDITOR
            bool asyncCompilation = UnityEditor.ShaderUtil.allowAsyncCompilation;
#endif
            try
            {
                var camera = root.AddComponent<Camera>();
                camera.CopyFrom(template); // Also copies the template's pose and aspect; both are replaced below.
                camera.enabled = false;
                camera.targetTexture = null;
                root.transform.SetPositionAndRotation(Origin, Quaternion.identity);
                camera.aspect = 1; camera.fieldOfView = 60;
                camera.nearClipPlane = 0.05f; camera.farClipPlane = Distance + 2;
                camera.cullingMask = 1 << root.layer;

                var lightObject = new GameObject("Flashlight warm-up light") { hideFlags = HideFlags.HideAndDontSave };
                lightObject.transform.SetParent(root.transform, false);
                var light = lightObject.AddComponent<Light>();
                light.type = flashlight.type; light.color = flashlight.color;
                light.range = flashlight.range; light.intensity = flashlight.intensity;
                light.spotAngle = flashlight.spotAngle; light.innerSpotAngle = flashlight.innerSpotAngle;
                light.shadows = flashlight.shadows; light.shadowStrength = flashlight.shadowStrength;
                light.renderMode = flashlight.renderMode;

                // A square of small quads inside the beam: each draws its material lit and casts into the spot shadow map.
                var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                int columns = Mathf.CeilToInt(Mathf.Sqrt(materials.Count));
                float offset = (columns - 1) * Spacing * 0.5f;
                for (int i = 0; i < materials.Count; i++)
                {
                    var tile = new GameObject("Warm-up tile") { hideFlags = HideFlags.HideAndDontSave };
                    tile.transform.SetParent(root.transform, false);
                    tile.transform.localPosition = new Vector3(i % columns * Spacing - offset, i / columns * Spacing - offset, Distance);
                    tile.transform.localScale = Vector3.one * (Spacing * 0.9f);
                    tile.AddComponent<MeshFilter>().sharedMesh = quad;
                    var renderer = tile.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials[i];
                    renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                    renderer.receiveShadows = true;
                }

                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return 0;
#if UNITY_EDITOR
                // Compile now, behind the spawn, rather than showing placeholders at the first toggle.
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
                RenderPipeline.SubmitRenderRequest(camera, request);
                return materials.Count;
            }
            finally
            {
#if UNITY_EDITOR
                UnityEditor.ShaderUtil.allowAsyncCompilation = asyncCompilation;
#endif
                Object.DestroyImmediate(root);
                if (target != destination)
                {
                    target.Release();
                    if (Application.isPlaying) Object.Destroy(target); else Object.DestroyImmediate(target);
                }
            }
        }
    }
}
