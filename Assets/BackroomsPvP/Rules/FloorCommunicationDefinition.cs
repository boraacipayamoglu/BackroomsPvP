using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace BackroomsPvP
{
    public readonly struct FloorAcousticRegion
    {
        public readonly int Room, Area;
        public FloorAcousticRegion(int room,int area) { Room=room;Area=area; }
    }
    public readonly struct FloorRadioLink
    {
        public readonly int First, Second;
        public FloorRadioLink(int first,int second) { First=first;Second=second; }
    }

    // Owns a validated snapshot of labels/membership/direct links, not spatial volumes or mutable inputs.
    public sealed class FloorCommunicationDefinition
    {
        // Current byte-based voice capacity, not a permanent game-size rule. Room 0/area -1 are unknown.
        public const int MaximumId=254;
        public const int MaximumRadioLinks=MaximumId*(MaximumId+1)/2;
        private readonly HashSet<int> rooms,areas;
        private readonly Dictionary<int,HashSet<int>> regions;
        private readonly HashSet<ulong> links;
        private readonly int regionCount;
        private readonly ulong graphId;
        private FloorCommunicationDefinition(HashSet<int> rooms,HashSet<int> areas,Dictionary<int,HashSet<int>> regions,
            HashSet<ulong> links,int regionCount)
        {
            this.rooms=rooms;this.areas=areas;this.regions=regions;this.links=links;this.regionCount=regionCount;
            var orderedRooms = new List<int>(rooms);
            var orderedLinks = new List<ulong>(links);
            var orderedRegions = new List<ulong>(regionCount);
            foreach (var room in regions)
                foreach (int area in room.Value) orderedRegions.Add(((ulong)(uint)room.Key << 32) | (uint)area);
            orderedRooms.Sort(); orderedRegions.Sort(); orderedLinks.Sort();
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes);
            writer.Write(orderedRooms.Count);
            foreach (int room in orderedRooms) writer.Write(room);
            writer.Write(orderedRegions.Count);
            foreach (ulong region in orderedRegions) writer.Write(region);
            writer.Write(orderedLinks.Count);
            foreach (ulong link in orderedLinks) writer.Write(link);
            graphId = Digest(bytes, writer);
        }

        public ulong FloorVoiceId(FloorContentIdentity content, int floor)
        {
            if (content == null || floor < 0) return 0;
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes);
            writer.Write(graphId);
            writer.Write(content.ResultTag);
            writer.Write(floor);
            return Digest(bytes, writer);
        }

        private static ulong Digest(MemoryStream bytes, BinaryWriter writer)
        {
            writer.Flush();
            bytes.Position = 0;
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(bytes);
            ulong value = 0;
            for (int i = 0; i < sizeof(ulong); i++) value = (value << 8) | hash[i];
            return value == 0 ? 1 : value; // Zero denotes unavailable topology.
        }
        public int RoomCount => rooms.Count;
        public int AcousticAreaCount => areas.Count;
        public int AcousticRegionCount => regionCount;
        public int RadioLinkCount => links.Count;
        public bool ContainsRoom(int id) => rooms.Contains(id);
        public bool ContainsAcousticArea(int id) => areas.Contains(id);
        public bool ContainsRegion(int room,int area) => regions.TryGetValue(room,out var known) && known.Contains(area);
        // Room 0/area -1 is outside coverage. A known room may have no acoustic assignment,
        // so radio can remain available where proximity has no authored region.
        public bool AcceptsSpatialProfile(int room,int area) => room==0 ? area==-1 :
            ContainsRoom(room) && (area==-1 || ContainsRegion(room,area));
        // Compatibility adapter only: spatial selection must supply the area when a room has partitions.
        public bool TryGetSingleAcousticArea(int room,out int area)
        {
            area=-1;
            if(!regions.TryGetValue(room,out var known) || known.Count!=1)return false;
            foreach(int id in known){area=id;return true;}
            return false;
        }
        public bool HasRadioLink(int first,int second) => ContainsRoom(first) && ContainsRoom(second) &&
            links.Contains(Key(first,second));
        private static ulong Key(int first,int second) => ((ulong)(uint)Math.Min(first,second)<<32)|(uint)Math.Max(first,second);

        public static bool TryCreate(int[] roomIds,FloorAcousticRegion[] acousticRegions,FloorRadioLink[] radioLinks,
            out FloorCommunicationDefinition definition,out string error)
        {
            definition=null;error="";
            if(roomIds==null || roomIds.Length==0 || roomIds.Length>MaximumId)
            { error="A playable communication definition needs 1-254 unique rooms.";return false; }
            if(acousticRegions==null || acousticRegions.Length>MaximumId*(MaximumId+1))
            { error="Provide an explicit bounded acoustic-region list; an empty list has no proximity coverage.";return false; }
            if(radioLinks==null || radioLinks.Length>MaximumRadioLinks)
            { error="Provide an explicit bounded radio-link list; an empty list disables radio.";return false; }
            var rooms=new HashSet<int>();var areas=new HashSet<int>();var regions=new Dictionary<int,HashSet<int>>();
            foreach(int id in roomIds)
            {
                if(id<1 || id>MaximumId){error="Room IDs must be 1-254.";return false;}
                if(!rooms.Add(id)){error="Room IDs must be unique.";return false;}
            }
            foreach(var region in acousticRegions)
            {
                if(!rooms.Contains(region.Room) || region.Area<0 || region.Area>MaximumId)
                { error="Acoustic membership needs a known room and an area ID from 0-254.";return false; }
                if(!regions.TryGetValue(region.Room,out var memberships))
                { memberships=new HashSet<int>();regions.Add(region.Room,memberships); }
                if(!memberships.Add(region.Area)){error="Duplicate room/area memberships are invalid.";return false;}
                areas.Add(region.Area);
            }
            var links=new HashSet<ulong>();
            foreach(var link in radioLinks)
            {
                if(!rooms.Contains(link.First) || !rooms.Contains(link.Second))
                { error="Each radio link needs two known room endpoints; equal endpoints explicitly enable radio within that room.";return false; }
                if(!links.Add(Key(link.First,link.Second)))
                { error="Duplicate radio links, including reversed pairs, are invalid.";return false; }
            }
            definition=new FloorCommunicationDefinition(rooms,areas,regions,links,acousticRegions.Length);return true;
        }

        // Legacy technical-arena adapter. Authored floors supply their own explicit graph, including self-links.
        public static FloorCommunicationDefinition ThreeRoomPrototype { get; } = CreatePrototype();
        private static FloorCommunicationDefinition CreatePrototype()
        {
            if(!TryCreate(new[]{1,2,3},new[]{new FloorAcousticRegion(1,1),new FloorAcousticRegion(2,2),new FloorAcousticRegion(3,3)},
                new[]{new FloorRadioLink(1,2),new FloorRadioLink(2,3)},out var definition,out string error))
                throw new InvalidOperationException("Invalid prototype communication definition: "+error);
            return definition;
        }
    }
}
