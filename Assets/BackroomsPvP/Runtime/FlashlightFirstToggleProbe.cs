using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    // "flashlight-first": every free survivor presses F once from off, as a player would, and checks that the beam
    // works on that press: warmed shaders, a lit and correctly posed light in front of the eye, a rendered beam
    // without the cyan shader placeholder, then off again. The monster checks that it still has no flashlight.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int BeamWidth = 320, BeamHeight = 180;
        private int flashlightStep;
        private Color32[] flashlightOff;
        private double flashlightPressedAt;

        private bool StepFlashlightFirst()
        {
            if (command != "flashlight-first") return false;
            var local = Local;
            if (Run == null || local == null || !Run.PvpRunning || Elapsed < 0.3) return true;
            if (!acted) { acted = true; flashlightStep = 0; flashlightOff = null; }
            var role = Run.AssignedRole(manager.LocalClientId);
            Require(local.FlashlightWarmedMaterials > 0, "local view did not warm the flashlight shaders");
            if (role != VoiceRole.Survivor || !local.Life.IsFree || local.RejoinedSpectator)
            {
                if (role == VoiceRole.Monster)
                    Require(!local.FlashlightRoleAllowed && !local.TryToggleFlashlight() && !local.FlashlightIsOn &&
                        !local.TestFlashlight.enabled, "monster flashlight");
                Ack(); return true;
            }
            var light = local.TestFlashlight;
            switch (flashlightStep)
            {
                case 0:
                    Require(!local.FlashlightIsOn && !light.enabled, "flashlight was not off before the first press");
                    flashlightOff = RenderBeamView(local.LocalCamera);
                    Require(local.TryToggleFlashlight(), "first flashlight press refused");
                    flashlightPressedAt = Time.realtimeSinceStartupAsDouble; flashlightStep = 1;
                    return true;
                case 1:
                    if (!local.FlashlightIsOn || !light.enabled)
                    {
                        Require(Time.realtimeSinceStartupAsDouble - flashlightPressedAt < 3, "first flashlight press did not light");
                        return true;
                    }
                    var eye = local.LocalCamera.transform;
                    float distance = Vector3.Distance(light.transform.position, eye.position);
                    float angle = Vector3.Angle(light.transform.forward, eye.forward);
                    Require(distance > 0.4f && distance < 0.7f && Vector3.Dot(light.transform.position - eye.position, eye.forward) > 0.3f &&
                        angle < 2 && light.shadows == LightShadows.Soft && light.intensity > 0, "first beam pose or settings");
                    var on = RenderBeamView(local.LocalCamera);
                    int lit = 0, cyan = 0;
                    for (int i = 0; i < on.Length; i++)
                    {
                        if (on[i].r + on[i].g + on[i].b - (flashlightOff[i].r + flashlightOff[i].g + flashlightOff[i].b) > 30) lit++;
                        if (on[i].r < 40 && on[i].g > 200 && on[i].b > 200) cyan++;
                    }
                    Require(lit >= 200 && cyan * 20 < on.Length, "first beam frame: lit=" + lit + " cyan=" + cyan);
                    Debug.Log("[BPVP-CCTV-LIFECYCLE] flashlight-first slot=" + slot + " floor=" + Run.Lobby.Floor +
                        " warmed=" + local.FlashlightWarmedMaterials + " latency=" +
                        (Time.realtimeSinceStartupAsDouble - flashlightPressedAt).ToString("F2") + "s distance=" + distance.ToString("F2") +
                        " angle=" + angle.ToString("F1") + " lit=" + lit + " cyan=" + cyan);
                    Require(local.TryToggleFlashlight(), "second flashlight press refused");
                    flashlightPressedAt = Time.realtimeSinceStartupAsDouble; flashlightStep = 2;
                    return true;
                default:
                    if (local.FlashlightIsOn || light.enabled)
                    {
                        Require(Time.realtimeSinceStartupAsDouble - flashlightPressedAt < 3, "flashlight did not turn off");
                        return true;
                    }
                    Ack(); return true;
            }
        }

        private static Color32[] RenderBeamView(Camera camera)
        {
            var target = new RenderTexture(BeamWidth, BeamHeight, 24);
            var image = new Texture2D(BeamWidth, BeamHeight, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("URP camera render request unavailable");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, BeamWidth, BeamHeight), 0, 0); image.Apply();
                return image.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(image);
            }
        }
#endif
    }
}
