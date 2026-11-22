using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class DefensePresentationChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Defense Presentation Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Defense view: "+label);}
            var prefab=AssetDatabase.LoadAssetAtPath<DefensePresentation>(DefensePresentationAssets.PrefabPath);
            Check(prefab!=null && prefab.HasBindings,"authored prefab references/zone");
            Check(prefab.GetComponentsInChildren<Unity.Netcode.NetworkObject>(true).Length==0,"view has no independent network object");
            Check(prefab.SwitchTarget.Run==null && prefab.FuseTarget.Run==null,"asset has no scene run reference");
            var view=UnityEngine.Object.Instantiate(prefab);
            try
            {
                var owner=UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
                Check(view.Bind(owner) && view.IsBoundTo(owner),"explicit owner binding");
                Check(view.SwitchTarget.transform.position==new Vector3(-13.7f,1.55f,-4.75f) &&
                    view.FuseTarget.transform.position==new Vector3(3,1.55f,-4.75f),"legacy target centers");
                Check(view.Zone.transform.position==new Vector3(10,0.015f,-2.5f) && view.Zone.transform.localScale==new Vector3(5,0.02f,4),"legacy zone marker");
                foreach(var target in new[]{view.SwitchTarget,view.FuseTarget})
                    Check(target.GetComponent<BoxCollider>().enabled && !target.GetComponent<BoxCollider>().isTrigger &&
                        target.transform.localScale==new Vector3(1.3f,1.1f,0.2f),"solid legacy target");
                Check(!view.Zone.GetComponent<Collider>().enabled,"zone has no collision");
                var state=new DefenseState();
                view.Render(state,false,false,100,0);
                Check(!view.gameObject.activeSelf,"neutral mode hides view/colliders");
                view.Render(state,true,false,100,1);
                Check(view.gameObject.activeSelf && view.SwitchText.text=="SLOW ZONE\nWAITING","lobby label");
                Check(view.FuseText.text=="SLOW ZONE POWER ON\nMonster: hit fuse\nto cut power","intact fuse label");
                Color Painted(Renderer renderer){var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);return block.GetColor("_BaseColor");}
                Check(Painted(view.Zone)==new Color(0.3f,0.35f,0.4f) && Painted(view.FuseBody)==new Color(0.1f,0.8f,0.2f),"idle palette");
                view.Render(state,true,true,100,2);
                Check(view.SwitchText.text=="SLOW ZONE\nE: ACTIVATE","ready label");
                state.TryActivate(100,out state);view.Render(state,true,true,101,3);
                Check(view.SwitchText.text=="SLOW ZONE\nACTIVE 7 s" && Painted(view.Zone)==new Color(0.1f,0.8f,1),"active snapshot/color");
                var captured=state;view.Render(state,true,true,108,4);
                Check(view.SwitchText.text=="SLOW ZONE\nREADY IN 12 s" && Painted(view.Zone)==new Color(0.3f,0.35f,0.4f),"expiry/cooldown display");
                Check(state.Equals(captured),"presentation cannot modify its value snapshot");
                state.TryBreak(out state);view.Render(state,true,true,109,5);
                Check(view.SwitchText.text=="SLOW ZONE\nFUSE BROKEN" && view.FuseText.text=="SLOW ZONE POWER OFF\nSurvivor: hold E\nto restore power","broken labels");
                Check(Painted(view.Zone)==new Color(0.7f,0.1f,0.08f) && Painted(view.FuseBody)==new Color(0.8f,0.1f,0.05f),"broken palette");
                state.TryRepair(state.Epoch,out state);view.Render(state,true,true,110,6);
                Check(view.SwitchText.text=="SLOW ZONE\nREADY IN 10 s" && !state.Broken,"repair preserves remaining cooldown");
                view.Render(state,true,true,120,6.05);
                Check(view.SwitchText.text=="SLOW ZONE\nREADY IN 10 s","presentation throttle retained");
                view.Render(state,true,true,120,7);
                Check(view.SwitchText.text=="SLOW ZONE\nE: ACTIVATE","cooldown complete");
                var text=view.SwitchText;view.SwitchText=null;Check(!view.HasBindings,"missing label invalid");view.SwitchText=text;
                var originalSwitch=view.SwitchTarget;view.SwitchTarget=view.FuseTarget;Check(!view.HasBindings,"duplicate/wrong target invalid");view.SwitchTarget=originalSwitch;
                view.transform.position=Vector3.right;Check(view.Bind(owner) && view.Area.ContainsFeet(new Vector3(11,0,-3)),"moved root binds its authored area");
                view.transform.position=Vector3.zero;
                view.enabled=false;Check(!view.HasBindings,"disabled presenter invalid");view.enabled=true;
                view.Release();view.Release();
                Check(!view.gameObject.activeSelf && view.SwitchTarget.Run==null && view.FuseTarget.Run==null,"idempotent release removes owner");
            }
            finally{UnityEngine.Object.DestroyImmediate(view.gameObject);}
            Debug.Log("[BPVP-DEFENSE-VIEW-CHECKS] PASS checks="+checks+"; prefab/bindings, legacy geometry, snapshot labels/colors, throttle, invalid data and release.");
        }
    }
}
