using UnityEngine;

namespace BackroomsPvP
{
    // Footsteps (decision 097). Every client follows every player's replicated position and plays one step for each
    // stride of travel by a free survivor or the monster (ChaseRules.FootstepStride: walking sounds the same for both). Only this client's own player is the listener:
    // it hears steps within FootstepRange, or SprintFootstepRange while the walker sprints, through walls. A crouched
    // survivor's steps are heard only close by (decision 136).
    // Eliminated players and returning spectators hear none. A player's own steps play at half volume.
    public sealed partial class LanPlayer
    {
        private const float TeleportDistance = 3;
        private Vector3 lastStepPosition;
        private bool stepTracked;
        private float strideTravel;
        private AudioSource footstepSource;

        // How many of this player's steps this client's own player has heard. Own steps are not counted.
        public int FootstepsHeard { get; private set; }

        private void UpdateFootsteps()
        {
            var run = RoomTestRun.Active; var tuning = ChaseTuningOrNull();
            if (run == null || !run.PvpRunning || tuning == null || !Walker(run)) { stepTracked = false; return; }
            Vector3 now = transform.position;
            if (!stepTracked) { stepTracked = true; lastStepPosition = now; strideTravel = 0; return; }
            Vector3 travel = now - lastStepPosition; travel.y = 0;
            lastStepPosition = now;
            // A placement or a capture moves a player in one frame. That is not walking.
            if (travel.magnitude > TeleportDistance) { strideTravel = 0; return; }
            strideTravel += travel.magnitude;
            float stride = ChaseRules.FootstepStride(tuning, run.AssignedRole(OwnerClientId) == VoiceRole.Monster);
            if (strideTravel < stride) return;
            strideTravel -= stride;
            PlayFootstep(tuning);
        }

        private bool Walker(RoomTestRun run)
        {
            var role = run.AssignedRole(OwnerClientId);
            return role == VoiceRole.Monster || role == VoiceRole.Survivor && Life.IsFree && !RejoinedSpectator;
        }

        private void PlayFootstep(ChaseTuning tuning)
        {
            var playerObject = NetworkManager.LocalClient?.PlayerObject;
            var listener = playerObject != null ? playerObject.GetComponent<LanPlayer>() : null;
            if (listener == null) return;
            float range = Crouched ? BodyRules.CrouchStepsHeard : Sprinting ? tuning.SprintFootstepRange : tuning.FootstepRange;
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
