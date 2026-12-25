using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // What took the stun gun's bolt.
    public enum BoltEnd : byte { Nothing, Wall, Friend, Monster }

    // The stun gun (decision 137): one shot, which stops the monster for three seconds. The hand of the shooter's computer raises the gun and
    // fires (GunPress). What the shooter sees counts: the computer tells the host where its picture shows everybody, and the host looks up
    // where they really stood when they were there, at most 0.6 seconds ago, and checks the shot at those places (RoomStun.cs).
    public sealed partial class LanPlayer
    {
        private const double ShotWait = 0.6;             // owner: after a shot the gun stays up until the host answers, but not longer
        private const float RaiseSlack = 0.15f;          // host: the news of a raised gun may come later than the shot by so much

        // Owner.
        private GunPress gun; private bool gunByMouse, gunDown;
        private double gunShotUntil; private int gunLowered = -1;      // the frame in which E lowered it: that press does nothing else
        private double gunOld; private bool gunKnown; private uint gunLife;      // the host's raise before this one, whether it knows of this one, and the life in which it began

        // Host: where this body and its eye were in the last physics steps.
        private struct Past { public double At; public Vector3 Feet, Eye; public float Height; }
        private readonly Past[] past = new Past[Mathf.CeilToInt((float)FindRules.PastSeconds * 50) + 2];
        private int pastNext;

        private readonly NetworkVariable<double> stunnedUntil = new NetworkVariable<double>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Every computer: the seconds for which the stun gun still holds this monster, by the host's clock.
        internal float StunLeft => IsSpawned && stunnedUntil.Value > 0 ? Mathf.Max(0, (float)(stunnedUntil.Value - NetworkManager.ServerTime.Time)) : 0;
        internal bool Stunned => StunLeft > 0;

        // Owner: the gun is in the hand before the eyes.
        private bool GunShown => gun.Up || Time.timeAsDouble < gunShotUntil && RoomTestRun.Active != null && RoomTestRun.Active.FindOf(OwnerClientId) == FindKind.StunGun;
        // Owner: the hands are at a find, so that E, G and the paper map wait.
        private bool HandsAtFind => findUse.Value.Kind != FindKind.None || GunShown || gunLowered == Time.frameCount;

        // Owner, every frame, before the view turns: what was in the picture is what the shot goes for.
        private void StepGun()
        {
            var run = RoomTestRun.Active; bool holds = StoneAllowed && run.FindOf(OwnerClientId) == FindKind.StunGun;
            bool captured = Application.isFocused && Cursor.lockState == CursorLockMode.Locked, test = false, lower = false;
            var keyboard = Keyboard.current;
#if UNITY_EDITOR || DEBUG
            test = testUseKey.Down; lower = testLower; testLower = false;
#endif
            bool down = usePressed || test, began = down && !gunDown;
            gunDown = down;
            if (began) gunByMouse = usePressed;
            // Esc and a click into another window free the mouse. The button is not down any more then, but nobody has let go of it.
            lower |= gunByMouse && (!captured || keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || captured && keyboard != null && keyboard.eKey.wasPressedThisFrame;
            if (began && holds && Cursed) { findNote = "Your hand is cursed."; findNoteUntil = Time.timeAsDouble + FindNoteSeconds; }
            // A hit takes the gun down, and so does the host when it hears nothing for a moment or refuses the gun. Then it is down in this picture too: letting go
            // of the button fires nothing, and the next press raises it again.
            bool raised = findUse.Value.Kind == FindKind.StunGun && findUse.Value.Began != gunOld;
            if (gun.Up && (gunLife != Life.Epoch || !raised && (gunKnown || gun.Seconds(Time.timeAsDouble) > 1)) || Time.timeAsDouble < gunShotUntil && gunLife != Life.Epoch)
            {
                gun.Clear(); gunShotUntil = 0;
                findNote = "The stun gun is down again.\nLet go of the button and press it once more"; findNoteUntil = Time.timeAsDouble + FindNoteSeconds;
            }
            gunKnown = gun.Up && raised;
            bool busy = !gun.Up && (gateHold.Value.Gate != 0 || stoneHold.Value.Act != StoneAct.None || rescueBegan.Value >= 0 || GunShown), up = gun.Up;
            bool fires = gun.Step(Time.timeAsDouble, began, down, holds && !Cursed && !busy && !CodeWindowOpen && !CctvAllowed, lower);
            if (up && !gun.Up && lower) { gunLowered = Time.frameCount; gateSpent = stoneSpent = true; }
            if (!up && gun.Up)
            {
                findNoteUntil = 0;           // an old line goes when the gun comes up
                gunOld = findUse.Value.Kind == FindKind.StunGun ? findUse.Value.Began : 0; gunLife = Life.Epoch;
            }
            if (fires) Shoot(run);
        }

        private void Shoot(RoomTestRun run)
        {
            gunShotUntil = Time.timeAsDouble + ShotWait;
            var who = new List<ulong>(); var where = new List<Vector3>();
            foreach (var player in run.PlayersShown)
                if (player != null && player != this && player.IsSpawned && who.Count < LanSession.PlayerLimit) { who.Add(player.OwnerClientId); where.Add(player.transform.position); }
            ShootRpc(lookYaw, lookPitch, transform.TransformPoint(ShownEyeOffset), who.ToArray(), where.ToArray(), inputStamp, inputLifeEpoch);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ShootRpc(float yaw, float pitch, Vector3 eye, ulong[] who, Vector3[] where, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !StoneAllowed || !AcceptPlayerInput(stamp, epoch) ||
                !AttackGeometry.ValidAim(yaw, pitch) || !AttackGeometry.Finite(eye.x + eye.y + eye.z) || who == null || where == null || who.Length != where.Length || who.Length > LanSession.PlayerLimit ||
                serverUse != FindKind.StunGun || serverUseHeld < FindRules.RaiseSeconds - RaiseSlack || serverUseEpoch != Life.Epoch || CursedOnServer) return;
            var run = RoomTestRun.Active; int find = run.Finds.Of(OwnerClientId);
            var end = run.BoltOnServer(this, new Ray(StoodOnServer(eye, true).Eye, Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward), who, where, out var taken, out var at);
            if (end == BoltEnd.Monster) taken.StunOnServer(FindRules.StunSeconds);
            run.SoundFindOnServer(FindSound.Shot, PhysicalEye);
#if UNITY_EDITOR || DEBUG
            TestShotRaised = serverUseHeld;
#endif
            ShotRpc((byte)find, end, taken != null ? taken.OwnerClientId : StoneBoard.Nobody, at, stamp);
            // The gun is empty, whatever the bolt met.
            run.UseUpFindOnServer(OwnerClientId);
            PublishFindUse(FindKind.None); useFinished = true;
        }

        // at: where the bolt ended, in the world or from the feet of the one who took it.
        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ShotRpc(byte find, BoltEnd end, ulong taken, Vector3 at, uint stamp)
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpRunning || run.Stamp != stamp) return;
            run.ShowShot(find, end, taken, at);
            if (!IsOwner) return;
            gunShotUntil = 0;
            findNote = end == BoltEnd.Monster ? "Hit. The monster stands still for " + FindRules.StunSeconds + " seconds" :
                (end == BoltEnd.Friend ? "The bolt hit Player " + taken + "." : "The bolt missed.") + "\nThe stun gun is empty";
            findNoteUntil = Time.timeAsDouble + FindNoteSeconds;
        }

        // Host, at the beginning of every physics step.
        private void RecordPastOnServer()
        {
            past[pastNext] = Now;
            pastNext = (pastNext + 1) % past.Length;
        }
        private Past Now => new Past { At = FixedNow, Feet = transform.position, Eye = PhysicalEye, Height = controller.height };
        private void ForgetPastOnServer() => Array.Clear(past, 0, past.Length);

        // Host: how this body stood when its feet (or its eye) were nearest to the place at which another computer's picture shows them. A
        // changed client can name any place: the answer is always one where the body really was a moment ago.
        private Past StoodOnServer(Vector3 seen, bool eye = false)
        {
            var best = Now; float nearest = ((eye ? best.Eye : best.Feet) - seen).sqrMagnitude;
            // From the newest on: for a body that stands still the newest counts.
            for (int i = 1; i <= past.Length; i++)
            {
                var then = past[(pastNext - i + past.Length) % past.Length];
                if (then.At <= 0 || FixedNow - then.At > FindRules.PastSeconds) break;
                float off = ((eye ? then.Eye : then.Feet) - seen).sqrMagnitude;
                if (off < nearest - 0.000001f) { nearest = off; best = then; }
            }
            return best;
        }

        // Host: whether a bolt met this body where it stood in the shooter's picture. along: how far along the view. from: the way from the feet
        // to the place that it met.
        internal bool BoltMeetsOnServer(Ray view, Vector3 seen, float slack, out float enters, out float along, out Vector3 side, out Vector3 from)
        {
            var stood = StoodOnServer(seen); float round = controller.radius;
            bool meets = AttackGeometry.InBolt(view, stood.Feet + Vector3.up * round, stood.Feet + Vector3.up * Mathf.Max(round, stood.Height - round), round, slack, FindRules.ShotMetres, out enters, out side);
            along = Vector3.Dot(side - view.origin, view.direction); from = side - stood.Feet;
            return meets;
        }

        // Host: the monster stands still. A lunge ends here, and a gate falls out of the hands (GateWishOnServer).
        internal void StunOnServer(float seconds)
        {
            if (!IsServer || !IsSpawned || !(seconds > 0)) return;
            stunnedUntil.Value = NetworkManager.ServerTime.Time + seconds;
            if (!(ChaseTuningOrNull() is ChaseTuning tuning) || !lunge.Break(tuning, FixedNow)) return;
            dashAimed = false; PublishLungeReadyAt();
        }

        // The monster's own screen: one flash that fades, then a slow, weak flicker, and the seconds that are left. Slower than three times a
        // second, because faster flashes can hurt people.
        private void DrawStunned()
        {
            float left = StunLeft;
            if (left <= 0 || !GameplayAllowed) return;
            float since = FindRules.StunSeconds - left, flash = Mathf.Clamp01(1 - since / 0.5f), flicker = Mathf.Clamp01(left / 0.5f) * (0.14f + 0.1f * Mathf.Sin(since * 2 * Mathf.PI * 2.4f));
            var before = GUI.color;
            GUI.color = new Color(0.55f, 0.75f, 1, Mathf.Max(0.6f * flash * flash, flicker));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = before;
            GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 82, 380, 34), StunnedLine);
        }
        private string StunnedLine => Stunned ? "The stun gun hit you. You cannot move for " + Mathf.CeilToInt(StunLeft) + " s" : null;

#if UNITY_EDITOR || DEBUG
        private bool testLower;
        // Test driver: a press of E while the gun is up.
        internal void LowerTestGun() { if (Debug.isDebugBuild && IsOwner && IsSpawned) testLower = true; }
        internal bool TestGunUp => gun.Up;
        internal float TestShotRaised { get; private set; }      // host: for how long the gun was up before its last shot
        internal string TestStunnedLine => StunnedLine;
        // Test driver: the shot of a changed client, with any numbers.
        internal void SendTestShot(float yaw, float pitch, Vector3 eye, ulong[] who, Vector3[] where)
        { if (Debug.isDebugBuild && IsOwner && IsSpawned) ShootRpc(yaw, pitch, eye, who, where, inputStamp, inputLifeEpoch); }
#endif
    }
}
