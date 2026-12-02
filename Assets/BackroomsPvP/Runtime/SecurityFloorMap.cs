using UnityEngine;

namespace BackroomsPvP
{
    // A saved public diagram. No Update, player tracking, live objectives or gameplay authority.
    public sealed class SecurityFloorMap : MonoBehaviour
    {
        // Keep the authored anchor and its editor references. The playable pickup replaces the wall display.
        private void Awake()
        {
            foreach (var panel in GetComponentsInChildren<Renderer>(true)) panel.enabled = false;
        }

        public FacilityLevelLayout Owner;
        public Renderer Face;
        public Texture2D Diagram;
        public TextMesh Title,Legend,Note;
        public TextMesh[] Markers;
        public string GeometryFingerprint;
        public bool HasBindings
        {
            get
            {
                bool Owns(Component part)=>part!=null && part.transform!=transform && part.transform.IsChildOf(transform) && part.gameObject.activeInHierarchy;
                if(!isActiveAndEnabled || Owner==null || Owner.SecurityMap!=this || transform==Owner.transform || !transform.IsChildOf(Owner.transform) ||
                    !Owns(Face) || Diagram==null || Diagram.width!=1800 || Diagram.height!=1800 || Face.sharedMaterial==null ||
                    Face.sharedMaterial.GetTexture("_BaseMap")!=Diagram || !Owns(Title) || !Owns(Legend) || !Owns(Note) ||
                    Markers==null || Markers.Length!=11 || GeometryFingerprint==null || GeometryFingerprint.Length!=64)return false;
                if(Title==Legend || Title==Note || Legend==Note)return false;
                for(int i=0;i<Markers.Length;i++)
                {if(!Owns(Markers[i]) || Markers[i]==Title || Markers[i]==Legend || Markers[i]==Note)return false;
                    for(int j=0;j<i;j++)if(Markers[i]==Markers[j])return false;}
                return GetComponentsInChildren<Collider>(true).Length==0;
            }
        }
    }
}
