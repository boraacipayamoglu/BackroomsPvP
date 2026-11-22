using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class FloorProgressAssets
    {
        public static void Ensure()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open the saved room scene outside Play before binding floor progress.");
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null || run.Exit == null || run.Terminal == null || run.Exit.Terminal != run.Terminal)
                throw new InvalidOperationException("Repair the existing run/exit/terminal references before binding floor progress.");
            bool hadSlots = run.PuzzleSlots != null;
            FloorPuzzleSlotAssets.Ensure(run);
            if (run.Exit.Run != null)
            {
                if (!run.HasValidPuzzleBindings) throw new InvalidOperationException("Repair authored floor-progress ownership; existing data is preserved.");
                if (!hadSlots) EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                return;
            }
            run.Exit.Run = run;
            if (!run.HasValidPuzzleBindings) throw new InvalidOperationException("Floor-progress binding is invalid.");
            EditorUtility.SetDirty(run.Exit); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-FLOOR-PROGRESS] Bound the current one-puzzle floor to its exit coordinator.");
        }
        public static void Migrate()
        {
            if (!RoomPrototypeBuilder.OpenSceneForMigration()) return;
            FloorProgressChecks.Run();
        }
    }
}
