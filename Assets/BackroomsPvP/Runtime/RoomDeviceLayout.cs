using UnityEngine;

namespace BackroomsPvP
{
    // Scene authoring only. Server reach/line-of-sight checks still use the spawned colliders.
    public sealed class RoomDeviceLayout : MonoBehaviour
    {
        public Transform CctvPose,CctvUse,DefenseSwitch,DefenseFuse;
        private bool Owns(Transform value) => value!=null && value!=transform && value.IsChildOf(transform) &&
            value.gameObject.activeInHierarchy && Finite(value.position) &&
            Vector3.Distance(value.lossyScale,Vector3.one)<0.001f;
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        public bool IsValid => isActiveAndEnabled && Owns(CctvPose) && Owns(CctvUse) && Owns(DefenseSwitch) && Owns(DefenseFuse) &&
            CctvPose!=CctvUse && DefenseSwitch!=DefenseFuse && CctvPose!=DefenseSwitch && CctvPose!=DefenseFuse && CctvUse!=DefenseSwitch && CctvUse!=DefenseFuse &&
            Vector3.Dot(CctvPose.up,Vector3.up)>0.999f &&
            Quaternion.Angle(DefenseSwitch.rotation,Quaternion.identity)<0.01f &&
            Quaternion.Angle(DefenseFuse.rotation,Quaternion.identity)<0.01f &&
            Mathf.Abs(CctvUse.position.y-0.1f)<0.01f &&
            Vector3.Distance(CctvUse.position+Vector3.up*1.55f,CctvPose.position)>0.5f &&
            Vector3.Distance(CctvUse.position+Vector3.up*1.55f,CctvPose.position)<LanPlayer.InteractionReach;
    }
}
