using UnityEngine;

namespace BackroomsPvP
{
    public static class CctvRules
    {
        public const int CameraCount = 10, HiddenLayer = 30;
        public const string LayerName = "CCTVHidden";
        public const float FieldOfView = 50, FarClip = 12, NearClip = 0.05f;
        public const int HiddenBit = 1 << HiddenLayer;
        public static bool Allowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life, bool operating) =>
            spawned && owner && running && operating && role == VoiceRole.Survivor &&
            (life == SurvivorCondition.Healthy || life == SurvivorCondition.Injured);
        public static bool SpectatorAllowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life) =>
            spawned && owner && running && role == VoiceRole.Survivor && life == SurvivorCondition.Eliminated;
        public static int Mask(int normalMask) => normalMask & ~HiddenBit;
    }
}
