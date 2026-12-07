using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public sealed class MerchantContractCriteria
    {
        public string ContractId;
        public string Title;
        public EssenceType RequiredEssence;
        public float MinEssenceAmount;
        public bool EnforceDeliveryForm;
        public DeliveryForm RequiredForm;
        public float MinCoherence;
        public EssenceType ForbiddenEssence;
        public float ForbiddenMaxAmount = 9999.0f;
        public int RewardBonusGold;
    }

    public sealed class AppraisalQuote
    {
        public int BaseValue;
        public int DiscoveryBonus;
        public int ContractBonus;
        public int TotalGold;
        public bool IsFirstDiscovery;
        public bool MatchesContract;
        public string Verdict;
    }

    public sealed class MerchantAppraisalEngine
    {
        public static AppraisalQuote Appraise(
            BrewedPotionResult potion,
            HashSet<string> discoveredSignatures,
            MerchantContractCriteria contract = null
        )
        {
            if (potion == null)
            {
                throw new ArgumentNullException(nameof(potion));
            }

            float potencySum = 0.0f;
            int nonBackfireCount = 0;
            bool hasBackfire = false;
            foreach (PotionEffectEntry e in potion.Effects)
            {
                if (e.IsBackfire)
                {
                    hasBackfire = true;
                }
                else
                {
                    nonBackfireCount++;
                    potencySum += e.Potency;
                }
            }

            float coherenceFactor = 0.5f + (potion.Coherence / 100.0f) * 0.8f;
            float tierBonus = 1.0f + Math.Max(0, nonBackfireCount - 1) * 0.35f;
            int baseVal = (int)Math.Round(Math.Max(5.0f, (10.0f + potencySum * 2.2f) * coherenceFactor * tierBonus));
            if (hasBackfire)
            {
                baseVal = Math.Max(3, baseVal / 2);
            }

            bool isNew = discoveredSignatures == null || !discoveredSignatures.Contains(potion.SignatureHash);
            int discoveryBonus = isNew ? baseVal : 0;

            bool matchesContract = false;
            int contractBonus = 0;
            if (contract != null)
            {
                bool essenceOk = potion.FinalSpectrum.Get(contract.RequiredEssence) >= contract.MinEssenceAmount;
                bool formOk = !contract.EnforceDeliveryForm || potion.DeliveryForm == contract.RequiredForm;
                bool coherenceOk = potion.Coherence >= contract.MinCoherence;
                bool forbiddenOk = potion.FinalSpectrum.Get(contract.ForbiddenEssence) <= contract.ForbiddenMaxAmount;
                if (essenceOk && formOk && coherenceOk && forbiddenOk)
                {
                    matchesContract = true;
                    contractBonus = contract.RewardBonusGold;
                }
            }

            string verdict = hasBackfire
                ? "Volatile mixture! Careful handling required."
                : (isNew ? "Fascinating new discovery!" : "Solid alchemical craftsmanship.");

            return new AppraisalQuote
            {
                BaseValue = baseVal,
                DiscoveryBonus = discoveryBonus,
                ContractBonus = contractBonus,
                TotalGold = baseVal + discoveryBonus + contractBonus,
                IsFirstDiscovery = isNew,
                MatchesContract = matchesContract,
                Verdict = verdict
            };
        }
    }
}
