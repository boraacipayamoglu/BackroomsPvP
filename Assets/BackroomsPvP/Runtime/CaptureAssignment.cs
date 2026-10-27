namespace BackroomsPvP
{
    public static class CaptureAssignment
    {
        public static bool TryIndex(PvpLobbyState state,ulong id,out int index)
        {
            index=-1;
            if(state.Phase!=PvpPhase.Running || state.Count!=4 || state.Monster==ulong.MaxValue ||
                state.RoleOf(state.Monster)!=VoiceRole.Monster || state.RoleOf(id)!=VoiceRole.Survivor)return false;
            for(int i=0;i<4;i++)for(int j=0;j<i;j++)if(state.PlayerAt(i)==state.PlayerAt(j))return false;
            int survivor=0;
            for(int i=0;i<4;i++)
            {
                ulong member=state.PlayerAt(i);
                if(member==state.Monster)continue;
                if(member==id){index=survivor;return true;}
                survivor++;
            }
            return false;
        }
    }
}
