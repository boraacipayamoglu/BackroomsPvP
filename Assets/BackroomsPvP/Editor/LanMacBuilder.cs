using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class LanMacBuilder
    {
        [MenuItem("BackroomsPvP/Build Apple Silicon LAN Test")]
        public static void BuildAppleSilicon() => WithAppleSilicon(BuildArena);

        internal static void WithAppleSilicon(Action build)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX))
                throw new InvalidOperationException("Install Mac Build Support (Mono) for this Unity Editor first.");

            // Resolve the optional Mac module at build time so Windows-only Editor installs
            // can still compile this project. This is Unity 6.6's public architecture API.
            var settings = Type.GetType(
                "UnityEditor.OSXStandalone.UserBuildSettings, UnityEditor.OSXStandalone.Extensions", true);
            var architecture = settings.GetProperty("architecture", BindingFlags.Public | BindingFlags.Static);
            if (architecture == null)
                throw new InvalidOperationException("The Mac build module has no architecture setting.");

            object previousArchitecture = architecture.GetValue(null);
            var previousBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            try
            {
                architecture.SetValue(null, Enum.Parse(architecture.PropertyType, "ARM64"));
                // Mono supports building for macOS from Windows.
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                Debug.Log("[BPVP] Mac build: architecture=" + architecture.GetValue(null) + ", backend=Mono");
                build();
            }
            finally
            {
                architecture.SetValue(null, previousArchitecture);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, previousBackend);
            }
        }

        private static void BuildArena()
        {
            LanPrototypeBuilder.ValidateSavedTest();
            string[] args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "-lanBuildOutput");
            string output = outputIndex >= 0 && outputIndex + 1 < args.Length ? args[outputIndex + 1]
                : Path.GetFullPath("Builds/LanPrototypeMac/BackroomsPvP.app");
            if (!output.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The Mac build output must end in .app.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { LanPrototypeBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Apple Silicon LAN build failed: " + report.summary.result);
            Debug.Log("[BPVP] MAC BUILD SUCCEEDED: " + output);
        }
    }
}
