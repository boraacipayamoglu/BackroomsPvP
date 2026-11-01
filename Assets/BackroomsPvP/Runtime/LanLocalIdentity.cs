using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace BackroomsPvP
{
    // Public prototype identity, persisted independently for each local test profile. Not a secret/Steam ID.
    public static class LanLocalIdentity
    {
        public static string DirectoryFor(string[] args)
        {
            int i = Array.IndexOf(args, "-lanProfileDirectory");
            if (i >= 0)
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                    throw new ArgumentException("Missing LAN profile directory.");
                return Path.GetFullPath(args[i + 1]);
            }
#if UNITY_EDITOR || DEBUG
            foreach (string flag in new[] { "-cctvLifecycleFolder", "-editorLifecycleFolder" })
            {
                i = Array.IndexOf(args, flag);
                if (i >= 0 && i + 1 < args.Length) return Path.Combine(Path.GetFullPath(args[i + 1]), "LanProfiles");
            }
            i = Array.IndexOf(args, "-logFile");
            if (Debug.isDebugBuild && Array.IndexOf(args, "-batchmode") >= 0 && i >= 0 && i + 1 < args.Length)
                return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[i + 1])), "LanProfiles");
#endif
            return Path.Combine(Application.persistentDataPath, "LanPrototypeProfiles");
        }
        public static int ProfileFor(string[] args)
        {
            int i = Array.IndexOf(args, "-lanProfile");
            if (i >= 0) return i + 1 < args.Length && int.TryParse(args[i + 1], out int selected) && selected >= 0 && selected <= 3 ? selected : -1;
#if UNITY_EDITOR || DEBUG
            foreach (string flag in new[] { "-cctvLifecycleSlot", "-lobbySlot", "-attackSlot", "-captureSlot", "-escapeSlot", "-defenseSlot", "-cctvSlot" })
            {
                i = Array.IndexOf(args, flag);
                if (i >= 0) return i + 1 < args.Length && int.TryParse(args[i + 1], out int slot) && slot >= 0 && slot <= 3 ? slot : 0;
            }
#endif
            return 0;
        }
        public static bool TryLoad(string directory, int profile, bool host, out Guid id)
        {
            id = Guid.Empty;
            if (profile < 0 || profile > 3 || string.IsNullOrEmpty(directory)) return false;
            string name = (host ? "host" : "client") + (profile == 0 ? "" : "-" + profile);
            System.IO.Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name + ".id");
            using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            if (file.Length == 0)
            {
                id = Guid.NewGuid(); byte[] bytes = Encoding.ASCII.GetBytes(id.ToString("N"));
                file.Write(bytes, 0, bytes.Length); file.Flush(true); return true;
            }
            if (file.Length != 32) return false;
            var saved = new byte[32]; if (file.Read(saved, 0, saved.Length) != saved.Length) return false;
            return Guid.TryParseExact(Encoding.ASCII.GetString(saved), "N", out id) && id != Guid.Empty;
        }
    }
}
