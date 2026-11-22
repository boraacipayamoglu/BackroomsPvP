using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class VoicePanelChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run PvP Panel Checks")]
        public static void Run()
        {
            int checks=0;
            void Check(bool value,string label){checks++;if(!value)throw new InvalidOperationException("PvP panel: "+label);}
            foreach(VoiceRole role in Enum.GetValues(typeof(VoiceRole)))
                foreach(VoiceLifeState life in Enum.GetValues(typeof(VoiceLifeState)))
                    foreach(int room in new[]{-1,1,3,9876})
                        foreach(int area in new[]{-1,0,5432})
                            foreach(bool restricted in new[]{false,true})
                                Check(VoicePanelText.Participant(7,0,role,life,room,area,true,restricted)=="Player 7","other-player label independent of private fields/view mode");
            foreach(VoiceRole role in Enum.GetValues(typeof(VoiceRole)))
                foreach(VoiceLifeState life in Enum.GetValues(typeof(VoiceLifeState)))
                {
                    Check(VoicePanelText.Participant(7,7,role,life,9876,5432,true,false)=="Player 7 (you): "+role+" / "+life,"own role/life retained, locations hidden");
                    Check(VoicePanelText.LocalStatus(role,life,9876,5432,true)==role+" / "+life,"local PvP header omits implementation locations");
                }
            Check(VoicePanelText.Participant(7,0,VoiceRole.Monster,VoiceLifeState.Free,3,42,false,false)=="Player 7: Monster / Free / Room 3 / Area 42","neutral diagnostics retained");
            Check(VoicePanelText.LocalStatus(VoiceRole.Survivor,VoiceLifeState.Imprisoned,2,42,false)=="Survivor / Imprisoned | Room 2 | Area 42","neutral header retained");
            Check(VoicePanelText.Participant(ulong.MaxValue,0,(VoiceRole)999,(VoiceLifeState)999,int.MaxValue,int.MinValue,true,false)=="Player "+ulong.MaxValue,"unexpected hidden values cannot leak through formatting");
            Check(VoicePanelText.Participant(7,0,VoiceRole.Monster,VoiceLifeState.Free,3,42,false,true)=="Player 7: Monster / Free","restricted neutral mode keeps existing location hiding");
            Debug.Log("[BPVP-PANEL-CHECKS] PASS checks="+checks+"; private-field noninterference, own status, player identity and neutral diagnostics.");
        }
    }
}
