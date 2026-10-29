using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<CctvWarningState> warning = new NetworkVariable<CctvWarningState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public CctvWarningState Warning => warning.Value;
        private GameObject warningRoot;
        private Material warningMaterial;
        private MaterialPropertyBlock warningColors;
        private readonly Renderer[] warningBulbs = new Renderer[CctvRules.CameraCount];
        private readonly Light[] warningLights = new Light[CctvRules.CameraCount];
        public bool WarningReady => IsSpawned && PvpRunning && CctvReady && Warning.Ready(NetworkManager.ServerTime.Time);
        internal bool TriggerCctvWarningOnServer(int camera)
        {
            if (!IsServer || !PvpRunning || !CctvReady || !Warning.TryTrigger(NetworkManager.ServerTime.Time, camera, out var next)) return false;
            warning.Value = next; return true;
        }
        private void CreateCctvWarning()
        {
            if (IsServer) warning.Value = default;
            if (warningRoot != null || Panel == null || Panel.Indicator == null) return;
            warningRoot = new GameObject("CCTV warning lamps"); warningRoot.transform.SetParent(transform, false);
            warningMaterial = new Material(Panel.Indicator.sharedMaterial); warningMaterial.EnableKeyword("_EMISSION");
            warningColors = new MaterialPropertyBlock();
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = (i + 1) + " " + CctvFeedName(i) + " CCTV warning lamp"; bulb.transform.SetParent(warningRoot.transform, false);
                bulb.transform.localScale = Vector3.one * 0.4f;
                bulb.GetComponent<Collider>().enabled = false;
                warningBulbs[i] = bulb.GetComponent<Renderer>(); warningBulbs[i].sharedMaterial = warningMaterial;
                warningBulbs[i].shadowCastingMode = ShadowCastingMode.Off;
                var lightObject = new GameObject("Warning glow"); lightObject.transform.SetParent(bulb.transform, false);
                var light = lightObject.AddComponent<Light>(); warningLights[i] = light;
                light.type = LightType.Point; light.color = new Color(1, 0.75f, 0.02f); light.intensity = 2;
                light.range = 2.5f; light.shadows = LightShadows.None; light.enabled = false;
            }
            UpdateCctvWarning();
        }
        private void UpdateCctvWarning()
        {
            if (warningRoot == null) return;
            var set=Session!=null && Session.Rooms!=null?Session.Rooms.CctvCameras:null;
            bool valid=set!=null && set.IsValid;
            warningRoot.SetActive(PvpEnabled && valid);
            double now = IsSpawned ? NetworkManager.ServerTime.Time : 0;
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                if(valid)warningBulbs[i].transform.position=set.Signal(i).position;
                bool lit = valid && PvpRunning && Warning.Lit(now, i);
                warningLights[i].enabled = lit;
                warningColors.SetColor("_BaseColor", lit ? new Color(1, 0.8f, 0.03f) : new Color(0.12f, 0.12f, 0.06f));
                warningColors.SetColor("_EmissionColor", lit ? new Color(2, 1.5f, 0.01f) : Color.black);
                warningBulbs[i].SetPropertyBlock(warningColors);
            }
        }
        private void DestroyCctvWarning()
        {
            if (warningRoot != null) { warningRoot.SetActive(false); Destroy(warningRoot); }
            if (warningMaterial != null) Destroy(warningMaterial);
        }
#if UNITY_EDITOR || DEBUG
        public Light TestWarningLight(int index) => warningLights[index];
        public Renderer TestWarningBulb(int index) => warningBulbs[index];
#endif
    }
}
