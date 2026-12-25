using System;

namespace BackroomsPvP
{
    // A survivor's body on the new Floor 1: standing or crouched, on the ground or in a jump (decision 136). First numbers from
    // the test floor; its walker and the game read them. The monster neither crouches nor jumps.
    public static class BodyRules
    {
        public const float StandHeight = 2.0f, CrouchHeight = 1.1f;
        public const float StandEye = GateRules.StandEye, CrouchEye = GateRules.CrouchEye;   // over the feet
        public const float StepOffset = 0.3f;            // the body walks up a step this high ...
        public const float Skin = 0.08f;                 // ... and rests this far over what it stands on
        public const float CrouchSpeed = 2.0f;           // forwards and sideways; backwards slower, as at a walk
        public const float CrouchStepsHeard = 6f;        // metres; a walking survivor's steps are heard within 12, a sprinting one's within 18
        public const float EyeSpeed = 5f;                // the picture's eye goes down and comes up this fast: 0.15 s
        public const float JumpApex = 1.0f;              // the feet rise this high: onto things of up to 1.0 m, not onto 1.1 m ones
        public const float Gravity = 20f;
        public static readonly float JumpSpeed = (float)Math.Sqrt(2 * Gravity * JumpApex);   // upwards, when the feet leave the ground

        public const float JumpWishSeconds = 0.12f;      // a press just before the landing still counts
        public const float OffGroundSeconds = 0.06f;     // without ground for longer than this, the body is in the air
        public const float LandingSeconds = 0.1f;        // in the air for longer than this, it lands with the sound of a step
        public const float SlideOffSpeed = 3f;           // nobody stands on another player or hangs by the toes on an edge: the body slides off

        // How high the body reaches when its eye is there.
        public static float HeightAt(float eye)
        {
            float x = (eye - CrouchEye) / (StandEye - CrouchEye);
            return CrouchHeight + (StandHeight - CrouchHeight) * (x < 0 ? 0 : x > 1 ? 1 : x);
        }

        // How long a jump lasts until the feet are back at this height over the ground it began on; 0 when they never get so high.
        public static float AirSeconds(float rise) => rise > JumpApex ? 0 : (JumpSpeed + (float)Math.Sqrt(2 * Gravity * (JumpApex - rise))) / Gravity;

        // backward: the share of the speed that is left when walking backwards.
        public static float CrouchedSpeed(float forwardAxis, float backward) => forwardAxis < 0 ? CrouchSpeed * backward : CrouchSpeed;
    }

    [Flags] public enum Posture : byte { None, Crouched = 1, InAir = 2 }
}
