#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace BackroomsPvP
{
    // The player of the new Floor 1 test floor (Docs/FloorOneBuildPlan.md), for the Editor only and without networking.
    // It moves like the game's host does: ChaseStamina and ChaseRules give the speed, one CharacterController.Move per step,
    // gravity -20 (-2 on the ground). Keys and a test Route both go through Move. It also animates the pillar ring's landmarks.
    public sealed class FloorDraftWalker : MonoBehaviour
    {
        // Iron-bar gates, keys, jump and crouch (Bora 2026-12-18). First numbers, all here.
        public const float GateReach = 1.5f;             // hold E within this many metres of a gate, looking at it
        public const float SurvivorLiftSeconds = 1.0f;   // a survivor lifts a gate
        public const float MonsterLiftSeconds = 0.5f;    // the monster lifts an unlocked gate
        public const float PullDownSeconds = 0.5f;       // either role pulls an open gate down
        public const float MonsterBreakSeconds = 4.0f;   // the monster breaks through a locked gate
        public const float BreakHeardMetres = 25f;       // everyone this near hears a gate break (no sound on the test floor)
        public const float GateHeight = 2.4f;            // the bars; the wall piece above closes the opening up to the ceiling
        public const float JumpApex = 1.0f;              // the feet rise this high: onto 0.9 m things, not onto 1.1 m ones
        public const float Gravity = 20f;
        public const float StandHeight = 2.0f, StandEye = 1.65f, CrouchHeight = 1.1f, CrouchEye = 0.9f, CrouchSpeed = 2.0f, StepOffset = 0.3f;

        // A gate as the test floor builds it: the bars move up into the wall piece; Bent replaces them when the monster breaks it.
        [Serializable] public sealed class Gate
        {
            public string Name; public bool LockedAtStart; public Bounds Opening; public Transform Bars, Bent, Locks;
            public bool Locked, Open, Broken; public float Lift;   // Lift: 0 down, 1 fully up in the wall piece

            // The bars at this lift; their colliders stop bodies until the gate is fully up.
            public void Set(float lift)
            {
                Lift = Mathf.Clamp01(lift);
                Bars.localPosition = Vector3.up * Lift * GateHeight;
                foreach (var c in Bars.GetComponents<BoxCollider>()) c.enabled = Lift < 1;
                Physics.SyncTransforms();   // bodies meet the bars where they are now, also within one frame
            }

            // Bent open for good: the bent bars instead of the straight ones, nothing stops a body, the lock is gone.
            public void Break()
            {
                Broken = true; Open = true; Locked = false; Set(0);
                foreach (var c in Bars.GetComponents<BoxCollider>()) c.enabled = false;
                Bars.gameObject.SetActive(false); Bent.gameObject.SetActive(true); Locks.gameObject.SetActive(false);
                Physics.SyncTransforms();
            }

            public void Reset()
            {
                Broken = false; Open = false; Locked = LockedAtStart;
                Bars.gameObject.SetActive(true); Bent.gameObject.SetActive(false); Locks.gameObject.SetActive(Locked);
                Set(0);
            }
        }

        [Serializable] public sealed class Area { public string Name; public Rect Rect; }
        public ChaseTuning Tuning; public Vector3 SurvivorStart, MonsterStart; public Area[] Areas;      // filled by FloorOneDraft; the last area wins
        public Transform Things, CardDoors, Landmarks, Signs; public string MapFile; public Vector3 MapPlace;   // MapPlace: x0, y0, k of the picture
        public Camera Eye; public Light Flashlight;
        public bool Monster, HasCard; public int ItemsFound; public float Seconds, Metres;
        public Vector3[] Route; public bool RouteDone; public int RouteIndex;
        public Gate[] Gates = new Gate[0]; public int Keys, GatesOpened; public float HoldSeconds;
        public bool Crouching { get; private set; }
        public string GateText { get; private set; } = "";
        public float GateProgress { get; private set; }
        public float EyeHeight => Crouching ? CrouchEye : StandEye;
        // On the ground: the controller touches something below and the middle of the body stands on it. A body hanging with its
        // rounded bottom on the edge of something higher than its feet is not on the ground: it cannot jump again or step up there.
        public bool Grounded => controller != null && controller.isGrounded && Supported();
        private bool Supported()
        {
            float r = controller.radius * 0.5f;
            var origin = transform.position + Vector3.up * (r + 0.05f);
            foreach (var hit in Physics.SphereCastAll(origin, r, Vector3.down, 0.05f + controller.skinWidth + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != controller && hit.distance > 0) return true;
            return false;
        }
        public string Note { get; private set; } = "";   // a refused stand-up

        // The gate looked at: within GateReach of the body and the view line passes through its opening.
        public Gate Aimed()
        {
            Vector3 eye = transform.position + Vector3.up * EyeHeight, look = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            Gate best = null; float bestDistance = float.MaxValue;
            foreach (var g in Gates)
            {
                var flat = new Vector3(transform.position.x, g.Opening.center.y, transform.position.z);
                if (Vector3.Distance(g.Opening.ClosestPoint(flat), flat) > GateReach) continue;
                if (!g.Opening.IntersectRay(new Ray(eye, look), out float d) || d > GateReach + 1) continue;
                if (d < bestDistance) { best = g; bestDistance = d; }
            }
            return best;
        }

        private Gate holdGate;
        private string holdAction = "";
        private float holdTime;
        private bool waitRelease;   // a finished action needs E released before the next one

        // Hold E: lift, pull down, unlock with a key, break. One call per step with the state of the key.
        public void Interact(bool holding, float dt)
        {
            var aimed = Aimed();
            if (!holding || aimed == null || waitRelease)
            {
                CancelHold();
                if (!holding) waitRelease = false;
                GateProgress = 0; GateText = aimed == null ? "" : waitRelease ? GateText : Describe(aimed);
                return;
            }
            if (aimed != holdGate) { CancelHold(); holdGate = aimed; holdTime = 0; holdAction = Begin(aimed); }
            var g = holdGate;
            switch (holdAction)
            {
                case "lift":
                {
                    float seconds = Monster ? MonsterLiftSeconds : SurvivorLiftSeconds;
                    holdTime += dt; HoldSeconds += dt;
                    g.Set(holdTime / seconds); GateProgress = g.Lift; GateText = "Lifting the gate";
                    if (holdTime >= seconds - 0.0001f) { g.Set(1); g.Open = true; GatesOpened++; Done("The gate is up. It stays open until someone pulls it down."); }
                    break;
                }
                case "pull":
                    if (BodyIn(g)) { holdTime = 0; g.Set(1); GateProgress = 0; GateText = "Cannot pull it down: someone stands in the gateway"; break; }
                    holdTime += dt;
                    g.Set(1 - holdTime / PullDownSeconds); GateProgress = holdTime / PullDownSeconds; GateText = "Pulling the gate down";
                    if (holdTime >= PullDownSeconds - 0.0001f) { g.Set(0); g.Open = false; Done("The gate is down."); }
                    break;
                case "break":
                    holdTime += dt; GateProgress = holdTime / MonsterBreakSeconds;
                    GateText = $"Breaking the locked gate, loudly: everyone within {BreakHeardMetres:0} m hears it";
                    if (holdTime >= MonsterBreakSeconds - 0.0001f) { g.Break(); Done($"The gate is broken open. Everyone within {BreakHeardMetres:0} m heard it."); }
                    break;
                default:
                    GateProgress = 0; GateText = Describe(g);
                    break;
            }
        }

        private string Begin(Gate g)
        {
            if (g.Broken) return "";
            if (g.Open) return "pull";
            if (!g.Locked) return "lift";
            if (Monster) return "break";
            if (Keys <= 0) return "";
            Keys--; g.Locked = false; g.Locks.gameObject.SetActive(false);   // the key is used up; the gate stays unlocked
            return "lift";
        }

        private string Describe(Gate g) =>
            g.Broken ? "A broken gate. It cannot be pulled down." :
            g.Open ? "An open gate. Hold E to pull it down." :
            !g.Locked ? "A gate. Hold E to lift it." :
            Monster ? "A locked gate. Hold E to break through it." :
            Keys > 0 ? "A locked gate. Hold E to open it with a key." : "Locked. A key from the floor opens it.";

        private void Done(string text) { GateText = text; GateProgress = 1; waitRelease = true; holdGate = null; holdAction = ""; }

        // Let go before the end: a half-lifted gate drops back, a half-pulled one goes up again.
        private void CancelHold()
        {
            if (holdGate != null && holdAction == "lift" && !holdGate.Open) holdGate.Set(0);
            if (holdGate != null && holdAction == "pull" && holdGate.Open) holdGate.Set(1);
            holdGate = null; holdAction = ""; holdTime = 0;
        }

        // Any body (a character controller) in the gate's opening, up to its own height.
        private static bool BodyIn(Gate g)
        {
            var box = g.Opening;
            foreach (var c in Physics.OverlapBox(box.center, box.extents - new Vector3(0.01f, 0.01f, 0.01f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (c is CharacterController) return true;
            return false;
        }

        // Space: only from the ground and standing.
        public bool Jump()
        {
            if (!Grounded || Crouching) return false;
            verticalVelocity = Mathf.Sqrt(2 * Gravity * JumpApex);
            return true;
        }

        // Hold Ctrl or C. Standing up is refused while something is above the crouched body. True when the wanted state holds.
        public bool SetCrouch(bool want)
        {
            if (want == Crouching) { if (!want) Note = ""; return true; }
            float r = controller.radius;
            if (!want)
            {
                Vector3 p = transform.position;
                foreach (var c in Physics.OverlapCapsule(p + Vector3.up * (CrouchHeight - r), p + Vector3.up * (StandHeight - r), r - 0.03f, ~0, QueryTriggerInteraction.Ignore))
                    if (c != controller) { Note = "No room to stand up here"; return false; }
            }
            Crouching = want; Note = "";
            float h = want ? CrouchHeight : StandHeight;
            controller.height = h; controller.center = new Vector3(0, h / 2, 0);
            if (Eye != null) Eye.transform.localPosition = new Vector3(0, EyeHeight, 0);
            return true;
        }   // when Route is set, the walker follows it with the key movement code
        public bool Sprinting { get; private set; }
        public bool FlashlightOn => Flashlight != null && Flashlight.enabled;
        public bool DarkSight { get; private set; }

        private const float LookSensitivity = 0.12f, PitchLimit = 85, TakeRange = 1.2f, DoorRange = 1.5f, Chest = 1.2f, RouteReach = 0.3f;
        private static readonly Color DarkSightAmbient = new Color(0.45f, 0.45f, 0.5f);
        private CharacterController controller;
        private ChaseStamina stamina;
        private float verticalVelocity, yaw, pitch;
        private bool hideText, showMap;
        private Color normalAmbient;
        private Texture2D mapPicture, mapShown;   // the drawing as loaded, and scaled to the pixels it fills on screen
        // Animated landmarks by name: one light and glowing material each, or a drop.
        private sealed class Glowing { public Light Light; public Material Material; public Color Glow; }
        private readonly List<Glowing> tubes = new List<Glowing>(), redLamps = new List<Glowing>(), warningLamps = new List<Glowing>();
        private readonly List<Transform> drops = new List<Transform>();
        public float DropFrom = 2.95f;   // where a water drop starts: just under the ceiling; the builder sets it
        public int WarningLamps => warningLamps.Count;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            normalAmbient = RenderSettings.ambientLight;
            yaw = transform.eulerAngles.y;
            if (Things != null) RestoreGlow(Things.parent);
            if (Landmarks != null)
                foreach (Transform mark in Landmarks)
                {
                    if (mark.name == "flickering tube") Add(tubes, mark, "Tube");
                    if (mark.name == "slow red lamp") Add(redLamps, mark, "Lamp");
                    if (mark.name == "warning lamp") Add(warningLamps, mark, "Lamp");
                    if (mark.name == "dripping water" && mark.Find("Drop") != null) drops.Add(mark.Find("Drop"));
                }
            Restart(false);
        }

        private static void Add(List<Glowing> list, Transform mark, string part)
        {
            var renderer = mark.Find(part)?.GetComponent<Renderer>();
            if (renderer == null) return;
            var material = renderer.material;   // its own copy, so each one can be animated
            list.Add(new Glowing { Light = mark.GetComponentInChildren<Light>(), Material = material, Glow = material.GetColor("_EmissionColor") });
        }

        // The materials of the test floor live in the unsaved scene. Entering Play mode reloads the scene and keeps their
        // emission colour but drops the _EMISSION keyword, so every lit area would go dark. Turn it on again where there is glow.
        private static void RestoreGlow(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.HasProperty("_EmissionColor") && material.GetColor("_EmissionColor").maxColorComponent > 0)
                        material.EnableKeyword("_EMISSION");
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(MapFile) && File.Exists(MapFile))
            {
                mapPicture = new Texture2D(2, 2);
                if (!mapPicture.LoadImage(File.ReadAllBytes(MapFile))) { Destroy(mapPicture); mapPicture = null; }
                else if (!Application.isBatchMode) MapFor(Screen.width, Screen.height, out _);   // scale it now, not on the first M
            }
            // The first soft-shadowed flashlight would show the cyan placeholder while its shaders compile.
            if (!Application.isBatchMode && Eye != null && Flashlight != null) FlashlightShaderWarmup.Warm(Eye, Flashlight);
        }

        private void OnDestroy()
        {
            RenderSettings.ambientLight = normalAmbient;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (mapPicture != null) Destroy(mapPicture);
            if (mapShown != null) Destroy(mapShown);
        }

        public void Restart(bool monster)
        {
            Monster = monster; HasCard = false; ItemsFound = 0; Seconds = Metres = 0; Keys = 0; GatesOpened = 0; HoldSeconds = 0;
            CancelHold(); waitRelease = false; GateText = ""; GateProgress = 0;
            foreach (var g in Gates) g.Reset();
            if (Crouching) { Crouching = false; controller.height = StandHeight; controller.center = new Vector3(0, StandHeight / 2, 0); if (Eye != null) Eye.transform.localPosition = new Vector3(0, StandEye, 0); }
            Note = "";
            Route = null; RouteDone = false; RouteIndex = 0;
            if (Things != null)
            {
                foreach (Transform thing in Things) thing.gameObject.SetActive(true);
                ShowOne("Stun gun spot"); ShowOne("Card spot");
            }
            if (CardDoors != null) foreach (Transform door in CardDoors) door.gameObject.SetActive(true);
            if (Flashlight != null) Flashlight.enabled = false;
            DarkSight = false; RenderSettings.ambientLight = normalAmbient;
            PlaceAt(monster ? MonsterStart : SurvivorStart, 0);
        }

        // One random place of this kind stays; the others are hidden for the round.
        private void ShowOne(string name)
        {
            int count = 0;
            foreach (Transform thing in Things) if (thing.name == name) count++;
            int keep = Random.Range(0, count);
            foreach (Transform thing in Things) if (thing.name == name) thing.gameObject.SetActive(keep-- == 0);
        }

        public void PlaceAt(Vector3 point, float yaw)
        {
            controller.enabled = false;
            this.yaw = yaw; pitch = 0;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            controller.enabled = true;
            verticalVelocity = 0; Sprinting = false;
            stamina = ChaseStamina.Full(Tuning);
        }

        public void Move(Vector2 axes, bool sprint, float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            axes = Vector2.ClampMagnitude(axes, 1);
            Sprinting = stamina.Step(Tuning, !Monster && !Crouching && sprint && axes.y > 0, dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            float speed = Crouching ? CrouchSpeed * (axes.y < 0 ? Tuning.BackwardFactor : 1) : ChaseRules.MoveSpeed(Tuning, Monster, axes.y, Sprinting);
            Vector3 velocity = transform.TransformDirection(new Vector3(axes.x, 0, axes.y)) * speed;
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            // The mean speed over the step, so a jump peaks at JumpApex whatever the frame time.
            float before_ = verticalVelocity;
            verticalVelocity += -Gravity * dt;
            velocity.y = (before_ + verticalVelocity) / 2;
            // No stepping up while in the air: a jump must clear a thing by itself.
            bool grounded = Grounded;
            controller.stepOffset = grounded ? Mathf.Min(StepOffset, controller.height / 2) : 0;

            Vector3 before = transform.position;
            Vector3 step = velocity * dt;
            if (!grounded) { var flat = AirSlide(new Vector3(step.x, 0, step.z)); step = new Vector3(flat.x, step.y, flat.z); }
            controller.Move(step);
            Vector3 moved = transform.position - before; moved.y = 0;
            Metres += moved.magnitude; Seconds += dt;
            TakeThings();
            OpenCardDoors();
        }

        // In the air the body does not push sideways into anything whose top is above its feet; it slides along it. Without this
        // the rounded bottom of the capsule rides up an edge up to 0.35 m above the feet, and a 1.0 m jump gets onto 1.1 m things.
        private Vector3 AirSlide(Vector3 horizontal)
        {
            float feet = transform.position.y - controller.skinWidth;   // the body rests one skin width above what it stands on
            for (int k = 0; k < 2; k++)
            {
                float length = horizontal.magnitude;
                if (length < 1e-5f) break;
                Vector3 centre = transform.position + controller.center, half = Vector3.up * (controller.height / 2 - controller.radius);
                bool found = false; Vector3 normal = Vector3.zero; float nearest = float.MaxValue;
                foreach (var hit in Physics.CapsuleCastAll(centre + half, centre - half, controller.radius, horizontal / length, length + controller.skinWidth, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == controller || hit.collider.bounds.max.y <= feet + 0.02f) continue;
                    var n = new Vector3(hit.normal.x, 0, hit.normal.z);
                    if (n.sqrMagnitude < 0.01f || hit.distance >= nearest) continue;
                    found = true; nearest = hit.distance; normal = n.normalized;
                }
                if (!found) break;
                float into = Vector3.Dot(horizontal, normal);
                if (into >= 0) break;
                horizontal -= normal * into;
            }
            return horizontal;
        }

        // Within 1.2 m on the floor and nothing between the chest and the thing.
        public bool CanTake(Transform thing)
        {
            Vector3 flat = thing.position - transform.position; flat.y = 0;
            if (flat.magnitude > TakeRange) return false;
            Vector3 chest = transform.position + Vector3.up * Chest, to = thing.position - chest;
            foreach (var hit in Physics.RaycastAll(chest, to.normalized, to.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != controller && !hit.transform.IsChildOf(thing)) return false;
            return true;
        }

        private void TakeThings()
        {
            if (Monster || Things == null) return;
            foreach (Transform thing in Things)
            {
                if (!thing.gameObject.activeSelf || (thing.name != "Item" && thing.name != "Stun gun spot" && thing.name != "Card spot" && thing.name != "Key") || !CanTake(thing)) continue;
                thing.gameObject.SetActive(false);
                if (thing.name == "Item") ItemsFound++;
                if (thing.name == "Key") Keys++;
                if (thing.name == "Card spot") HasCard = true;
            }
        }

        // As in the game: a survivor with the card opens a card door by walking up to it, and it stays open.
        private void OpenCardDoors()
        {
            if (Monster || !HasCard || CardDoors == null) return;
            foreach (Transform door in CardDoors)
            {
                if (!door.gameObject.activeSelf) continue;
                var box = door.GetComponent<Collider>().bounds;
                Vector3 at = new Vector3(transform.position.x, box.center.y, transform.position.z);
                if (Vector3.Distance(box.ClosestPoint(at), at) <= DoorRange) door.gameObject.SetActive(false);
            }
        }

        public bool ToggleFlashlight()
        {
            if (Flashlight == null) return false;
            if (Monster) { Flashlight.enabled = false; return false; }
            Flashlight.enabled = !Flashlight.enabled;
            return true;
        }

        // The monster's choice to try: ambient light raised so dark areas show. Off at first, as in today's game.
        public bool SetDarkSight(bool on)
        {
            DarkSight = on && Monster;
            RenderSettings.ambientLight = DarkSight ? DarkSightAmbient : normalAmbient;
            return DarkSight;
        }

        private void Update()
        {
            AnimateLandmarks(Time.time);
            if (Route != null && !RouteDone) { FollowRoute(Time.deltaTime); return; }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Application.isFocused) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = LocalLookSettings.ScaleDelta(mouse.delta.ReadValue(), LookSensitivity);
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -PitchLimit, PitchLimit);
            }
            Vector2 axes = Vector2.zero;
            bool sprint = false;
            showMap = false;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Restart(false);
                if (keyboard.digit2Key.wasPressedThisFrame) Restart(true);
                if (keyboard.fKey.wasPressedThisFrame) ToggleFlashlight();
                if (keyboard.hKey.wasPressedThisFrame) hideText = !hideText;
                if (keyboard.nKey.wasPressedThisFrame) SetDarkSight(!DarkSight);
                showMap = keyboard.mKey.isPressed;
                SetCrouch(keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed);
                if (keyboard.spaceKey.wasPressedThisFrame) Jump();
                Interact(keyboard.eKey.isPressed, Time.deltaTime);
                axes = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                    (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }
            Move(axes, sprint, Time.deltaTime);
        }

        private void FollowRoute(float dt)
        {
            while (RouteIndex < Route.Length)
            {
                Vector3 gap = Route[RouteIndex] - transform.position; gap.y = 0;
                if (gap.magnitude > RouteReach) break;
                RouteIndex++;
            }
            if (RouteIndex >= Route.Length) { RouteDone = true; return; }
            Vector3 to = Route[RouteIndex] - transform.position;
            yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; pitch = 0;
            // A closed gate ahead that the way goes through: hold E, as a player does, and wait.
            var gate = Aimed();
            bool onWay = false;
            for (int i = RouteIndex; gate != null && i < Mathf.Min(Route.Length, RouteIndex + 4) && !onWay; i++)
                onWay = gate.Opening.Contains(new Vector3(Route[i].x, gate.Opening.center.y, Route[i].z));
            if (onWay && !gate.Open)
            {
                Interact(true, dt);
                Move(Vector2.zero, false, dt);
                return;
            }
            Interact(false, dt);
            Move(Vector2.up, false, dt);
        }

        private void LateUpdate()
        {
            if (Eye != null) Eye.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (Signs == null || Eye == null) return;
            foreach (Transform sign in Signs)
            {
                Vector3 away = sign.position - Eye.transform.position; away.y = 0;
                if (away.sqrMagnitude > 0.01f) sign.rotation = Quaternion.LookRotation(away);
            }
        }

        // The tube flickers, the red lamp swells and fades in 4 s, a drop falls every 1.5 s, the warning lamps blink slowly
        // (1.4 s on, 1.4 s off; glow only, they have no light).
        public void AnimateLandmarks(float t)
        {
            bool on = Mathf.PerlinNoise(t * 6, 0.3f) > 0.35f && Mathf.PerlinNoise(t * 31, 2.7f) > 0.2f;
            foreach (var tube in tubes)
            {
                if (tube.Light != null) tube.Light.intensity = on ? 2 : 0.1f;
                tube.Material.SetColor("_EmissionColor", tube.Glow * (on ? 1 : 0.05f));
            }
            float swell = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2 / 4);
            foreach (var lamp in redLamps)
            {
                if (lamp.Light != null) lamp.Light.intensity = 2 * swell;
                lamp.Material.SetColor("_EmissionColor", lamp.Glow * (0.1f + 0.9f * swell));
            }
            bool blink = t % 2.8f < 1.4f;
            foreach (var lamp in warningLamps) lamp.Material.SetColor("_EmissionColor", lamp.Glow * (blink ? 1 : 0.04f));
            float fall = t % 1.5f, y = DropFrom - 0.5f * 9.81f * fall * fall;
            foreach (var drop in drops)
            {
                drop.gameObject.SetActive(y > 0);
                drop.localPosition = new Vector3(0, Mathf.Max(y, 0), 0);
            }
        }

        // Glow of the first warning lamp, red lamp and tube now; for the test walk.
        public float WarningGlow => warningLamps.Count > 0 ? warningLamps[0].Material.GetColor("_EmissionColor").maxColorComponent : 0;
        public float RedLampLight => redLamps.Count > 0 && redLamps[0].Light != null ? redLamps[0].Light.intensity : 0;

        private void OnGUI()
        {
            if (showMap && mapPicture != null) DrawMap();
            if (hideText) return;
            string area = "-";
            Vector2 at = new Vector2(transform.position.x, transform.position.z);
            if (Areas != null)
                for (int i = Areas.Length - 1; i >= 0; i--)
                    if (Areas[i].Rect.Contains(at)) { area = Areas[i].Name; break; }
            int found = 0;
            if (Things != null) foreach (Transform thing in Things) if (thing.name == "Item") found++;
            string text = $"{(Monster ? "Monster" : "Survivor")}   {area}   {(int)Seconds / 60}:{(int)Seconds % 60:00}   {Metres:0} m   " +
                $"items {ItemsFound} of {found}   card: {(HasCard ? "yes" : "no")}" + (Monster ? $"   dark sight: {(DarkSight ? "on" : "off")}" : $"   keys: {Keys}") +
                (Crouching ? "   crouching" : "") +
                "\nWASD walk, mouse look, Shift sprint, Space jump, Ctrl or C crouch, hold E gate, F flashlight, hold M map, 1 survivor, 2 monster, N dark sight (monster), H hide, Esc mouse";
            // Readable on a sharp screen: the text grows with the Game view.
            float scale = Mathf.Max(1, Screen.height / 600f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.Label(new Rect(10, 8, Screen.width / scale - 20, 60), text);
            // The gate in view: what holding E does, and how far along it is.
            string line = !string.IsNullOrEmpty(Note) ? Note : GateText;
            if (!string.IsNullOrEmpty(line))
            {
                float w = Screen.width / scale, h = Screen.height / scale;
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, h * 0.62f, w, 24), line, style);
                if (GateProgress > 0 && GateProgress < 1)
                {
                    var bar = new Rect(w / 2 - 100, h * 0.62f + 26, 200, 8);
                    GUI.Box(bar, GUIContent.none);
                    GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * GateProgress, bar.height - 2), Texture2D.whiteTexture);
                }
            }
            if (Monster) return;
            var frame = new Rect(10, Screen.height / scale - 24, 160, 10);
            GUI.Box(frame, GUIContent.none);
            float fill = stamina.Fraction(Tuning);
            var previous = GUI.color;
            GUI.color = fill < 0.34f ? new Color(0.9f, 0.35f, 0.2f) : new Color(0.85f, 0.85f, 0.8f);
            GUI.DrawTexture(new Rect(frame.x + 1, frame.y + 1, (frame.width - 2) * Mathf.Clamp01(fill), frame.height - 2), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // The drawing with a red dot at the walker and a short line in the view direction. The picture is scaled once to
        // the whole pixels it fills (90% of the view's height, or of its width when that is smaller) and drawn 1:1, so a large
        // picture stays sharp; it is scaled again when the view changes size.
        private void DrawMap()
        {
            GUI.matrix = Matrix4x4.identity;
            if (!MapFor(Screen.width, Screen.height, out var frame)) return;
            GUI.DrawTexture(frame, mapShown);
            var dot = MapDot(frame, transform.position);
            float size = Mathf.Max(1, Screen.height / 600f);
            var previous = GUI.color;
            GUI.color = Color.red;
            GUIUtility.RotateAroundPivot(yaw, dot);
            GUI.DrawTexture(new Rect(dot.x - 1.5f * size, dot.y - 22 * size, 3 * size, 22 * size), Texture2D.whiteTexture);
            GUI.matrix = Matrix4x4.identity;
            GUI.DrawTexture(new Rect(dot.x - 6 * size, dot.y - 6 * size, 12 * size, 12 * size), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public Texture2D MapShown => mapShown;

        // The frame of the map in a view of this size, with the scaled picture ready in MapShown; false without a picture.
        public bool MapFor(int viewWidth, int viewHeight, out Rect frame)
        {
            frame = default;
            if (mapPicture == null || viewWidth <= 0 || viewHeight <= 0) return false;
            float scale = Mathf.Min(viewHeight * 0.9f / mapPicture.height, viewWidth * 0.9f / mapPicture.width);
            int width = Mathf.Max(1, Mathf.RoundToInt(mapPicture.width * scale)), height = Mathf.Max(1, Mathf.RoundToInt(mapPicture.height * scale));
            frame = new Rect(Mathf.Round((viewWidth - width) / 2f), Mathf.Round((viewHeight - height) / 2f), width, height);
            if (mapShown == null || mapShown.width != width || mapShown.height != height)
            {
                if (mapShown != null) Destroy(mapShown);
                mapShown = Shrink(mapPicture, width, height);
            }
            return true;
        }

        // Where a world point lies on the map frame: the drawing's pixel (x0 + x * k, y0 - z * k), scaled to the frame.
        public Vector2 MapDot(Rect frame, Vector3 world)
        {
            float sx = frame.width / mapPicture.width, sy = frame.height / mapPicture.height;
            return new Vector2(frame.x + (MapPlace.x + world.x * MapPlace.z) * sx, frame.y + (MapPlace.y - world.z * MapPlace.z) * sy);
        }

        // Area average: every new pixel is the mean of the source pixels it covers, with partial pixels weighted.
        private static Texture2D Shrink(Texture2D source, int width, int height)
        {
            var from = source.GetPixels32();
            int sw = source.width, sh = source.height;
            var result = new Color32[width * height];
            float fx = (float)sw / width, fy = (float)sh / height;
            var row = new Vector4[width];
            for (int y = 0; y < height; y++)
            {
                Array.Clear(row, 0, width);
                float y0 = y * fy, y1 = y0 + fy;
                for (int sy = (int)y0; sy < Mathf.Min(sh, Mathf.CeilToInt(y1)); sy++)
                {
                    float wy = Mathf.Min(y1, sy + 1) - Mathf.Max(y0, sy);
                    if (wy <= 0) continue;
                    int line = sy * sw;
                    for (int x = 0; x < width; x++)
                    {
                        float x0 = x * fx, x1 = x0 + fx;
                        var sum = row[x];
                        for (int sx = (int)x0; sx < Mathf.Min(sw, Mathf.CeilToInt(x1)); sx++)
                        {
                            float w = (Mathf.Min(x1, sx + 1) - Mathf.Max(x0, sx)) * wy;
                            var c = from[line + sx];
                            sum += new Vector4(c.r, c.g, c.b, c.a) * w;
                        }
                        row[x] = sum;
                    }
                }
                float area = fx * fy;
                for (int x = 0; x < width; x++)
                {
                    var c = row[x] / area;
                    result[y * width + x] = new Color32((byte)Mathf.Clamp(c.x + 0.5f, 0, 255), (byte)Mathf.Clamp(c.y + 0.5f, 0, 255),
                        (byte)Mathf.Clamp(c.z + 0.5f, 0, 255), (byte)Mathf.Clamp(c.w + 0.5f, 0, 255));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(result);
            texture.Apply(false);
            return texture;
        }
    }
}
#endif
