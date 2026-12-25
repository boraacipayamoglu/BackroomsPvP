using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace BackroomsPvP
{
    // The pictures of the things on a survivor's bar (decision 138). Each is a picture of the floor's own model, so a thing looks on the bar
    // as it looks in the hand. All of them are drawn once, side by side on one sheet, when a computer first shows the floor: far below the
    // floors, by a camera of its own, as FlashlightShaderWarmup does. Without a graphics card there is no sheet, and the bar shows names.
    public sealed class ItemPictures : IDisposable
    {
        public const int Columns = 4, Rows = 4, Cell = 160;
        public const int Sheet = 4, ExitKey = 5, Glasses = 6, GateKey = 7, Papers = 8;
        public static readonly Color Ground = new Color(0.09f, 0.1f, 0.1f);
        private static readonly string[] Names = { "Drink", "Bandage", "Wedge", "Stun gun", "Sheet", "Exit key", "Glasses", "Key" };

        private Texture2D sheet;
        public Texture2D Picture => sheet;

        public static int Of(FindKind kind) => (int)kind - 1;
        public static int Of(StoneThing thing, int paper) => thing == StoneThing.Sheet ? Sheet : thing == StoneThing.ExitKey ? ExitKey : thing == StoneThing.Glasses ? Glasses : Papers + paper;
        public static string NameOf(int picture) => picture < Papers ? Names[picture] : "Paper " + (picture - Papers + 1);
        // Where a picture is on the sheet, from 0 to 1.
        public static Rect PartOf(int picture) => new Rect(picture % Columns / (float)Columns, 1 - (picture / Columns + 1) / (float)Rows, 1f / Columns, 1f / Rows);

        public ItemPictures(FindSet finds, StoneSet stones, FloorGateSet gates)
        {
            var models = new Transform[Papers + StonePuzzleDeal.Symbols]; var turns = new Quaternion[models.Length];
            void Set(int picture, Transform model, float x, float y, float z) { models[picture] = model; turns[picture] = Quaternion.Euler(x, y, z); }
            Set(Of(FindKind.Drink), finds.Piece(FindKind.Drink), -12, 0, -14);
            Set(Of(FindKind.Bandage), finds.Piece(FindKind.Bandage), -22, 32, 0);
            Set(Of(FindKind.Wedge), finds.Piece(FindKind.Wedge), -28, 62, 0);
            Set(Of(FindKind.StunGun), finds.Piece(FindKind.StunGun), 0, 82, 0);
            Set(Sheet, stones.Sheet.Find("Roll"), 0, 0, -38);
            Set(ExitKey, stones.Places[0].Find("Exit key"), 0, 0, 0);
            Set(Glasses, stones.Glasses, 0, 180, 0);
            Set(GateKey, gates.Keys[0], -90, 0, 0);
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++) Set(Papers + i, stones.Fire.Find("Paper " + i), 0, 0, 0);
            sheet = Draw(models, turns);
        }

        public void Dispose()
        {
            if (sheet == null) return;
            if (Application.isPlaying) Object.Destroy(sheet); else Object.DestroyImmediate(sheet);
            sheet = null;
        }

        private static Texture2D Draw(Transform[] models, Quaternion[] turns)
        {
            var root = new GameObject("Item pictures") { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture target = null; var before = RenderTexture.active;
#if UNITY_EDITOR
            bool asyncCompilation = UnityEditor.ShaderUtil.allowAsyncCompilation;
#endif
            try
            {
                root.transform.position = new Vector3(0, -1200, 0);
                var camera = root.AddComponent<Camera>();
                camera.enabled = false; camera.orthographic = true; camera.orthographicSize = Rows / 2f; camera.aspect = Columns / (float)Rows;
                camera.nearClipPlane = 0.1f; camera.farClipPlane = 30; camera.cullingMask = 1 << root.layer;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Ground;
                // One strong light from the upper left and a weak one from the right, so far away that every cell gets the same.
                void Lamp(Vector3 at, float intensity, Color colour)
                {
                    var lamp = new GameObject("Picture light") { hideFlags = HideFlags.HideAndDontSave }; lamp.transform.SetParent(root.transform, false);
                    lamp.transform.localPosition = at;
                    var light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.range = 60; light.intensity = intensity; light.color = colour;
                    light.shadows = LightShadows.None; light.renderMode = LightRenderMode.ForcePixel;
                }
                Lamp(new Vector3(-9, 12, -8), 260, Color.white); Lamp(new Vector3(14, 1, -6), 90, new Color(0.75f, 0.85f, 1));
                for (int i = 0; i < models.Length; i++)
                {
                    var copy = Object.Instantiate(models[i].gameObject, root.transform).transform;
                    copy.gameObject.hideFlags = HideFlags.HideAndDontSave; copy.gameObject.SetActive(true);
                    if (i == Glasses) copy.Find("Case").gameObject.SetActive(false);
                    copy.localRotation = turns[i]; copy.localScale = Vector3.one;
                    var looks = copy.GetComponentsInChildren<Renderer>();
                    foreach (var part in copy.GetComponentsInChildren<Transform>()) part.gameObject.layer = root.layer;
                    if (looks.Length == 0) continue;
                    var all = looks[0].bounds; foreach (var look in looks) { all.Encapsulate(look.bounds); look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; }
                    float size = 0.8f / Mathf.Max(all.size.x, all.size.y, 0.01f);
                    var cell = root.transform.TransformPoint(new Vector3(i % Columns - Columns / 2f + 0.5f, Rows / 2f - i / Columns - 0.5f, 10));
                    copy.localScale = Vector3.one * size; copy.position = cell - (all.center - copy.position) * size;
                }
                target = new RenderTexture(Columns * Cell, Rows * Cell, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
#if UNITY_EDITOR
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, true) { name = "Item pictures", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); picture.Apply(true, false);
                return picture;
            }
            finally
            {
#if UNITY_EDITOR
                UnityEditor.ShaderUtil.allowAsyncCompilation = asyncCompilation;
#endif
                RenderTexture.active = before;
                Object.DestroyImmediate(root);
                if (target != null) { target.Release(); if (Application.isPlaying) Object.Destroy(target); else Object.DestroyImmediate(target); }
            }
        }
    }
}
