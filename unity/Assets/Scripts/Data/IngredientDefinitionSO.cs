using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Data
{
    [CreateAssetMenu(menuName = "AlchemyForest/Data/Ingredient Definition", fileName = "Ingredient_New")]
    public sealed class IngredientDefinitionSO : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public bool IsSolvent;
        public float[] ActiveEssences = new float[EssenceSpectrum.ChannelCount];
        public float[] HiddenEssences = new float[EssenceSpectrum.ChannelCount];
        [Range(0.0f, 100.0f)] public float BaseCoherence = 65.0f;
        [Range(0.0f, 100.0f)] public float BaseEntropy = 20.0f;
        [Range(0.0f, 360.0f)] public float BasePhaseAngle = 0.0f;
        public DeliveryForm PreferredForm = DeliveryForm.Drink;
        public List<string> Tags = new List<string>();

        public SubstanceProfile CreateRuntimeInstance()
        {
            SubstanceProfile profile = new SubstanceProfile
            {
                Id = string.IsNullOrEmpty(Id) ? name : Id,
                DisplayName = string.IsNullOrEmpty(DisplayName) ? name : DisplayName,
                ActiveSpectrum = new EssenceSpectrum(ActiveEssences),
                HiddenSpectrum = new EssenceSpectrum(HiddenEssences),
                Coherence = BaseCoherence,
                Entropy = BaseEntropy,
                PhaseAngle = SubstanceProfile.NormalizeAngle(BasePhaseAngle),
                PreferredForm = PreferredForm
            };
            if (Tags != null)
            {
                foreach (string t in Tags)
                {
                    if (!string.IsNullOrWhiteSpace(t))
                    {
                        profile.Tags.Add(t.Trim());
                    }
                }
            }
            return profile;
        }
    }
}
