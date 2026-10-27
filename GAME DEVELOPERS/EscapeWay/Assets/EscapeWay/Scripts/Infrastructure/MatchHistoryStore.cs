using System;
using System.IO;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    // Local completed-match telemetry; never uploads data. One record per match ID.
    public sealed class MatchHistoryStore
    {
        private readonly string directory;
        public MatchHistoryStore(string root) { directory = Path.Combine(root, "MatchHistory"); }
        public void Record(MatchState state)
        {
            if (state.phase != MatchPhase.Finished || string.IsNullOrEmpty(state.matchId)) return;
            try
            {
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, state.matchId + ".json");
                if (!File.Exists(path)) File.WriteAllText(path, JsonUtility.ToJson(state, true));
            }
            catch (Exception e) { Debug.LogWarning("EscapeWay history: " + e.Message); }
        }
    }
}
