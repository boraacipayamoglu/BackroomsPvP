using UnityEngine;

namespace BackroomsPvP
{
    public enum VoiceRole { Unknown, Survivor, Monster }
    public enum VoiceLifeState { Unknown, Free, Imprisoned, Eliminated }
    public enum VoiceChannel { Unknown, Proximity, Radio, Party, Camera }

    // Integration must construct these snapshots from server-owned player state.
    // They are not client claims, and this type does not assign gameplay roles.
    public readonly struct VoiceParticipant
    {
        public readonly ulong ClientId;
        public readonly VoiceRole Role;
        public readonly VoiceLifeState LifeState;
        public readonly int Room;
        public readonly int AcousticArea;
        public readonly Vector3 Position;

        public VoiceParticipant(ulong clientId, VoiceRole role, VoiceLifeState lifeState,
            int room, int acousticArea, Vector3 position)
        {
            ClientId = clientId;
            Role = role;
            LifeState = lifeState;
            Room = room;
            AcousticArea = acousticArea;
            Position = position;
        }
    }

    public static class VoiceRoutingPolicy
    {
        // Provisional test setting, not a confirmed gameplay balance value.
        public const float DefaultProximityRange = 8f;

        public static bool CanReceive(VoiceParticipant sender, VoiceParticipant recipient,
            VoiceChannel channel, float proximityRange = DefaultProximityRange)
            => CanReceive(sender,recipient,channel,FloorCommunicationDefinition.ThreeRoomPrototype,proximityRange);

        public static bool CanReceive(VoiceParticipant sender,VoiceParticipant recipient,VoiceChannel channel,
            FloorCommunicationDefinition definition,float proximityRange=DefaultProximityRange)
        {
            if (definition==null || sender.ClientId == recipient.ClientId || !IsSpeakingSurvivor(sender)) return false;

            if (channel == VoiceChannel.Radio)
            {
                return IsSpeakingSurvivor(recipient) &&
                       definition.HasRadioLink(sender.Room,recipient.Room);
            }
            if (channel != VoiceChannel.Proximity) return false;

            bool canHear = IsSpeakingSurvivor(recipient) ||
                           (recipient.Role == VoiceRole.Monster && recipient.LifeState == VoiceLifeState.Free);
            if (!canHear || sender.AcousticArea < 0 || sender.AcousticArea != recipient.AcousticArea ||
                !Finite(proximityRange) || proximityRange <= 0f ||
                !Finite(sender.Position) || !Finite(recipient.Position)) return false;

            float distanceSquared = (sender.Position - recipient.Position).sqrMagnitude;
            float rangeSquared = proximityRange * proximityRange;
            return Finite(distanceSquared) && Finite(rangeSquared) && distanceSquared <= rangeSquared;
        }

        private static bool IsSpeakingSurvivor(VoiceParticipant participant)
        {
            return participant.Role == VoiceRole.Survivor &&
                   (participant.LifeState == VoiceLifeState.Free ||
                    participant.LifeState == VoiceLifeState.Imprisoned);
        }

        private static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
        private static bool Finite(Vector3 value) { return Finite(value.x) && Finite(value.y) && Finite(value.z); }
    }
}
