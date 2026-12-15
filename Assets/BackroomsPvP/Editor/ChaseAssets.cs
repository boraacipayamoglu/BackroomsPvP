using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    // Saves the chase numbers (decision 097) once and binds them to Room Greybox's RoomTestRun. An existing asset is
    // never overwritten, so numbers that Bora tunes stay as saved.
    public static class ChaseAssets
    {
        public const string AssetPath = "Assets/BackroomsPvP/Settings/ChaseSettings.asset";

        [MenuItem("BackroomsPvP/Level/Bind Chase Settings")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before binding the chase settings.");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            Ensure(); CheckWiring();
        }

        public static void Ensure()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode before binding the chase settings.");
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null) throw new InvalidOperationException("RoomTestRun missing.");
            if (run.Chase != null)
            {
                if (!EditorUtility.IsPersistent(run.Chase) || !run.HasChaseSettings)
                    throw new InvalidOperationException("Repair the bound chase settings. They will not be replaced.");
                return;
            }
            var asset = AssetDatabase.LoadAssetAtPath<ChaseSettings>(AssetPath);
            if (asset == null)
            {
                if (!FloorCommunicationAssets.CanCreateAtPath(AssetPath))
                    throw new InvalidOperationException("The chase settings path is occupied or unreadable. Repair it; it will not be overwritten.");
                asset = ScriptableObject.CreateInstance<ChaseSettings>();
                asset.Tuning = ChaseTuning.Default();
                AssetDatabase.CreateAsset(asset, AssetPath); AssetDatabase.SaveAssets();
            }
            if (!asset.IsValid) throw new InvalidOperationException("Repair the saved chase settings. They will not be overwritten.");
            run.Chase = asset; EditorUtility.SetDirty(run);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-CHASE-ASSET] Bound " + AssetPath + " to RoomTestRun; no geometry changed.");
        }

        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null || !run.HasChaseSettings || !EditorUtility.IsPersistent(run.Chase) ||
                AssetDatabase.GetAssetPath(run.Chase) != AssetPath)
                throw new InvalidOperationException("Expected the saved chase settings at " + AssetPath + " bound to RoomTestRun.");
            var saved = run.Chase; var numbers = saved.Tuning.Copy();
            Ensure();
            if (run.Chase != saved || !saved.Tuning.SameAs(numbers))
                throw new InvalidOperationException("Repeated setup replaced the chase settings or changed their numbers.");
            Debug.Log("[BPVP-CHASE-ASSET] PASS bound saved chase settings; repeated setup changed nothing.");
        }
    }
}
