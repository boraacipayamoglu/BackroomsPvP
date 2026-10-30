using System;

namespace BackroomsPvP
{
    // Stable technical IDs, independent of scene paths, display names and Unity object identity.
    public sealed class FloorContentIdentity
    {
        public const string BaseLayout="base";
        public const int MaximumFloorLength=32,MaximumLayoutLength=24,MaximumTagLength=57;
        public string FloorId { get; }
        public string LayoutId { get; }
        // Preserve the established base-layout result tag. Other layouts have an unambiguous suffix.
        public string ResultTag { get; }
        private FloorContentIdentity(string floor,string layout)
        {FloorId=floor;LayoutId=layout;ResultTag=layout==BaseLayout?floor:floor+"/"+layout;}
        private static bool Alphanumeric(char c)=>(c>='a' && c<='z') || (c>='0' && c<='9');
        private static bool ValidId(string value,int maximum)
        {
            if(string.IsNullOrEmpty(value) || value.Length>maximum || !Alphanumeric(value[0]) || !Alphanumeric(value[value.Length-1]))return false;
            foreach(char c in value)if(!Alphanumeric(c) && c!='-' && c!='_')return false;
            return true;
        }
        public static bool TryCreate(string floor,string layout,out FloorContentIdentity identity)
        {
            identity=null;
            if(!ValidId(floor,MaximumFloorLength) || !ValidId(layout,MaximumLayoutLength))return false;
            identity=new FloorContentIdentity(floor,layout);return true;
        }
        public static bool TryParseResultTag(string tag,out FloorContentIdentity identity)
        {
            identity=null;
            if(string.IsNullOrEmpty(tag) || tag.Length>MaximumTagLength)return false;
            int slash=tag.IndexOf('/');
            if(slash<0)return TryCreate(tag,BaseLayout,out identity);
            if(tag.IndexOf('/',slash+1)>=0 || !TryCreate(tag.Substring(0,slash),tag.Substring(slash+1),out var parsed) ||
                !string.Equals(parsed.ResultTag,tag,StringComparison.Ordinal))return false;
            identity=parsed;return true;
        }
    }
}
