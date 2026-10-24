using UnityEngine;

namespace BackroomsPvP
{
    public enum DefenseTargetKind { Switch, Fuse }
    // Local geometry below the existing run NetworkObject; authority remains on RoomTestRun.
    public sealed class DefenseTarget : MonoBehaviour
    {
        public DefenseTargetKind Kind;
        public RoomTestRun Run;
    }
}
