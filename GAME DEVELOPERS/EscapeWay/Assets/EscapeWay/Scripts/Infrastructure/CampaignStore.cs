using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [Serializable]
    public sealed class CampaignProfile
    {
        public int version = 1, coins, bestScore;
        public int AccountExperience
        {
            get
            {
                long total = 0;
                foreach (int xp in experience) total += xp;
                return (int)Math.Min(int.MaxValue, total);
            }
        }
        public int[] experience = new int[4];
        public int[] stock = new int[CampaignRules.StockSize];
        public bool[] completed = new bool[CampaignRules.StageCount];
        public string activeMatch = "";
        public CampaignReward lastReward = new CampaignReward();

        public bool IsUnlocked(int stage) => stage >= 1 && stage <= completed.Length && (stage == 1 || completed[stage - 2]);
    }

    [Serializable]
    public sealed class CampaignReward
    {
        public string matchId;
        public int experience, coins, nextStage, previousTier, tier;
        public bool completedCampaign;
    }

    public sealed class CampaignStore
    {
        [Serializable] private sealed class Envelope { public string data, checksum; }
        private readonly string path;
        private bool available = true;
        public CampaignProfile Profile { get; private set; }

        public CampaignStore(string directory)
        {
            path = Path.Combine(directory, "campaign-v1.json");
            Profile = Read();
        }

        public MatchState ActiveMatch() => string.IsNullOrEmpty(Profile.activeMatch)
            ? null : JsonUtility.FromJson<MatchState>(Profile.activeMatch);

        public bool Buy(int sku, MatchState live = null)
        {
            if (sku < 0 || sku >= CampaignRules.StockSize || Profile.coins < CampaignRules.Price(sku) ||
                Profile.stock[sku] >= CampaignRules.StockLimit) return false;
            var next = Copy();
            next.coins -= CampaignRules.Price(sku);
            next.stock[sku]++;
            var previous = ActiveMatch();
            // Purchases from home also belong to a saved stage when it resumes.
            if (live == null) live = previous;
            if (live == null) return Commit(next);

            // The profile and active snapshot share one atomic write. Publish to the
            // running engine only after that write succeeds, without replacing its state.
            if (previous == null || live.matchId != previous.matchId || live.phase == MatchPhase.Finished ||
                live.lastCommandId != previous.lastCommandId || live.config?.IsCampaign != true || !MatchEngine.IsValidSnapshot(live)) return false;
            for (int i = 0; i < next.stock.Length; i++)
                if (previous.players[0].stock[i] != live.players[0].stock[i]) return false;
            var snapshot = MatchSnapshots.Copy(live);
            int count = ++snapshot.players[0].stock[sku];
            snapshot.config.campaignStock[sku] = Math.Max(snapshot.config.campaignStock[sku], count);
            if (!MatchEngine.IsValidSnapshot(snapshot)) return false;
            next.activeMatch = JsonUtility.ToJson(snapshot);
            if (!Commit(next)) return false;
            live.config.campaignStock[sku] = snapshot.config.campaignStock[sku];
            live.players[0].stock[sku] = count;
            return true;
        }

        public bool Start(MatchState state)
        {
            if (state?.config?.IsCampaign != true || ActiveMatch() != null || !Profile.IsUnlocked(state.config.progressionLevel) ||
                !MatchEngine.IsValidSnapshot(state)) return false;
            for (int sku = 0; sku < Profile.stock.Length; sku++)
                if (state.players[0].stock[sku] != Profile.stock[sku]) return false;
            var next = Copy();
            next.activeMatch = JsonUtility.ToJson(state);
            return Commit(next);
        }

        public bool Save(MatchState state)
        {
            if (state?.config?.IsCampaign != true) return false;
            var previous = ActiveMatch();
            if (previous == null || previous.matchId != state.matchId)
                return state.phase == MatchPhase.Finished && Profile.lastReward.matchId == state.matchId;
            if (state.lastCommandId < previous.lastCommandId || !MatchEngine.IsValidSnapshot(state)) return false;

            var next = Copy();
            for (int sku = 0; sku < next.stock.Length; sku++)
            {
                int used = previous.players[0].stock[sku] - state.players[0].stock[sku];
                if (used < 0 || used > next.stock[sku]) return false;
                next.stock[sku] -= used;
            }
            if (state.phase == MatchPhase.Finished)
            {
                next.activeMatch = "";
                next.lastReward = Reward(next, state);
            }
            else next.activeMatch = JsonUtility.ToJson(state);
            return Commit(next);
        }

        public bool Abandon()
        {
            var state = ActiveMatch();
            if (state == null) return false;
            var next = Copy();
            next.activeMatch = "";
            next.lastReward = new CampaignReward { matchId = state.matchId };
            return Commit(next);
        }

        private static CampaignReward Reward(CampaignProfile profile, MatchState state)
        {
            profile.bestScore = Math.Max(profile.bestScore, state.scores[0]);
            bool won = state.winner == 0;
            int stage = state.config.progressionLevel;
            int character = state.config.characters[0];
            int before = CampaignRules.Tier(profile.experience[character]);
            int xp = state.finishReason == "resign" ? 0 : won ? 100 : 40;
            int coins = state.finishReason == "resign" ? 0 : won ? 30 : 10;
            bool firstWin = won && !profile.completed[stage - 1];
            if (won) profile.completed[stage - 1] = true;
            profile.coins = (int)Math.Min(int.MaxValue, (long)profile.coins + coins);
            profile.experience[character] = (int)Math.Min(int.MaxValue, (long)profile.experience[character] + xp);
            return new CampaignReward
            {
                matchId = state.matchId, experience = xp, coins = coins,
                previousTier = before, tier = CampaignRules.Tier(profile.experience[character]),
                nextStage = firstWin && stage < CampaignRules.StageCount ? stage + 1 : 0,
                completedCampaign = won && stage == CampaignRules.StageCount
            };
        }

        private CampaignProfile Copy() => JsonUtility.FromJson<CampaignProfile>(JsonUtility.ToJson(Profile));

        private CampaignProfile Read()
        {
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(candidate));
                    if (envelope == null || envelope.data == null || Digest(envelope.data) != envelope.checksum)
                        throw new InvalidDataException("Campaign checksum mismatch.");
                    var profile = JsonUtility.FromJson<CampaignProfile>(envelope.data);
                    if (profile == null || profile.version != 1 || profile.coins < 0 || profile.experience?.Length != 4 ||
                        !Array.TrueForAll(profile.experience, xp => xp >= 0) || profile.completed?.Length != CampaignRules.StageCount ||
                        !CampaignRules.ValidStock(profile.stock) || profile.lastReward == null)
                        throw new InvalidDataException("Invalid campaign profile.");
                    for (int i = 1; i < profile.completed.Length; i++)
                        if (profile.completed[i] && !profile.completed[i - 1]) throw new InvalidDataException("Invalid campaign unlocks.");
                    if (!string.IsNullOrEmpty(profile.activeMatch))
                    {
                        var match = JsonUtility.FromJson<MatchState>(profile.activeMatch);
                        bool upgraded = UpgradeMovement(match);
                        if (match?.config?.IsCampaign != true || !MatchEngine.IsValidSnapshot(match) || match.phase == MatchPhase.Finished ||
                            !profile.IsUnlocked(match.config.progressionLevel))
                            throw new InvalidDataException("Invalid active campaign match.");
                        for (int sku = 0; sku < profile.stock.Length; sku++)
                            if (match.players[0].stock[sku] > profile.stock[sku]) throw new InvalidDataException("Invalid campaign inventory.");
                        if (upgraded) profile.activeMatch = JsonUtility.ToJson(match);
                    }
                    return profile;
                }
                catch (Exception exception) { Debug.LogWarning("EscapeWay campaign load: " + exception.Message); }
            }
            available = !File.Exists(path) && !File.Exists(path + ".bak");
            return new CampaignProfile();
        }

        private static bool UpgradeMovement(MatchState match)
        {
            if (match?.config?.IsCampaign != true || match.openingBombRollsRemaining != 0) return false;

            bool hasDice = match.die1 >= 1 && match.die1 <= 6 && match.die2 >= 1 && match.die2 <= 6;
            bool beforeRoll = match.phase == MatchPhase.AwaitRoll && match.stepsLeft == 0 &&
                (match.turn == 1 ? hasDice : match.die1 == 0 && match.die2 == 0);
            bool afterRoll = match.phase == MatchPhase.Acting && hasDice && match.stepsLeft == match.die1 + match.die2;
            if (!beforeRoll && !afterRoll) return false;

            match.phase = MatchPhase.Acting;
            match.stepsLeft = 1;
            match.die1 = match.die2 = 0;
            return true;
        }

        private bool Commit(CampaignProfile next)
        {
            if (!available) return false;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string data = JsonUtility.ToJson(next);
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope { data = data, checksum = Digest(data) }));
                using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (File.Exists(path))
                {
                    // Keep a validated previous generation, including when startup fell back to the backup.
                    string prior = JsonUtility.ToJson(Profile);
                    File.WriteAllText(path + ".bak.tmp", JsonUtility.ToJson(new Envelope { data = prior, checksum = Digest(prior) }));
                    Replace(path + ".bak.tmp", path + ".bak");
                }
                Replace(temporary, path);
                Profile = next;
                return true;
            }
            catch (Exception exception) { Debug.LogWarning("EscapeWay campaign save: " + exception.Message); return false; }
        }

        private static void Replace(string temporary, string destination)
        {
            if (File.Exists(destination)) File.Replace(temporary, destination, null);
            else File.Move(temporary, destination);
        }

        private static string Digest(string value)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
    }
}
