using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Saved inspection paths only; this is neither procedural runtime generation nor AI navigation.
    public sealed class FacilityLevelLayout : MonoBehaviour
    {
        [Serializable] public sealed class Walk { public string Name; public Transform[] Points; }
        public SecurityFloorMap SecurityMap;
        public bool IsLabyrinth;
        public Transform[] Circuit;
        public Walk[] Walks;
        public Transform SymbolsFeet,TranslationFeet,CodeFeet,SwitchFeet,FuseFeet,SecurityFeet;
        public Vector2Int[] Cells;
        public bool HasBindings
        {
            get
            {
                bool Owns(Transform p)=>p!=null && p.IsChildOf(transform) && p!=transform && p.gameObject.activeInHierarchy &&
                    float.IsFinite(p.position.x) && float.IsFinite(p.position.z) && Mathf.Abs(p.position.y-0.1f)<0.01f;
                if(!isActiveAndEnabled || Circuit==null || Circuit.Length<10 || Walks==null || Walks.Length!=8 || Cells==null || Cells.Length<(IsLabyrinth ? 30 : 40))return false;
                foreach(var p in Circuit)if(!Owns(p))return false;
                foreach(var walk in Walks)
                { if(walk==null || string.IsNullOrEmpty(walk.Name) || walk.Points==null || walk.Points.Length<2)return false;
                    foreach(var p in walk.Points)if(!Owns(p))return false; }
                foreach(var p in new[]{SymbolsFeet,TranslationFeet,CodeFeet,SwitchFeet,FuseFeet,SecurityFeet})if(!Owns(p))return false;
                return true;
            }
        }
        private void OnDrawGizmosSelected()
        {
            if(Circuit==null)return;Gizmos.color=Color.cyan;
            for(int i=1;i<Circuit.Length;i++)if(Circuit[i]!=null && Circuit[i-1]!=null)
                Gizmos.DrawLine(Circuit[i-1].position,Circuit[i].position);
        }
    }
}
