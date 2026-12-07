using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AlchemyForest.Core
{
    public sealed class CompoundRuleDefinition
    {
        public string RuleId;
        public string DisplayName;
        public EssenceType PrimaryEssence;
        public EssenceType SecondaryEssence;
        public bool RequiresSecondary;
        public PhaseRelation RequiredRelation;
        public float MinCombinedPower;
        public string RequiredTag;
        public string EffectId;
        public bool IsParadoxInversion;
    }

    public sealed class PotionEffectEntry
    {
        public string EffectId;
        public string DisplayName;
        public float Potency;
        public float DurationSeconds;
        public bool IsBackfire;
    }

    public sealed class CauldronSession
    {
        public SubstanceProfile BaseLiquid;
        public List<SubstanceProfile> Reagents = new List<SubstanceProfile>();
        public HeatLevel Heat = HeatLevel.Boil;
        public StirMode Stir = StirMode.None;
    }

    public sealed class AlchemyVfxProfile
    {
        public float PrimaryHue01;
        public float SecondaryHue01;
        public float BurstEnergy;
        public ArcaneRingStyle RingStyle;
        public ElementalMotif Motif;
        public int PetalSymmetry;
    }

    public sealed class BrewedPotionResult
    {
        public string SignatureHash;
        public string DisplayName;
        public EssenceSpectrum FinalSpectrum;
        public float Coherence;
        public float Entropy;
        public float DominantHue01;
        public DeliveryForm DeliveryForm;
        public PhaseRelation DominantPhaseRelation;
        public AlchemyVfxProfile VfxProfile;
        public List<PotionEffectEntry> Effects = new List<PotionEffectEntry>();
        public HashSet<string> Tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<string> StepSummary = new List<string>();
    }

    public sealed class HarmonicBrewResolver
    {
        public static List<CompoundRuleDefinition> DefaultCompoundRules()
        {
            return new List<CompoundRuleDefinition>
            {
                new CompoundRuleDefinition
                {
                    RuleId = "rule_polymorph_frog",
                    DisplayName = "Polymorph: Frog",
                    PrimaryEssence = EssenceType.Flux,
                    SecondaryEssence = EssenceType.Feral,
                    RequiresSecondary = true,
                    RequiredRelation = PhaseRelation.InPhase,
                    MinCombinedPower = 30.0f,
                    RequiredTag = string.Empty,
                    EffectId = "PolymorphFrog",
                    IsParadoxInversion = false
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_molten_armor",
                    DisplayName = "Molten Aegis",
                    PrimaryEssence = EssenceType.Ignis,
                    SecondaryEssence = EssenceType.Terra,
                    RequiresSecondary = true,
                    RequiredRelation = PhaseRelation.InPhase,
                    MinCombinedPower = 30.0f,
                    RequiredTag = string.Empty,
                    EffectId = "MoltenArmor",
                    IsParadoxInversion = false
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_thermal_shatter",
                    DisplayName = "Thermal Shatter",
                    PrimaryEssence = EssenceType.Ignis,
                    SecondaryEssence = EssenceType.Cryo,
                    RequiresSecondary = true,
                    RequiredRelation = PhaseRelation.AntiPhase,
                    MinCombinedPower = 28.0f,
                    RequiredTag = string.Empty,
                    EffectId = "ThermalShatter",
                    IsParadoxInversion = true
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_anti_gravity",
                    DisplayName = "Anti-Gravity Paradox",
                    PrimaryEssence = EssenceType.Terra,
                    RequiresSecondary = false,
                    RequiredRelation = PhaseRelation.AntiPhase,
                    MinCombinedPower = 22.0f,
                    RequiredTag = string.Empty,
                    EffectId = "AntiGravity",
                    IsParadoxInversion = true
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_life_drain",
                    DisplayName = "Withering Drain",
                    PrimaryEssence = EssenceType.Vitalis,
                    RequiresSecondary = false,
                    RequiredRelation = PhaseRelation.AntiPhase,
                    MinCombinedPower = 22.0f,
                    RequiredTag = string.Empty,
                    EffectId = "LifeDrain",
                    IsParadoxInversion = true
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_swiftness_combo",
                    DisplayName = "Quicksilver Swiftness",
                    PrimaryEssence = EssenceType.Aether,
                    SecondaryEssence = EssenceType.Vitalis,
                    RequiresSecondary = true,
                    RequiredRelation = PhaseRelation.InPhase,
                    MinCombinedPower = 24.0f,
                    RequiredTag = string.Empty,
                    EffectId = "Swiftness",
                    IsParadoxInversion = false
                },
                new CompoundRuleDefinition
                {
                    RuleId = "rule_titan_strength",
                    DisplayName = "Titan Strength",
                    PrimaryEssence = EssenceType.Terra,
                    SecondaryEssence = EssenceType.Feral,
                    RequiresSecondary = true,
                    RequiredRelation = PhaseRelation.InPhase,
                    MinCombinedPower = 26.0f,
                    RequiredTag = string.Empty,
                    EffectId = "TitanStrength",
                    IsParadoxInversion = false
                }
            };
        }

        public BrewedPotionResult Resolve(CauldronSession session, IReadOnlyList<CompoundRuleDefinition> extraRules = null)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            List<SubstanceProfile> working = new List<SubstanceProfile>();
            if (session.BaseLiquid != null)
            {
                working.Add(session.BaseLiquid.Clone());
            }
            if (session.Reagents != null)
            {
                foreach (SubstanceProfile r in session.Reagents)
                {
                    if (r != null)
                    {
                        working.Add(r.Clone());
                    }
                }
            }

            BrewedPotionResult result = new BrewedPotionResult
            {
                FinalSpectrum = new EssenceSpectrum()
            };

            if (working.Count == 0)
            {
                result.DisplayName = "Empty Vessel";
                result.SignatureHash = "empty";
                return result;
            }

            bool hasPrismFixation = false;
            float coherenceSum = 0.0f;
            float entropySum = 0.0f;
            float weightSum = 0.0f;
            List<string> ingredientIds = new List<string>();

            foreach (SubstanceProfile item in working)
            {
                if (item.Tags.Contains("HarmonicPrism"))
                {
                    hasPrismFixation = true;
                }
                foreach (string tag in item.Tags)
                {
                    result.Tags.Add(tag);
                }
                foreach (string step in item.ProcessHistory)
                {
                    result.StepSummary.Add(item.Id + ":" + step);
                }
                ingredientIds.Add(item.Id);

                float w = Math.Max(5.0f, item.ActiveSpectrum.TotalMagnitude());
                coherenceSum += item.Coherence * w;
                entropySum += item.Entropy * w;
                weightSum += w;
                result.FinalSpectrum.AddScaled(item.ActiveSpectrum, 1.0f);
            }

            float coherence = weightSum > 0.0f ? coherenceSum / weightSum : 50.0f;
            float entropy = weightSum > 0.0f ? entropySum / weightSum : 25.0f;

            if (session.Heat == HeatLevel.Simmer)
            {
                coherence += 8.0f;
                entropy -= 6.0f;
            }
            else if (session.Heat == HeatLevel.Overheat)
            {
                coherence -= 12.0f;
                entropy += 18.0f;
            }

            if (session.Stir == StirMode.Stabilize)
            {
                coherence += 10.0f;
                entropy -= 12.0f;
            }
            else if (session.Stir == StirMode.Agitate)
            {
                coherence -= 10.0f;
                entropy += 16.0f;
            }

            if (result.Tags.Contains("Muddy"))
            {
                coherence -= 22.0f;
            }

            PhaseRelation dominantRelation = ComputePairwiseRelation(working, hasPrismFixation);

            if (hasPrismFixation)
            {
                coherence += 12.0f;
            }

            result.Coherence = SubstanceProfile.Clamp(coherence, 0.0f, 100.0f);
            result.Entropy = SubstanceProfile.Clamp(entropy, 0.0f, 100.0f);
            result.DominantPhaseRelation = dominantRelation;
            result.DominantHue01 = result.FinalSpectrum.ComputeDominantHue01();
            result.DeliveryForm = ResolveDeliveryForm(working, result.Entropy, result.Tags);

            List<CompoundRuleDefinition> allRules = DefaultCompoundRules();
            if (extraRules != null)
            {
                allRules.AddRange(extraRules);
            }

            float relationMultiplier = dominantRelation == PhaseRelation.InPhase ? 1.45f : (dominantRelation == PhaseRelation.QuarterPhase ? 1.0f : 1.15f);
            float coherenceScale = 0.65f + (result.Coherence / 100.0f) * 0.65f;

            foreach (CompoundRuleDefinition rule in allRules)
            {
                if (MatchesRule(rule, result.FinalSpectrum, dominantRelation, result.Tags))
                {
                    float power = result.FinalSpectrum.Get(rule.PrimaryEssence) + (rule.RequiresSecondary ? result.FinalSpectrum.Get(rule.SecondaryEssence) : 0.0f);
                    float baseDuration = result.Tags.Contains("LongDuration") ? 18.0f : 12.0f;
                    result.Effects.Add(new PotionEffectEntry
                    {
                        EffectId = rule.EffectId,
                        DisplayName = rule.DisplayName,
                        Potency = power * relationMultiplier * coherenceScale * 0.25f,
                        DurationSeconds = baseDuration * (result.Tags.Contains("Distilled") ? 0.8f : 1.0f),
                        IsBackfire = false
                    });
                }
            }

            int reagentCount = session.Reagents != null ? session.Reagents.Count : 0;
            AddBaselineChannelEffects(result, relationMultiplier, coherenceScale, reagentCount >= 4 ? 3 : 2);

            if (result.Tags.Contains("BurntAsh"))
            {
                result.Effects.Add(new PotionEffectEntry
                {
                    EffectId = "SmokeBlind",
                    DisplayName = "Smoke Blindness",
                    Potency = 8.0f,
                    DurationSeconds = 7.0f,
                    IsBackfire = false
                });
            }

            if (result.Coherence < 35.0f)
            {
                result.Effects.Add(new PotionEffectEntry
                {
                    EffectId = "ChaosBackfire",
                    DisplayName = result.Tags.Contains("Muddy") ? "Contaminated Sludge" : "Unstable Backfire",
                    Potency = (40.0f - result.Coherence) * 0.4f,
                    DurationSeconds = 6.0f,
                    IsBackfire = true
                });
            }

            result.VfxProfile = BuildVfxProfile(result);
            result.DisplayName = BuildDisplayName(result);
            result.SignatureHash = BuildSignatureHash(ingredientIds, result, session.Heat, session.Stir);
            return result;
        }

        private static AlchemyVfxProfile BuildVfxProfile(BrewedPotionResult result)
        {
            List<EssenceChannelValue> sorted = result.FinalSpectrum.GetSortedChannels();
            EssenceType primary = sorted.Count > 0 ? sorted[0].Essence : EssenceType.Aether;
            EssenceType secondary = sorted.Count > 1 ? sorted[1].Essence : primary;

            float[] baseHues = { 0.04f, 0.54f, 0.11f, 0.34f, 0.72f, 0.28f, 0.96f, 0.82f };
            float secondaryHue = baseHues[(int)secondary];

            ArcaneRingStyle ringStyle;
            int symmetry;
            if (result.Coherence < 35.0f)
            {
                ringStyle = ArcaneRingStyle.ChaosFracture;
                symmetry = 5;
            }
            else if (result.DominantPhaseRelation == PhaseRelation.AntiPhase)
            {
                ringStyle = ArcaneRingStyle.ParadoxVortex;
                symmetry = 4;
            }
            else if (result.DominantPhaseRelation == PhaseRelation.QuarterPhase)
            {
                ringStyle = ArcaneRingStyle.DualOrbit;
                symmetry = 6;
            }
            else
            {
                ringStyle = ArcaneRingStyle.HarmonicMandala;
                symmetry = 8;
            }

            return new AlchemyVfxProfile
            {
                PrimaryHue01 = result.DominantHue01,
                SecondaryHue01 = secondaryHue,
                BurstEnergy = SubstanceProfile.Clamp(0.45f + (result.FinalSpectrum.TotalMagnitude() / 160.0f) + (result.Entropy / 200.0f), 0.35f, 2.0f),
                RingStyle = ringStyle,
                Motif = (ElementalMotif)(int)primary,
                PetalSymmetry = symmetry
            };
        }

        private static PhaseRelation ComputePairwiseRelation(List<SubstanceProfile> items, bool hasPrism)
        {
            if (hasPrism || items.Count <= 1)
            {
                return PhaseRelation.InPhase;
            }
            float maxAbsDelta = 0.0f;
            for (int i = 0; i < items.Count; i++)
            {
                for (int j = i + 1; j < items.Count; j++)
                {
                    float d = Math.Abs(SubstanceProfile.ShortestAngleDelta(items[i].PhaseAngle, items[j].PhaseAngle));
                    if (d > maxAbsDelta)
                    {
                        maxAbsDelta = d;
                    }
                }
            }
            if (maxAbsDelta < 45.0f)
            {
                return PhaseRelation.InPhase;
            }
            if (maxAbsDelta < 135.0f)
            {
                return PhaseRelation.QuarterPhase;
            }
            return PhaseRelation.AntiPhase;
        }

        private static DeliveryForm ResolveDeliveryForm(List<SubstanceProfile> working, float entropy, HashSet<string> tags)
        {
            for (int i = working.Count - 1; i >= 0; i--)
            {
                if (working[i].Tags.Contains("Crystallized"))
                {
                    return working[i].PreferredForm;
                }
            }
            if (entropy >= 70.0f)
            {
                return tags.Contains("VolatileDust") ? DeliveryForm.ClusterBomb : DeliveryForm.GasCloud;
            }
            if (entropy >= 42.0f)
            {
                return DeliveryForm.ThrowSplash;
            }
            return DeliveryForm.Drink;
        }

        private static bool MatchesRule(CompoundRuleDefinition rule, EssenceSpectrum spec, PhaseRelation relation, HashSet<string> tags)
        {
            if (rule.RequiredRelation != relation)
            {
                return false;
            }
            if (!string.IsNullOrEmpty(rule.RequiredTag) && !tags.Contains(rule.RequiredTag))
            {
                return false;
            }
            float p1 = spec.Get(rule.PrimaryEssence);
            if (p1 < 10.0f)
            {
                return false;
            }
            if (rule.RequiresSecondary)
            {
                float p2 = spec.Get(rule.SecondaryEssence);
                if (p2 < 10.0f || (p1 + p2) < rule.MinCombinedPower)
                {
                    return false;
                }
                return true;
            }
            return p1 >= rule.MinCombinedPower;
        }

        private static void AddBaselineChannelEffects(BrewedPotionResult result, float relationMultiplier, float coherenceScale, int maxBaselineEffects)
        {
            List<EssenceChannelValue> channels = result.FinalSpectrum.GetSortedChannels();
            int limit = Math.Min(maxBaselineEffects, channels.Count);
            for (int i = 0; i < limit; i++)
            {
                EssenceChannelValue ch = channels[i];
                if (ch.Amount < 12.0f)
                {
                    continue;
                }
                string effectId;
                string label;
                bool invert = result.DominantPhaseRelation == PhaseRelation.AntiPhase;
                switch (ch.Essence)
                {
                    case EssenceType.Terra:
                        if (invert && HasEffect(result.Effects, "AntiGravity"))
                        {
                            continue;
                        }
                        effectId = "StoneSkin";
                        label = "Stone Skin";
                        break;
                    case EssenceType.Feral:
                        effectId = "FeralSurge";
                        label = "Feral Surge";
                        break;
                    case EssenceType.Flux:
                        effectId = "MutagenSplash";
                        label = "Mutagenic Pulse";
                        break;
                    case EssenceType.Cryo:
                        effectId = "CryoFreeze";
                        label = "Frost Chill";
                        break;
                    case EssenceType.Ignis:
                        effectId = "PyroBlast";
                        label = "Ember Burst";
                        break;
                    case EssenceType.Aether:
                        effectId = "Swiftness";
                        label = "Arcane Swiftness";
                        break;
                    case EssenceType.Vitalis:
                        if (invert && HasEffect(result.Effects, "LifeDrain"))
                        {
                            continue;
                        }
                        effectId = "Regeneration";
                        label = "Vital Renewal";
                        break;
                    case EssenceType.Venom:
                        effectId = "ToxicCloud";
                        label = "Corrosive Venom";
                        break;
                    default:
                        continue;
                }

                if (!HasEffect(result.Effects, effectId))
                {
                    float duration = result.Tags.Contains("LongDuration") ? 16.0f : 10.0f;
                    result.Effects.Add(new PotionEffectEntry
                    {
                        EffectId = effectId,
                        DisplayName = label,
                        Potency = ch.Amount * relationMultiplier * coherenceScale * 0.20f,
                        DurationSeconds = duration,
                        IsBackfire = false
                    });
                }
            }
        }

        private static bool HasEffect(List<PotionEffectEntry> effects, string id)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                if (string.Equals(effects[i].EffectId, id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string BuildDisplayName(BrewedPotionResult result)
        {
            if (result.Effects.Count > 0)
            {
                return result.Effects[0].DisplayName + " (" + result.DeliveryForm + ")";
            }
            return "MysteriousConcoction (" + result.DeliveryForm + ")";
        }

        private static string BuildSignatureHash(List<string> ids, BrewedPotionResult result, HeatLevel heat, StirMode stir)
        {
            StringBuilder sb = new StringBuilder();
            ids.Sort(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                sb.Append(id).Append('|');
            }
            sb.Append((int)heat).Append('|').Append((int)stir).Append('|').Append((int)result.DeliveryForm).Append('|');
            foreach (PotionEffectEntry eff in result.Effects)
            {
                sb.Append(eff.EffectId).Append(',');
            }
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                StringBuilder hex = new StringBuilder(16);
                for (int i = 0; i < 8; i++)
                {
                    hex.Append(bytes[i].ToString("x2"));
                }
                return hex.ToString();
            }
        }
    }
}
