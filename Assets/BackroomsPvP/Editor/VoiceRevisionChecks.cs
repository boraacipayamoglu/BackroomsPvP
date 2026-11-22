using System;
using UnityEditor;

namespace BackroomsPvP.Editor
{
    public static class VoiceRevisionChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Voice Revision Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value,string label) { checks++; if (!value) throw new InvalidOperationException("Voice revision: " + label); }
            foreach (uint minimum in new[] {1u,10u,20u})
            foreach (uint packet in new[] {0u,1u,9u,10u,19u,20u,25u,30u,31u})
                Check(VoiceRevisionPolicy.AcceptUp(packet,30,minimum) == (packet >= minimum && packet <= 30),"sender retained-context window");
            for (uint sender=10;sender<=12;sender++)
            for (uint receiver=10;receiver<=12;receiver++)
            foreach (uint packet in new[] {0u,9u,10u,11u,12u,13u})
                Check(VoiceRevisionPolicy.AcceptDown(packet,sender,receiver) == (packet >= sender && packet >= receiver),"both observed contexts required");
            Check(VoiceRevisionPolicy.AcceptUp(10,20,5),"unrelated revision leaves old sender frames valid");
            Check(!VoiceRevisionPolicy.AcceptUp(10,20,15),"changed sender rejects former context");
            Check(!VoiceRevisionPolicy.AcceptUp(21,20,5),"client cannot claim a future server revision");
            Check(VoiceRevisionPolicy.AcceptDown(21,5,5),"authenticated server frame can precede its unchanged-profile state message");
            Check(!VoiceRevisionPolicy.AcceptDown(10,15,5) && !VoiceRevisionPolicy.AcceptDown(10,5,15),"either changed endpoint rejects old down frame");
            foreach (uint packet in new[] {uint.MaxValue-1,uint.MaxValue,1u,2u,3u})
                Check(VoiceRevisionPolicy.AcceptUp(packet,3,uint.MaxValue-1) &&
                    VoiceRevisionPolicy.AcceptDown(packet,uint.MaxValue-1,uint.MaxValue-1),"serial wrap retains context");
            Check(!VoiceRevisionPolicy.AcceptUp(uint.MaxValue-2,3,uint.MaxValue-1) &&
                !VoiceRevisionPolicy.AcceptDown(uint.MaxValue-2,uint.MaxValue-1,uint.MaxValue-1),"pre-wrap stale context rejected");
            Check(VoiceRevisionPolicy.Next(0)==1 && VoiceRevisionPolicy.Next(uint.MaxValue)==1 && VoiceRevisionPolicy.Next(9)==10,"reserved zero skipped");
            Check(!VoiceRevisionPolicy.AcceptUp(1,0,1) && !VoiceRevisionPolicy.AcceptUp(1,1,0) &&
                !VoiceRevisionPolicy.AcceptDown(1,0,1) && !VoiceRevisionPolicy.AcceptDown(1,1,0),"unknown context fails closed");
            Check(!VoiceRevisionPolicy.Newer(10,10) && !VoiceRevisionPolicy.Newer(9,10) && VoiceRevisionPolicy.Newer(1,uint.MaxValue),"state ordering/wrap");
            Check(!VoiceRevisionPolicy.AtLeast(0x80000001,1),"ambiguous half-range rejected");
            UnityEngine.Debug.Log("[BPVP-VOICE-REVISION] PASS checks="+checks+"; scoped context windows, both endpoint fences, authenticated future down frames and serial wrap.");
        }
    }
}
