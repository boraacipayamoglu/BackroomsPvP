using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public enum CodeSubmitResult : byte { None, Rejected, RateLimited, Wrong, Accepted, AlreadySolved }

    [RequireComponent(typeof(NetworkObject))]
    public sealed class RoomCodeTerminal : NetworkBehaviour
    {
        public Renderer Indicator;
        public TextMesh Label;
        private readonly NetworkVariable<bool> solved = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private MaterialPropertyBlock colors;
        public bool IsSolved => solved.Value;
        public event Action<bool> SolvedStateChanged;

        public override void OnNetworkSpawn()
        {
            if (IsServer) solved.Value = false;
            solved.OnValueChanged += Changed;
            Show(solved.Value);
        }

        public override void OnNetworkDespawn()
        {
            solved.OnValueChanged -= Changed;
            Show(false);
        }

        // The fixed answer matches the accepted clue boards. No round generation in this slice.
        internal CodeSubmitResult SubmitOnServer(FixedString32Bytes code)
        {
            if (!IsServer || !IsSpawned || code.Length != 4) return CodeSubmitResult.Rejected;
            for (int i = 0; i < code.Length; i++)
                if (code[i] < (byte)'0' || code[i] > (byte)'9') return CodeSubmitResult.Rejected;
            if (solved.Value) return CodeSubmitResult.AlreadySolved;
            if (!code.Equals(new FixedString32Bytes("7427"))) return CodeSubmitResult.Wrong;
            solved.Value = true;
            return CodeSubmitResult.Accepted;
        }

        private void Changed(bool before, bool after) => Show(after);

        internal void ResetOnServer()
        {
            if (IsServer && IsSpawned) { solved.Value = false; Show(false); }
        }

        private void Show(bool complete)
        {
            SolvedStateChanged?.Invoke(complete);
            if (Label != null) Label.text = complete ? "CODE TERMINAL\n\nSOLVED" :
                "CODE TERMINAL\n\nAWAITING CODE\n\nAim here to enter 4 digits";
            if (Indicator == null) return;
            if (colors == null) colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", complete ? new Color(0.15f, 1, 0.25f) : new Color(0.8f, 0.35f, 0.05f));
            Indicator.SetPropertyBlock(colors);
        }
    }
}
