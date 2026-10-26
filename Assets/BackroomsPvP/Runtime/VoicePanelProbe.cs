using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private bool StepVoicePanel()
        {
            if(command==null || !command.StartsWith("panel-",StringComparison.Ordinal))return false;
            if(Local==null || Run==null || !Run.IsSpawned || voice.Profiles.Count!=4)return true;
            Local.SubmitTestInput(Vector2.zero,command.StartsWith("panel-injury",StringComparison.Ordinal) && slot==1?270:90);
            if(!acted)
            {
                acted=true;
                if(command=="panel-move" && slot==0)Player(2).ResetForRunOnServer(new Vector3(9,0.1f,2));
                if(command=="panel-injury-place" && slot==0)
                    for(int i=0;i<4;i++)Player(i).ResetForRunOnServer(i==0?new Vector3(-11,0.1f,0):i==1?new Vector3(-9.5f,0.1f,0):new Vector3(-9+i,0.1f,-3));
            }
            if(command=="panel-injury-hit" && slot==0 && !selected && Elapsed>=0.7)
            {selected=true;Local.SendTestRawAttack(90,0,Run.Stamp);}
            if(Elapsed<0.9)return true;
            if(command=="panel-injury-hit" && Player(1).Life.Condition!=SurvivorCondition.Injured)return true;
            if(command=="panel-captured" && voice.Profiles[ids[1]].Life!=VoiceLifeState.Imprisoned)return true;
            if(command=="panel-rescued" && voice.Profiles[ids[1]].Life!=VoiceLifeState.Free)return true;
            if(command=="panel-eliminated" && voice.Profiles[ids[1]].Life!=VoiceLifeState.Eliminated)return true;
            if(command=="panel-move" && voice.Profiles[ids[2]].Room!=3)return true;
            Require(Run.PvpEnabled,"panel fixture must use actual PvP, including lobby/results");
            var lines=new List<string>();
            foreach(var profile in voice.Profiles.Values)
            {
                string actual=VoicePanelText.Participant(profile.Id,manager.LocalClientId,profile.Role,profile.Life,profile.Room,profile.Area,true,voice.CctvUiRestricted);
                string expected="Player "+profile.Id+(profile.Id==manager.LocalClientId?" (you): "+profile.Role+" / "+profile.Life:"");
                Require(actual==expected,"PvP profile details disclosed or identity/own status lost");
                lines.Add(actual);
            }
            var own=voice.Profiles[manager.LocalClientId];
            Require(VoicePanelText.LocalStatus(own.Role,own.Life,own.Room,own.Area,true)==own.Role+" / "+own.Life,"own PvP header exposed room/area");
            lines.Sort(StringComparer.Ordinal);File.WriteAllLines(Path.Combine(folder,command+"-"+slot+".labels"),lines);
            Ack();return true;
        }
#endif
    }
}
