using System.IO;
using System.Reflection;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private readonly ulong[] participantIds = new ulong[4];
        private ulong departedConnection;
        private LanParticipantRegistry IdentityRegistry => (LanParticipantRegistry)typeof(LanSession)
            .GetField("lanParticipants", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
        private bool StepParticipantIdentity()
        {
            switch (command)
            {
                case "identity-baseline":
                    if (slot == 0)
                    {
                        Require(IdentityRegistry.ActiveCount == 4 && IdentityRegistry.RememberedCount == 4, "four unique initial participants");
                        for (int i = 0; i < 4; i++)
                        {
                            Require(session.TryGetParticipantId(ids[i], out participantIds[i]) && participantIds[i] != 0, "participant mapping");
                            for (int j = 0; j < i; j++) Require(participantIds[j] != participantIds[i], "distinct participants");
                        }
                        departedConnection = ids[1];
                    }
                    Ack(); return true;
                case "identity-departed":
                    if (slot == 0)
                    {
                        Require(IdentityRegistry.ActiveCount == 3 && IdentityRegistry.RememberedCount == 4 &&
                            !session.TryGetParticipantId(departedConnection, out _), "leave releases connection but remembers participant");
                        CheckOtherParticipants();
                    }
                    Ack(); return true;
                case "identity-duplicate":
                    if (slot == 1)
                    {
                        if (!acted)
                        {
                            acted = true;
                            Require(session.SelectLanProfile(2) && session.StartTestSession(false), "attempt connected local profile");
                        }
                        if (!Offline() || Elapsed < 1) return true;
                        // Require actual host-side approval rejection, not merely a client timeout.
                        if (!File.Exists(Path.Combine(folder, "identity-denied.txt"))) return true;
                        Require(session.SelectLanProfile(1), "restore local profile after rejection");
                    }
                    else if (slot == 0)
                    {
                        if (Elapsed < 2) return true;
                        Require(IdentityRegistry.ActiveCount == 3 && IdentityRegistry.RememberedCount == 4, "duplicate consumes no participant");
                        if (!FileHasIdentityDenial()) return true;
                        File.WriteAllText(Path.Combine(folder, "identity-denied.txt"), "host rejected duplicate");
                    }
                    if (slot != 1 && slot != 0 && Elapsed < 2) return true;
                    Ack(); return true;
                case "identity-returned":
                    if (slot == 0)
                    {
                        Require(ids[1] != departedConnection && !session.TryGetParticipantId(departedConnection, out _) &&
                            session.TryGetParticipantId(ids[1], out var returned) && returned == participantIds[1], "new connection resolves original participant");
                        Require(IdentityRegistry.ActiveCount == 4 && IdentityRegistry.RememberedCount == 4, "return consumes no new history");
                        CheckOtherParticipants();
                    }
                    Ack(); return true;
                case "identity-restart-client":
                    if (Local == null || Run == null || Run.Lobby.Count != 4 || Elapsed < 0.5) return true;
                    Ack(); return true;
                case "identity-cleared":
                    if (!Offline()) return true;
                    Require(IdentityRegistry.ActiveCount == 0 && IdentityRegistry.RememberedCount == 0, "shutdown clears session registry");
                    Ack(); return true;
                default: return false;
            }
        }
        private void CheckOtherParticipants()
        {
            for (int i = 0; i < 4; i++) if (i != 1)
                Require(session.TryGetParticipantId(ids[i], out var participant) && participant == participantIds[i], "unrelated identity stable");
        }
        private bool FileHasIdentityDenial()
        {
            using var log = new FileStream(Path.Combine(folder, "peer-0.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(log);
            string line;
            while ((line = reader.ReadLine()) != null)
                if (line.Contains("event=approval-rejected id=") && line.Contains(" detail=identity ")) return true;
            return false;
        }
#endif
    }
}
