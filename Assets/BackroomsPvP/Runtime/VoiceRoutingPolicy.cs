using UnityEngine;

namespace BackroomsPvP
{
    public enum VoiceRole { Unknown, Survivor, Monster }
    public enum VoiceLifeState { Unknown, Free, Imprisoned, Eliminated }
    public enum VoiceChannel { Unknown, Proximity, Radio, Party, Camera, Pipe }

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

            if (!CanHear(recipient) || sender.AcousticArea < 0 || sender.AcousticArea != recipient.AcousticArea ||
                !Finite(proximityRange) || proximityRange <= 0f ||
                !Finite(sender.Position) || !Finite(recipient.Position)) return false;

            float distanceSquared = (sender.Position - recipient.Position).sqrMagnitude;
            float rangeSquared = proximityRange * proximityRange;
            return Finite(distanceSquared) && Finite(rangeSquared) && distanceSquared <= rangeSquared;
        }

        // A voice out of a pipe (decision 135). The host has already seen that the speaker, a free survivor, stands at the pipe's
        // other end.
        public static bool HearsPipe(VoiceParticipant sender, VoiceParticipant recipient, Vector3 mouth) =>
            sender.ClientId != recipient.ClientId && IsSpeakingSurvivor(sender) && sender.LifeState == VoiceLifeState.Free && HearsAtPipe(recipient, mouth);

        // What sounds at the opening of a pipe, a voice or a knock, is for everybody alive near it, in whatever sector they stand.
        public static bool HearsAtPipe(VoiceParticipant listener, Vector3 mouth) => HearsAt(listener, mouth, StoneRules.PipeHears);

        // A sound at a place, for everybody alive within that many metres of it, in whatever sector they stand. A height does not
        // count.
        public static bool HearsAt(VoiceParticipant listener, Vector3 at, float metres)
        {
            if (!CanHear(listener) || !Finite(at) || !Finite(listener.Position) || !Finite(metres) || metres <= 0) return false;
            float x = listener.Position.x - at.x, z = listener.Position.z - at.z;
            return x * x + z * z <= metres * metres;
        }

        private static bool CanHear(VoiceParticipant participant) => IsSpeakingSurvivor(participant) ||
            participant.Role == VoiceRole.Monster && participant.LifeState == VoiceLifeState.Free;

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
