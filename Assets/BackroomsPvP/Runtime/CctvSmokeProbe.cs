using System;
using System.IO;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    // Observes the real capture fixture; does not set life states or simulate microphone devices.
    public sealed class CctvSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private CaptureSmokeProbe capture;
        private int slot, phase = -1, checks;
        private bool selected, checkedPhase, ready, done, testEnabled;
        private int normalMask;
        private float normalFov, normalNear, normalFar, originalVolume;
        private Vector3 bodyBefore;
        private string renderFolder;
        private RoomTestRun Run => RoomTestRun.Active;
        private string Folder => renderFolder;
        private void Start()
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-cctvSlot");
            if (!Debug.isDebugBuild || i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out slot))
            { enabled = false; return; }
            testEnabled = true; originalVolume = AudioListener.volume; AudioListener.volume = 0.37f;
            int output = Array.IndexOf(args, "-cctvRenderPath");
            renderFolder = output >= 0 && output + 1 < args.Length ? args[output + 1] : Path.Combine(Environment.CurrentDirectory, "TestResults/CCTV");
            manager = GetComponent<NetworkManager>(); capture = GetComponent<CaptureSmokeProbe>();
        }
        private void Update()
        {
            if (done || !manager.IsConnectedClient || manager.LocalClient.PlayerObject == null || Run == null || !Run.IsSpawned) return;
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            int current = capture.TestPhase;
            if (current < 0) return;
            if (!ready)
            {
                ready = true; normalMask = local.LocalCamera.cullingMask; normalFov = local.LocalCamera.fieldOfView;
                normalNear = local.LocalCamera.nearClipPlane; normalFar = local.LocalCamera.farClipPlane;
            }
            if (phase != current)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase"); return; }
                phase = current; selected = checkedPhase = false;
            }
            double within = manager.ServerTime.Time - 12 - phase * 3.5;
            bool expected = false; // The capture fixture never enters the survivor station.
            int camera = phase == 11 ? 1 : phase == 12 || phase == 18 ? 2 : 0;
            if (!selected && within >= 1.4)
            {
                selected = true; bodyBefore = local.transform.position;
                if (local.SelectCctvCamera(camera) != expected) { Fail("local camera selection permission"); return; }
                if (local.SelectCctvCamera(-1) || local.SelectCctvCamera(CctvRules.CameraCount)) { Fail("out-of-bounds selection"); return; }
                foreach (var p in FindObjectsByType<LanPlayer>())
                    if (!p.IsOwner && p.SelectCctvCamera(1)) { Fail("remote camera selection"); return; }
            }
            if (!checkedPhase && within >= 2.1)
            {
                try { Check(local, expected, camera); }
                catch (Exception e) { Fail(e.Message); return; }
                checkedPhase = true; checks++;
                Debug.Log("[BPVP-CCTV-SMOKE] phase=" + phase + " slot=" + slot + " viewing=" + local.CctvAllowed +
                    " camera=" + local.CctvCameraIndex + " volume=" + AudioListener.volume.ToString("0.00"));
                if (phase == 23) { done = true; Debug.Log("[BPVP-CCTV-SMOKE] PASS slot=" + slot + " phases=" + checks); }
            }
        }
        private void Check(LanPlayer local, bool expected, int index)
        {
            if (!Run.CctvReady || Run.CctvPrivateRenderers.Count < 7) throw new InvalidOperationException("private surfaces not prepared");
            bool spectating = local.Life.Condition == SurvivorCondition.Eliminated && Run.PvpRunning;
            if (local.CctvAllowed != expected || local.SpectatingAllowed != spectating ||
                manager.GetComponent<LanVoice>().CctvUiRestricted != (expected || spectating))
                throw new InvalidOperationException("eligibility/location UI mismatch");
            if (Vector3.Distance(bodyBefore, local.transform.position) > 0.1f && expected)
                throw new InvalidOperationException("camera moved the player body");
            int cameras = 0, listeners = 0;
            foreach (var p in FindObjectsByType<LanPlayer>())
            {
                if (p.LocalCamera.enabled != p.IsOwner) throw new InvalidOperationException("camera ownership");
            }
            foreach (var camera in FindObjectsByType<Camera>()) if (camera.isActiveAndEnabled) cameras++;
            foreach (var listener in FindObjectsByType<AudioListener>()) if (listener.isActiveAndEnabled) listeners++;
            if (cameras != 1 || listeners != 1) throw new InvalidOperationException("extra cameras/listeners");
            foreach (var renderer in Run.CctvPrivateRenderers)
                if (renderer.gameObject.layer != CctvRules.HiddenLayer || renderer.shadowCastingMode != ShadowCastingMode.Off)
                    throw new InvalidOperationException("private layer/shadow mismatch");
            if (expected)
            {
                if (!Run.TryGetCctvPose(index, out var position, out var rotation)) throw new InvalidOperationException("camera binding missing");
                var cam = local.LocalCamera;
                if (local.CctvCameraIndex != index || Vector3.Distance(cam.transform.position, position) > 0.01f ||
                    Quaternion.Angle(cam.transform.rotation, rotation) > 0.1f || cam.cullingMask != CctvRules.Mask(normalMask) ||
                    cam.fieldOfView != CctvRules.FieldOfView || cam.nearClipPlane != CctvRules.NearClip || cam.farClipPlane != CctvRules.FarClip || AudioListener.volume != 0)
                    throw new InvalidOperationException("fixed camera/mask/audio state");
                if (slot == 1)
                {
                    Directory.CreateDirectory(Folder);
                    Render(cam, Path.Combine(Folder, "feed-" + (index + 1) + ".png"));
                    CheckRedaction(cam, index);
                }
            }
            else if (local.LocalCamera.cullingMask != (spectating ? CctvRules.Mask(normalMask) : normalMask) || local.LocalCamera.fieldOfView != normalFov ||
                local.LocalCamera.nearClipPlane != normalNear || local.LocalCamera.farClipPlane != normalFar ||
                Mathf.Abs(AudioListener.volume - (spectating ? 0 : 0.37f)) > 0.001f)
                throw new InvalidOperationException("normal/spectator camera/audio not restored");
        }
        public void CaptureStationEvidence(LanPlayer local, int index, string output)
        {
            renderFolder = output; normalMask = local.LocalCamera.cullingMask | CctvRules.HiddenBit;
            Directory.CreateDirectory(Folder);
            Render(local.LocalCamera, Path.Combine(Folder, "feed-" + (index + 1) + ".png"));
            CheckRedaction(local.LocalCamera, index);
        }
        public void CaptureTargetEvidence(LanPlayer local,LanPlayer target,int index)
        {
            var renderer=target.BodyRenderer;var camera=local.LocalCamera;
            if(renderer==null || !renderer.enabled || renderer.forceRenderingOff ||
                !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera),renderer.bounds))
                throw new InvalidOperationException("CCTV representative actor unavailable/outside feed "+(index+1));
            var visible=Render(camera,Path.Combine(Folder,"actor-"+(index+1)+"-visible.png"));
            Color32[] hidden;
            try{renderer.forceRenderingOff=true;hidden=Render(camera,Path.Combine(Folder,"actor-"+(index+1)+"-hidden.png"));}
            finally{renderer.forceRenderingOff=false;}
            int changed=0;for(int i=0;i<visible.Length;i++)if(Difference(visible[i],hidden[i])>12)changed++;
            if(changed<100)throw new InvalidOperationException("CCTV actor occluded feed="+(index+1)+" pixels="+changed);
            Debug.Log("[BPVP-CCTV-COVERAGE-RENDER] PASS feed="+(index+1)+" actorPixels="+changed+" target="+target.transform.position);
        }
        public void CaptureClipEvidence(LanPlayer local, int index)
        {
            var camera=local.LocalCamera;float saved=camera.farClipPlane;
            try
            {
                if(saved!=150)throw new InvalidOperationException("CCTV floor-scale far clipping missing");
                var full=Render(camera,Path.Combine(Folder,"clip-"+(index+1)+"-150m.png"));
                camera.farClipPlane=12;
                var old=Render(camera,Path.Combine(Folder,"clip-"+(index+1)+"-12m.png"));
                int changed=0;for(int i=0;i<full.Length;i++)if(Difference(full[i],old[i])>12)changed++;
                Debug.Log("[BPVP-CCTV-CLIP-RENDER] feed="+(index+1)+" restoredPixels="+changed+" far=150 old=12");
            }
            finally{camera.farClipPlane=saved;}
        }
        private Color32[] Render(Camera camera, string path)
        {
            var target = new RenderTexture(320, 200, 24);
            var texture = new Texture2D(320, 200, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) throw new InvalidOperationException("URP render request unavailable");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 320, 200), 0, 0); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG()); return texture.GetPixels32();
            }
            finally { RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(texture); }
        }
        private void CheckRedaction(Camera cam, int index)
        {
            TextMesh label = index % 3 == 0 ? GameObject.Find("Room 1 symbol clue text").GetComponent<TextMesh>() :
                index % 3 == 1 ? Run.Terminal.TranslationLabel : Run.Terminal.Label;
            var position = cam.transform.position; var rotation = cam.transform.rotation; int mask = cam.cullingMask;
            bool[] enabled = new bool[Run.CctvPrivateRenderers.Count];
            for (int i = 0; i < enabled.Length; i++) enabled[i] = Run.CctvPrivateRenderers[i].enabled;
            // This synthetic close-up compares the private display, not incidental actor/console occlusion or AO.
            // The real feed image above retains the full scene. Restore all incidental flags before returning.
            var incidental = new Dictionary<Renderer, bool>();
            foreach (var player in FindObjectsByType<LanPlayer>())
                if (player.BodyRenderer != null) incidental[player.BodyRenderer] = player.BodyRenderer.enabled;
            var station = GameObject.Find("Survivor CCTV station");
            if (station != null) foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
                incidental[renderer] = renderer.enabled;
            var ambientOcclusion = new List<ScreenSpaceAmbientOcclusion>();
            foreach (var feature in Resources.FindObjectsOfTypeAll<ScreenSpaceAmbientOcclusion>())
                if (feature.isActive) ambientOcclusion.Add(feature);
            try
            {
                foreach (var item in incidental) item.Key.enabled = false;
                // Compare the mask without changing screen-space noise between the three diagnostic renders.
                foreach (var feature in ambientOcclusion) feature.SetActive(false);
                cam.transform.SetPositionAndRotation(label.transform.position-label.transform.forward*2.5f,label.transform.rotation);
                cam.cullingMask = normalMask;
                var live = Render(cam, Path.Combine(Folder, "private-" + index + "-live.png"));
                cam.cullingMask = CctvRules.Mask(normalMask);
                var hidden = Render(cam, Path.Combine(Folder, "private-" + index + "-hidden.png"));
                for (int i = 0; i < enabled.Length; i++)
                { Run.CctvPrivateRenderers[i].enabled = false; }
                cam.cullingMask = normalMask;
                var reference = Render(cam, Path.Combine(Folder, "private-" + index + "-reference.png"));
                int changed = 0, leaked = 0;
                for (int i = 0; i < live.Length; i++)
                {
                    if (Difference(live[i], hidden[i]) > 12) changed++;
                    if (Difference(hidden[i], reference[i]) > 6) leaked++;
                }
                if (changed < 100 || leaked > 10) throw new InvalidOperationException("redaction pixels=" + changed + " reference mismatches=" + leaked);
                Debug.Log("[BPVP-CCTV-RENDER] PASS display=" + index + " removedPixels=" + changed + " hiddenReferenceMismatches=" + leaked + " folder=" + Folder);
            }
            finally
            {
                for (int i = 0; i < enabled.Length; i++) Run.CctvPrivateRenderers[i].enabled = enabled[i];
                foreach (var item in incidental) if (item.Key != null) item.Key.enabled = item.Value;
                foreach (var feature in ambientOcclusion) feature.SetActive(true);
                cam.cullingMask = mask; cam.transform.SetPositionAndRotation(position, rotation);
            }
        }
        private static int Difference(Color32 a, Color32 b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b);
        private void Fail(string reason) { done = true; Debug.LogError("[BPVP-CCTV-SMOKE] FAIL phase=" + phase + " slot=" + slot + " " + reason); manager.Shutdown(); Application.Quit(2); }
        private void OnDestroy() { if (testEnabled) AudioListener.volume = originalVolume; }
#endif
    }
}
