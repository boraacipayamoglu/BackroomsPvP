using UnityEngine;

namespace BackroomsPvP
{
    public sealed class JourneyElevatorCabin : MonoBehaviour
    {
        public RoomTestRun Run;
        public Transform RideEye, LeftDoor, RightDoor;
        public GameObject Shaft;
        public Transform[] ShaftBands;
        public int ViewMask => 1 << gameObject.layer;

        private void LateUpdate()
        {
            bool descending = Run.BetweenFloors;
            float elapsed = (float)Run.DescentSeconds;
            float open = descending ? 1 - Mathf.SmoothStep(0, 1, elapsed / 0.85f) :
                Run.FloorExitReady ? 1 : 0;
            SetDoor(LeftDoor, -1, open);
            SetDoor(RightDoor, 1, open);
            if (Shaft.activeSelf != descending) Shaft.SetActive(descending);
            if (!descending) return;
            for (int i = 0; i < ShaftBands.Length; i++)
            {
                var band = ShaftBands[i];
                var p = band.localPosition;
                p.y = -0.25f + Mathf.Repeat(elapsed * 1.6f + i * 0.9f, ShaftBands.Length * 0.9f);
                band.localPosition = p;
            }
        }

        private static void SetDoor(Transform door, float side, float open)
        {
            var p = door.localPosition;
            p.z = side * (0.75f + open * 1.5f);
            door.localPosition = p;
        }

        public void SetRideView(Camera camera)
        {
            camera.cullingMask = ViewMask;
            camera.fieldOfView = 66;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 12;
            camera.transform.SetPositionAndRotation(RideEye.position, RideEye.rotation);
        }
    }
}
