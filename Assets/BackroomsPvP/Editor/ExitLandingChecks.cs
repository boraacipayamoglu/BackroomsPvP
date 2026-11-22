using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class ExitLandingChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Exit Landing Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { checks++; if (!value) throw new InvalidOperationException("Exit landing: " + name); }
            var root = new GameObject("Temporary exit landing checks");
            try
            {
                var volume = root.AddComponent<ExitLandingVolume>();
                Check(volume.IsValid, "default definition valid");
                foreach (float x in new[] {16.49f,16.5f,17f,19.3f,19.31f})
                foreach (float y in new[] {-0.16f,-0.15f,0.1f,0.5f,0.51f})
                foreach (float z in new[] {-1.51f,-1.5f,0f,1.5f,1.51f})
                    Check(volume.ContainsFeet(new Vector3(x,y,z)) ==
                        (x >= 16.5f && x <= 19.3f && y >= -0.15f && y <= 0.5f && z >= -1.5f && z <= 1.5f), "legacy inclusive boundary");
                foreach (float bad in new[] {float.NaN,float.NegativeInfinity,float.PositiveInfinity})
                    Check(!volume.ContainsFeet(new Vector3(bad,0.1f,0)) && !volume.ContainsFeet(new Vector3(17,bad,0)) &&
                        !volume.ContainsFeet(new Vector3(17,0.1f,bad)), "nonfinite feet rejected");
                root.transform.position = new Vector3(30,0,0);
                Check(volume.ContainsFeet(new Vector3(47,0.1f,0)) && !volume.ContainsFeet(new Vector3(17,0.1f,0)), "translated geometry replaces old location");
                Check(!volume.ContainsFeet(new Vector3(46.49f,0.1f,0)) && !volume.ContainsFeet(new Vector3(49.31f,0.1f,0)), "translated outside");
                root.transform.SetPositionAndRotation(new Vector3(10,0,30), Quaternion.Euler(0,90,0));
                Check(volume.ContainsFeet(new Vector3(10,0.1f,13)) && !volume.ContainsFeet(new Vector3(12,0.1f,13)), "rotated volume");
                Check(!volume.ContainsFeet(new Vector3(17,0.1f,0)), "rotation cannot retain old world landing");
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one * 2;
                Check(volume.ContainsFeet(new Vector3(34,0.1f,0)) && !volume.ContainsFeet(new Vector3(32.9f,0.1f,0)), "scaled volume");
                root.transform.localScale = Vector3.zero;
                Check(!volume.IsValid && !volume.ContainsFeet(Vector3.zero), "degenerate transform fails closed");
                root.transform.localScale = Vector3.one;
                var min = volume.LocalMin; var max = volume.LocalMax;
                volume.LocalMin = max;
                Check(!volume.IsValid && !volume.ContainsFeet(new Vector3(17,0.1f,0)), "zero size fails closed");
                volume.LocalMin = max + Vector3.one;
                Check(!volume.IsValid, "reversed bounds fail closed");
                volume.LocalMin = new Vector3(float.NaN,0,0);
                Check(!volume.IsValid, "nonfinite bounds fail closed");
                volume.LocalMin = min; volume.enabled = false;
                Check(!volume.IsValid, "disabled landing fails closed"); volume.enabled = true;
                root.SetActive(false); Check(!volume.IsValid, "inactive landing fails closed"); root.SetActive(true);
                var door = root.AddComponent<RoomExitDoor>();
                Check(!door.HasValidLanding && !door.ContainsLanding(new Vector3(17,0.1f,0)), "missing reference fails closed");
                door.Landing = volume; Check(door.HasValidLanding && door.ContainsLanding(new Vector3(17,0.1f,0)), "explicit binding");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("[BPVP-EXIT-LANDING-CHECKS] PASS checks=" + checks + "; inclusive defaults, translation/rotation/scale and invalid binding guards.");
        }
    }
}
