using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    public sealed class MatchSaveStore
    {
        [Serializable] private sealed class Envelope { public int version = 2; public string payload, checksum; public long savedUtcTicks; public bool clockWasRunning; }
        private readonly Func<DateTime> utcNow;
        private readonly int version;
        private static string CheckedContent(Envelope e) => e.payload + "|" + e.savedUtcTicks.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + (e.clockWasRunning ? "1" : "0");
        public string PathName { get; private set; }
        public string LastError { get; private set; } = "";
        public MatchSaveStore(string directory, Func<DateTime> utcNow = null, int version = 2) { this.version=version; Directory.CreateDirectory(directory); PathName = Path.Combine(directory, "match-v"+version+".json"); this.utcNow = utcNow ?? (() => DateTime.UtcNow); }
        private static string Hash(string value)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
        public bool Save(MatchState state, bool clockWasRunning = false)
        {
            try
            {
                if (state.phase == MatchPhase.Finished) { Clear(); return true; }
                var payload = JsonUtility.ToJson(state);
                var envelope = new Envelope { version=version, payload = payload, savedUtcTicks = utcNow().Ticks, clockWasRunning = clockWasRunning && !state.handoverPending && !state.IsOpeningBombRoll };
                envelope.checksum = Hash(CheckedContent(envelope));
                var text = JsonUtility.ToJson(envelope);
                string temporary = PathName + ".tmp";
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text); stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                if (File.Exists(PathName))
                {
                    // Copy the old complete file, then atomically rename both files.
                    // Android SELinux forbids the hard link attempted by File.Replace with a backup name.
                    string backup = PathName + ".bak", backupTemporary = backup + ".tmp";
                    File.Copy(PathName, backupTemporary, true);
                    ReplaceOrMove(backupTemporary, backup);
                    ReplaceOrMove(temporary, PathName);
                }
                else File.Move(temporary, PathName);
                LastError = ""; return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogWarning("EscapeWay save: " + e.Message); return false; }
        }
        private static void ReplaceOrMove(string source, string destination)
        {
            if (File.Exists(destination)) File.Replace(source, destination, null);
            else File.Move(source, destination);
        }
        public MatchState Load()
        {
            foreach (var filename in new[] { PathName, PathName + ".bak" })
            {
                if (!File.Exists(filename)) continue;
                try
                {
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(filename));
                    if (envelope == null || envelope.version != version || string.IsNullOrEmpty(envelope.payload) || Hash(CheckedContent(envelope)) != envelope.checksum) throw new InvalidDataException("Save checksum mismatch");
                    var state = JsonUtility.FromJson<MatchState>(envelope.payload);
                    MatchEngine.UpgradeSavedOpeningBombRolls(state);
                    if ((version==3 && state.config.rulesVersion!=3) || !MatchEngine.IsValidSnapshot(state) || state.phase == MatchPhase.Finished) throw new InvalidDataException("Invalid match state");
                    if (envelope.clockWasRunning)
                    {
                        // An orderly pause writes a stopped clock. A process killed while
                        // running must charge elapsed real time instead of refunding the autosave gap.
                        double elapsed = Math.Max(0, (utcNow().Ticks - envelope.savedUtcTicks) / (double)TimeSpan.TicksPerSecond);
                        new MatchEngine(state).AdvanceClock(elapsed);
                    }
                    return state;
                }
                catch (Exception e) { LastError = e.Message; Debug.LogWarning("EscapeWay load: " + e.Message); }
            }
            return null;
        }
        public void Clear()
        {
            foreach (var p in new[] { PathName, PathName + ".bak", PathName + ".tmp", PathName + ".bak.tmp" }) if (File.Exists(p)) File.Delete(p);
        }
    }
}
