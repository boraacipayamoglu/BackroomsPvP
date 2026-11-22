using UnityEngine;

namespace BackroomsPvP
{
    // Template geometry checks remain fixed; live voice uses the bound communication footprint.
    public sealed class RoomLayout : MonoBehaviour
    {
        public RoomSpawnSet Spawns;
        public FloorContentAsset Content;
        public PvpEntrySet PvpEntries;
        public CctvCameraSet CctvCameras;
        public RoomCaptureSet Captures;
        public RoomVoiceBounds VoiceBounds;
        public FloorCommunicationAsset Communication;
        public FloorCommunicationAsset FloorTwoCommunication;
        public RoomVoiceBounds FloorTwoVoiceBounds;
        public GameObject FloorTwoSigns;
        public JourneyFloorLayout FloorTwoLayout;
        public PrototypeLevelLayout Level;
        public const float RoomWidth = 10f, HalfDepth = 5f, DoorHalfWidth = 1.5f;

        public static int RoomAt(Vector3 position)
        {
            if (!Finite(position.x) || !Finite(position.y) || !Finite(position.z) ||
                position.x < -15 || position.x > 15 || position.z < -HalfDepth ||
                position.z > HalfDepth || position.y < -1 || position.y > 4) return 0;
            return position.x < -5 ? 1 : position.x < 5 ? 2 : 3;
        }

        public static int AreaForRoom(int room) => FloorCommunicationDefinition.ThreeRoomPrototype.TryGetSingleAcousticArea(room,out int area) ? area : -1;

        public bool TryGetContentIdentity(out FloorContentIdentity identity)
        {
            identity=null;return isActiveAndEnabled && Content!=null && Content.TryGetCurrentIdentity(out identity);
        }
        public bool TryGetContentIdentity(int floor, out FloorContentIdentity identity) =>
            floor == 2 && FloorTwoLayout != null ? FloorTwoLayout.TryGetIdentity(out identity) : TryGetContentIdentity(out identity);

        public bool HasValidCommunication => TryGetCommunication(out _);
        public bool TryGetCommunication(out FloorCommunicationDefinition definition)
        {
            definition=null;
            if (!isActiveAndEnabled || Communication == null || !Communication.TryGetPrototypeDefinition(out definition))
                return false;
            if (!OwnsVoiceBounds || VoiceBounds.Matches(definition)) return true;
            definition = null;
            return false;
        }

        public bool TryGetCommunication(int floor, out FloorCommunicationDefinition definition)
        {
            if (!UsesFloorTwoVoice(floor)) return TryGetCommunication(out definition);
            definition = null;
            if (!OwnsBounds(FloorTwoVoiceBounds) || !FloorTwoVoiceBounds.IsValid || !FloorTwoVoiceBounds.HasAuthoredRegions ||
                FloorTwoCommunication == null || !FloorTwoCommunication.TryGetSameSectorDefinition(4, out var candidate) ||
                !FloorTwoVoiceBounds.Matches(candidate)) return false;
            definition = candidate;
            return true;
        }

        private bool UsesFloorTwoVoice(int floor) => floor == 2 &&
            (FloorTwoCommunication != null || FloorTwoVoiceBounds != null || FloorTwoSigns != null);

        public bool TryGetVoiceProfile(Vector3 feet,out int room,out int area)
            => TryGetVoiceProfile(feet, 0, out room, out area);

        public bool TryGetVoiceProfile(Vector3 feet, int floor, out int room, out int area)
        {
            room=0;area=-1;
            var bounds = UsesFloorTwoVoice(floor) ? FloorTwoVoiceBounds : VoiceBounds;
            if (!TryGetCommunication(floor, out var definition) || !OwnsBounds(bounds) ||
                !bounds.TryGetRegion(feet, out int found, out int acoustic)) return false;
            if (found == 0) return true;
            if (!bounds.HasAuthoredRegions && !definition.TryGetSingleAcousticArea(found, out acoustic)) return false;
            room = found;
            area = acoustic;
            return true;
        }

        private bool OwnsBounds(RoomVoiceBounds bounds) => isActiveAndEnabled && bounds != null &&
            bounds.transform != transform && bounds.transform.IsChildOf(transform);
        private bool OwnsVoiceBounds => OwnsBounds(VoiceBounds);
        public bool HasValidVoiceBounds => OwnsVoiceBounds && VoiceBounds.IsValid;

        public bool TryGetVoiceRoom(Vector3 feet, out int room)
        {
            room = 0;
            var bounds = FloorTwoLayout != null && FloorTwoLayout.Showing ? FloorTwoVoiceBounds : VoiceBounds;
            return OwnsBounds(bounds) && bounds.TryGetRegion(feet, out room, out _);
        }

        public bool TryGetSpawnPosition(int slot, out Vector3 position)
        {
            position = default;
            return isActiveAndEnabled && Spawns != null && Spawns.transform.IsChildOf(transform) &&
                Spawns.transform != transform && Spawns.TryGetPosition(slot, out position);
        }

        public bool TryGetCctvPose(int index, out Vector3 position, out Quaternion rotation)
        {
            position = default; rotation = Quaternion.identity;
            return isActiveAndEnabled && CctvCameras != null && CctvCameras.transform != transform &&
                CctvCameras.transform.IsChildOf(transform) && CctvCameras.TryGetPose(index,out position,out rotation);
        }

        public bool TryGetCctvSignal(int index,out Vector3 position)
        {
            position=default;
            return isActiveAndEnabled && CctvCameras!=null && CctvCameras.transform!=transform &&
                CctvCameras.transform.IsChildOf(transform) && CctvCameras.TryGetSignal(index,out position);
        }

        public bool TryGetHoldingPosition(int index,out Vector3 position)
        {
            position=default;
            return isActiveAndEnabled && Captures!=null && Captures.transform!=transform &&
                Captures.transform.IsChildOf(transform) && Captures.TryGetPosition(index,out position);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
