using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    [Serializable]
    public sealed class SubstanceProfile
    {
        public string Id;
        public string DisplayName;
        public EssenceSpectrum ActiveSpectrum;
        public EssenceSpectrum HiddenSpectrum;
        public float Coherence;
        public float Entropy;
        public float PhaseAngle;
        public DeliveryForm PreferredForm;
        public bool PhaseLocked;
        public HashSet<string> Tags;
        public List<string> ProcessHistory;

        public SubstanceProfile()
        {
            Id = string.Empty;
            DisplayName = string.Empty;
            ActiveSpectrum = new EssenceSpectrum();
            HiddenSpectrum = new EssenceSpectrum();
            Coherence = 60.0f;
            Entropy = 20.0f;
            PhaseAngle = 0.0f;
            PreferredForm = DeliveryForm.Drink;
            PhaseLocked = false;
            Tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ProcessHistory = new List<string>();
        }

        public SubstanceProfile Clone()
        {
            SubstanceProfile copy = new SubstanceProfile
            {
                Id = Id,
                DisplayName = DisplayName,
                ActiveSpectrum = ActiveSpectrum != null ? ActiveSpectrum.Clone() : new EssenceSpectrum(),
                HiddenSpectrum = HiddenSpectrum != null ? HiddenSpectrum.Clone() : new EssenceSpectrum(),
                Coherence = Coherence,
                Entropy = Entropy,
                PhaseAngle = PhaseAngle,
                PreferredForm = PreferredForm,
                PhaseLocked = PhaseLocked,
                Tags = Tags != null ? new HashSet<string>(Tags, StringComparer.OrdinalIgnoreCase) : new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                ProcessHistory = ProcessHistory != null ? new List<string>(ProcessHistory) : new List<string>()
            };
            return copy;
        }

        public static float NormalizeAngle(float deg)
        {
            float wrapped = deg % 360.0f;
            return wrapped < 0.0f ? wrapped + 360.0f : wrapped;
        }

        public static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        public static float ShortestAngleDelta(float aDeg, float bDeg)
        {
            float diff = NormalizeAngle(bDeg - aDeg);
            if (diff > 180.0f)
            {
                diff -= 360.0f;
            }
            return diff;
        }
    }
}
