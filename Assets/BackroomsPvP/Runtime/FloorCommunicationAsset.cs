using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Authoring data only. Consumers receive an immutable copy, never the serialized arrays.
    [CreateAssetMenu(menuName="BackroomsPvP/Floor Communication",fileName="FloorCommunication")]
    public sealed class FloorCommunicationAsset : ScriptableObject, ISerializationCallbackReceiver
    {
        [Serializable] private struct AcousticRegion
        { public int room,area;public AcousticRegion(int room,int area){this.room=room;this.area=area;} }
        [Serializable] private struct RadioLink
        { public int first,second;public RadioLink(int first,int second){this.first=first;this.second=second;} }
        [SerializeField] private int[] roomIds=Array.Empty<int>();
        [SerializeField] private AcousticRegion[] acousticRegions=Array.Empty<AcousticRegion>();
        [SerializeField] private RadioLink[] radioLinks=Array.Empty<RadioLink>();
        [NonSerialized] private bool built;
        [NonSerialized] private int supportedSectorCount;
        [NonSerialized] private FloorCommunicationDefinition snapshot;
        [NonSerialized] private string problem;

        private void Invalidate() { built=false;supportedSectorCount=0;snapshot=null;problem=null; }
        private void OnValidate() => Invalidate();
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() => Invalidate();

        public bool TryGetDefinition(out FloorCommunicationDefinition definition,out string error)
        {
            if(!built)
            {
                if(acousticRegions==null || radioLinks==null || acousticRegions.Length>64770 || radioLinks.Length>FloorCommunicationDefinition.MaximumRadioLinks)
                    problem="Provide explicit bounded acoustic-region and radio-link arrays.";
                else
                {
                    var regions=new FloorAcousticRegion[acousticRegions.Length];
                    var links=new FloorRadioLink[radioLinks.Length];
                    for(int i=0;i<regions.Length;i++)regions[i]=new FloorAcousticRegion(acousticRegions[i].room,acousticRegions[i].area);
                    for(int i=0;i<links.Length;i++)links[i]=new FloorRadioLink(radioLinks[i].first,radioLinks[i].second);
                    FloorCommunicationDefinition.TryCreate(roomIds,regions,links,out snapshot,out problem);
                }
                supportedSectorCount = SupportedSectorCount(snapshot);
                built=true;
            }
            definition=snapshot;error=problem;return definition!=null;
        }
        public bool TryGetPrototypeDefinition(out FloorCommunicationDefinition definition)
            => TryGetSameSectorDefinition(3, out definition);

        internal bool TryGetSameSectorDefinition(int sectors, out FloorCommunicationDefinition definition)
            => TryGetSectors(sectors, sectors, out definition);
        // The same sectors without any radio: the new Floor 1 (decision 135).
        public bool TryGetNoRadioDefinition(int sectors, out FloorCommunicationDefinition definition)
            => TryGetSectors(sectors, 0, out definition);

        private bool TryGetSectors(int sectors, int links, out FloorCommunicationDefinition definition)
        {
            if(TryGetDefinition(out definition,out _) && supportedSectorCount == sectors && definition.RadioLinkCount == links)return true;
            definition=null;return false;
        }
        // Three or four sectors with an area each, and a radio in every sector or in none.
        private static int SupportedSectorCount(FloorCommunicationDefinition value)
        {
            if (value == null) return 0;
            int count = value.RoomCount;
            if ((count != 3 && count != 4) || value.AcousticAreaCount != count ||
                value.AcousticRegionCount != count || value.RadioLinkCount != count && value.RadioLinkCount != 0) return 0;
            for (int room = 1; room <= count; room++)
                if (!value.ContainsRegion(room, room) || value.RadioLinkCount > 0 && !value.HasRadioLink(room, room)) return 0;
            return count;
        }
    }
}
