using UnityEngine;

namespace BackroomsPvP
{
    public static class CctvRules
    {
        public const int CameraCount = 3, HiddenLayer = 30;
        public const string LayerName = "CCTVHidden";
        public const float FieldOfView = 50, FarClip = 12, NearClip = 0.05f;
        public const int HiddenBit = 1 << HiddenLayer;
        public static bool Allowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life, bool operating) =>
            spawned && owner && running && operating && role == VoiceRole.Survivor &&
            (life == SurvivorCondition.Healthy || life == SurvivorCondition.Injured);
        public static bool SpectatorAllowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life) =>
            spawned && owner && running && role == VoiceRole.Survivor && life == SurvivorCondition.Eliminated;
        public static int Mask(int normalMask) => normalMask & ~HiddenBit;
        public static bool TryPose(int index, out Vector3 position, out Quaternion rotation)
        {
            position = default; rotation = Quaternion.identity;
            if (index < 0 || index >= CameraCount) return false;
            position = new Vector3(index == 0 ? -9 : index == 1 ? 0 : 9, 2.6f, 4.2f);
            Vector3 target = new Vector3(index == 0 ? -5 : 5, 1.3f, 0);
            rotation = Quaternion.LookRotation(target - position, Vector3.up);
            return true;
        }
    }
}
