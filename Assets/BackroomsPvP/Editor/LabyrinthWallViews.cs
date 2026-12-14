using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Renders fixed eye-height views of the wall-fix sites and top-down plans of both floors, so the same
    // poses can be compared before and after a wall change. Run in batch mode with graphics (no -nographics):
    //   -executeMethod BackroomsPvP.Editor.LabyrinthWallViews.Capture -wallViewsOut <folder> -wallViewsTag <before|after>
    public static class LabyrinthWallViews
    {
        // Camera and look target (x, z) at the densest former defect sites on Floor 1. Both points are walkable before and after.
        internal static readonly (string name, Vector2 camera, Vector2 target)[] Views =
        {
            ("1-code-wing", new Vector2(19.49f, 58.25f), new Vector2(24.26f, 61f)),
            ("2-switch-wing", new Vector2(-31.74f, 66.5f), new Vector2(-31.74f, 70f)),
            ("3-east-wing", new Vector2(39.79f, 22.04f), new Vector2(44f, 18.5f)),
            ("4-translator-wing", new Vector2(2.76f, 82.25f), new Vector2(-2f, 79.5f)),
            ("5-north-west-wing", new Vector2(-23.83f, 79.29f), new Vector2(-20f, 82.5f)),
            ("6-west-wing", new Vector2(-39.79f, 22.04f), new Vector2(-44f, 18.5f)),
        };

        [MenuItem("BackroomsPvP/Level/Capture Wall Views")]
        public static void Capture()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name, string fallback)
            {
                int i = Array.IndexOf(args, name);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
            }
            string folder = Arg("-wallViewsOut", "TestResults/WallViews");
            string tag = Arg("-wallViewsTag", "current");
            Directory.CreateDirectory(folder);
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var floorTwo = run.Session.Rooms.FloorTwoLayout;

            // World labels get their depth-tested shader only at runtime; in an Editor render they would show through walls.
            foreach (var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                label.GetComponent<MeshRenderer>().enabled = false;
            var cameraObject = new GameObject("Wall view camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200;
            camera.fieldOfView = 70;
            try
            {
                foreach (var view in Views)
                {
                    var eye = new Vector3(view.camera.x, 1.65f, view.camera.y);
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(view.target.x, 1.4f, view.target.y) - eye));
                    Save(camera, Path.Combine(folder, $"{view.name}-{tag}.jpg"), 1280, 720);
                }

                // Plans: an orthographic camera straight down with the ceiling layer hidden and flat light.
                var hidden = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
                    .Where(r => r.enabled && r.bounds.min.y > 2.85f).ToList();
                var sun = new GameObject("Wall view light").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(90, 0, 0);
                camera.orthographic = true;
                camera.orthographicSize = 46;
                camera.transform.SetPositionAndRotation(new Vector3(0, 40, 40), Quaternion.Euler(90, 0, 0));
                try
                {
                    foreach (var r in hidden) r.enabled = false;
                    Save(camera, Path.Combine(folder, $"floor-1-plan-{tag}.jpg"), 1400, 1400);
                    floorTwo.Preview(true);
                    var hiddenTwo = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
                        .Where(r => r.enabled && r.bounds.min.y > 2.85f).ToList();
                    foreach (var r in hiddenTwo) r.enabled = false;
                    hidden.AddRange(hiddenTwo);
                    Save(camera, Path.Combine(folder, $"floor-2-plan-{tag}.jpg"), 1400, 1400);
                }
                finally
                {
                    floorTwo.Preview(false);
                    foreach (var r in hidden) if (r != null) r.enabled = true;
                    Object.DestroyImmediate(sun.gameObject);
                }
            }
            finally { Object.DestroyImmediate(cameraObject); }
            Debug.Log($"[BPVP-WALL-VIEWS] Saved {Views.Length} eye-height views and two floor plans ({tag}) to {folder}.");
        }

        private static void Save(Camera camera, string path, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToJPG(88));
                Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
            }
        }
    }
}
