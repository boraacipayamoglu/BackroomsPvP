using UnityEngine;

namespace BackroomsPvP
{
    // Footsteps (decision 097). Every client follows every player's replicated position and plays one step for each
    // stride of travel by a free survivor or the monster (ChaseRules.FootstepStride: walking sounds the same for both). Only this client's own player is the listener:
    // it hears steps within FootstepRange, or SprintFootstepRange while the walker sprints, through walls. A crouched
    // survivor's steps are heard only close by. In the air nobody steps, and a landing sounds like one step (decision 136).
    // Eliminated players and returning spectators hear none. A player's own steps play at half volume.
    public sealed partial class LanPlayer
    {
        private const float TeleportDistance = 3;
        private Vector3 lastStepPosition;
        private bool stepTracked;
        private float strideTravel;
        private byte landingsHeard;
        private float landSeconds;                       // since this computer knows of a landing that it has not played yet ...
        private bool landFalls;                          // ... and whether its picture of the body has come down since
        private const float LandedOver = 0.2f;           // metres over the floor
        private AudioSource footstepSource;

        // How many of this player's steps this client's own player has heard. Own steps are not counted.
        public int FootstepsHeard { get; private set; }
#if UNITY_EDITOR || DEBUG
        internal int TestLandingsSounded { get; private set; }          // that many of them were landings
#endif

        private void UpdateFootsteps()
        {
            var run = RoomTestRun.Active; var tuning = ChaseTuningOrNull();
            if (run == null || !run.PvpRunning || tuning == null || !Walker(run)) { stepTracked = false; return; }
            Vector3 now = transform.position;
            if (!stepTracked) { stepTracked = true; lastStepPosition = now; strideTravel = landSeconds = 0; landingsHeard = landings.Value; return; }
            Vector3 travel = now - lastStepPosition; bool falls = travel.y < -0.002f; travel.y = 0;
            lastStepPosition = now;
            // A placement or a capture moves a player in one frame. That is not walking.
            if (travel.magnitude > TeleportDistance) { strideTravel = landSeconds = 0; landingsHeard = landings.Value; return; }
            if (landingsHeard != landings.Value)
            {
                // The picture of another computer's body comes down a moment later, and can still be on its way up: the landing sounds when it is near
                // the floor, or going up again out of the landing.
                landFalls = falls || landFalls && landSeconds > 0;
                landSeconds += Time.deltaTime;
                if (landSeconds < 0.4f && (falls || !landFalls) && RoomTestRun.FloorUnder(now, out var floor) && now.y - floor.y > BodyRules.Skin + LandedOver) return;
                landingsHeard = landings.Value; strideTravel = landSeconds = 0;
#if UNITY_EDITOR || DEBUG
                TestLandingsSounded -= FootstepsHeard;
#endif
                PlayFootstep(StepRange(tuning, (landings.Value & HowLanded) == LandedCrouched, (landings.Value & HowLanded) == LandedSprinting));
#if UNITY_EDITOR || DEBUG
                TestLandingsSounded += FootstepsHeard;
#endif
                return;
            }
            if (InAir) { strideTravel = 0; return; }
            strideTravel += travel.magnitude;
            float stride = ChaseRules.FootstepStride(tuning, run.AssignedRole(OwnerClientId) == VoiceRole.Monster, run.Lobby.FastMonster);
            if (strideTravel < stride) return;
            strideTravel -= stride;
            PlayFootstep(StepRange(tuning, Crouched, Sprinting));
        }

        private bool Walker(RoomTestRun run)
        {
            var role = run.AssignedRole(OwnerClientId);
            return role == VoiceRole.Monster || role == VoiceRole.Survivor && Life.IsFree && !RejoinedSpectator;
        }

        private static float StepRange(ChaseTuning tuning, bool crouched, bool sprinting) => crouched ? BodyRules.CrouchStepsHeard : sprinting ? tuning.SprintFootstepRange : tuning.FootstepRange;

        private void PlayFootstep(float range)
        {
            var playerObject = NetworkManager.LocalClient?.PlayerObject;
            var listener = playerObject != null ? playerObject.GetComponent<LanPlayer>() : null;
            if (listener == null) return;
            if (listener == this) { if (!ChaseSounds.Silent) FootstepSource(range).PlayOneShot(ChaseSounds.Footstep, 0.5f); return; }
            if (listener.Life.Condition == SurvivorCondition.Eliminated || listener.RejoinedSpectator) return;
            if (Vector3.Distance(listener.transform.position, transform.position) > range) return;
            FootstepsHeard++;
            if (!ChaseSounds.Silent) FootstepSource(range).PlayOneShot(ChaseSounds.Footstep, 1);
        }

        // A 3D source at the player's feet that fades linearly to silence at the hearing range.
        private AudioSource FootstepSource(float range)
        {
            if (footstepSource == null)
            {
                var feet = new GameObject("Footsteps");
                feet.transform.SetParent(transform, false);
                footstepSource = feet.AddComponent<AudioSource>();
                footstepSource.playOnAwake = false; footstepSource.spatialBlend = 1;
                footstepSource.rolloffMode = AudioRolloffMode.Linear; footstepSource.minDistance = 1;
            }
            footstepSource.maxDistance = range;
            return footstepSource;
        }
    }
}
