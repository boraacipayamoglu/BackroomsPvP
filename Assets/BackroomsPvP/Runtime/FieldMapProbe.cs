#if UNITY_EDITOR || DEBUG
using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
        private Vector3 firstDot;
        private bool StepFieldMap()
        {
            if (!command.StartsWith("map-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (command == "map-carrier-leaves" && slot == 1)
            {
                if (!acted) { acted = true; manager.Shutdown(); }
                if (Offline()) Ack();
                return true;
            }
            if (Run == null || local == null || !Run.PvpRunning) return true;
            var pickup = Run.MapPickup;
            Require(pickup != null, "missing map");
            if (command == "map-contest")
            {
                if (slot == 0 && !acted)
                {
                    acted = true;
                    // Both owners stand on the corridor side with a clear ray to the paper.
                    for (int i = 1; i <= 2; i++)
                    {
                        var feet = pickup.transform.position + new Vector3(i == 1 ? -0.55f : 0.55f,0,1.1f);
                        feet.y = 0.1f;
                        Player(i).ResetForRunOnServer(feet);
                    }
                }
                if ((slot == 1 || slot == 2) && !sampled && Elapsed > 0.8)
                {
                    var aim = Quaternion.LookRotation(pickup.transform.position-local.PhysicalEye).eulerAngles;
                    sampled = local.SendTestInteraction(Run.NetworkObject,aim.y,Mathf.DeltaAngle(0,aim.x));
                }
                if (Elapsed < 1.5 || !(Run.HasFloorMap(ids[1]) || Run.HasFloorMap(ids[2]))) return true;
                Require(Run.HasFloorMap(ids[1]) != Run.HasFloorMap(ids[2]) && !pickup.gameObject.activeSelf, "two-owner map contest");
            }
            else if (command == "map-carrier-leaves")
            {
                if (Elapsed < 1 || Run.HasFloorMap(ids[1]) || !pickup.gameObject.activeSelf) return true;
                Require(pickup.transform.position.y < 0.35f && Run.Lobby.Floor == 2,"disconnect did not drop Floor 2 map");
            }
            else if (command == "map-home" || command == "map-new-floor")
            {
                if (Elapsed < 0.6) return true;
                var anchor = session.Rooms.Level.Facility.SecurityMap;
                Require(!anchor.Face.enabled && pickup.gameObject.activeSelf, "wall map visible or pickup missing");
                Vector3 home = command == "map-home" ? anchor.transform.position - anchor.transform.forward*0.2f - Vector3.up*0.35f : Run.CctvStationPosition + Run.Devices.CctvPose.right*1.05f + Run.CctvStationFront*0.18f;
                Require(Vector3.Distance(home,pickup.transform.position)<0.02f && !Run.HasFloorMap(ids[1]), "wrong floor map home");
            }
            else if (command == "map-pickup1" || command == "map-pickup2")
            {
                int actor = command == "map-pickup1" ? 1 : 2;
                if (!acted && slot == 0)
                {
                    acted=true;
                    var feet = pickup.transform.position + (Run.Lobby.Floor == 2 ? Run.CctvStationFront : Vector3.forward)*1.1f;
                    feet.y=0.1f;
                    Player(actor).ResetForRunOnServer(feet);
                }
                if (!sampled && slot == actor && Elapsed > 0.6)
                {
                    var aim = Quaternion.LookRotation(pickup.transform.position-local.PhysicalEye).eulerAngles;
                    sampled=local.SendTestInteraction(Run.NetworkObject,aim.y,Mathf.DeltaAngle(0,aim.x));
                }
                if (!Run.HasFloorMap(ids[actor]) || pickup.gameObject.activeSelf) return true;
                if (slot==0)
                {
                    Run.TryUseSecurityAccessOnServer(Player(0),pickup);
                    Run.TryUseSecurityAccessOnServer(Player(3),pickup);
                    Require(Run.HasFloorMap(ids[actor]) && !Run.HasFloorMap(ids[3]),"second claim took owned map");
                }
            }
            else if (command == "map-read" || command == "map-move")
            {
                if (!acted)
                {
                    acted=true;
                    local.TestReadMap=true;
                    if (command=="map-move" && slot==0) Player(1).ResetForRunOnServer(Run.Terminal.StandingFeet);
                }
                if (Elapsed<1.2) return true;
                Require(local.TestMapVisible==(slot==1),"map privacy");
                if (slot==1)
                {
                    if (command=="map-read") { firstDot=local.TestMarker; CheckMapSheet(local); LevelCapture(local.LocalCamera,"handheld-map-floor"+Mathf.Max(1,(int)Run.Lobby.Floor)); }
                    else Require((local.TestMarker-firstDot).sqrMagnitude>0.000001f,"live marker did not move");
                }
            }
            else if (command.StartsWith("map-dot-", StringComparison.Ordinal))
            {
                // The carrier stands on one of the sheet's saved check points: a corridor or a junction.
                var sheet = Run.MapSheet;
                int index = command[command.Length - 1] - '0';
                Require(sheet != null && index >= 0 && index < sheet.References.Length, "missing map check point");
                var reference = sheet.References[index];
                if (!acted)
                {
                    acted = true;
                    local.TestReadMap = true;
                    if (slot == 0) Player(1).ResetForRunOnServer(new Vector3(reference.World.x, 0.1f, reference.World.y));
                }
                if (Elapsed < 1.2) return true;
                Require(local.TestMapVisible == (slot == 1), "map privacy");
                if (slot == 1)
                {
                    var feet = local.transform.position;
                    if (Vector2.Distance(new Vector2(feet.x, feet.z), reference.World) > 0.05f)
                    {
                        Require(Elapsed < 15, "carrier did not reach the check point " + reference.Name);
                        return true;
                    }
                    CheckMapDot(local, sheet, reference, index);
                }
            }
            else if (command == "map-dropped")
            {
                if (Elapsed<0.7) return true;
                Require(!Player(1).Life.IsFree && !Run.HasFloorMap(ids[1]) && !Run.HasSecurityCard(ids[1]) &&
                    pickup.gameObject.activeSelf && Run.Security.Card.enabled && !local.TestMapVisible &&
                    Vector3.Distance(pickup.transform.position,Run.Security.Card.transform.position)<0.5f &&
                    Vector3.Distance(pickup.transform.position,Player(1).transform.position)>2,"capture item drops");
                local.TestReadMap=false;
            }
            else throw new InvalidOperationException(command);
            Ack();return true;
        }

        // The held sheet is this floor's sheet, and every print lies on it.
        private void CheckMapSheet(LanPlayer local)
        {
            int floor = Run.Lobby.Floor == 2 ? 2 : 1;
            var sheet = local.TestSheet;
            Require(sheet != null && sheet == Run.MapSheet && sheet.IsFor(floor), "wrong floor sheet in hand");
            Vector2 dot = local.TestMarker;
            Require((dot - sheet.OnPaper(local.transform.position)).magnitude < 0.00002f, "dot is not placed with the sheet's frame");
            var half = sheet.PaperSize / 2;
            var prints = local.TestMap.GetComponentsInChildren<TextMesh>();
            Require(prints.Length == sheet.Prints.Length, "printed labels");
            int letters = 0;
            foreach (var print in prints)
            {
                var bounds = print.GetComponent<MeshRenderer>().localBounds;
                Vector2 at = print.transform.localPosition;
                float scale = print.transform.localScale.x;
                Vector2 min = at + (Vector2)bounds.min * scale, max = at + (Vector2)bounds.max * scale;
                Require(min.x > -half.x && min.y > -half.y && max.x < half.x && max.y < half.y, "label leaves the paper: " + print.text);
                if (print.text.Length != 1 || print.text == "N") continue;
                letters++;
                var window = sheet.Window;
                Require(min.x > window.xMin && min.y > window.yMin && max.x < window.xMax && max.y < window.yMax &&
                    max.y - min.y > 0.006f, "sector letter outside the map window or too small: " + print.text);
            }
            Require(letters == (floor == 2 ? 4 : 3), "sector letters");
        }

        // The frame the carrier sees must show the dot on the check point, between the same walls that stand around the carrier.
        private void CheckMapDot(LanPlayer local, FloorMapSheet sheet, FloorMapSheet.Reference reference, int index)
        {
            const int width = 1920, height = 1080;
            Vector2 dot = local.TestMarker;
            float off = (dot - reference.Paper).magnitude;
            Require(local.TestSheet == sheet && off < 0.0002f, "dot is " + (off * 1000).ToString("F2") + " mm from " + reference.Name);
            var camera = local.LocalCamera;
            var map = local.TestMap;
            float tan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 Pixel(Vector2 paper, float lift)
            {
                var p = camera.transform.InverseTransformPoint(map.TransformPoint(new Vector3(paper.x, paper.y, lift)));
                return new Vector2((0.5f + 0.5f * p.x * height / (p.z * tan * width)) * width, (0.5f + 0.5f * p.y / (p.z * tan)) * height);
            }
            var seen = MapFrame(camera, width, height, "handheld-map-floor" + sheet.Floor + "-dot" + index);
            Color32[] bare;
            local.TestDot.gameObject.SetActive(false);
            try { bare = MapFrame(camera, width, height, null); }
            finally { local.TestDot.gameObject.SetActive(true); }
            float Light(Color32[] image, Vector2 pixel)
            {
                var c = image[Mathf.Clamp((int)pixel.y, 0, height - 1) * width + Mathf.Clamp((int)pixel.x, 0, width - 1)];
                return (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
            }

            // The drawn dot: its red pixels centre on the predicted place and cover the disc's area.
            Vector2 centre = Pixel(dot, local.TestDot.localPosition.z), sum = Vector2.zero;
            float size = (Pixel(dot + Vector2.right * (FloorMapSheet.DotDiameter / 2), 0) - Pixel(dot - Vector2.right * (FloorMapSheet.DotDiameter / 2), 0)).magnitude;
            int red = 0, reach = Mathf.CeilToInt(size);
            for (int y = (int)centre.y - reach; y <= (int)centre.y + reach; y++)
            for (int x = (int)centre.x - reach; x <= (int)centre.x + reach; x++)
            {
                if (x < 0 || y < 0 || x >= width || y >= height) continue;
                var c = seen[y * width + x];
                if (c.r < 110 || c.r < 2 * c.g || c.r < 2 * c.b) continue;
                red++;
                sum += new Vector2(x + 0.5f, y + 0.5f);
            }
            float area = Mathf.PI * size * size / 4;
            Require(red > area * 0.7f && red < area * 1.2f, "drawn dot covers " + red + " pixels, expected about " + area.ToString("F0") + " at " + reference.Name);
            float drift = (sum / red - centre).magnitude;
            Require(drift < 1f, "drawn dot is " + drift.ToString("F2") + " pixels off at " + reference.Name);

            // Blank corridor beside the dot, and the nearest wall line.
            float open = 0, wall = 1;
            Vector2 openPixel = Pixel(reference.OpenPaper, 0), wallPixel = Pixel(reference.WallPaper, 0);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                open += Light(seen, openPixel + new Vector2(dx, dy)) / 9;
                wall = Mathf.Min(wall, Light(seen, wallPixel + new Vector2(dx, dy)));
            }
            Require(open > 0.45f && wall < open * 0.6f, "printed corridor " + open.ToString("F2") + " or wall line " + wall.ToString("F2") + " is not where the sheet says at " + reference.Name);

            // Distances from the dot to the printed walls, read from the frame, match the collision around the carrier.
            var door = Run.Exit != null && Run.Exit.DoorLeaf != null ? Run.Exit.DoorLeaf.transform : null;
            Vector3 eye = local.transform.position;
            eye.y = 1.5f;
            float Wall(Vector3 from, Vector3 direction)
            {
                float nearest = float.PositiveInfinity;
                foreach (var hit in Physics.RaycastAll(from, direction, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (hit.distance < nearest && FloorMapSheet.IsFixedWall(hit.collider as BoxCollider, door)) nearest = hit.distance;
                return nearest;
            }
            // Compares the walls around a standing place with the printed walls around the drawn dot, in eight directions.
            void Read(Vector3 from, out int count, out float error)
            {
                count = 0;
                error = 0;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var side = new Vector3(-direction.z, 0, direction.x) * 0.25f;
                    float expected = Wall(from, direction);
                    // A ray that grazes a wall end or crosses the shifting-wall symbol is not a fair measurement.
                    if (float.IsInfinity(expected) || !(Mathf.Abs(Wall(from + side, direction) - expected) < 0.3f) ||
                        !(Mathf.Abs(Wall(from - side, direction) - expected) < 0.3f)) continue;
                    var flat = new Vector2(direction.x, direction.z);
                    var toShift = sheet.ShiftingWall - new Vector2(from.x, from.z);
                    if ((toShift - flat * Mathf.Clamp(Vector2.Dot(toShift, flat), 0, expected + 1)).magnitude < 3.4f) continue;
                    float found = float.PositiveInfinity;
                    for (float t = 0; t <= expected + 1; t += 0.04f)
                        if (Light(bare, Pixel(dot + flat * (t * sheet.Scale), 0)) < open * 0.6f) { found = t; break; }
                    count++;
                    error = Mathf.Max(error, Mathf.Abs(found - expected));
                }
            }
            Read(eye, out int measured, out float worst);
            Require(measured >= 2 && worst < 0.4f, measured + " wall distances, worst error " + worst.ToString("F2") + " m at " + reference.Name);
            // Control: the same reading refuses a carrier who stands one metre away from where the dot is drawn.
            int refused = 0;
            foreach (var step in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                Read(eye + step, out int compared, out float gap);
                if (compared > 0 && gap >= 0.4f) refused++;
            }
            Require(refused >= 2, "only " + refused + " of 4 one-metre displacements are refused at " + reference.Name);
            Debug.Log("[BPVP-FIELD-MAP] PASS dot floor " + sheet.Floor + " " + reference.Name + " at world (" + reference.World.x.ToString("F1") + ", " +
                reference.World.y.ToString("F1") + "): " + (off * 1000).ToString("F3") + " mm from the saved point, drawn centre " + drift.ToString("F2") +
                " px off, " + measured + " wall distances within " + worst.ToString("F2") + " m, " + refused + " of 4 one-metre displacements refused");
        }

        private Color32[] MapFrame(Camera camera, int width, int height, string name)
        {
            var target = new RenderTexture(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var savedTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                if (name != null) File.WriteAllBytes(Path.Combine(folder, "level-" + name + ".png"), texture.EncodeToPNG());
                return texture.GetPixels32();
            }
            finally
            {
                camera.targetTexture = savedTarget;
                RenderTexture.active = previous;
                target.Release();
                Destroy(target);
                Destroy(texture);
            }
        }
    }
}
#endif
