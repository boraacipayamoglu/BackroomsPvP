using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // A survivor's body on the new Floor 1 (BodyRules, decision 136). It crouches for as long as Ctrl or C is held. The player's
    // computer says only that the key is down: the host crouches the body in its physics step, and stands it up as soon as the
    // key is up and there is room over the head. What the host decides and what the owner aims at use the eye of the posture at
    // once (PhysicalEye). Every picture, the lamp and the voice follow an eye that glides there.
    public sealed partial class LanPlayer
    {
        private const byte CrouchKey = 0x80;             // in the input packet's body byte
        private bool serverCrouch;                       // host: the key in the latest input
        private readonly NetworkVariable<Posture> posture = new NetworkVariable<Posture>(Posture.None,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private static readonly Collider[] overHead = new Collider[16];
        private float shownEye;                          // every computer: the eye over the feet in the picture
        private Transform bodyFrame;                     // what the body carries shows on this: it goes down with a crouch
        private Vector3 bodyHome, bodySize;
        private bool crouchWish;                         // owner: the key is down
        private float noRoom;                            // owner: the seconds for which the body has stayed down without the key

        // Every computer: the host has this survivor crouched.
        public bool Crouched => IsSpawned && (posture.Value & Posture.Crouched) != 0;
        private Vector3 EyeOffset => Crouched ? new Vector3(cameraOffset.x, BodyRules.CrouchEye, cameraOffset.z) : cameraOffset;
        internal Vector3 PhysicalEye => transform.TransformPoint(EyeOffset);
        private Vector3 ShownEyeOffset => new Vector3(cameraOffset.x, shownEye, cameraOffset.z);
        // Where this player's voice comes from, a little below the eye.
        internal Vector3 MouthShown => transform.position + Vector3.up * (shownEye - 0.15f);
        internal Transform BodyFrame => bodyFrame;

        // Free survivors crouch, in a round on a floor with gates. Nobody does at the Security seat.
        private bool CrouchAllowed => StoneAllowed && RoomTestRun.Active.GateSet != null;

        private void CreateBodyFrame()
        {
            shownEye = cameraOffset.y;
            bodyFrame = new GameObject("Body frame").transform; bodyFrame.SetParent(transform, false);
            if (BodyRenderer == null) return;
            bodyHome = BodyRenderer.transform.localPosition; bodySize = BodyRenderer.transform.localScale;
        }

        // Host, every physics step, before anything moves. Input that has stopped for a moment changes nothing.
        private void StepBodyOnServer()
        {
            bool may = CrouchAllowed, down = Crouched;
            bool wish = may && (Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout ? down : serverCrouch);
            if (wish != down && (wish || !may || RoomToStand())) SetPostureOnServer(wish ? Posture.Crouched : Posture.None);
        }

        private void SetPostureOnServer(Posture next)
        {
            if (posture.Value != next) posture.Value = next;
            float height = next == Posture.None ? BodyRules.StandHeight : BodyRules.CrouchHeight;
            controller.height = height; controller.center = Vector3.up * (height / 2);
        }

        // Host: a new round, a new floor or a new place. The body stands until the next input says otherwise.
        private void StandOnServer()
        {
            serverCrouch = false;
            SetPostureOnServer(Posture.None);
        }

        // Host: nothing hangs over the crouched body, up to where a standing head would be.
        private bool RoomToStand()
        {
            float round = controller.radius;
            int count = Physics.OverlapCapsuleNonAlloc(transform.position + Vector3.up * (BodyRules.CrouchHeight - round),
                transform.position + Vector3.up * (BodyRules.StandHeight - round), round - 0.03f, overHead, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!overHead[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        // Every computer, every frame: the shown eye glides to where the posture has it, and the body's picture goes with it.
        private void UpdateBodyShown()
        {
            float eye = Crouched ? BodyRules.CrouchEye : cameraOffset.y;
            if (shownEye != eye)
            {
                shownEye = Mathf.MoveTowards(shownEye, eye, BodyRules.EyeSpeed * Time.deltaTime);
                float share = BodyRules.HeightAt(shownEye) / BodyRules.StandHeight;
                bodyFrame.localScale = new Vector3(1, share, 1);
                if (BodyRenderer != null)
                {
                    BodyRenderer.transform.localPosition = new Vector3(bodyHome.x, bodyHome.y * share, bodyHome.z);
                    BodyRenderer.transform.localScale = new Vector3(bodySize.x, bodySize.y * share, bodySize.z);
                }
            }
            // On a client nothing but this collider stands for the body: what the view line meets goes down at once.
            float height = Crouched ? BodyRules.CrouchHeight : BodyRules.StandHeight;
            if (remoteHitCollider.height != height) { remoteHitCollider.height = height; remoteHitCollider.center = Vector3.up * (height / 2); }
            if (IsOwner) noRoom = Crouched && !crouchWish ? noRoom + Time.deltaTime : 0;
        }

        // Owner: under the box that says what E does.
        private void DrawBodyPrompt()
        {
            if (NoRoomToStand) GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 82, 380, 26), "No room to stand up here");
        }
        private bool NoRoomToStand => noRoom > 0.7f;       // longer than the host needs to stand the body up over a slow network

#if UNITY_EDITOR || DEBUG
        internal bool TestNoRoomToStand => NoRoomToStand;
        // How high what this computer meets of the body reaches: on the host the body that moves, on a client the one that E looks for.
        internal float TestBodyHeight => IsServer ? controller.height : remoteHitCollider.height;
        internal float TestShownEye => shownEye;
#endif
    }
}
