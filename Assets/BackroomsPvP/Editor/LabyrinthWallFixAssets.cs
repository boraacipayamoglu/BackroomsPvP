using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Floor 1 wall correction (WALL-FIX-v66). Every wall is 0.42 m thick, runs straight on a half-metre line,
    // meets its neighbours at square corners and leaves no slot narrower than 1.2 m. The list was derived once
    // from the saved collision and is now the explicit source for the labyrinth partitions.
    public static class LabyrinthWallFixAssets
    {
        internal const float Thickness = 0.42f;
        private const string GroupName = "Continuous labyrinth partitions";
        private const float Height = 3f;

        private static readonly (string name, float x0, float z0, float x1, float z1)[] FloorOneWalls =
        {
            ("Wing boundary", -17.71f, -5.21f, -17.29f, 4.71f),
            ("Wing boundary", -17.71f, -5.21f, 15.21f, -4.79f),
            ("Wing boundary", -17.71f, 4.29f, -9.29f, 4.71f),
            ("Wing boundary", -9.71f, 4.29f, -9.29f, 5.71f),
            ("Wing boundary", 14.79f, 4.79f, 15.21f, 7.71f),
            ("Wing boundary", -15.21f, 5.29f, -14.79f, 7.71f),
            ("Wing boundary", -15.21f, 5.29f, -9.29f, 5.71f),
            ("Wing boundary", -1.71f, 5.29f, -1.29f, 18.71f),
            ("Wing boundary", -1.71f, 5.29f, 1.71f, 5.71f),
            ("Wing boundary", 1.29f, 5.29f, 1.71f, 18.71f),
            ("Wing boundary", -22.71f, 7.29f, -22.29f, 13.71f),
            ("Wing boundary", -22.71f, 7.29f, -14.79f, 7.71f),
            ("Wing boundary", 14.79f, 7.29f, 21.71f, 7.71f),
            ("Wing boundary", 21.29f, 7.29f, 21.71f, 18.71f),
            ("Wing boundary", -5.71f, 8.29f, -5.29f, 18.71f),
            ("Wing boundary", -5.71f, 8.29f, -4.29f, 8.71f),
            ("Wing boundary", -4.71f, 8.29f, -4.29f, 18.71f),
            ("Wing boundary", -19.21f, 9.79f, -18.79f, 14.21f),
            ("Wing boundary", -19.21f, 9.79f, -8.79f, 10.21f),
            ("Wing boundary", -9.21f, 9.79f, -8.79f, 18.71f),
            ("Wing boundary", 12.79f, 9.79f, 13.21f, 15.71f),
            ("Wing boundary", 12.79f, 9.79f, 17.21f, 10.21f),
            ("Wing boundary", 16.79f, 9.79f, 17.21f, 15.71f),
            ("Wing boundary", 3.79f, 12.29f, 4.21f, 18.71f),
            ("Wing boundary", 3.79f, 12.29f, 10.71f, 12.71f),
            ("Wing boundary", 10.29f, 12.29f, 10.71f, 18.71f),
            ("Wing boundary", -30.21f, 13.29f, -29.79f, 15.21f),
            ("Wing boundary", -30.21f, 13.29f, -22.29f, 13.71f),
            ("Wing boundary", -19.21f, 13.79f, -17.79f, 14.21f),
            ("Wing boundary", -18.21f, 13.79f, -17.79f, 22.21f),
            ("Wing boundary", -42.71f, 14.79f, -42.29f, 17.21f),
            ("Wing boundary", -42.71f, 14.79f, -29.79f, 15.21f),
            ("Wing boundary", 12.79f, 15.29f, 17.21f, 15.71f),
            ("Wing boundary", 36.29f, 15.29f, 36.71f, 18.71f),
            ("Wing boundary", 36.29f, 15.29f, 44.71f, 15.71f),
            ("Wing boundary", 44.29f, 15.29f, 44.71f, 44.21f),
            ("Wing boundary", -45.21f, 16.79f, -44.79f, 24.71f),
            ("Wing boundary", -45.21f, 16.79f, -42.29f, 17.21f),
            ("Wing boundary", -15.21f, 18.29f, -14.79f, 22.21f),
            ("Wing boundary", -15.21f, 18.29f, -8.79f, 18.71f),
            ("Wing boundary", -5.71f, 18.29f, -4.29f, 18.71f),
            ("Wing boundary", -1.71f, 18.29f, 1.71f, 18.71f),
            ("Wing boundary", 3.79f, 18.29f, 10.71f, 18.71f),
            ("Wing boundary", 21.29f, 18.29f, 36.71f, 18.71f),
            ("Wing boundary", -38.71f, 19.29f, -38.29f, 22.21f),
            ("Wing boundary", -38.71f, 19.29f, -21.29f, 19.71f),
            ("Wing boundary", -21.71f, 19.29f, -21.29f, 22.21f),
            ("Wing boundary", -12.21f, 21.29f, -11.79f, 27.21f),
            ("Wing boundary", -12.21f, 21.29f, -8.79f, 21.71f),
            ("Wing boundary", -9.21f, 21.29f, -8.79f, 27.21f),
            ("Wing boundary", -5.71f, 21.29f, -5.29f, 32.21f),
            ("Wing boundary", -5.71f, 21.29f, -3.29f, 21.71f),
            ("Wing boundary", -3.71f, 21.29f, -3.29f, 24.71f),
            ("Wing boundary", 16.29f, 21.29f, 16.71f, 24.71f),
            ("Wing boundary", 16.29f, 21.29f, 38.71f, 21.71f),
            ("Wing boundary", 38.29f, 21.29f, 38.71f, 28.21f),
            ("Wing boundary", -38.71f, 21.79f, -21.29f, 22.21f),
            ("Wing boundary", -18.21f, 21.79f, -14.79f, 22.21f),
            ("Wing boundary", -45.21f, 24.29f, -15.29f, 24.71f),
            ("Wing boundary", -15.71f, 24.29f, -15.29f, 28.71f),
            ("Wing boundary", -3.71f, 24.29f, 2.21f, 24.71f),
            ("Wing boundary", 1.79f, 24.29f, 2.21f, 28.71f),
            ("Wing boundary", 3.79f, 24.29f, 4.21f, 28.71f),
            ("Wing boundary", 3.79f, 24.29f, 16.71f, 24.71f),
            ("Wing boundary", -12.21f, 26.79f, -8.79f, 27.21f),
            ("Wing boundary", 38.29f, 27.79f, 41.21f, 28.21f),
            ("Wing boundary", 40.79f, 27.79f, 41.21f, 41.71f),
            ("Wing boundary", -23.71f, 28.29f, -23.29f, 35.21f),
            ("Wing boundary", -23.71f, 28.29f, -15.29f, 28.71f),
            ("Wing boundary", -1.71f, 28.29f, -1.29f, 38.21f),
            ("Wing boundary", -1.71f, 28.29f, 2.21f, 28.71f),
            ("Wing boundary", 3.79f, 28.29f, 4.71f, 28.71f),
            ("Wing boundary", 4.29f, 28.29f, 4.71f, 31.71f),
            ("Wing boundary", 3.79f, 31.29f, 4.21f, 44.21f),
            ("Wing boundary", 3.79f, 31.29f, 4.71f, 31.71f),
            ("Wing boundary", -37.21f, 31.79f, -36.79f, 54.21f),
            ("Wing boundary", -37.21f, 31.79f, -32.79f, 32.21f),
            ("Wing boundary", -33.21f, 31.79f, -32.79f, 35.21f),
            ("Wing boundary", -20.21f, 31.79f, -19.79f, 38.71f),
            ("Wing boundary", -20.21f, 31.79f, -5.29f, 32.21f),
            ("Wing boundary", 18.79f, 34.29f, 19.21f, 50.21f),
            ("Wing boundary", 18.79f, 34.29f, 39.71f, 34.71f),
            ("Wing boundary", 39.29f, 34.29f, 39.71f, 41.71f),
            ("Wing boundary", -24.21f, 34.79f, -23.29f, 35.21f),
            ("Wing boundary", 20.79f, 36.79f, 21.21f, 47.71f),
            ("Wing boundary", 20.79f, 36.79f, 36.71f, 37.21f),
            ("Wing boundary", 36.29f, 36.79f, 36.71f, 55.21f),
            ("Wing boundary", -15.21f, 37.79f, -14.79f, 41.71f),
            ("Wing boundary", -15.21f, 37.79f, -1.29f, 38.21f),
            ("Wing boundary", -22.71f, 38.29f, -22.29f, 48.71f),
            ("Wing boundary", -22.71f, 38.29f, -19.79f, 38.71f),
            ("Wing boundary", -28.71f, 41.29f, -28.29f, 45.21f),
            ("Wing boundary", -28.71f, 41.29f, -25.29f, 41.71f),
            ("Wing boundary", -25.71f, 41.29f, -25.29f, 48.71f),
            ("Wing boundary", -15.21f, 41.29f, -5.79f, 41.71f),
            ("Wing boundary", -6.21f, 41.29f, -5.79f, 50.21f),
            ("Wing boundary", 39.29f, 41.29f, 41.21f, 41.71f),
            ("Wing boundary", 3.79f, 43.79f, 8.21f, 44.21f),
            ("Wing boundary", 7.79f, 43.79f, 8.21f, 50.21f),
            ("Wing boundary", 43.29f, 43.79f, 43.71f, 58.71f),
            ("Wing boundary", 43.29f, 43.79f, 44.71f, 44.21f),
            ("Wing boundary", -33.71f, 44.79f, -33.29f, 48.71f),
            ("Wing boundary", -0.71f, 45.29f, -0.29f, 50.21f),
            ("Wing boundary", -0.71f, 45.29f, 1.21f, 45.71f),
            ("Wing boundary", 0.79f, 45.29f, 1.21f, 51.71f),
            ("Wing boundary", 4.29f, 46.29f, 4.71f, 54.21f),
            ("Wing boundary", 4.29f, 46.29f, 5.71f, 46.71f),
            ("Wing boundary", 5.29f, 46.29f, 5.71f, 53.71f),
            ("Wing boundary", 20.79f, 47.29f, 27.71f, 47.71f),
            ("Wing boundary", 27.29f, 47.29f, 27.71f, 55.21f),
            ("Wing boundary", -33.71f, 48.29f, -25.29f, 48.71f),
            ("Wing boundary", -22.71f, 48.29f, -18.29f, 48.71f),
            ("Wing boundary", -18.71f, 48.29f, -18.29f, 51.21f),
            ("Wing boundary", -6.21f, 49.79f, -0.29f, 50.21f),
            ("Wing boundary", 7.79f, 49.79f, 19.21f, 50.21f),
            ("Wing boundary", -18.71f, 50.79f, -8.79f, 51.21f),
            ("Wing boundary", -9.21f, 50.79f, -8.79f, 59.71f),
            ("Wing boundary", -1.71f, 51.29f, -1.29f, 63.71f),
            ("Wing boundary", -1.71f, 51.29f, 1.21f, 51.71f),
            ("Wing boundary", 5.29f, 53.29f, 18.71f, 53.71f),
            ("Wing boundary", 18.29f, 53.29f, 18.71f, 57.71f),
            ("Wing boundary", -41.21f, 53.79f, -40.79f, 66.71f),
            ("Wing boundary", -41.21f, 53.79f, -36.79f, 54.21f),
            ("Wing boundary", 2.29f, 53.79f, 2.71f, 66.21f),
            ("Wing boundary", 2.29f, 53.79f, 4.71f, 54.21f),
            ("Wing boundary", 27.29f, 54.79f, 28.21f, 55.21f),
            ("Wing boundary", 31.79f, 54.79f, 36.71f, 55.21f),
            ("Wing boundary", 15.29f, 57.29f, 15.71f, 61.71f),
            ("Wing boundary", 15.29f, 57.29f, 18.71f, 57.71f),
            ("Wing boundary", 39.29f, 58.29f, 39.71f, 60.71f),
            ("Wing boundary", 39.29f, 58.29f, 43.71f, 58.71f),
            ("Wing boundary", -28.21f, 58.79f, -27.79f, 66.21f),
            ("Wing boundary", -28.21f, 58.79f, -19.79f, 59.21f),
            ("Wing boundary", -20.21f, 58.79f, -19.79f, 61.71f),
            ("Wing boundary", -17.21f, 59.29f, -16.79f, 61.71f),
            ("Wing boundary", -17.21f, 59.29f, -8.79f, 59.71f),
            ("Wing boundary", 34.29f, 60.29f, 34.71f, 69.71f),
            ("Wing boundary", 34.29f, 60.29f, 39.71f, 60.71f),
            ("Wing boundary", -34.71f, 61.29f, -34.29f, 65.71f),
            ("Wing boundary", -34.71f, 61.29f, -31.29f, 61.71f),
            ("Wing boundary", -31.71f, 61.29f, -31.29f, 65.71f),
            ("Wing boundary", -20.21f, 61.29f, -16.79f, 61.71f),
            ("Wing boundary", 15.29f, 61.29f, 28.71f, 61.71f),
            ("Wing boundary", 28.29f, 61.29f, 28.71f, 63.21f),
            ("Wing boundary", 22.29f, 62.79f, 22.71f, 69.71f),
            ("Wing boundary", 22.29f, 62.79f, 28.71f, 63.21f),
            ("Wing boundary", -8.21f, 63.29f, -7.79f, 74.21f),
            ("Wing boundary", -8.21f, 63.29f, -1.29f, 63.71f),
            ("Wing boundary", -34.71f, 65.29f, -31.29f, 65.71f),
            ("Wing boundary", -28.21f, 65.79f, -23.29f, 66.21f),
            ("Wing boundary", -23.71f, 65.79f, -23.29f, 71.71f),
            ("Wing boundary", -4.71f, 65.79f, -4.29f, 73.71f),
            ("Wing boundary", -4.71f, 65.79f, 2.71f, 66.21f),
            ("Wing boundary", -41.71f, 66.29f, -41.29f, 80.21f),
            ("Wing boundary", -41.71f, 66.29f, -40.79f, 66.71f),
            ("Wing boundary", -21.71f, 68.29f, -21.29f, 71.71f),
            ("Wing boundary", -21.71f, 68.29f, -18.79f, 68.71f),
            ("Wing boundary", -19.21f, 68.29f, -18.79f, 74.21f),
            ("Wing boundary", -1.71f, 68.29f, -1.29f, 73.71f),
            ("Wing boundary", -1.71f, 68.29f, 1.71f, 68.71f),
            ("Wing boundary", 1.29f, 68.29f, 1.71f, 77.21f),
            ("Wing boundary", -35.21f, 68.79f, -34.79f, 74.71f),
            ("Wing boundary", -35.21f, 68.79f, -26.79f, 69.21f),
            ("Wing boundary", -27.21f, 68.79f, -26.79f, 74.71f),
            ("Wing boundary", 22.29f, 69.29f, 34.71f, 69.71f),
            ("Wing boundary", -23.71f, 71.29f, -21.29f, 71.71f),
            ("Wing boundary", -4.71f, 73.29f, -1.29f, 73.71f),
            ("Wing boundary", -19.21f, 73.79f, -7.79f, 74.21f),
            ("Wing boundary", -35.21f, 74.29f, -26.79f, 74.71f),
            ("Wing boundary", -36.71f, 76.79f, -36.29f, 80.21f),
            ("Wing boundary", -36.71f, 76.79f, -25.79f, 77.21f),
            ("Wing boundary", -26.21f, 76.79f, -25.79f, 85.21f),
            ("Wing boundary", -12.71f, 76.79f, -12.29f, 78.71f),
            ("Wing boundary", -12.71f, 76.79f, -8.29f, 77.21f),
            ("Wing boundary", -8.71f, 76.79f, -8.29f, 85.21f),
            ("Wing boundary", 1.29f, 76.79f, 4.71f, 77.21f),
            ("Wing boundary", 4.29f, 76.79f, 4.71f, 85.21f),
            ("Wing boundary", -4.71f, 77.29f, -4.29f, 80.71f),
            ("Wing boundary", -4.71f, 77.29f, -1.29f, 77.71f),
            ("Wing boundary", -1.71f, 77.29f, -1.29f, 80.71f),
            ("Wing boundary", -18.71f, 78.29f, -18.29f, 82.71f),
            ("Wing boundary", -18.71f, 78.29f, -12.29f, 78.71f),
            ("Wing boundary", -41.71f, 79.79f, -36.29f, 80.21f),
            ("Wing boundary", -4.71f, 80.29f, -1.29f, 80.71f),
            ("Wing boundary", -21.21f, 82.29f, -20.79f, 85.21f),
            ("Wing boundary", -21.21f, 82.29f, -18.29f, 82.71f),
            ("Wing boundary", -26.21f, 84.79f, -20.79f, 85.21f),
            ("Wing boundary", -8.71f, 84.79f, -1.79f, 85.21f),
            ("Wing boundary", 1.79f, 84.79f, 4.71f, 85.21f),
            ("Code backing", 27.79f, 54.79f, 32.21f, 55.21f),
            ("Console and static map backing", -35.21f, 34.79f, -32.79f, 35.21f),
            ("Console and static map backing", -33.21f, 34.79f, -23.79f, 35.21f),
            ("Console side baffle", -35.21f, 34.79f, -34.79f, 41.21f),
            ("Fuse backing", 0.79f, 34.79f, 4.21f, 35.21f),
            ("Holding north baffle", -34.71f, 54.79f, -31.79f, 55.21f),
            ("Holding north baffle", -28.21f, 54.79f, -25.29f, 55.21f),
            ("Holding south baffle", -34.71f, 44.79f, -33.29f, 45.21f),
            ("Holding south baffle", -33.71f, 44.79f, -28.29f, 45.21f),
            ("Maze partition", -20.21f, 9.79f, -18.79f, 10.21f),
            ("Maze partition", -9.21f, 9.79f, -7.79f, 10.21f),
            ("Maze partition", 3.79f, 9.79f, 13.21f, 10.21f),
            ("Maze partition", 16.79f, 9.79f, 18.21f, 10.21f),
            ("Maze partition", -36.21f, 14.79f, -35.79f, 17.21f),
            ("Maze partition", -28.21f, 15.79f, -19.79f, 16.21f),
            ("Maze partition", -19.21f, 21.79f, -17.79f, 22.21f),
            ("Maze partition", -15.21f, 21.79f, -11.79f, 22.21f),
            ("Maze partition", -1.21f, 21.79f, 14.21f, 22.21f),
            ("Maze partition", 1.79f, 27.79f, 4.21f, 28.21f),
            ("Maze partition", 40.79f, 27.79f, 42.21f, 28.21f),
            ("Maze partition", -21.21f, 31.79f, -19.79f, 32.21f),
            ("Maze partition", 1.79f, 31.79f, 4.21f, 32.21f),
            ("Maze partition", 18.79f, 37.79f, 21.21f, 38.21f),
            ("Maze partition", 2.79f, 43.79f, 4.21f, 44.21f),
            ("Maze partition", 41.79f, 43.79f, 43.71f, 44.21f),
            ("Maze partition", 7.79f, 49.79f, 8.21f, 51.21f),
            ("Maze partition", 18.79f, 49.79f, 25.21f, 50.21f),
            ("Maze partition", -16.21f, 50.79f, -15.79f, 54.21f),
            ("Maze partition", -37.21f, 53.79f, -34.79f, 54.21f),
            ("Maze partition", -24.21f, 53.79f, -12.6f, 54.21f),
            ("Maze partition", -10.4f, 53.79f, -8.79f, 54.21f),
            ("Maze partition", 0.79f, 53.79f, 2.71f, 54.21f),
            ("Maze partition", 23.79f, 53.79f, 27.71f, 54.21f),
            ("Maze partition", -38.21f, 55.79f, -37.79f, 66.21f),
            ("Maze partition", 23.79f, 55.79f, 24.21f, 61.71f),
            ("Maze partition", -20.21f, 57.79f, -19.79f, 59.21f),
            ("Maze partition", -41.21f, 65.79f, -35.79f, 66.21f),
            ("Maze partition", -29.21f, 65.79f, -27.79f, 66.21f),
            ("Maze partition", -6.21f, 65.79f, -4.29f, 66.21f),
            ("Maze partition", 22.29f, 65.79f, 24.9f, 66.21f),
            ("Maze partition", 27.1f, 65.79f, 32.21f, 66.21f),
            ("Maze partition", -41.71f, 73.79f, -39.1f, 74.21f),
            ("Maze partition", -36.9f, 73.79f, -34.79f, 74.21f),
            ("Maze partition", -20.21f, 73.79f, -18.79f, 74.21f),
            ("Maze partition", -8.21f, 73.79f, -6.79f, 74.21f),
            ("Switch backing", -25.21f, 74.79f, -20.79f, 75.21f),
            ("Symbol backing", -32.21f, 54.79f, -27.79f, 55.21f),
            ("Translator backing", -2.21f, 84.79f, 2.21f, 85.21f),
        };

        private static bool IsFixed(string name) =>
            name.StartsWith("Shifting junction ", StringComparison.Ordinal) || name == "Central sightline baffle";

        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before correcting the walls.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            var facility = rooms.Level.Facility;
            var group = facility.transform.Find(GroupName);
            if (!facility.IsLabyrinth || group == null) throw new InvalidOperationException("Prepare the labyrinth before correcting its walls.");
            Physics.SyncTransforms();
            int replaced = Matches(group) ? 0 : ReplaceWalls(run, facility, group);
            // Its old ribbon is gone; the nearest Sector C wall that faces walkable floor now carries the sign.
            RelocateSign(facility.transform.Find(LevelPresentationAssets.RootName), "SECTOR C", 35f, 36.79f);
            Physics.SyncTransforms();

            LabyrinthWallSurfaces.Bake(group, LabyrinthWallSurfaces.Walls(group), "Labyrinth Wall Surfaces");
            TrimFloorTwoScreen(rooms);
            LabyrinthLevelAssets.AuthorWalks(rooms, run);
            Physics.SyncTransforms();
            LabyrinthLevelAssets.RefreshMap(run, facility.SecurityMap);
            HandheldMapAssets.Regenerate(run);
            EditorUtility.SetDirty(facility);
            EditorUtility.SetDirty(rooms.Level);
            EditorUtility.SetDirty(rooms.CctvCameras);
            EditorUtility.SetDirty(run);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BPVP-WALL-FIX] Replaced {replaced} wall pieces with {FloorOneWalls.Length} straight {Thickness:F2} m walls.");

            CheckWiring();
            LabyrinthFitAssets.CheckWiring();
            IndustrialLabyrinthAssets.CheckWiring();
            SecurityAccessAssets.CheckWiring();
            LevelPresentationChecks.Run();
            CctvCameraAssets.CheckWiring();
            PvpEntryChecks.Run();
            SecurityMapChecks.Run();
            HandheldMapAssets.CheckWiring();
            LevelBlockoutChecks.Run();
        }

        private static int ReplaceWalls(RoomTestRun run, FacilityLevelLayout facility, Transform group)
        {
            var old = OldWalls(group);
            var fixedWalls = group.Cast<Transform>().Where(t => IsFixed(t.name)).Select(t => t.GetComponent<BoxCollider>()).ToArray();
            if (fixedWalls.Length != 3) throw new InvalidOperationException("Expected the shifting junction jambs and the central baffle.");
            var template = old.First(c => c.name == "Wing boundary").gameObject;
            var materials = new Dictionary<string, Material>();
            foreach (var wall in old)
                if (!materials.ContainsKey(wall.name)) materials[wall.name] = wall.GetComponent<MeshRenderer>().sharedMaterial;

            // Record what each mounted item leans on before the old walls go away.
            var mounts = Mounts(run, facility);
            var oldBounds = old.Select(c => c.bounds).Concat(fixedWalls.Select(c => c.bounds)).ToArray();
            foreach (var mount in mounts) mount.Contact = Contact(mount.Bounds, oldBounds, mount.Tolerance);

            foreach (var w in FloorOneWalls)
            {
                var go = Object.Instantiate(template, group);
                go.name = w.name;
                var t = go.transform;
                var size = new Vector3(w.x1 - w.x0, Height, w.z1 - w.z0);
                t.rotation = Quaternion.identity;
                t.position = new Vector3((w.x0 + w.x1) / 2, Height / 2, (w.z0 + w.z1) / 2);
                var parentScale = group.lossyScale;
                t.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, size.z / parentScale.z);
                var box = go.GetComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = Vector3.one;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = materials.TryGetValue(w.name, out var material) ? material : materials["Wing boundary"];
                renderer.enabled = false;
            }
            foreach (var wall in old) Object.DestroyImmediate(wall.gameObject);

            // The fixed jambs and the central baffle keep their centrelines and take the common thickness.
            foreach (var wall in fixedWalls)
            {
                var t = wall.transform;
                var scale = t.localScale;
                if (scale.x < scale.z) scale.x = Thickness / group.lossyScale.x; else scale.z = Thickness / group.lossyScale.z;
                t.localScale = scale;
            }
            Physics.SyncTransforms();

            var newBounds = LabyrinthWallSurfaces.Walls(group).Select(c => c.bounds).ToArray();
            foreach (var mount in mounts) Reseat(mount, newBounds);
            ClearStrips(group, newBounds);
            return old.Length;
        }

        private static BoxCollider[] OldWalls(Transform group) => group.Cast<Transform>()
            .Select(t => t.GetComponent<BoxCollider>())
            .Where(c => c != null && c.enabled && !c.isTrigger && c.GetComponent<MeshRenderer>() != null &&
                c.bounds.min.y < 0.5f && c.bounds.max.y > 1.45f && !IsFixed(c.name))
            .ToArray();

        private static bool Matches(Transform group)
        {
            var walls = OldWalls(group);
            if (walls.Length != FloorOneWalls.Length) return false;
            return FloorOneWalls.All(w => walls.Any(c => c.name == w.name &&
                Mathf.Abs(c.bounds.min.x - w.x0) < 0.002f && Mathf.Abs(c.bounds.min.z - w.z0) < 0.002f &&
                Mathf.Abs(c.bounds.max.x - w.x1) < 0.002f && Mathf.Abs(c.bounds.max.z - w.z1) < 0.002f));
        }

        // ---- Mounted items: boards, signs, camera mounts, landmarks and device anchors follow their wall face.
        private sealed class Mount
        {
            public string Name;
            public Transform[] Items;
            public Bounds Bounds;
            public float Tolerance;
            public (int axis, int side, float face)? Contact;
        }

        private static List<Mount> Mounts(RoomTestRun run, FacilityLevelLayout facility)
        {
            var list = new List<Mount>();
            void Add(string name, float tolerance, params Transform[] items)
            {
                items = items.Where(i => i != null).ToArray();
                if (items.Length == 0) return;
                var renderers = items.SelectMany(i => i.GetComponentsInChildren<Renderer>(true)).ToArray();
                Bounds bounds;
                if (renderers.Length == 0) bounds = new Bounds(items[0].position, Vector3.zero);
                else
                {
                    bounds = renderers[0].bounds;
                    foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                }
                list.Add(new Mount { Name = name, Items = items, Bounds = bounds, Tolerance = renderers.Length == 0 ? 0.25f : 0.06f });
            }
            var cameras = run.Session.Rooms.CctvCameras;
            var signs = facility.transform.Find(LevelPresentationAssets.RootName);
            foreach (Transform item in signs.Cast<Transform>().ToArray())
            {
                if (item.name.StartsWith("SECTOR ", StringComparison.Ordinal) && item.name.EndsWith(" plate", StringComparison.Ordinal))
                    Add(item.name, 0.06f, item, signs.Find(item.name.Substring(0, item.name.Length - " plate".Length)));
                else if (item.name.StartsWith("Camera ", StringComparison.Ordinal) && item.name.EndsWith(" mount", StringComparison.Ordinal))
                {
                    int index = int.Parse(item.name.Substring(7, 2)) - 1;
                    var holder = new List<Transform> { item };
                    // The mount has no renderer of its own; its children start at the wall plate.
                    Add(item.name, 0.06f, holder.Concat(new[] { cameras.Feeds[index].Pose, cameras.Feeds[index].Signal }).ToArray());
                    list[list.Count - 1].Bounds = MountBounds(item);
                }
            }
            var landmarks = facility.transform.Find("Industrial landmarks");
            if (landmarks != null) foreach (Transform item in landmarks) Add(item.name, 0.06f, item);
            Add("Static map", 0.06f, facility.SecurityMap.transform);
            Add("Code terminal", 0.06f, run.Terminal.transform);
            Add("Room 1 panel", 0.06f, run.Panel.transform);
            foreach (Transform clue in run.PrivateClues.Cast<Transform>().ToArray())
                if (!clue.name.EndsWith(" text", StringComparison.Ordinal))
                    Add(clue.name, 0.06f, clue, run.PrivateClues.Find(clue.name + " text"));
            Add("Defense switch", 0.25f, run.Devices.DefenseSwitch);
            Add("Defense fuse", 0.25f, run.Devices.DefenseFuse);
            Add("CCTV screen", 0.25f, run.Devices.CctvPose);
            return list;
        }

        private static Bounds MountBounds(Transform mount)
        {
            // A camera mount's origin sits on the wall face; only its own pose matters for contact.
            return new Bounds(mount.position, Vector3.zero);
        }

        private static (int axis, int side, float face)? Contact(Bounds item, Bounds[] walls, float tolerance)
        {
            (int axis, int side, float face)? best = null;
            float bestGap = float.PositiveInfinity;
            foreach (var wall in walls)
            {
                if (wall.max.y < item.min.y || wall.min.y > item.max.y) continue;
                for (int axis = 0; axis <= 2; axis += 2)
                {
                    int other = 2 - axis;
                    if (Mathf.Min(wall.max[other], item.max[other]) - Mathf.Max(wall.min[other], item.min[other]) < -0.001f) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float face = side > 0 ? wall.max[axis] : wall.min[axis];
                        float back = side > 0 ? item.min[axis] : item.max[axis];
                        float gap = side * (back - face);
                        if (gap < -0.1f || gap > tolerance || Mathf.Abs(gap) >= bestGap) continue;
                        if (side * (item.center[axis] - wall.center[axis]) <= 0) continue;
                        bestGap = Mathf.Abs(gap);
                        best = (axis, side, face);
                    }
                }
            }
            return best;
        }

        private static void Reseat(Mount mount, Bounds[] walls)
        {
            if (mount.Contact == null) return;
            var (axis, side, face) = mount.Contact.Value;
            int other = 2 - axis;
            float bestFace = float.NaN, bestMove = float.PositiveInfinity;
            foreach (var wall in walls)
            {
                if (wall.max.y < mount.Bounds.min.y || wall.min.y > mount.Bounds.max.y) continue;
                if (mount.Bounds.center[other] < wall.min[other] - 0.05f || mount.Bounds.center[other] > wall.max[other] + 0.05f) continue;
                float candidate = side > 0 ? wall.max[axis] : wall.min[axis];
                if (side * (candidate - wall.center[axis]) <= 0) continue;
                float move = Mathf.Abs(candidate - face);
                if (move > 1.2f || move >= bestMove) continue;
                bestMove = move;
                bestFace = candidate;
            }
            if (float.IsNaN(bestFace))
            {
                Debug.LogWarning("[BPVP-WALL-FIX] No wall face near " + mount.Name + "; it keeps its place.");
                return;
            }
            var shift = Vector3.zero;
            shift[axis] = bestFace - face;
            if (shift.sqrMagnitude < 1e-8f) return;
            foreach (var item in mount.Items) item.position += shift;
            Debug.Log($"[BPVP-WALL-FIX] Reseated {mount.Name} by {shift[axis]:+0.000;-0.000} m on {(axis == 0 ? "x" : "z")}.");
        }

        // Floor 2: the fan approach screen ran 1.5 cm through the east corridor wall it joins. End it flush with that wall.
        private static Transform FloorTwoScreen(RoomLayout rooms, out BoxCollider joined)
        {
            var group = rooms.FloorTwoLayout.transform.Find("Corridor walls");
            var screen = group.Find("Fan approach screen");
            var end = screen.GetComponent<BoxCollider>().bounds;
            joined = group.Cast<Transform>().Select(t => t.GetComponent<BoxCollider>())
                .Where(c => c != null && c.name == "Corridor partition" && c.bounds.size.z > c.bounds.size.x &&
                    c.bounds.min.x < end.max.x && c.bounds.max.x > end.max.x - 0.5f &&
                    c.bounds.min.z <= end.min.z && c.bounds.max.z >= end.max.z)
                .OrderBy(c => Mathf.Abs(c.bounds.center.x - end.max.x)).FirstOrDefault();
            return screen;
        }

        private static void TrimFloorTwoScreen(RoomLayout rooms)
        {
            var floor = rooms.FloorTwoLayout;
            floor.Preview(true);
            Physics.SyncTransforms();
            try
            {
                var screen = FloorTwoScreen(rooms, out var joined);
                if (joined == null) throw new InvalidOperationException("Floor 2 fan approach screen has no joining wall.");
                var b = screen.GetComponent<BoxCollider>().bounds;
                float face = joined.bounds.max.x;
                if (b.max.x > face + 0.0005f)
                {
                    float width = face - b.min.x;
                    var scale = screen.localScale;
                    scale.x *= width / b.size.x;
                    screen.localScale = scale;
                    screen.position += Vector3.right * ((b.min.x + face) / 2 - b.center.x);
                    Physics.SyncTransforms();
                    Debug.Log($"[BPVP-WALL-FIX] Trimmed the Floor 2 fan approach screen by {b.max.x - face:F3} m to the wall face.");
                }
                var floorGroup = floor.transform.Find("Corridor walls");
                LabyrinthWallSurfaces.Bake(floorGroup, LabyrinthWallSurfaces.Walls(floorGroup), "Ventilation Wall Surfaces");
            }
            finally { floor.Preview(false); Physics.SyncTransforms(); }
        }

        private static void RelocateSign(Transform root, string name, float x, float wallFace)
        {
            var plate = root.Find(name + " plate");
            var text = root.Find(name);
            var position = plate.position;
            position.x = x;
            // The plate faces south: its back sits on the wall's south face.
            position.z = wallFace - plate.lossyScale.z / 2;
            var shift = position - plate.position;
            plate.position = position;
            text.position += shift;
            Debug.Log($"[BPVP-WALL-FIX] Moved {name} sign to x={x:F2} on the wall face at z={wallFace:F2}.");
        }

        private static void ClearStrips(Transform group, Bounds[] walls)
        {
            foreach (Transform strip in group.Cast<Transform>().ToArray())
            {
                if (!strip.name.StartsWith("Fluorescent strip ", StringComparison.Ordinal)) continue;
                var light = group.Find("Ceiling light " + strip.name.Substring("Fluorescent strip ".Length));
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    var b = strip.GetComponent<Renderer>().bounds;
                    var hit = walls.Where(w => Overlap(b, w, 0.015f)).Cast<Bounds?>().FirstOrDefault();
                    if (hit == null) break;
                    var w = hit.Value;
                    int axis = w.size.x < w.size.z ? 0 : 2;
                    var shift = Vector3.zero;
                    shift[axis] = b.center[axis] >= w.center[axis] ? w.max[axis] + 0.04f - b.min[axis] : w.min[axis] - 0.04f - b.max[axis];
                    strip.position += shift;
                    if (light != null) light.position += shift;
                    Debug.Log($"[BPVP-WALL-FIX] Moved {strip.name} by {shift[axis]:+0.00;-0.00} m off a wall.");
                }
            }
        }

        private static bool Overlap(Bounds a, Bounds b, float tolerance) =>
            Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > tolerance &&
            Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y) > tolerance &&
            Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) > tolerance;

        [MenuItem("BackroomsPvP/Checks/Run Floor 1 Wall Checks")]
        public static void CheckWiring()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Floor 1 walls: " + why); }
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var facility = run.Session.Rooms.Level.Facility;
            var group = facility.transform.Find(GroupName);
            Physics.SyncTransforms();
            Check(Matches(group), "partitions match the corrected wall list");
            var walls = LabyrinthWallSurfaces.Walls(group);
            foreach (var wall in walls)
            {
                var b = wall.bounds;
                Check(Mathf.Abs(Mathf.Min(b.size.x, b.size.z) - Thickness) < 0.002f, "one 0.42 m thickness: " + wall.name + " " + b.center);
                Check(wall.transform.rotation == Quaternion.identity && !wall.GetComponent<MeshRenderer>().enabled, "axis-aligned hidden collider: " + wall.name);
            }
            // No duplicate collision: two parallel walls on one line may only share a corner.
            for (int i = 0; i < walls.Length; i++)
            for (int j = i + 1; j < walls.Length; j++)
            {
                Bounds a = walls[i].bounds, b = walls[j].bounds;
                bool ax = a.size.x > a.size.z, bx = b.size.x > b.size.z;
                if (ax != bx) continue;
                int along = ax ? 0 : 2, across = 2 - along;
                if (Mathf.Abs(a.center[across] - b.center[across]) > 0.01f) continue;
                float shared = Mathf.Min(a.max[along], b.max[along]) - Mathf.Max(a.min[along], b.min[along]);
                Check(shared <= Thickness + 0.002f, "duplicate collision on one line: " + walls[i].name + " / " + walls[j].name + " at " + a.center);
            }
            Check(group.Find(LabyrinthWallSurfaces.SurfaceName) != null, "joined wall surfaces baked");
            var rooms = run.Session.Rooms;
            rooms.FloorTwoLayout.Preview(true);
            Physics.SyncTransforms();
            try
            {
                var screen = FloorTwoScreen(rooms, out var joined);
                Check(joined != null && Mathf.Abs(screen.GetComponent<BoxCollider>().bounds.max.x - joined.bounds.max.x) < 0.001f,
                    "Floor 2 fan approach screen ends flush with its wall");
            }
            finally { rooms.FloorTwoLayout.Preview(false); Physics.SyncTransforms(); }
            // Openings under 1.2 m: every walkable floor point must also be reachable by a 1.2 m wide probe,
            // except within half a metre of a wall end, a door or a device.
            var doors = run.Security.Doors;
            foreach (var door in doors) door.enabled = false;
            try
            {
                Check(NarrowOnlyArea(run) < 1.0f, "no walkable pocket reached only through an opening under 1.2 m");
            }
            finally { foreach (var door in doors) door.enabled = true; Physics.SyncTransforms(); }
            Debug.Log("[BPVP-WALL-FIX-CHECKS] PASS checks=" + checks + "; " + walls.Length + " straight 0.42 m walls, no duplicate collision, no narrow pockets.");
        }

        private static float NarrowOnlyArea(RoomTestRun run)
        {
            const float step = 0.25f, x0 = -45f, z0 = -5f;
            const int size = 361;
            bool Clear(int x, int z, float radius)
            {
                var feet = new Vector3(x0 + x * step, 0.1f, z0 + z * step);
                return !Physics.CheckCapsule(feet + Vector3.up * (0.1f + radius), feet + Vector3.up * 1.65f, radius,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            bool[,] Flood(float radius, Vector2Int start)
            {
                var seen = new bool[size, size];
                var queue = new Queue<Vector2Int>();
                if (!Clear(start.x, start.y, radius)) return seen;
                seen[start.x, start.y] = true; queue.Enqueue(start);
                var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    foreach (var d in directions)
                    {
                        var n = c + d;
                        if (n.x < 0 || n.y < 0 || n.x >= size || n.y >= size || seen[n.x, n.y] || !Clear(n.x, n.y, radius)) continue;
                        seen[n.x, n.y] = true; queue.Enqueue(n);
                    }
                }
                return seen;
            }
            var origin = new Vector2Int(Mathf.RoundToInt((0 - x0) / step), Mathf.RoundToInt((0 - z0) / step));
            var walk = Flood(0.35f, origin);
            var wide = Flood(0.6f, origin);
            // Areas only a 0.7 m capsule reaches, more than two samples from any 1.2 m probe position.
            var lost = new bool[size, size];
            for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
            {
                if (!walk[x, z]) continue;
                bool near = false;
                for (int dx = -2; dx <= 2 && !near; dx++)
                for (int dz = -2; dz <= 2 && !near; dz++)
                    near = x + dx >= 0 && z + dz >= 0 && x + dx < size && z + dz < size && wide[x + dx, z + dz];
                lost[x, z] = !near;
            }
            float largest = 0;
            var visited = new bool[size, size];
            for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
            {
                if (!lost[x, z] || visited[x, z]) continue;
                int count = 0; var queue = new Queue<Vector2Int>(); queue.Enqueue(new Vector2Int(x, z)); visited[x, z] = true;
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue(); count++;
                    foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                    {
                        var n = c + d;
                        if (n.x < 0 || n.y < 0 || n.x >= size || n.y >= size || visited[n.x, n.y] || !lost[n.x, n.y]) continue;
                        visited[n.x, n.y] = true; queue.Enqueue(n);
                    }
                }
                float area = count * step * step;
                if (area > largest) largest = area;
                if (area >= 1f) Debug.LogWarning($"[BPVP-WALL-FIX] Narrow-only pocket {area:F2} m2 near ({x0 + x * step:F1}, {z0 + z * step:F1}).");
            }
            return largest;
        }
    }
}
