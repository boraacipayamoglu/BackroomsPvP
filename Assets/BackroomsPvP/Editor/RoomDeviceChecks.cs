using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class RoomDeviceChecks
    {
        public static void Run()
        {
            int count=0;void Check(bool value,string name){count++;if(!value)throw new InvalidOperationException("World device: "+name);}
            var run=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();var source=run.Devices;
            var root=UnityEngine.Object.Instantiate(source.gameObject);var layout=root.GetComponent<RoomDeviceLayout>();
            var foreign=new GameObject("Foreign device check");
            try
            {
                Check(layout.IsValid,"valid saved layout");
                var pose=layout.CctvPose;layout.CctvPose=null;Check(!layout.IsValid,"missing screen denies view");layout.CctvPose=pose;
                var fuse=layout.DefenseFuse;layout.DefenseFuse=layout.DefenseSwitch;Check(!layout.IsValid,"duplicate defense target denied");layout.DefenseFuse=fuse;
                pose.SetParent(foreign.transform,true);Check(!layout.IsValid,"foreign screen denied");pose.SetParent(root.transform,true);
                var p=layout.CctvUse.position;layout.CctvUse.position+=Vector3.right*20;Check(!layout.IsValid,"unreachable standing point denied");layout.CctvUse.position=p;
                var rotation=pose.rotation;pose.rotation=Quaternion.Euler(90,0,0);Check(!layout.IsValid,"tilted screen denied");pose.rotation=rotation;
                var fuseRotation = fuse.rotation;
                fuse.rotation = Quaternion.Euler(0, 90, 0);
                Check(layout.IsValid, "upright fuse can face a side wall");
                fuse.rotation = Quaternion.Euler(90, 0, 0);
                Check(!layout.IsValid, "tilted fuse denied");
                fuse.rotation = fuseRotation;
                layout.DefenseFuse.localScale=Vector3.zero;Check(!layout.IsValid,"singular target denied");layout.DefenseFuse.localScale=Vector3.one;
                layout.enabled=false;Check(!layout.IsValid,"disabled layout denied");layout.enabled=true;
                root.transform.position+=new Vector3(100,0,-100);Check(layout.IsValid,"whole-layout translation retained");
                Check(source.IsValid,"checks preserve actual authored layout");
                run.Devices=layout;Check(!run.HasDeviceLayout,"foreign valid device set denied by actual owner");
                run.Devices=source;Check(run.HasDeviceLayout,"restored saved owner binding");
            }
            finally { run.Devices=source;UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(foreign); }
            Debug.Log("[BPVP-DEVICE-CHECKS] PASS checks="+count+"; missing/foreign/duplicate, reach, frame and translation.");
        }
    }
}
