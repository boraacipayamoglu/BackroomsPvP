using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // A survivor's body on the new Floor 1 (BodyRules, decision 136). It crouches for as long as Ctrl or C is held, and Space makes it
    // jump. The player's computer says only that the crouch key is down and how often Space was pressed: the host crouches the body
    // in its physics step, stands it up as soon as the key is up and there is room over the head, and lets it jump from the ground.
    // What the host decides and what the owner aims at use the eye of the posture at once (PhysicalEye). Every picture, the lamp and
    // the voice follow an eye that glides there.
    public sealed partial class LanPlayer
    {
        // The input packet's body byte: the crouch key, and how often Space was pressed. Every packet carries the count, so a lost
        // packet loses no jump and one that comes twice makes no second one.
        private const byte CrouchKey = 0x80, JumpPresses = 0x7F;
        private bool serverCrouch;                       // host: the key in the latest input
        private int serverJumps = -1;                    // host: the presses in the latest input; -1: none came since the last placement
        private float jumpWish;                          // host: the latest press still counts for so many seconds
        private float offGround;                         // host: the seconds without ground under the feet
        private byte jumpPresses;                        // owner
        private readonly NetworkVariable<Posture> posture = new NetworkVariable<Posture>(Posture.None,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // How often this body came down out of the air. A count, because the next jump can begin in the moment of the landing.
        // Counts the landings, and says how the last one was: that decides how far it is heard, whatever the body does a moment later.
        private const int LandedCrouched = 1, LandedSprinting = 2, HowLanded = 3;
        private readonly NetworkVariable<byte> landings = new NetworkVariable<byte>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float shownEye;                          // every computer: the eye over the feet in the picture
        private Transform bodyFrame;                     // what the body carries shows on this: it goes down with a crouch
        private Vector3 bodyHome, bodySize;
        private bool crouchWish;                         // owner: the key is down
        private float noRoom;                            // owner: the seconds for which the body has stayed down without the key

        // Every computer: the host has this survivor crouched.
        public bool Crouched => IsSpawned && (posture.Value & Posture.Crouched) != 0;
        // Every computer: the host has this survivor in the air, after a jump or off the edge of something.
        public bool InAir => (posture.Value & Posture.InAir) != 0;
        // Host: where the feet are, or where they would be on the ground below them.
        internal Vector3 GroundOnServer => InAir && RoomTestRun.FloorUnder(transform.position, out var ground) ? ground + Vector3.up * BodyRules.Skin : transform.position;
        private Vector3 EyeOffset => Crouched ? new Vector3(cameraOffset.x, BodyRules.CrouchEye, cameraOffset.z) : cameraOffset;
        internal Vector3 PhysicalEye => transform.TransformPoint(EyeOffset);
        private Vector3 ShownEyeOffset => new Vector3(cameraOffset.x, shownEye, cameraOffset.z);
        // Where this player's voice comes from, a little below the eye.
        internal Vector3 MouthShown => transform.position + Vector3.up * (shownEye - 0.15f);
        internal Transform BodyFrame => bodyFrame;

        // Free survivors crouch and jump, in a round on a floor with gates. Nobody does at the Security seat.
        private bool BodyAllowed => StoneAllowed && RoomTestRun.Active.GateSet != null;

        private void CreateBodyFrame()
        {
            shownEye = cameraOffset.y;
            bodyFrame = new GameObject("Body frame").transform; bodyFrame.SetParent(transform, false);
            if (BodyRenderer == null) return;
            bodyHome = BodyRenderer.transform.localPosition; bodySize = BodyRenderer.transform.localScale;
        }

        private byte BodyByte(bool crouch) => (byte)((crouch ? CrouchKey : 0) | jumpPresses & JumpPresses);

        private void SetBodyInput(byte body)
        {
            serverCrouch = (body & CrouchKey) != 0;
            int presses = body & JumpPresses;
            if (serverJumps >= 0 && presses != serverJumps) jumpWish = BodyRules.JumpWishSeconds;
            serverJumps = presses;
        }

        // Host, every physics step, before anything moves. Input that has stopped for a moment changes nothing.
        private void StepBodyOnServer()
        {
            if (!BodyAllowed) { StandOnServer(); return; }
            bool down = Crouched, wish = Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout ? down : serverCrouch;
            if (wish != down && (wish || BodyMotion.RoomToStand(controller))) SetPostureOnServer(posture.Value ^ Posture.Crouched);
        }

        private void SetPostureOnServer(Posture next)
        {
            if (posture.Value != next) posture.Value = next;
            BodyMotion.SetHeight(controller, (next & Posture.Crouched) != 0);
        }

        // Host: a new round, a new floor or a new place. The body stands on the ground until the next input says otherwise.
        private void StandOnServer()
        {
            serverCrouch = false; serverJumps = -1; jumpWish = offGround = 0;
            controller.stepOffset = BodyRules.StepOffset;
            SetPostureOnServer(Posture.None);
        }

        // Host, one physics step of a survivor's walk on a floor with a jump. flat: over the floor, metres a second.
        private void MoveBodyOnServer(Vector3 flat)
        {
            float dt = Time.fixedDeltaTime;
            bool ground = BodyMotion.Grounded(controller);
            bool jumps = jumpWish > 0 && ground && !Crouched && !WorkingAtGateOnServer;
            jumpWish = jumps ? 0 : Mathf.Max(0, jumpWish - dt);
            if (jumps) verticalVelocity = BodyRules.JumpSpeed;
            if (ground && offGround > BodyRules.LandingSeconds)       // also when the next jump begins at once
                landings.Value = (byte)((landings.Value & ~HowLanded) + HowLanded + 1 | (Crouched ? LandedCrouched : Sprinting ? LandedSprinting : 0));
            offGround = jumps ? dt : ground ? 0 : offGround + dt;
            bool air = verticalVelocity > 0 || offGround > BodyRules.OffGroundSeconds;
            if (air != InAir) SetPostureOnServer(posture.Value ^ Posture.InAir);
            if (!ground && OnSomebody(out var off)) flat = off * BodyRules.SlideOffSpeed;
            BodyMotion.Step(controller, flat, ref verticalVelocity, ground, dt);
        }

        // Host: this body rests on other players and on nothing else. Nobody stands there: a friend would be a step up to places that
        // the monster does not reach. off: sideways away from them.
        private bool OnSomebody(out Vector3 off)
        {
            off = default; bool found = false;
            if (!controller.isGrounded) return false;
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                var other = clients[i].PlayerObject != null ? clients[i].PlayerObject.GetComponent<LanPlayer>() : null;
                if (other == null || other == this || !other.controller.enabled) continue;
                Vector3 way = transform.position - other.transform.position; float over = way.y - other.controller.height; way.y = 0;
                float round = other.controller.radius, touch = controller.radius + round + controller.skinWidth + 0.02f;
                if (over < -round - 0.1f || over > 0.2f || way.magnitude > touch) continue;
                found = true; if (way.magnitude > 0.05f) off += way.normalized;
            }
            off = off.magnitude > 0.1f ? off.normalized : transform.forward;
            return found;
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
            if (NoRoomToStand) GUI.Box(BodyPrompt, "No room to stand up here");
        }
        internal static Rect BodyPrompt => new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 82, 380, 26);
        internal bool NoRoomToStand => noRoom > 0.7f;       // longer than the host needs to stand the body up over a slow network

#if UNITY_EDITOR || DEBUG
        internal byte TestJumpPresses { get => jumpPresses; set => jumpPresses = value; }
        // Host: this player lies in wait crouched where nobody can stand up.
        internal void PlaceTestCrouched(Vector3 feet) { ResetForRunOnServer(feet); serverCrouch = true; SetPostureOnServer(Posture.Crouched); }
        internal void PressTestJump() { if (Debug.isDebugBuild && IsOwner && IsSpawned) jumpPresses++; }
        // How high what this computer meets of the body reaches: on the host the body that moves, on a client the one that E looks for.
        internal float TestBodyHeight => IsServer ? controller.height : remoteHitCollider.height;
        internal float TestShownEye => shownEye;
#endif
    }
}
