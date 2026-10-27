using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoiceBoundsChecks
    {
        [MenuItem("BackroomsPvP/Run Voice Bounds Checks")]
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
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(foreign); }
            Debug.Log("[BPVP-VOICE-BOUNDS-CHECKS] PASS checks=" + checks + "; default edges/differential, transformed frame and invalid ownership.");
        }
    }
}
