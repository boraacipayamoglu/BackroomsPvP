using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    internal struct SecurityAccessState : INetworkSerializable, IEquatable<SecurityAccessState>
    {
        public ulong Carrier;
        public Vector3 CardPosition;
        public byte OpenDoors;
        public bool Lost;
        public bool CanPickUp => !Lost && Carrier == ulong.MaxValue;
        public static SecurityAccessState At(Vector3 position) => new SecurityAccessState { Carrier = ulong.MaxValue, CardPosition = position };
        public bool IsOpen(int door) => (OpenDoors & (1 << door)) != 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Carrier);
            serializer.SerializeValue(ref CardPosition);
            serializer.SerializeValue(ref OpenDoors);
            serializer.SerializeValue(ref Lost);
        }

        public bool Equals(SecurityAccessState other) => Carrier == other.Carrier &&
            CardPosition.Equals(other.CardPosition) && OpenDoors == other.OpenDoors && Lost == other.Lost;
    }

    public sealed partial class RoomTestRun
    {
        public SecurityAccessLayout Security;
        private readonly NetworkVariable<SecurityAccessState> security = new NetworkVariable<SecurityAccessState>(
            SecurityAccessState.At(default), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Vector3 cardStand, baseCardStand, lastCardCarrierFeet;
        private Renderer cardView;
        private Renderer[] securityDoorViews;
        public bool HasSecurityCard(ulong player) => PvpRunning && cardView != null && player != ulong.MaxValue && security.Value.Carrier == player;

        private void SpawnSecurityAccess()
        {
            if (Security == null || !Security.HasBindings(this)) return;
            baseCardStand = Security.Card.transform.position;
            var floor = Session.Rooms.ShownLayout;
            cardStand = floor != null ? floor.CardStand.position : baseCardStand;
            cardView = Security.Card.GetComponent<Renderer>();
            securityDoorViews = new Renderer[SecurityAccessLayout.DoorCount];
            for (int i = 0; i < securityDoorViews.Length; i++) securityDoorViews[i] = Security.Doors[i].GetComponent<Renderer>();
            security.OnValueChanged += SecurityChanged;
            ResetSecurityAccess();
            DrawSecurityAccess(security.Value);
        }

        private void DespawnSecurityAccess()
        {
            if (cardView == null) return;
            security.OnValueChanged -= SecurityChanged;
            DrawSecurityAccess(SecurityAccessState.At(baseCardStand));
            SetSecurityVisible(Security.Card, cardView, false);
            cardView = null;
            securityDoorViews = null;
        }

        private void ResetSecurityAccess(bool nextFloor = false)
        {
            if (!IsServer || cardView == null) return;
            var next = SecurityAccessState.At(cardStand);
            if (nextFloor)
            {
                ulong carrier = security.Value.Carrier;
                if (acceptedJourneyRoster.TryGetConnection(carrier, out var rider) &&
                    rider.Mode == JourneyConnectionMode.RoundPlayer && rider.OriginalRole == JourneyRosterRole.Survivor &&
                    NetworkManager.ConnectedClients.ContainsKey(carrier))
                    next.Carrier = carrier;
                else
                    next.Lost = true;
            }
            security.Value = next;
        }

        private void SecurityChanged(SecurityAccessState before, SecurityAccessState after) => DrawSecurityAccess(after);

        private void DrawSecurityAccess(SecurityAccessState state)
        {
            if (cardView == null) return;
            bool onFloor = PvpRunning && state.CanPickUp;
            Security.Card.transform.position = state.CardPosition;
            SetSecurityVisible(Security.Card, cardView, onFloor);
            for (int i = 0; i < securityDoorViews.Length; i++) SetSecurityVisible(Security.Doors[i], securityDoorViews[i], !state.IsOpen(i));
        }

        private static void SetSecurityVisible(BoxCollider hit, Renderer view, bool visible)
        {
            hit.enabled = visible;
            view.enabled = visible;
        }

        private void UpdateSecurityAccess()
        {
            if (!IsServer || cardView == null || !HasSecurityCard(security.Value.Carrier)) return;
            ulong carrier = security.Value.Carrier;
            if (NetworkManager.ConnectedClients.TryGetValue(carrier, out var client) && client.PlayerObject != null && client.PlayerObject.IsSpawned)
                lastCardCarrierFeet = client.PlayerObject.transform.position;
            else DropSecurityCardOnServer(carrier, lastCardCarrierFeet);
        }

        internal void DropSecurityCardOnServer(ulong owner, Vector3 feet)
        {
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress || cardView == null ||
                owner == ulong.MaxValue || security.Value.Carrier != owner) return;
            var next = security.Value;
            next.Carrier = ulong.MaxValue;
            next.CardPosition = feet + Vector3.up * 0.25f;
            security.Value = next;
            Physics.SyncTransforms();
        }

        internal string SecurityPrompt(BoxCollider hit, ulong owner)
        {
            if (!PvpRunning || cardView == null || hit == null) return null;
            if (hit == MapPickup && floorMap.Value.Carrier == ulong.MaxValue) return "E: take sector map";
            if (hit == Security.Card && security.Value.CanPickUp) return "E: take security card";
            int door = Array.IndexOf(Security.Doors, hit);
            if (door < 0 || security.Value.IsOpen(door)) return null;
            return HasSecurityCard(owner) ? "E: unlock security door" : "Locked: security card required";
        }

        internal void TryUseSecurityAccessOnServer(LanPlayer player, BoxCollider hit)
        {
            if (!IsServer || !PvpRunning || cardView == null || hit == null || player == null ||
                AssignedRole(player.OwnerClientId) != VoiceRole.Survivor || !player.Life.IsFree) return;
            var next = security.Value;
            if (hit == MapPickup)
            {
                // A cursed hand takes nothing, the paper map included (the stone puzzle's curse).
                if (floorMap.Value.Carrier == ulong.MaxValue && !player.CursedOnServer)
                    floorMap.Value = new MapLocation(player.OwnerClientId, floorMap.Value.Position);
                return;
            }
            if (hit == Security.Card && next.CanPickUp)
            {
                next.Carrier = player.OwnerClientId;
                lastCardCarrierFeet = player.transform.position;
            }
            else
            {
                int door = Array.IndexOf(Security.Doors, hit);
                if (door < 0 || next.IsOpen(door) || !HasSecurityCard(player.OwnerClientId)) return;
                next.OpenDoors |= (byte)(1 << door);
            }
            security.Value = next;
        }
    }
}
