using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public sealed class OperatorContext
    {
        public SubstanceProfile Solvent;
        public float Intensity = 0.5f;
        public float Duration = 0.5f;
        public DeliveryForm TargetForm = DeliveryForm.ThrowSplash;
        public bool HasSilverMortar;
        public bool HasStationMastery;
    }

    public sealed class SubstanceOperationResult
    {
        public SubstanceProfile PrimaryOutput;
        public SubstanceProfile ByproductOutput;
        public string Summary;
    }

    public interface IAlchemicalOperator
    {
        ProcessStationType StationType { get; }
        SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context);
    }

    public sealed class AlchemicalOperatorRegistry
    {
        private readonly Dictionary<ProcessStationType, IAlchemicalOperator> _operators = new Dictionary<ProcessStationType, IAlchemicalOperator>();

        public AlchemicalOperatorRegistry()
        {
            Register(new AblutionOperator());
            Register(new TriturationOperator());
            Register(new CalcinationOperator());
            Register(new MacerationOperator());
            Register(new DistillationOperator());
            Register(new CrystallizationOperator());
        }

        public void Register(IAlchemicalOperator op)
        {
            if (op != null)
            {
                _operators[op.StationType] = op;
            }
        }

        public SubstanceOperationResult Execute(ProcessStationType station, SubstanceProfile input, OperatorContext context)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }
            if (!_operators.TryGetValue(station, out IAlchemicalOperator op))
            {
                throw new InvalidOperationException("No operator registered for station: " + station);
            }
            OperatorContext safeContext = context ?? new OperatorContext();
            SubstanceOperationResult res = op.Apply(input, safeContext);
            if (safeContext.HasStationMastery && res != null && res.PrimaryOutput != null)
            {
                if (res.PrimaryOutput.ActiveSpectrum != null)
                {
                    res.PrimaryOutput.ActiveSpectrum.Scale(1.08f);
                }
                res.PrimaryOutput.Coherence = SubstanceProfile.Clamp(res.PrimaryOutput.Coherence + 5.0f, 0.0f, 100.0f);
            }
            return res;
        }
    }

    public sealed class AblutionOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Ablution;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            SubstanceProfile outSub = input.Clone();
            SubstanceProfile solvent = context.Solvent;

            if (solvent != null)
            {
                outSub.ActiveSpectrum.AddScaled(solvent.ActiveSpectrum, 0.35f);
                foreach (string tag in solvent.Tags)
                {
                    if (string.Equals(tag, "Solvent", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    outSub.Tags.Add(tag);
                }
                if (!input.Tags.Contains("Solvent"))
                {
                    outSub.Tags.Remove("Solvent");
                }

                if (solvent.Tags.Contains("PureWater"))
                {
                    outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence + 28.0f, 0.0f, 100.0f);
                    outSub.Tags.Remove("Muddy");
                    outSub.Tags.Remove("SporeDust");
                    outSub.ProcessHistory.Add("Ablution(PureWater)");
                }
                else if (solvent.Tags.Contains("Muddy"))
                {
                    outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence - 24.0f, 0.0f, 100.0f);
                    outSub.Tags.Add("Muddy");
                    outSub.ProcessHistory.Add("Ablution(MuddyWater)");
                }
                else if (solvent.Tags.Contains("WolfBlood"))
                {
                    if (!outSub.PhaseLocked)
                    {
                        outSub.PhaseAngle = SubstanceProfile.NormalizeAngle(outSub.PhaseAngle + 60.0f);
                    }
                    outSub.Entropy = SubstanceProfile.Clamp(outSub.Entropy + 14.0f, 0.0f, 100.0f);
                    outSub.ProcessHistory.Add("Ablution(WolfBlood)");
                }
                else if (solvent.Tags.Contains("Moondew"))
                {
                    if (!outSub.PhaseLocked)
                    {
                        float delta = SubstanceProfile.ShortestAngleDelta(outSub.PhaseAngle, 240.0f);
                        outSub.PhaseAngle = SubstanceProfile.NormalizeAngle(outSub.PhaseAngle + delta * 0.5f);
                    }
                    outSub.ProcessHistory.Add("Ablution(Moondew)");
                }
                else
                {
                    outSub.ProcessHistory.Add("Ablution(" + solvent.DisplayName + ")");
                }
            }
            else
            {
                outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence + 15.0f, 0.0f, 100.0f);
                outSub.Tags.Remove("Muddy");
                outSub.ProcessHistory.Add("Ablution(Rinse)");
            }

            return new SubstanceOperationResult
            {
                PrimaryOutput = outSub,
                Summary = "Ablution applied: Coherence=" + outSub.Coherence.ToString("0")
            };
        }
    }

    public sealed class TriturationOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Trituration;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            OperatorContext safeContext = context ?? new OperatorContext();
            SubstanceProfile outSub = input.Clone();
            float intensity = SubstanceProfile.Clamp(safeContext.Intensity, 0.0f, 1.0f);

            if (intensity < 0.4f)
            {
                outSub.ActiveSpectrum.Scale(1.12f);
                outSub.Tags.Add("LongDuration");
                outSub.ProcessHistory.Add("Trituration(Coarse)");
            }
            else if (intensity <= 0.8f)
            {
                outSub.ActiveSpectrum.Scale(1.55f);
                outSub.Tags.Add("FinePowder");
                outSub.ProcessHistory.Add("Trituration(Fine)");
            }
            else
            {
                outSub.ActiveSpectrum.Scale(1.65f);
                outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence - 18.0f, 0.0f, 100.0f);
                outSub.Entropy = SubstanceProfile.Clamp(outSub.Entropy + 26.0f, 0.0f, 100.0f);
                outSub.Tags.Add("VolatileDust");
                outSub.ProcessHistory.Add("Trituration(Overground)");
            }

            string summary = "Trituration intensity " + intensity.ToString("0.00");
            if (safeContext.HasSilverMortar)
            {
                outSub.ActiveSpectrum.Scale(1.18f);
                outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence + 8.0f, 0.0f, 100.0f);
                outSub.Tags.Add("SilverMortar");
                summary += " (SilverMortar +18%)";
            }

            return new SubstanceOperationResult
            {
                PrimaryOutput = outSub,
                Summary = summary
            };
        }
    }

    public sealed class CalcinationOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Calcination;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            SubstanceProfile outSub = input.Clone();
            float duration = SubstanceProfile.Clamp(context.Duration, 0.0f, 1.0f);

            bool cleansedSoil = outSub.Tags.Remove("Muddy") | outSub.Tags.Remove("OrganicRot");
            if (cleansedSoil)
            {
                outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence + 22.0f, 0.0f, 100.0f);
            }

            float cryo = outSub.ActiveSpectrum.Get(EssenceType.Cryo);
            if (cryo > 0.01f)
            {
                float converted = cryo * 0.5f;
                outSub.ActiveSpectrum.Set(EssenceType.Cryo, cryo - converted);
                outSub.ActiveSpectrum.Add(EssenceType.Ignis, converted);
            }

            if (!outSub.PhaseLocked)
            {
                outSub.PhaseAngle = SubstanceProfile.NormalizeAngle(outSub.PhaseAngle + 180.0f);
            }

            if (outSub.Tags.Remove("RoughDiamond"))
            {
                outSub.Tags.Add("HarmonicPrism");
                outSub.ActiveSpectrum.Add(EssenceType.Aether, 18.0f);
            }

            outSub.Tags.Add("Calcinated");

            if (duration > 0.85f)
            {
                outSub.Tags.Add("BurntAsh");
                outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence - 12.0f, 0.0f, 100.0f);
                outSub.ProcessHistory.Add("Calcination(Burnt)");
            }
            else
            {
                outSub.ProcessHistory.Add("Calcination(Calx)");
            }

            return new SubstanceOperationResult
            {
                PrimaryOutput = outSub,
                Summary = "Calcination phase flipped to " + outSub.PhaseAngle.ToString("0") + " deg"
            };
        }
    }

    public sealed class MacerationOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Maceration;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            SubstanceProfile outSub = input.Clone();
            float extractRatio = SubstanceProfile.Clamp(context.Duration, 0.35f, 1.0f);

            for (int i = 0; i < EssenceSpectrum.ChannelCount; i++)
            {
                EssenceType e = (EssenceType)i;
                float hiddenVal = outSub.HiddenSpectrum.Get(e);
                if (hiddenVal > 0.001f)
                {
                    float extracted = hiddenVal * extractRatio;
                    outSub.HiddenSpectrum.Set(e, hiddenVal - extracted);
                    outSub.ActiveSpectrum.Add(e, extracted);
                }
            }

            if (context.Solvent != null && !outSub.PhaseLocked)
            {
                float delta = SubstanceProfile.ShortestAngleDelta(outSub.PhaseAngle, context.Solvent.PhaseAngle);
                outSub.PhaseAngle = SubstanceProfile.NormalizeAngle(outSub.PhaseAngle + delta * 0.5f);
            }

            outSub.Tags.Add("Macerated");
            outSub.ProcessHistory.Add("Maceration");

            return new SubstanceOperationResult
            {
                PrimaryOutput = outSub,
                Summary = "Maceration extracted hidden spectrum"
            };
        }
    }

    public sealed class DistillationOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Distillation;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            SubstanceProfile primary = input.Clone();
            SubstanceProfile byproduct = new SubstanceProfile
            {
                Id = input.Id + "_residue",
                DisplayName = input.DisplayName + " Residue",
                Coherence = 25.0f,
                Entropy = 65.0f,
                PhaseAngle = SubstanceProfile.NormalizeAngle(input.PhaseAngle + 90.0f),
                PreferredForm = DeliveryForm.ThrowSplash
            };
            byproduct.Tags.Add("Residue");

            List<EssenceChannelValue> sorted = primary.ActiveSpectrum.GetSortedChannels();
            EssenceSpectrum kept = new EssenceSpectrum();
            for (int i = 0; i < sorted.Count; i++)
            {
                EssenceChannelValue ch = sorted[i];
                if (i < 2)
                {
                    kept.Set(ch.Essence, ch.Amount * 1.25f);
                }
                else
                {
                    byproduct.ActiveSpectrum.Set(ch.Essence, ch.Amount);
                }
            }

            primary.ActiveSpectrum = kept;
            primary.Coherence = SubstanceProfile.Clamp(Math.Max(primary.Coherence, 95.0f), 0.0f, 100.0f);

            string[] negativeTags = { "Muddy", "BurntAsh", "VolatileDust" };
            foreach (string badTag in negativeTags)
            {
                if (primary.Tags.Remove(badTag))
                {
                    byproduct.Tags.Add(badTag);
                }
            }

            primary.Tags.Add("Distilled");
            primary.ProcessHistory.Add("Distillation");

            return new SubstanceOperationResult
            {
                PrimaryOutput = primary,
                ByproductOutput = byproduct,
                Summary = "Distillation purified Coherence to " + primary.Coherence.ToString("0")
            };
        }
    }

    public sealed class CrystallizationOperator : IAlchemicalOperator
    {
        public ProcessStationType StationType => ProcessStationType.Crystallization;

        public SubstanceOperationResult Apply(SubstanceProfile input, OperatorContext context)
        {
            SubstanceProfile outSub = input.Clone();
            outSub.PreferredForm = context.TargetForm;
            outSub.PhaseLocked = true;
            outSub.Coherence = SubstanceProfile.Clamp(outSub.Coherence + 6.0f, 0.0f, 100.0f);
            outSub.Tags.Add("Crystallized");

            if (context.TargetForm == DeliveryForm.GasCloud || context.TargetForm == DeliveryForm.ClusterBomb)
            {
                outSub.Entropy = SubstanceProfile.Clamp(outSub.Entropy + 20.0f, 0.0f, 100.0f);
            }
            else if (context.TargetForm == DeliveryForm.Drink || context.TargetForm == DeliveryForm.ToolCoat)
            {
                outSub.Entropy = SubstanceProfile.Clamp(outSub.Entropy - 12.0f, 0.0f, 100.0f);
            }

            outSub.ProcessHistory.Add("Crystallization(" + context.TargetForm + ")");

            return new SubstanceOperationResult
            {
                PrimaryOutput = outSub,
                Summary = "Crystallized delivery form: " + context.TargetForm
            };
        }
    }
}
