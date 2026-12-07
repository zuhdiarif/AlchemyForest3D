using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Data
{
    [CreateAssetMenu(menuName = "AlchemyForest/Data/Compound Effect Rule", fileName = "Rule_New")]
    public sealed class CompoundEffectRuleSO : ScriptableObject
    {
        public string RuleId;
        public string DisplayName;
        public EssenceType PrimaryEssence;
        public EssenceType SecondaryEssence;
        public bool RequiresSecondary = true;
        public PhaseRelation RequiredRelation = PhaseRelation.InPhase;
        public float MinCombinedPower = 25.0f;
        public string RequiredTag;
        public string EffectId;
        public bool IsParadoxInversion;

        public CompoundRuleDefinition ToRuleDefinition()
        {
            return new CompoundRuleDefinition
            {
                RuleId = string.IsNullOrEmpty(RuleId) ? name : RuleId,
                DisplayName = string.IsNullOrEmpty(DisplayName) ? name : DisplayName,
                PrimaryEssence = PrimaryEssence,
                SecondaryEssence = SecondaryEssence,
                RequiresSecondary = RequiresSecondary,
                RequiredRelation = RequiredRelation,
                MinCombinedPower = MinCombinedPower,
                RequiredTag = RequiredTag ?? string.Empty,
                EffectId = EffectId,
                IsParadoxInversion = IsParadoxInversion
            };
        }
    }
}
