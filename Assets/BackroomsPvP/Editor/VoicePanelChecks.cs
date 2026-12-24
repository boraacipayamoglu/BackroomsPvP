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
            // The panel names the radio and its key only where there is one (decision 135).
            foreach(bool radio in new[]{false,true})
            {
                foreach(string line in new[]{VoicePanelText.Title(false,radio),VoicePanelText.Keys(false,radio),VoicePanelText.Keys(true,radio),
                    VoicePanelText.Idle(false,radio),VoicePanelText.Idle(true,radio)})
                    Check(line.Contains("V") && (line.Contains("B radio") || line.Contains("B:") || line.Contains("or B"))==radio,"a floor "+(radio?"with":"without")+" a radio: "+line);
                Check(!VoicePanelText.Title(true,radio).Contains("radio") && VoicePanelText.Title(true,radio).Contains("everyone"),"group voice has no radio key");
            }
            // Only two of the four ends take a voice, so the panel must not promise it for every end.
            Check(VoicePanelText.Keys(false,false)=="V: nearby within your sector (8 m), and into the pipe at the fire and the right one at the symbols. This floor has no radio.","the floor without a radio names the two pipes that take a voice");
            Check(VoicePanelText.Prisoner(true)=="Call a teammate. They must aim at you and hold E for 2 s." &&
                VoicePanelText.Prisoner(false)=="Everyone within 8 m hears you, the monster too.\nA friend must aim at you and hold E for 2 s.","a prisoner without a radio reads who hears them: "+VoicePanelText.Prisoner(false));
            // The box of the life state does not wrap its lines.
            var box=EditorGUIUtility.GetBuiltinSkin(EditorSkin.Game).box;
            foreach(bool radio in new[]{false,true})
                foreach(string line in VoicePanelText.Prisoner(radio).Split('\n'))
                {
                    float wide=box.CalcSize(new GUIContent(line)).x;
                    Check(wide>100 && wide<=LanPlayer.LifeBoxWidth,"a prisoner's line is "+wide+" wide in a box of "+LanPlayer.LifeBoxWidth+": "+line);
                }
            // The line at a pipe, for every place, key and microphone.
            // The symbols hang between two pipes, so there the line says which one it means.
            const string noRadio="No radio on this floor. Talk nearby or through the pipes.";
            foreach(PipeMouth at in Enum.GetValues(typeof(PipeMouth)))
                foreach(bool open in new[]{false,true})
                    foreach(bool microphone in new[]{false,true})
                        foreach(bool talks in new[]{false,true})
                            foreach(bool radio in new[]{false,true})
                                foreach(bool free in new[]{false,true})
                                {
                                    bool takes=free && (at==PipeMouth.Fire || at==PipeMouth.Out),listens=free && (at==PipeMouth.In || at==PipeMouth.Stone);
                                    string the=at==PipeMouth.Out?"the right pipe":"the pipe",into="You talk into "+the+".",hold="Hold V to talk into "+the+".",
                                        blocked=(at==PipeMouth.Out?"The right pipe":"The pipe")+" is blocked. Its other end is still in the wall.",
                                        back=(at==PipeMouth.In?"The left pipe":"This pipe")+" does not carry your voice back. Knock on it to answer.",
                                        off="Your microphone is off. Press Esc and click Enable microphone, then V talks into "+the+".";
                                    string wanted=takes && open && microphone && talks?into:radio?(free?noRadio:"No radio on this floor."):
                                        takes?(!open?blocked:microphone?hold:off):listens && talks?back:null;
                                    Check(VoicePanelText.TalkLine(at,open,microphone,talks,radio,free)==wanted,"at the end "+at+(open?", open":", blocked")+(microphone?", microphone on":", microphone off")+
                                        (talks?", V":"")+(radio?", B":"")+(free?"":", not free")+": "+(VoicePanelText.TalkLine(at,open,microphone,talks,radio,free)??"no line")+" instead of "+(wanted??"no line"));
                                }
            Debug.Log("[BPVP-PANEL-CHECKS] PASS checks="+checks+"; private-field noninterference, own status, player identity and neutral diagnostics.");
        }
    }
}
