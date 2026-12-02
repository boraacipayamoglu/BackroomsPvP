#if UNITY_EDITOR || DEBUG
using System;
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
                    if (command=="map-read") { firstDot=local.TestMarker; LevelCapture(local.LocalCamera,"handheld-map-floor"+Mathf.Max(1,(int)Run.Lobby.Floor)); }
                    else Require((local.TestMarker-firstDot).sqrMagnitude>0.000001f,"live marker did not move");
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
    }
}
#endif
