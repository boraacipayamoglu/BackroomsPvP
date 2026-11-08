using UnityEngine;

namespace BackroomsPvP
{
    public static class CctvRules
    {
        public const int CameraCount = 10, HiddenLayer = 30;
        public const string LayerName = "CCTVHidden";
        public const float FieldOfView = 50, FarClip = 150, NearClip = 0.05f;
        public const float MaxAimOffset = 5;
        public const float HousingBackOffset = 0.14f;
        public static readonly Vector3 HousingSize = new Vector3(0.19f, 0.13f, 0.24f);
        public static Vector2 LimitAim(Vector2 offset) => Vector2.ClampMagnitude(offset, MaxAimOffset);
        public static bool CameraLit(bool running, CctvStationState station, int camera, double now) =>
            running && station.Occupied && station.Camera == camera && camera >= 0 && camera < CameraCount &&
            !double.IsNaN(now) && !double.IsInfinity(now) && now >= 0 && now % 1 < 0.5;
        public const int HiddenBit = 1 << HiddenLayer;
        public static bool Allowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life, bool operating) =>
            spawned && owner && running && operating && role == VoiceRole.Survivor &&
            (life == SurvivorCondition.Healthy || life == SurvivorCondition.Injured);
        public static bool SpectatorAllowed(bool spawned, bool owner, bool running, VoiceRole role, SurvivorCondition life) =>
            spawned && owner && running && role == VoiceRole.Survivor && life == SurvivorCondition.Eliminated;
        public static int Mask(int normalMask) => normalMask & ~HiddenBit;
    }
}
