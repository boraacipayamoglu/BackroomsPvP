using UnityEngine;

namespace BackroomsPvP
{
    // Presentation only. Network/body aim still drives all gameplay validation.
    public sealed class SpectatorLookSmoothing
    {
        private float yaw, pitch;
        private bool ready;
        public Quaternion Sample(float targetYaw, float targetPitch, bool smoothYaw, float deltaTime, bool snap)
        {
            if (!ready || snap || deltaTime > 0.25f)
            { yaw = targetYaw; pitch = targetPitch; ready = true; }
            float blend = 1f - Mathf.Exp(-24f * Mathf.Clamp(deltaTime, 0, 0.1f));
            yaw = smoothYaw ? Mathf.LerpAngle(yaw, targetYaw, blend) : targetYaw;
            pitch = Mathf.LerpAngle(pitch, targetPitch, blend);
            return Quaternion.Euler(pitch, yaw, 0);
        }
    }
}
