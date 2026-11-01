using System;

namespace BackroomsPvP
{
    // Read-only observation. The owner validates the bound network source before reading.
    // Notifications request a guarded reread; their payload never authorizes completion.
    public interface IPuzzleProgressSource
    {
        bool IsSolved { get; }
        event Action<bool> SolvedStateChanged;
    }
}
