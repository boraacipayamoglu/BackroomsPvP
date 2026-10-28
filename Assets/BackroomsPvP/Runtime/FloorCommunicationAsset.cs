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
        [NonSerialized] private bool built,supported;
        [NonSerialized] private FloorCommunicationDefinition snapshot;
        [NonSerialized] private string problem;

        private void Invalidate() { built=false;supported=false;snapshot=null;problem=null; }
        private void OnValidate() => Invalidate();
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() => Invalidate();

        public bool TryGetDefinition(out FloorCommunicationDefinition definition,out string error)
        {
            if(!built)
            {
                if(acousticRegions==null || radioLinks==null || acousticRegions.Length>64770 || radioLinks.Length>32131)
                    problem="Provide explicit bounded acoustic-region and radio-link arrays.";
                else
                {
                    var regions=new FloorAcousticRegion[acousticRegions.Length];
                    var links=new FloorRadioLink[radioLinks.Length];
                    for(int i=0;i<regions.Length;i++)regions[i]=new FloorAcousticRegion(acousticRegions[i].room,acousticRegions[i].area);
                    for(int i=0;i<links.Length;i++)links[i]=new FloorRadioLink(radioLinks[i].first,radioLinks[i].second);
                    FloorCommunicationDefinition.TryCreate(roomIds,regions,links,out snapshot,out problem);
                }
                supported=snapshot!=null && MatchesCurrentFootprint(snapshot);built=true;
            }
            definition=snapshot;error=problem;return definition!=null;
        }
        // Until spatial coverage and packet parsing migrate, a different topology must not partly work.
        public bool TryGetPrototypeDefinition(out FloorCommunicationDefinition definition)
        {
            if(TryGetDefinition(out definition,out _) && supported)return true;
            definition=null;return false;
        }
        private static bool MatchesCurrentFootprint(FloorCommunicationDefinition value)
        {
            if(value.RoomCount!=3 || value.AcousticAreaCount!=3 || value.AcousticRegionCount!=3 || value.RadioLinkCount!=2 ||
                !value.HasRadioLink(1,2) || !value.HasRadioLink(2,3))return false;
            for(int room=1;room<=3;room++)if(!value.ContainsRegion(room,room))return false;
            return true;
        }
    }
}
