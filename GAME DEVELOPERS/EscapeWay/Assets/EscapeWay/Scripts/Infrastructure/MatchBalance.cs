using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName = "Escape Way/Match Balance")]
    public sealed class MatchBalance : ScriptableObject
    {
        [Header("Competitive baseline: seconds per player")]
        [Min(1)] public int secondsPerPlayer = 120;
        [Header("Arcade: equal resources for both players")]
        public int chargeLow = 1, chargeHigh = 2, chargeHighThreshold = 9;
        public int maxCharge = 5, bombCost = 5, arcadeBombDamage = 50;
        public MatchConfig CreateConfig(MatchMode mode = MatchMode.Competitive) => new MatchConfig {
            rulesVersion = 3, mode = mode, balanceVersion = mode == MatchMode.Arcade ? 1 : 0, scoringVersion = 1,
            initialWalls = mode == MatchMode.Arcade ? 6 : 9,
            totalSeconds = secondsPerPlayer * 2, chargeLow = chargeLow, chargeHigh = chargeHigh,
            chargeHighThreshold = chargeHighThreshold, maxCharge = maxCharge, bombCost = bombCost, arcadeBombDamage = arcadeBombDamage };
    }
}
