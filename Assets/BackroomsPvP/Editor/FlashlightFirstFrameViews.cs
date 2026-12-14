using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Editor check for the first flashlight frame. It turns on a soft-shadowed spot light like a player's flashlight
    // at eye height and counts pixels in Unity's cyan shader-compilation placeholder in the first lit frame at
    // 13 poses: the start view, the six wall-view points on Floor 1, and the same points with Floor 2 shown.
    // Asynchronous compilation is on, as in Play mode, so this needs a windowed Editor (not -batchmode) and is
    // only meaningful with a cold Library/ShaderCache. Scripts/Test-FlashlightShaders.ps1 arranges both.
    //   Unity.exe -projectPath <project> -executeMethod BackroomsPvP.Editor.FlashlightFirstFrameViews.CaptureLive
    //     -flashlightViewsOut <folder> [-flashlightViewsWarm]
    // With -flashlightViewsWarm the runtime FlashlightShaderWarmup runs first, as it does at player spawn.
    public static class FlashlightFirstFrameViews
    {
        public static void CaptureLive()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-flashlightViewsOut");
            string folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : "TestResults/FlashlightViews/live";
            bool warm = Array.IndexOf(args, "-flashlightViewsWarm") >= 0;
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var floorTwo = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.FloorTwoLayout;
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BackroomsPvP/Prefabs/LanPlayer.prefab").GetComponent<LanPlayer>();
            var cameraObject = new GameObject("Flashlight view camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.CopyFrom(player.LocalCamera); // A player's view settings.
            camera.enabled = true;
            var lightObject = new GameObject("Flashlight view light");
            var light = lightObject.AddComponent<Light>();
            light.enabled = false; light.type = LightType.Spot; light.color = new Color(1f, 0.96f, 0.86f);
            light.range = player.FlashlightRange; light.intensity = player.FlashlightIntensity;
            light.spotAngle = player.FlashlightAngle; light.innerSpotAngle = player.FlashlightAngle * 0.6f;
            light.shadows = LightShadows.Soft; light.shadowStrength = 1; light.renderMode = LightRenderMode.ForcePixel;
            SetPose(camera, light, new Vector3(19.49f, 1.65f, 58.25f), new Vector3(24.26f, 1.4f, 61f));

            // Play mode follows Project Settings > Editor > Asynchronous Shader Compilation; -executeMethod startup does not.
            ShaderUtil.allowAsyncCompilation = EditorSettings.asyncShaderCompilation;
            int views = LabyrinthWallViews.Views.Length, poses = 1 + 2 * views;
            var firstFrameCyan = new int[poses];
            double start = EditorApplication.timeSinceStartup, poseAt = -1;
            int pose = 0, frame = 0, clearFrames = 0, warmed = -1;
            Debug.Log($"[BPVP-FLASHLIGHT-VIEWS] device={SystemInfo.graphicsDeviceType} async={ShaderUtil.allowAsyncCompilation} warm={warm}");
            EditorApplication.update += Tick;

            void Tick()
            {
                double now = EditorApplication.timeSinceStartup;
                if (poseAt < 0)
                {
                    // Let the Editor finish its own startup compiles first, as a Play session would.
                    if ((ShaderUtil.anythingCompiling || now - start < 8) && now - start < 90) return;
                    Render(camera, null);
                    if (warm)
                    {
                        var image = new RenderTexture(128, 128, 24);
                        warmed = FlashlightShaderWarmup.Warm(camera, light, image);
                        Save(image, Path.Combine(folder, "warm-up.png"));
                        image.Release(); Object.DestroyImmediate(image);
                    }
                    poseAt = EditorApplication.timeSinceStartup;
                    light.enabled = true;
                }
                var pixels = Render(camera, frame == 0 ? Path.Combine(folder, $"pose{pose:D2}-first.png") : null);
                int cyan = 0;
                foreach (var p in pixels) if (p.r < 40 && p.g > 200 && p.b > 200) cyan++;
                if (frame == 0) firstFrameCyan[pose] = cyan;
                Debug.Log($"[BPVP-FLASHLIGHT-VIEWS] pose={pose} frame={frame} t={now - poseAt:F2}s placeholderCyan={cyan}/{pixels.Length} " +
                    $"compiling={ShaderUtil.anythingCompiling} softKeyword={Shader.IsKeywordEnabled("_SHADOWS_SOFT")}");
                // Stay at a pose until nothing compiles, so each pose's first frame shows only its own new work.
                frame++;
                clearFrames = cyan == 0 && !ShaderUtil.anythingCompiling ? clearFrames + 1 : 0;
                if (clearFrames < 3 && now - poseAt < 60) return;
                if (++pose < poses)
                {
                    if (pose == 1 + views) floorTwo.Preview(true);
                    var view = LabyrinthWallViews.Views[(pose - 1) % views];
                    SetPose(camera, light, new Vector3(view.camera.x, 1.65f, view.camera.y), new Vector3(view.target.x, 1.4f, view.target.y));
                    frame = 0; clearFrames = 0; poseAt = now;
                    return;
                }
                EditorApplication.update -= Tick;
                floorTwo.Preview(false);
                Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(lightObject);
                int dirty = 0;
                foreach (int count in firstFrameCyan) if (count > 0) dirty++;
                Debug.Log($"[BPVP-FLASHLIGHT-VIEWS] {(warm && (dirty > 0 || warmed <= 0) ? "FAIL" : "DONE")} warm={warm} " +
                    $"warmedMaterials={warmed} poses={poses} posesWithPlaceholder={dirty} firstFrameCyan=[{string.Join(",", firstFrameCyan)}]");
                EditorApplication.Exit(warm && (dirty > 0 || warmed <= 0) ? 2 : 0);
            }
        }

        private static void SetPose(Camera camera, Light light, Vector3 eye, Vector3 target)
        {
            var aim = Quaternion.LookRotation(target - eye);
            camera.transform.SetPositionAndRotation(eye, aim);
            // The same offset from the eye as LanPlayer.UpdateFlashlightPose.
            light.transform.SetPositionAndRotation(eye + aim * new Vector3(0.18f, -0.12f, 0.5f), aim);
        }

        private static Color32[] Render(Camera camera, string path)
        {
            var target = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                return Save(target, path);
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(target);
            }
        }

        private static Color32[] Save(RenderTexture source, string path)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            var image = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            try
            {
                image.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                image.Apply();
                if (path != null) File.WriteAllBytes(path, image.EncodeToPNG());
                return image.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
            }
        }
    }
}
