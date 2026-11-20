using System;
using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName = "Escape Way/Campaign Catalog")]
    public sealed class CampaignCatalog : ScriptableObject
    {
        public CampaignStage[] stages = Defaults();

        public CampaignStage Stage(int number)
        {
            if (number < 1 || number > CampaignRules.StageCount) throw new ArgumentOutOfRangeException(nameof(number));
            if (stages == null || stages.Length != CampaignRules.StageCount ||
                stages[number - 1]?.number != number || !CampaignRules.ValidStage(stages[number - 1]))
                throw new InvalidOperationException($"Campaign stage {number} has invalid settings.");
            return stages[number - 1];
        }

        private static CampaignStage[] Defaults()
        {
            var data = new CampaignStage[CampaignRules.StageCount];
            for (int i = 0; i < data.Length; i++) data[i] = CampaignRules.DefaultStage(i + 1);
            return data;
        }
    }
}
