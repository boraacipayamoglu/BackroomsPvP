using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceBoundsChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Bounds Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string label) { checks++; if (!value) throw new InvalidOperationException("Voice bounds: " + label); }
            var root = new GameObject("Voice bounds checks"); var foreign = new GameObject("Unbound voice bounds");
            try
            {
                var rooms = root.AddComponent<RoomLayout>();
                var child = new GameObject("Bound footprint"); child.transform.SetParent(root.transform,false);
                var bounds = child.AddComponent<RoomVoiceBounds>(); rooms.VoiceBounds = bounds;
                Check(!rooms.HasValidVoiceBounds && !rooms.TryGetVoiceRoom(Vector3.zero,out int result) && result==0,"empty definition has no fallback");
                bounds.LocalMin = new Vector3(-15,-1,-5); bounds.LocalMax = new Vector3(15,4,5);
                bounds.FirstBoundary = -5; bounds.SecondBoundary = 5;
                Check(rooms.HasValidVoiceBounds,"default valid");
                foreach (float x in new[]{-15.001f,-15,-14.999f,-5.001f,-5,-4.999f,4.999f,5,5.001f,14.999f,15,15.001f})
                    foreach (float y in new[]{-1.001f,-1,0.1f,4,4.001f})
                        foreach (float z in new[]{-5.001f,-5,0,5,5.001f})
                        {
                            var point = new Vector3(x,y,z);
                            Check(rooms.TryGetVoiceRoom(point,out result) && result==RoomLayout.RoomAt(point),"exact template boundary " + point);
                        }
                var random = new System.Random(3917);
                for(int i=0;i<160;i++)
                {
                    var point = new Vector3((float)random.NextDouble()*34-17,(float)random.NextDouble()*7-2,(float)random.NextDouble()*14-7);
                    Check(rooms.TryGetVoiceRoom(point,out result) && result==RoomLayout.RoomAt(point),"default differential " + i);
                }
                child.name = "Renamed authored communication region";
                root.transform.SetPositionAndRotation(new Vector3(40,3,-20),Quaternion.Euler(0,37,0));root.transform.localScale=new Vector3(2,0.5f,1.5f);
                foreach (float x in new[]{-16f,-14f,-6f,-4f,4f,6f,14f,16f})
                {
                    var local = new Vector3(x,0.1f,0);
                    Check(rooms.TryGetVoiceRoom(child.transform.TransformPoint(local),out result) && result==RoomLayout.RoomAt(local),"transformed local classification");
                }
                root.transform.localScale=new Vector3(-2,0.5f,1.5f);
                Check(rooms.TryGetVoiceRoom(child.transform.TransformPoint(new Vector3(10,0,0)),out result) && result==3,"reflected nonsingular frame");
                root.transform.localScale=Vector3.one;root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity})
                    Check(!rooms.TryGetVoiceRoom(new Vector3(invalid,0,0),out result) && result==0,"nonfinite body denied");
                bounds.SecondBoundary=15;Check(!rooms.HasValidVoiceBounds,"split at max rejected");bounds.SecondBoundary=5;
                bounds.FirstBoundary=5;Check(!rooms.HasValidVoiceBounds,"coincident split rejected");bounds.FirstBoundary=-5;
                bounds.LocalMin=new Vector3(-15,4,-5);Check(!rooms.HasValidVoiceBounds,"empty height rejected");bounds.LocalMin=new Vector3(-15,-1,5);
                Check(!rooms.HasValidVoiceBounds,"empty depth rejected");bounds.LocalMin=new Vector3(float.NaN,-1,-5);
                Check(!rooms.HasValidVoiceBounds,"nonfinite definition rejected");bounds.LocalMin=new Vector3(-15,-1,-5);
                bounds.FirstBoundary=float.PositiveInfinity;Check(!rooms.HasValidVoiceBounds,"nonfinite split rejected");bounds.FirstBoundary=-5;
                root.transform.localScale=new Vector3(1,0,1);Check(!rooms.HasValidVoiceBounds,"singular parent rejected");root.transform.localScale=Vector3.one;
                bounds.enabled=false;Check(!rooms.HasValidVoiceBounds,"disabled definition rejected");bounds.enabled=true;
                child.SetActive(false);Check(!rooms.HasValidVoiceBounds,"inactive definition rejected");child.SetActive(true);
                rooms.enabled=false;Check(!rooms.TryGetVoiceRoom(Vector3.zero,out result) && result==0,"disabled owner rejected");rooms.enabled=true;
                child.transform.SetParent(foreign.transform,true);Check(!rooms.HasValidVoiceBounds,"foreign hierarchy rejected");child.transform.SetParent(root.transform,true);
                rooms.VoiceBounds=null;Check(!rooms.TryGetVoiceRoom(Vector3.zero,out result) && result==0,"missing reference denied");rooms.VoiceBounds=bounds;
                Check(rooms.TryGetVoiceRoom(new Vector3(0,0,0),out result) && result==2,"restored reference");

                rooms.Communication = AssetDatabase.LoadAssetAtPath<FloorCommunicationAsset>(FloorCommunicationAssets.AssetPath);
                var defaultRegions = new[]
                {
                    Region(3, 3, 5, 15), Region(1, 1, -15, -5), Region(2, 2, -5, 5)
                };
                bounds.ConfigureRegions(defaultRegions);
                Check(rooms.HasValidVoiceBounds && rooms.HasValidCommunication, "authored regions match the graph in any order");
                foreach (float x in new[] { -15.001f, -15, -5.001f, -5, -4.999f, 4.999f, 5, 5.001f, 15, 15.001f })
                    foreach (float y in new[] { -1.001f, -1, 0.1f, 4, 4.001f })
                        foreach (float z in new[] { -5.001f, -5, 0, 5, 5.001f })
                        {
                            var point = new Vector3(x, y, z);
                            int expected = RoomLayout.RoomAt(point);
                            Check(rooms.TryGetVoiceProfile(point, out int room, out int area) && room == expected &&
                                area == (expected == 0 ? -1 : expected), "authored volumes preserve template profile " + point);
                        }
                var irregular = new[]
                {
                    Region(1, 1, -15, -5, -5, -1), Region(1, 1, -15, -10, -1, 5), Region(1, -1, -10, -5, -1, 5),
                    defaultRegions[2], defaultRegions[0]
                };
                bounds.ConfigureRegions(irregular);
                Check(rooms.TryGetVoiceProfile(new Vector3(-9, 0, -2), out int sector, out int acoustic) && sector == 1 && acoustic == 1,
                    "L-shaped area retains its lower leg");
                Check(rooms.TryGetVoiceProfile(new Vector3(-9, 0, 0), out sector, out acoustic) && sector == 1 && acoustic == -1,
                    "radio-only box keeps its sector");
                Check(rooms.TryGetVoiceProfile(new Vector3(-10, 0, 0), out sector, out acoustic) && sector == 1 && acoustic == 1,
                    "touching areas choose the higher area ID within their sector");
                root.transform.SetPositionAndRotation(new Vector3(40, 3, -20), Quaternion.Euler(0, 37, 0));
                root.transform.localScale = new Vector3(-2, 0.5f, 1.5f);
                Check(rooms.TryGetVoiceProfile(child.transform.TransformPoint(new Vector3(-9, 0, 0)), out sector, out acoustic) &&
                    sector == 1 && acoustic == -1, "transformed and reflected authored volume");
                root.transform.localScale = Vector3.one;
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                irregular[0] = default;
                Check(rooms.HasValidVoiceBounds, "configure owns a copy of the array");
                bounds.ConfigureRegions(new[] { defaultRegions[0], defaultRegions[1], Region(2, 2, -6, 5) });
                Check(!rooms.HasValidVoiceBounds && !rooms.TryGetVoiceProfile(Vector3.zero, out sector, out acoustic) &&
                    sector == 0 && acoustic == -1, "overlapping interiors deny the entire set");
                bounds.ConfigureRegions(new[] { defaultRegions[0], defaultRegions[1], Region(2, 1, -5, 5) });
                Check(rooms.HasValidVoiceBounds && !rooms.HasValidCommunication, "unknown room/area pair denies communication");
                bounds.ConfigureRegions(new[] { defaultRegions[0], defaultRegions[1], Region(2, -1, -5, 5) });
                Check(rooms.HasValidVoiceBounds && !rooms.HasValidCommunication, "missing authored acoustic membership denied");
                bounds.ConfigureRegions(new[] { defaultRegions[0], defaultRegions[1], Region(2, 2, float.NaN, 5) });
                Check(!rooms.HasValidVoiceBounds, "nonfinite volume rejected");
                bounds.ConfigureRegions(Array.Empty<RoomVoiceBounds.Region>());
                Check(!rooms.HasValidVoiceBounds, "empty authored array never falls back to old stripes");
                bounds.ConfigureRegions(defaultRegions);
                Check(rooms.TryGetVoiceProfile(Vector3.zero, out sector, out acoustic) && sector == 2 && acoustic == 2,
                    "valid authored repair rebuilds the geometry and communication checks");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(foreign); }
            Debug.Log("[BPVP-VOICE-BOUNDS-CHECKS] PASS checks=" + checks + "; legacy and authored edges, irregular areas, radio-only coverage and invalid data.");
        }

        private static RoomVoiceBounds.Region Region(int room, int area, float minX, float maxX, float minZ = -5, float maxZ = 5) =>
            new RoomVoiceBounds.Region(room, area, new Vector3(minX, -1, minZ), new Vector3(maxX, 4, maxZ));
    }
}
