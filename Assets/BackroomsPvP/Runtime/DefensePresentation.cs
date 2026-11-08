using UnityEngine;

namespace BackroomsPvP
{
    // Local view/collision binding. Receives snapshots; it cannot activate, break or repair server state.
    public sealed class DefensePresentation : MonoBehaviour
    {
        public DefenseTarget SwitchTarget,FuseTarget;
        public Renderer Zone,SwitchBody,FuseBody;
        public TextMesh SwitchText,FuseText;
        public DefenseZoneVolume Area;
        private MaterialPropertyBlock colors;
        private double nextRefresh;
        public bool HasBindings => HasVisualBindings && Area!=null && Area.transform==transform && Area.MatchesMarker(Zone.transform);
        public bool HasVisualBindings => enabled && SwitchTarget!=null && FuseTarget!=null && SwitchTarget!=FuseTarget &&
            SwitchTarget.Kind==DefenseTargetKind.Switch && FuseTarget.Kind==DefenseTargetKind.Fuse &&
            Owns(SwitchTarget.transform) && Owns(FuseTarget.transform) && Zone!=null && SwitchBody!=null && FuseBody!=null &&
            Owns(Zone.transform) && SwitchBody.transform==SwitchTarget.transform && FuseBody.transform==FuseTarget.transform &&
            SwitchText!=null && FuseText!=null && SwitchText!=FuseText && Owns(SwitchText.transform) && Owns(FuseText.transform) &&
            Zone.sharedMaterial!=null && SwitchBody.sharedMaterial!=null && FuseBody.sharedMaterial!=null &&
            SwitchText.font!=null && FuseText.font!=null;
        private bool Owns(Transform value)=>value!=transform && value.IsChildOf(transform);
        public bool Bind(RoomTestRun owner)
        {
            if(owner==null || !HasBindings)return false;
            SwitchTarget.Run=owner;FuseTarget.Run=owner;nextRefresh=0;return true;
        }
        public bool IsBoundTo(RoomTestRun owner)=>owner!=null && HasBindings &&
            SwitchTarget.Run==owner && FuseTarget.Run==owner;
        public void Render(DefenseState state,bool enabledForPvp,bool running,double serverNow,double presentationNow)
        {
            gameObject.SetActive(enabledForPvp);
            if(!enabledForPvp || !HasBindings || presentationNow<nextRefresh)return;
            nextRefresh=presentationNow+0.1;
            bool active=running && state.Active(serverNow);
            Color color=state.Broken?new Color(0.7f,0.1f,0.08f):active?new Color(0.1f,0.8f,1):new Color(0.3f,0.35f,0.4f);
            Paint(Zone,color);Paint(SwitchBody,color);
            Paint(FuseBody,state.Broken?new Color(0.8f,0.1f,0.05f):new Color(0.1f,0.8f,0.2f));
            SwitchText.text="SLOW ZONE\n"+(state.Broken?"FUSE BROKEN":!running?"WAITING":active?
                "ACTIVE "+Mathf.CeilToInt((float)(state.ActiveUntil-serverNow))+" s":state.Ready(serverNow)?"E: ACTIVATE":
                "READY IN "+Mathf.CeilToInt((float)(state.ReadyAt-serverNow))+" s");
            FuseText.text=state.Broken?"SLOW ZONE POWER OFF\nSurvivor: hold E\nto restore power":"SLOW ZONE POWER ON\nMonster: hit fuse\nto cut power";
        }
        private void Paint(Renderer renderer,Color color)
        {
            if(colors==null)colors=new MaterialPropertyBlock();
            colors.SetColor("_BaseColor",color);renderer.SetPropertyBlock(colors);
        }
        public void Release()
        {
            if(SwitchTarget!=null)SwitchTarget.Run=null;
            if(FuseTarget!=null)FuseTarget.Run=null;
            gameObject.SetActive(false);
        }
    }
}
