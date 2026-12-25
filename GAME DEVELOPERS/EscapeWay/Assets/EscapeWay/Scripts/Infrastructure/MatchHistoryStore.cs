using System;
using System.IO;
using System.Text;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    // Local completed-match history. Each match ID contributes to XP at most once.
    public sealed class MatchHistoryStore
    {
        private readonly string directory;
        public MatchHistoryStore(string root) { directory = Path.Combine(root, "MatchHistory"); }
        public static bool EarnsExperience(MatchState state) => state?.phase == MatchPhase.Finished &&
            state.winner == 0 && state.config != null && state.config.solo &&
            state.config.progressionLevel >= 1 && state.config.progressionLevel <= PlayerProgression.MaxLevel;

        public bool Contains(string matchId) => Guid.TryParseExact(matchId, "N", out _) &&
            File.Exists(Path.Combine(directory, matchId + ".json"));

        public int BestScore { get; private set; }

        public int ReadExperience()
        {
            BestScore = 0;
            if (!Directory.Exists(directory)) return 0;
            int experience = 0;
            try
            {
                foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
                {
                    string id = Path.GetFileNameWithoutExtension(path);
                    if (!Guid.TryParseExact(id, "N", out _)) continue;
                    try
                    {
                        var state = JsonUtility.FromJson<MatchState>(File.ReadAllText(path));
                        if (state?.matchId != id || state.phase != MatchPhase.Finished) continue;
                        if (state.scores?.Length == 2) BestScore = Math.Max(BestScore, state.scores[0]);
                        if (EarnsExperience(state))
                            experience += PlayerProgression.ExperiencePerWin;
                    }
                    catch (Exception e) { Debug.LogWarning("EscapeWay history read: " + e.Message); }
                }
            }
            catch (Exception e) { Debug.LogWarning("EscapeWay history read: " + e.Message); }
            return experience;
        }

        public bool Record(MatchState state)
        {
            if (state?.phase != MatchPhase.Finished || !Guid.TryParseExact(state.matchId, "N", out _)) return false;
            if (Contains(state.matchId)) return true;

            string path = Path.Combine(directory, state.matchId + ".json");
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(state, true));
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                try { File.Move(temporary, path); }
                catch (IOException) when (File.Exists(path)) { } // A concurrent writer already committed the same match.
                return true;
            }
            catch (Exception e) { Debug.LogWarning("EscapeWay history: " + e.Message); return false; }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
