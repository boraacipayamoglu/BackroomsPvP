using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class InputSequenceChecks
    {
        private static int checks;
        [MenuItem("BackroomsPvP/Checks/Run Input Sequence Checks")]
        public static void Run()
        {
            checks = 0;
            var gate = new InputSequenceGate();
            Require(!gate.HasValue, "new stream has no accepted input");
            Accept(ref gate, 0, "zero is a valid first value");
            Reject(ref gate, 0, "duplicate zero");
            Reject(ref gate, uint.MaxValue, "older packet across wrap");
            Accept(ref gate, 1, "next input");
            Accept(ref gate, 100, "packet loss may skip values");
            Reject(ref gate, 2, "delayed old movement after newer stop");
            Reject(ref gate, 100, "duplicate stop cannot refresh freshness");
            Accept(ref gate, 101, "new input after rejections");
            Reject(ref gate, unchecked(101u + 0x80000000u), "ambiguous half-range");
            Accept(ref gate, unchecked(101u + 0x7fffffffu), "largest unambiguous forward step");

            gate = default;
            Accept(ref gate, uint.MaxValue - 1, "fresh stream may begin near wrap");
            Accept(ref gate, uint.MaxValue, "last value before wrap");
            Accept(ref gate, 0, "wrap to zero");
            Reject(ref gate, uint.MaxValue, "old held input after wrapped release");
            Accept(ref gate, 1, "continue after wrap");
            Reject(ref gate, 0, "wrapped duplicate");
            Reject(ref gate, 0x80000001u, "half-range at low value");

            var peer = new InputSequenceGate();
            Accept(ref peer, 1, "independent player stream");
            Accept(ref gate, 2, "other stream keeps its watermark");
            Reject(ref peer, 0, "peer rejects its own old input");
            Require(gate.Latest == 2 && peer.Latest == 1, "streams are independent");
            // Run/life transitions retain this stream; a freshly spawned object gets a new one.
            Accept(ref gate, 3, "stream continues across gameplay context changes");
            Reject(ref gate, 1, "restarting a run does not accept low sequence replay");
            gate = default;
            Accept(ref gate, 1, "fresh spawn can restart numbering");
            Reject(ref gate, 1, "fresh spawn still rejects duplicates");
            Debug.Log("[BPVP-INPUT-SEQUENCE] PASS checks=" + checks + "; serial ordering/wrap only; RPC authority/lifecycle tested separately.");
        }
        private static void Accept(ref InputSequenceGate gate, uint value, string name)
        { Require(gate.TryAccept(value) && gate.HasValue && gate.Latest == value, name); }
        private static void Reject(ref InputSequenceGate gate, uint value, string name)
        {
            uint before = gate.Latest;
            Require(!gate.TryAccept(value) && gate.HasValue && gate.Latest == before, name + " retains watermark");
        }
        private static void Require(bool passed, string name)
        { checks++; if (!passed) throw new InvalidOperationException("[BPVP-INPUT-SEQUENCE] FAIL " + name); }
    }
}
