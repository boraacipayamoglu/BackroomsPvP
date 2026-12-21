using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        [SerializeField] private GameObject cctvHousingPrefab;
        public GameObject CctvHousingPrefab => cctvHousingPrefab;

        private GameObject cameraIndicatorRoot;
        private Material cameraIndicatorMaterial;
        private MaterialPropertyBlock cameraIndicatorColors;
        private readonly Renderer[] cameraLeds = new Renderer[CctvRules.CameraCount];
        private readonly Transform[] cameraHousings = new Transform[CctvRules.CameraCount];
        private void CreateCctvCameraIndicators()
        {
            if (cameraIndicatorRoot != null || Panel == null || Panel.Indicator == null) return;
            cameraIndicatorRoot = new GameObject("Physical CCTV cameras"); cameraIndicatorRoot.transform.SetParent(transform, false);
            cameraIndicatorMaterial = new Material(Panel.Indicator.sharedMaterial); cameraIndicatorMaterial.EnableKeyword("_EMISSION");
            cameraIndicatorColors = new MaterialPropertyBlock();
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                if (!TryGetCctvPose(i, out _, out _)) continue;
                var housing = cctvHousingPrefab != null
                    ? Instantiate(cctvHousingPrefab, cameraIndicatorRoot.transform)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                housing.name = "Camera " + (i + 1).ToString("00"); housing.transform.SetParent(cameraIndicatorRoot.transform, false);
                cameraHousings[i] = housing.transform;
                housing.transform.localScale = CctvRules.HousingSize;
                if (cctvHousingPrefab == null)
                {
                    Destroy(housing.GetComponent<Collider>());
                    housing.GetComponent<Renderer>().sharedMaterial = Panel.Indicator.sharedMaterial;
                }
                var led = GameObject.CreatePrimitive(PrimitiveType.Cube);
                led.name = housing.name + " active LED"; led.transform.SetParent(cameraIndicatorRoot.transform, false);
                led.transform.localScale = new Vector3(0.035f, 0.022f, 0.012f); Destroy(led.GetComponent<Collider>());
                cameraLeds[i] = led.GetComponent<Renderer>(); cameraLeds[i].sharedMaterial = cameraIndicatorMaterial;
                cameraLeds[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            PlaceCctvCameras();
            UpdateCctvCameraIndicators();
        }
        private void PlaceCctvCameras()
        {
            for (int i = 0; i < cameraLeds.Length; i++)
            {
                if (cameraHousings[i] == null || cameraLeds[i] == null || !TryGetCctvPose(i, out var eye, out var rotation)) continue;
                cameraHousings[i].SetPositionAndRotation(eye - rotation * Vector3.forward * CctvRules.HousingBackOffset, rotation);
                cameraLeds[i].transform.SetPositionAndRotation(eye + rotation * new Vector3(0.07f, 0.015f, -0.017f), rotation);
            }
        }
        private void UpdateCctvCameraIndicators()
        {
            if (cameraIndicatorRoot == null) return;
            cameraIndicatorRoot.SetActive(PvpEnabled && Session?.Rooms?.ShownLayout is not { HidesCameras: true });
            double now = IsSpawned ? NetworkManager.ServerTime.Time : 0;
            for (int i = 0; i < cameraLeds.Length; i++)
            {
                if (cameraLeds[i] == null) continue;
                bool lit = CctvRules.CameraLit(PvpRunning, Station, i, now);
                cameraIndicatorColors.SetColor("_BaseColor", lit ? new Color(1, 0.04f, 0.02f) : new Color(0.08f, 0.015f, 0.01f));
                cameraIndicatorColors.SetColor("_EmissionColor", lit ? new Color(3, 0.04f, 0.01f) : Color.black);
                cameraLeds[i].SetPropertyBlock(cameraIndicatorColors);
            }
        }
        private void DestroyCctvCameraIndicators()
        {
            if (cameraIndicatorRoot != null) { cameraIndicatorRoot.SetActive(false); Destroy(cameraIndicatorRoot); }
            if (cameraIndicatorMaterial != null) Destroy(cameraIndicatorMaterial);
        }
#if UNITY_EDITOR || DEBUG
        public Renderer TestCameraLed(int index) => cameraLeds[index];
#endif
    }
}
