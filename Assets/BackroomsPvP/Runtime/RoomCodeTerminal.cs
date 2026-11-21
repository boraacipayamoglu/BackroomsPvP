using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public enum CodeSubmitResult : byte { None, Rejected, RateLimited, Wrong, Accepted, AlreadySolved }

    [RequireComponent(typeof(NetworkObject))]
    public sealed class RoomCodeTerminal : NetworkBehaviour, IPuzzleProgressSource
    {
        public const string AwaitingLabel = "CODE TERMINAL\n\nAWAITING CODE\n\nAim here and press E";
        public Vector3 StandingFeet
        {
            get
            {
                var point = transform.position + 1.75f * transform.forward;
                return new Vector3(point.x, 0.1f, point.z);
            }
        }
        public Renderer Indicator;
        public Material WindowSurface;
        public TextMesh Label;
        public TextMesh TranslationLabel;
        // One value keeps the puzzle identity and its solved state consistent for late joiners.
        private readonly NetworkVariable<ushort> puzzleState = new NetworkVariable<ushort>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private MaterialPropertyBlock colors;
        private int lastPuzzleId = -1;
        public int PuzzleId => puzzleState.Value >> 1;
        public bool IsSolved => (puzzleState.Value & 1) != 0;
        public event Action<bool> SolvedStateChanged;

        public override void OnNetworkSpawn()
        {
            if (IsServer) CreatePuzzle(true);
            puzzleState.OnValueChanged += Changed;
            Show(IsSolved);
        }

        public override void OnNetworkDespawn()
        {
            puzzleState.OnValueChanged -= Changed;
            Show(false);
            if (TranslationLabel != null) TranslationLabel.text = PuzzleMapping.WaitingText;
        }

        internal CodeSubmitResult SubmitOnServer(FixedString32Bytes code)
        {
            if (!IsServer || !IsSpawned || code.Length != 4) return CodeSubmitResult.Rejected;
            for (int i = 0; i < code.Length; i++)
                if (code[i] < (byte)'0' || code[i] > (byte)'9') return CodeSubmitResult.Rejected;
            if (IsSolved) return CodeSubmitResult.AlreadySolved;
            if (!code.Equals(new FixedString32Bytes(PuzzleMapping.Answer(PuzzleId)))) return CodeSubmitResult.Wrong;
            puzzleState.Value |= 1;
            return CodeSubmitResult.Accepted;
        }

        private void Changed(ushort before, ushort after) => Show(IsSolved);

        internal void ResetOnServer()
        {
            if (IsServer && IsSpawned) CreatePuzzle(false);
        }

        private void CreatePuzzle(bool initial)
        {
            // Sample all variants except the preceding one without resetting Unity's global RNG.
            int id = UnityEngine.Random.Range(0, PuzzleMapping.Count - (lastPuzzleId >= 0 ? 1 : 0));
            if (lastPuzzleId >= 0 && id >= lastPuzzleId) id++;
#if UNITY_EDITOR || DEBUG
            if (initial && Debug.isDebugBuild)
            {
                string[] args = Environment.GetCommandLineArgs();
                int option = Array.IndexOf(args, "-puzzleId");
                if (option >= 0 && option + 1 < args.Length && int.TryParse(args[option + 1], out int requested) &&
                    requested >= 0 && requested < PuzzleMapping.Count) id = requested;
            }
#endif
            lastPuzzleId = id;
            puzzleState.Value = (ushort)(id << 1);
            Debug.Log("[BPVP-PUZZLE] Started puzzle id=" + id + "; use -puzzleId " + id + " on a development host to reproduce.");
        }

        private void Show(bool complete)
        {
            if (TranslationLabel != null && IsSpawned) TranslationLabel.text = PuzzleMapping.TranslationText(PuzzleId);
            SolvedStateChanged?.Invoke(complete);
            if (Label != null) Label.text = complete ? "CODE TERMINAL\n\nSOLVED" : AwaitingLabel;
            if (Indicator == null) return;
            if (colors == null) colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", complete ? new Color(0.15f, 1, 0.25f) : new Color(0.8f, 0.35f, 0.05f));
            Indicator.SetPropertyBlock(colors);
        }
    }
}
