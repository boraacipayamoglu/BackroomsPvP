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
        // The new Floor 1 (decision 128): its own layout and voice areas. Its three sectors have no radio (decision 135).
        public FloorCommunicationAsset NewFloorCommunication;
        public RoomVoiceBounds NewFloorVoiceBounds;
        public JourneyFloorLayout NewFloorLayout;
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
        // The content of a layout (FloorLayouts): an authored layout's own identity, or today's Floor 1.
        public bool TryGetContentIdentity(int layout, out FloorContentIdentity identity) =>
            LayoutFor(layout) is { } authored ? authored.TryGetIdentity(out identity) : TryGetContentIdentity(out identity);

        // The authored layout behind a layout ID (FloorLayouts); null for today's Floor 1.
        public JourneyFloorLayout LayoutFor(int layout) =>
            layout == FloorLayouts.Ventilation ? FloorTwoLayout : layout == FloorLayouts.NewFloorOne ? NewFloorLayout : null;
        // The authored layout that is showing, or null while today's Floor 1 shows.
        // The scene has just loaded and nothing has moved: each layout learns today's places of the objects it moves.
        private void Awake()
        {
            if (FloorTwoLayout != null) FloorTwoLayout.RememberHome();
            if (NewFloorLayout != null) NewFloorLayout.RememberHome();
        }

        public JourneyFloorLayout ShownLayout => FloorTwoLayout != null && FloorTwoLayout.Showing ? FloorTwoLayout :
            NewFloorLayout != null && NewFloorLayout.Showing ? NewFloorLayout : null;
        public byte IdOf(JourneyFloorLayout layout) =>
            layout == null ? FloorLayouts.Base : layout == FloorTwoLayout ? FloorLayouts.Ventilation :
            layout == NewFloorLayout ? FloorLayouts.NewFloorOne : FloorLayouts.Base;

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

        public bool TryGetCommunication(int layout, out FloorCommunicationDefinition definition)
        {
            if (layout == FloorLayouts.NewFloorOne)
            {
                definition = null;
                if (!OwnsBounds(NewFloorVoiceBounds) || !NewFloorVoiceBounds.IsValid || !NewFloorVoiceBounds.HasAuthoredRegions ||
                    NewFloorCommunication == null || !NewFloorCommunication.TryGetNoRadioDefinition(3, out var sectors) ||
                    !NewFloorVoiceBounds.Matches(sectors)) return false;
                definition = sectors;
                return true;
            }
            if (!UsesFloorTwoVoice(layout)) return TryGetCommunication(out definition);
            definition = null;
            if (!OwnsBounds(FloorTwoVoiceBounds) || !FloorTwoVoiceBounds.IsValid || !FloorTwoVoiceBounds.HasAuthoredRegions ||
                FloorTwoCommunication == null || !FloorTwoCommunication.TryGetSameSectorDefinition(4, out var candidate) ||
                !FloorTwoVoiceBounds.Matches(candidate)) return false;
            definition = candidate;
            return true;
        }

        private bool UsesFloorTwoVoice(int layout) => layout == FloorLayouts.Ventilation &&
            (FloorTwoCommunication != null || FloorTwoVoiceBounds != null || FloorTwoSigns != null);

        public bool TryGetVoiceProfile(Vector3 feet,out int room,out int area)
            => TryGetVoiceProfile(feet, 0, out room, out area);

        public bool TryGetVoiceProfile(Vector3 feet, int layout, out int room, out int area)
        {
            room=0;area=-1;
            var bounds = BoundsFor(layout);
            if (!TryGetCommunication(layout, out var definition) || !OwnsBounds(bounds) ||
                !bounds.TryGetRegion(feet, out int found, out int acoustic)) return false;
            if (found == 0) return true;
            if (!bounds.HasAuthoredRegions && !definition.TryGetSingleAcousticArea(found, out acoustic)) return false;
            room = found;
            area = acoustic;
            return true;
        }

        // The voice areas of a layout (FloorLayouts).
        private RoomVoiceBounds BoundsFor(int layout) => layout == FloorLayouts.NewFloorOne ? NewFloorVoiceBounds :
            UsesFloorTwoVoice(layout) ? FloorTwoVoiceBounds : VoiceBounds;

        private bool OwnsBounds(RoomVoiceBounds bounds) => isActiveAndEnabled && bounds != null &&
            bounds.transform != transform && bounds.transform.IsChildOf(transform);
        private bool OwnsVoiceBounds => OwnsBounds(VoiceBounds);
        public bool HasValidVoiceBounds => OwnsVoiceBounds && VoiceBounds.IsValid;

        public bool TryGetVoiceRoom(Vector3 feet, out int room)
        {
            room = 0;
            var bounds = BoundsFor(IdOf(ShownLayout));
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
