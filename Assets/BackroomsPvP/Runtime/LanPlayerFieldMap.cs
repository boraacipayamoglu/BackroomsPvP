using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private GameObject heldMap;
        private Material paperMaterial;
        private Transform mapDot;
        private RoomVoiceBounds sheetBounds;
        private Bounds sheetExtent;
        private float mapLift;
#if UNITY_EDITOR || DEBUG
        internal bool TestReadMap;
        internal bool TestMapVisible => heldMap != null && heldMap.activeSelf;
        internal Vector3 TestMarker => mapDot.localPosition;
#endif
        private void UpdateHeldMap()
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.HasFloorMap(OwnerClientId) || !Life.IsFree || CodeWindowOpen ||
                remoteViewMode != 0 || !LocalCamera.enabled || !PuzzleInteractionAllowed)
            {
                if (heldMap != null) ClearHeldMap();
                return;
            }
            bool pressed = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.mKey.isPressed;
#if UNITY_EDITOR || DEBUG
            pressed |= Debug.isDebugBuild && TestReadMap;
#endif
            if (pressed && heldMap == null) CreateHeldMap(run);
            if (heldMap == null) return;
            mapLift = Mathf.MoveTowards(mapLift, pressed ? 1 : 0, Time.unscaledDeltaTime * 4.5f);
            heldMap.SetActive(mapLift > 0);
            if (mapLift <= 0) return;
            float t = Mathf.SmoothStep(0, 1, mapLift);
            heldMap.transform.localPosition = Vector3.Lerp(new Vector3(0,-0.36f,0.28f), new Vector3(0,-0.09f,0.28f), t);
            heldMap.transform.localRotation = Quaternion.Euler(Mathf.Lerp(58,12,t), 0, 0);
            var position = sheetBounds.transform.InverseTransformPoint(transform.position);
            mapDot.localPosition = PaperPoint(position, -0.003f);
        }

        private Vector3 PaperPoint(Vector3 p, float z)
        {
            float x = Mathf.InverseLerp(sheetExtent.min.x,sheetExtent.max.x,p.x);
            float y = Mathf.InverseLerp(sheetExtent.min.z,sheetExtent.max.z,p.z);
            return new Vector3((x-0.5f)*0.245f,(y-0.5f)*0.13f-0.006f,z);
        }

        private void CreateHeldMap(RoomTestRun run)
        {
            sheetBounds = run.MapBounds;
            if (sheetBounds == null || !sheetBounds.TryGetMapExtent(0,out sheetExtent)) return;
            heldMap = new GameObject("Handheld sector map");
            heldMap.transform.SetParent(LocalCamera.transform,false);
            var ink = new Color(0.13f,0.16f,0.15f);
            var cuff = new Color(0.20f,0.22f,0.21f);
            paperMaterial = new Material(run.Session.Rooms.Level.Facility.SecurityMap.Face.sharedMaterial);
            paperMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            Block("Paper",Vector3.zero,new Vector3(0.30f,0.21f,0.002f),new Color(0.88f,0.84f,0.69f));
            Block("Fold",new Vector3(0,0,-0.0012f),new Vector3(0.0007f,0.205f,0.0002f),new Color(0.70f,0.65f,0.53f));
            Block("Heading rule",new Vector3(0,0.066f,-0.0013f),new Vector3(0.266f,0.001f,0.0003f),ink);
            Print("SECTOR SURVEY   /   F" + Mathf.Max(1,(int)run.Lobby.Floor),new Vector3(0,0.083f,-0.002f),0.012f);
            Print("NORTH  ^",new Vector3(0,-0.089f,-0.002f),0.008f);
            for (int id=1; id<=FloorCommunicationDefinition.MaximumId; id++)
                if (sheetBounds.TryGetMapExtent(id,out var sector))
                    Print(((char)('A'+id-1)).ToString(),PaperPoint(sector.center,-0.002f),0.021f);
            mapDot = Block("Your position",Vector3.zero,new Vector3(0.009f,0.009f,0.001f),new Color(0.78f,0.12f,0.06f));
            for(int side=-1;side<=1;side+=2)
            {
                var grip = Block("Gloved hand",new Vector3(side*0.15f,-0.075f,-0.005f),new Vector3(0.039f,0.055f,0.02f),cuff);
                grip.localRotation = Quaternion.Euler(0,0,-side*14);
                Block("Thumb",new Vector3(side*0.135f,-0.065f,-0.017f),new Vector3(0.022f,0.029f,0.013f),ink);
            }

            Transform Block(string name, Vector3 position, Vector3 size, Color color)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                var collider=go.GetComponent<Collider>(); collider.enabled=false; Destroy(collider);
                go.name=name;go.layer=CctvRules.HiddenLayer;
                go.transform.SetParent(heldMap.transform,false);
                go.transform.localPosition=position; go.transform.localScale=size;
                var renderer=go.GetComponent<Renderer>(); renderer.sharedMaterial=paperMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
                var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",color);renderer.SetPropertyBlock(props);
                return go.transform;
            }
            void Print(string value, Vector3 position, float height)
            {
                var go=new GameObject(value);go.layer=CctvRules.HiddenLayer;
                go.transform.SetParent(heldMap.transform,false); go.transform.localPosition=position;
                var text=go.AddComponent<TextMesh>();
                text.font=run.Panel.Label.font;text.fontSize=64;text.text=value;text.anchor=TextAnchor.MiddleCenter;
                text.color=ink;text.characterSize=1;
                var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=text.font.material;
                go.transform.localScale=Vector3.one*(height/Mathf.Max(0.001f,renderer.localBounds.size.y));
            }
        }

        private void ClearHeldMap()
        {
            if (heldMap != null) { heldMap.SetActive(false);Destroy(heldMap); }
            if (paperMaterial != null) Destroy(paperMaterial);
            heldMap=null;mapDot=null;paperMaterial=null;mapLift=0;
        }
    }
}
