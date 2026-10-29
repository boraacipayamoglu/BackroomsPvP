using UnityEngine;

namespace BackroomsPvP
{
    // Authored walk/inspection paths, not navigation AI or gameplay authority.
    public sealed class PrototypeLevelLayout : MonoBehaviour
    {
        public const int RoofLayer=29;
        public Transform Geometry,Roof;
        public Transform Service;
        public FacilityLevelLayout Facility;
        public Transform[] MainRoute,NorthRoute,ObjectiveVisits;
        public Transform[] ServiceRoute,ArchiveRoute,UtilityRoute,GeneratorRoute;
        public bool HasBaseBindings => Owns(Geometry) && Owns(Roof) && Valid(MainRoute,2) && Valid(NorthRoute,2) && Valid(ObjectiveVisits,10);
        public bool HasBindings => HasBaseBindings && Owns(Service) && Valid(ServiceRoute,2) &&
            Valid(ArchiveRoute,2) && Valid(UtilityRoute,2) && Valid(GeneratorRoute,2);
        public Transform[][] Routes => new[]{MainRoute,NorthRoute,ServiceRoute,ArchiveRoute,UtilityRoute,GeneratorRoute};
        private bool Owns(Transform value) => value!=null && value!=transform && value.IsChildOf(transform);
        private bool Valid(Transform[] points,int minimum)
        {
            if(points==null || points.Length<minimum)return false;
            foreach(var point in points)
                if(!Owns(point) || !Finite(point.position) || Mathf.Abs(point.position.y-0.1f)>0.01f)return false;
            return true;
        }
        private static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsInfinity(p.x) &&
            !float.IsNaN(p.y) && !float.IsInfinity(p.y) && !float.IsNaN(p.z) && !float.IsInfinity(p.z);
        private void OnDrawGizmosSelected()
        {
            void Draw(Transform[] points,Color color)
            {
                if(points==null)return;Gizmos.color=color;
                for(int i=0;i<points.Length;i++)if(points[i]!=null)
                {
                    Gizmos.DrawWireSphere(points[i].position+Vector3.up*0.1f,0.3f);
                    if(i>0 && points[i-1]!=null)Gizmos.DrawLine(points[i-1].position+Vector3.up*0.1f,points[i].position+Vector3.up*0.1f);
                }
            }
            Draw(MainRoute,Color.cyan);Draw(NorthRoute,Color.yellow);
            Draw(ServiceRoute,new Color(1,0.5f,0));Draw(ArchiveRoute,Color.green);
            Draw(UtilityRoute,Color.magenta);Draw(GeneratorRoute,Color.red);
        }
    }
}
