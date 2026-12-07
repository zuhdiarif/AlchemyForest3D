using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AlchemyForest.Core;
using AlchemyForest.Data;
using AlchemyForest.Gameplay;
using AlchemyForest.Procedural;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyForest.Tests.EditMode
{
    public sealed class HarmonicAlchemyEngineTests
    {
        private static SubstanceProfile MakeHerb(string id, EssenceType primary, float amount, float phaseDeg, float coherence = 60.0f)
        {
            SubstanceProfile p = new SubstanceProfile
            {
                Id = id,
                DisplayName = id,
                Coherence = coherence,
                Entropy = 20.0f,
                PhaseAngle = phaseDeg
            };
            p.ActiveSpectrum.Set(primary, amount);
            return p;
        }

        private static SubstanceProfile MakeSolvent(string id, string tag, EssenceType primary, float amount, float phaseDeg)
        {
            SubstanceProfile s = MakeHerb(id, primary, amount, phaseDeg, 80.0f);
            s.Tags.Add(tag);
            return s;
        }

        [Test]
        public void Ablution_PureWater_RaisesCoherenceAndCleansContaminants()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 24.0f, 10.0f, 45.0f);
            herb.Tags.Add("Muddy");
            herb.Tags.Add("SporeDust");
            SubstanceProfile pureWater = MakeSolvent("pure_water", "PureWater", EssenceType.Vitalis, 6.0f, 10.0f);

            SubstanceOperationResult res = registry.Execute(
                ProcessStationType.Ablution,
                herb,
                new OperatorContext { Solvent = pureWater }
            );

            Assert.Greater(res.PrimaryOutput.Coherence, 70.0f);
            Assert.IsFalse(res.PrimaryOutput.Tags.Contains("Muddy"));
            Assert.IsFalse(res.PrimaryOutput.Tags.Contains("SporeDust"));
        }

        [Test]
        public void Ablution_MuddyWater_FollowedByCalcination_ConvertsSoilIntoCleanTerra()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile herb = MakeHerb("dewberry", EssenceType.Vitalis, 20.0f, 30.0f, 60.0f);
            SubstanceProfile muddyWater = MakeSolvent("muddy_water", "Muddy", EssenceType.Terra, 40.0f, 30.0f);

            SubstanceOperationResult dirty = registry.Execute(
                ProcessStationType.Ablution,
                herb,
                new OperatorContext { Solvent = muddyWater }
            );
            Assert.IsTrue(dirty.PrimaryOutput.Tags.Contains("Muddy"));
            Assert.Less(dirty.PrimaryOutput.Coherence, 40.0f);

            SubstanceOperationResult calcinated = registry.Execute(
                ProcessStationType.Calcination,
                dirty.PrimaryOutput,
                new OperatorContext { Duration = 0.5f }
            );
            Assert.IsFalse(calcinated.PrimaryOutput.Tags.Contains("Muddy"));
            Assert.Greater(calcinated.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Terra), 10.0f);
            Assert.Greater(calcinated.PrimaryOutput.Coherence, dirty.PrimaryOutput.Coherence);

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult brewed = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = MakeSolvent("pure_water", "PureWater", EssenceType.Vitalis, 8.0f, calcinated.PrimaryOutput.PhaseAngle),
                Reagents = new List<SubstanceProfile> { calcinated.PrimaryOutput },
                Heat = HeatLevel.Simmer,
                Stir = StirMode.Stabilize
            });

            Assert.IsTrue(brewed.Effects.Exists(e => e.EffectId == "StoneSkin"));
            Assert.IsFalse(brewed.Effects.Exists(e => e.IsBackfire));
        }

        [Test]
        public void Ablution_WolfBlood_InjectsFeralShiftsPhaseAndRaisesEntropy()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile herb = MakeHerb("mooncap", EssenceType.Aether, 22.0f, 20.0f, 65.0f);
            SubstanceProfile wolfBlood = MakeSolvent("wolf_blood", "WolfBlood", EssenceType.Feral, 30.0f, 80.0f);

            SubstanceOperationResult res = registry.Execute(
                ProcessStationType.Ablution,
                herb,
                new OperatorContext { Solvent = wolfBlood }
            );

            Assert.Greater(res.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Feral), 5.0f);
            Assert.AreEqual(80.0f, res.PrimaryOutput.PhaseAngle, 0.1f);
            Assert.Greater(res.PrimaryOutput.Entropy, herb.Entropy);
        }

        [Test]
        public void Distillation_PurifiesCoherenceAndProducesResidueByproduct()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile mixed = MakeHerb("raw_mix", EssenceType.Ignis, 35.0f, 15.0f, 32.0f);
            mixed.ActiveSpectrum.Set(EssenceType.Terra, 28.0f);
            mixed.ActiveSpectrum.Set(EssenceType.Venom, 12.0f);
            mixed.Tags.Add("Muddy");

            SubstanceOperationResult res = registry.Execute(
                ProcessStationType.Distillation,
                mixed,
                new OperatorContext()
            );

            Assert.GreaterOrEqual(res.PrimaryOutput.Coherence, 95.0f);
            Assert.IsFalse(res.PrimaryOutput.Tags.Contains("Muddy"));
            Assert.AreEqual(0.0f, res.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Venom), 0.001f);
            Assert.IsNotNull(res.ByproductOutput);
            Assert.IsTrue(res.ByproductOutput.Tags.Contains("Residue"));
            Assert.Greater(res.ByproductOutput.ActiveSpectrum.Get(EssenceType.Venom), 5.0f);
        }

        [Test]
        public void BrewResolver_InPhaseFluxAndFeral_TriggersPolymorphFrog()
        {
            SubstanceProfile fluxHerb = MakeHerb("toad_mucus", EssenceType.Flux, 24.0f, 100.0f, 75.0f);
            SubstanceProfile feralHerb = MakeHerb("fang_dust", EssenceType.Feral, 22.0f, 112.0f, 75.0f);
            SubstanceProfile baseLiq = MakeSolvent("pure", "PureWater", EssenceType.Vitalis, 6.0f, 106.0f);

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = baseLiq,
                Reagents = new List<SubstanceProfile> { fluxHerb, feralHerb },
                Heat = HeatLevel.Boil,
                Stir = StirMode.None
            });

            Assert.AreEqual(PhaseRelation.InPhase, result.DominantPhaseRelation);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "PolymorphFrog"));
        }

        [Test]
        public void BrewResolver_AntiPhaseTerra_TriggersAntiGravityParadox()
        {
            SubstanceProfile ironOre = MakeHerb("iron_ore", EssenceType.Terra, 32.0f, 10.0f, 70.0f);
            SubstanceProfile counterCatalyst = MakeHerb("moon_dust", EssenceType.Aether, 15.0f, 190.0f, 70.0f);

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = null,
                Reagents = new List<SubstanceProfile> { ironOre, counterCatalyst },
                Heat = HeatLevel.Boil,
                Stir = StirMode.None
            });

            Assert.AreEqual(PhaseRelation.AntiPhase, result.DominantPhaseRelation);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "AntiGravity"));
        }

        [Test]
        public void RoughDiamond_AfterCalcination_HarmonizesAntiPhaseReagentsIntoInPhase()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile diamond = MakeHerb("rough_diamond", EssenceType.Aether, 15.0f, 0.0f, 80.0f);
            diamond.Tags.Add("RoughDiamond");

            SubstanceOperationResult prism = registry.Execute(
                ProcessStationType.Calcination,
                diamond,
                new OperatorContext { Duration = 0.5f }
            );
            Assert.IsTrue(prism.PrimaryOutput.Tags.Contains("HarmonicPrism"));

            SubstanceProfile flux = MakeHerb("flux_a", EssenceType.Flux, 25.0f, 15.0f, 70.0f);
            SubstanceProfile feral = MakeHerb("feral_b", EssenceType.Feral, 25.0f, 195.0f, 70.0f);

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile> { flux, feral, prism.PrimaryOutput }
            });

            Assert.AreEqual(PhaseRelation.InPhase, result.DominantPhaseRelation);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "PolymorphFrog"));
        }

        [Test]
        public void MerchantAppraisal_AwardsDiscoveryBonusAndEvaluatesOpenContract()
        {
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            SubstanceProfile iron = MakeHerb("iron", EssenceType.Terra, 34.0f, 40.0f, 82.0f);
            BrewedPotionResult potion = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile> { iron }
            });

            MerchantContractCriteria quarryContract = new MerchantContractCriteria
            {
                ContractId = "quarry_defense",
                Title = "Quarry Stone Shield",
                RequiredEssence = EssenceType.Terra,
                MinEssenceAmount = 25.0f,
                EnforceDeliveryForm = true,
                RequiredForm = DeliveryForm.Drink,
                MinCoherence = 60.0f,
                ForbiddenEssence = EssenceType.Ignis,
                ForbiddenMaxAmount = 100.0f,
                RewardBonusGold = 50
            };

            HashSet<string> known = new HashSet<string>();
            AppraisalQuote firstQuote = MerchantAppraisalEngine.Appraise(potion, known, quarryContract);
            Assert.IsTrue(firstQuote.IsFirstDiscovery);
            Assert.IsTrue(firstQuote.MatchesContract);
            Assert.AreEqual(firstQuote.BaseValue, firstQuote.DiscoveryBonus);
            Assert.AreEqual(50, firstQuote.ContractBonus);

            known.Add(potion.SignatureHash);
            AppraisalQuote repeatQuote = MerchantAppraisalEngine.Appraise(potion, known, quarryContract);
            Assert.IsFalse(repeatQuote.IsFirstDiscovery);
            Assert.AreEqual(0, repeatQuote.DiscoveryBonus);
        }

        [Test]
        public void BrewResolver_GeneratesDistinctVfxProfiles_PerPhaseAndCoherence()
        {
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();

            BrewedPotionResult harmonic = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile>
                {
                    MakeHerb("ember", EssenceType.Ignis, 28.0f, 20.0f, 80.0f),
                    MakeHerb("iron", EssenceType.Terra, 28.0f, 30.0f, 80.0f)
                }
            });
            Assert.AreEqual(ArcaneRingStyle.HarmonicMandala, harmonic.VfxProfile.RingStyle);
            Assert.AreEqual(8, harmonic.VfxProfile.PetalSymmetry);

            BrewedPotionResult paradox = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile>
                {
                    MakeHerb("ember", EssenceType.Ignis, 28.0f, 10.0f, 80.0f),
                    MakeHerb("frost", EssenceType.Cryo, 28.0f, 190.0f, 80.0f)
                }
            });
            Assert.AreEqual(ArcaneRingStyle.ParadoxVortex, paradox.VfxProfile.RingStyle);
            Assert.AreEqual(4, paradox.VfxProfile.PetalSymmetry);

            BrewedPotionResult chaos = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile>
                {
                    MakeHerb("sludge", EssenceType.Venom, 24.0f, 15.0f, 20.0f)
                }
            });
            Assert.AreEqual(ArcaneRingStyle.ChaosFracture, chaos.VfxProfile.RingStyle);
            Assert.AreEqual(ElementalMotif.VenomBubbles, chaos.VfxProfile.Motif);
        }

        [Test]
        public void InventoryModel_TracksProcessedReagentsPotionsAndGold()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            Assert.AreEqual(80, inv.Gold);

            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 25.0f, 15.0f, 70.0f);
            inv.AddReagent(herb);
            Assert.AreEqual(1, inv.Reagents.Count);

            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceOperationResult calx = registry.Execute(ProcessStationType.Calcination, inv.Reagents[0], new OperatorContext { Duration = 0.5f });
            Assert.IsTrue(inv.RemoveReagentAt(0));
            inv.AddReagent(calx.PrimaryOutput);
            Assert.AreEqual(1, inv.Reagents.Count);
            Assert.IsTrue(inv.Reagents[0].Tags.Contains("Calcinated"));

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult potion = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile> { inv.Reagents[0] }
            });
            inv.AddPotion(potion);
            Assert.AreEqual(1, inv.BrewedPotions.Count);
            Assert.AreEqual(1, inv.Journal.Entries.Count);

            Assert.IsFalse(inv.TrySpendGold(999));
            Assert.IsTrue(inv.TrySpendGold(30));
            Assert.AreEqual(50, inv.Gold);
            inv.AddUpgrade("SilverMortar");
            Assert.IsTrue(inv.HasUpgrade("SilverMortar"));

            BrewedPotionResult consumed = inv.ConsumePotionAt(0);
            Assert.IsNotNull(consumed);
            Assert.AreEqual(0, inv.BrewedPotions.Count);
        }

        [Test]
        public void InventoryModel_FindsOwnedSolventsAndRemovesMultiIndicesSafely()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 24.0f, 15.0f, 70.0f);
            SubstanceProfile water = MakeHerb("pure_water", EssenceType.Vitalis, 10.0f, 15.0f, 88.0f);
            water.Tags.Add("Solvent");
            SubstanceProfile mud = MakeHerb("muddy_water", EssenceType.Terra, 32.0f, 30.0f, 36.0f);
            mud.Tags.Add("Solvent");

            inv.AddReagent(herb);
            inv.AddReagent(water);
            inv.AddReagent(mud);

            List<int> solIdx = inv.GetSolventIndices();
            Assert.AreEqual(2, solIdx.Count);
            Assert.AreEqual(1, solIdx[0]);
            Assert.AreEqual(2, solIdx[1]);
            Assert.AreEqual(1, inv.CountById("pure_water"));

            Assert.IsTrue(inv.RemoveReagentsByIndices(new[] { 0, 2, 2 }));
            Assert.AreEqual(1, inv.Reagents.Count);
            Assert.AreEqual("pure_water", inv.Reagents[0].Id);
        }

        [Test]
        public void InventoryModel_EmptyVialConsumptionBlocksWhenDepleted()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            inv.EmptyVials = 2;
            Assert.IsTrue(inv.TryConsumeEmptyVial());
            Assert.IsTrue(inv.TryConsumeEmptyVial());
            Assert.IsFalse(inv.TryConsumeEmptyVial());
            Assert.AreEqual(0, inv.EmptyVials);
        }

        [Test]
        public void AlchemyGuideFormatter_ProvidesStarterRecipesAndPlainDescriptions()
        {
            var recipes = AlchemyGuideFormatter.GetStarterRecipes();
            Assert.AreEqual(10, recipes.Count);
            for (int i = 0; i < recipes.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(recipes[i].Title));
                Assert.IsFalse(string.IsNullOrEmpty(recipes[i].PlainOutcome));
                Assert.IsFalse(string.IsNullOrEmpty(recipes[i].IngredientA));
            }
            string tagline = AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Calcination);
            Assert.IsTrue(tagline.Contains("Harmony Prism"));
        }

        [Test]
        public void StarterRecipe_HealingTonic_ProducesDrinkableRegeneration()
        {
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            SubstanceProfile water = MakeHerb("PureWater", EssenceType.Vitalis, 12.0f, 15.0f, 88.0f);
            water.Entropy = 12.0f;
            water.Tags.Add("Solvent");
            SubstanceProfile dewberry = MakeHerb("Dewberry", EssenceType.Vitalis, 26.0f, 45.0f, 78.0f);
            dewberry.Entropy = 16.0f;

            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = water,
                Reagents = new List<SubstanceProfile> { dewberry },
                Heat = HeatLevel.Simmer,
                Stir = StirMode.Stabilize
            });

            Assert.AreEqual(DeliveryForm.Drink, result.DeliveryForm);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "Regeneration"));
            string summary = AlchemyGuideFormatter.DescribePotionPlainSummary(result);
            Assert.IsTrue(summary.Contains("Restores Player HP"));
        }

        [Test]
        public void StarterRecipe_ThermalShatter_ProducesThrowableAntiPhaseShockwave()
        {
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            SubstanceProfile water = MakeHerb("PureWater", EssenceType.Cryo, 6.0f, 15.0f, 88.0f);
            water.Tags.Add("Solvent");
            SubstanceProfile ember = MakeHerb("Emberleaf", EssenceType.Ignis, 26.0f, 15.0f, 68.0f);
            ember.Entropy = 32.0f;
            SubstanceProfile mooncap = MakeHerb("Mooncap", EssenceType.Cryo, 10.0f, 210.0f, 72.0f);
            mooncap.Entropy = 24.0f;

            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = water,
                Reagents = new List<SubstanceProfile> { ember, mooncap },
                Heat = HeatLevel.Overheat,
                Stir = StirMode.Agitate
            });

            Assert.AreEqual(PhaseRelation.AntiPhase, result.DominantPhaseRelation);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "ThermalShatter"));
            Assert.AreNotEqual(DeliveryForm.Drink, result.DeliveryForm);
        }

        [Test]
        public void PlayerStatus_InvulnerabilityFrames_IgnoreIncomingDamage()
        {
            GameObject go = new GameObject("TestPlayerStatus");
            PlayerStatusController status = go.AddComponent<PlayerStatusController>();
            status.MaxHealth = 100.0f;
            status.Health = 100.0f;

            status.GrantInvulnerability(0.30f);
            Assert.IsTrue(status.IsInvulnerable);
            status.TakeDamage(25.0f);
            Assert.AreEqual(100.0f, status.Health, 0.01f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerStatus_ApplyToolCoat_SetsElementAndTimer()
        {
            GameObject go = new GameObject("TestCoatPlayer");
            PlayerStatusController status = go.AddComponent<PlayerStatusController>();
            EssenceSpectrum spec = new EssenceSpectrum();
            spec.Set(EssenceType.Cryo, 28.0f);
            BrewedPotionResult coatPotion = new BrewedPotionResult
            {
                DisplayName = "Frost Blade Coat",
                DeliveryForm = DeliveryForm.ToolCoat,
                FinalSpectrum = spec
            };

            status.ApplyToolCoat(coatPotion);
            Assert.IsTrue(status.HasBladeCoating);
            Assert.AreEqual(EssenceType.Cryo, status.CoatedBladeElement);
            Assert.Greater(status.BladeCoatRemaining, 10.0f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyCreatureAI_TakeMeleeDamage_ArmorMitigatesAndElementalShreds()
        {
            GameObject go = new GameObject("TestGolem");
            EnemyCreatureAI golem = go.AddComponent<EnemyCreatureAI>();
            golem.Species = CreatureSpecies.StoneGolem;
            golem.MaxHealth = 85.0f;

            MethodInfo awakeMi = typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awakeMi?.Invoke(golem, null);
            Assert.AreEqual(2.5f, golem.ArmorFactor, 0.01f);

            golem.TakeMeleeDamage(25.0f, Vector3.forward, false);
            Assert.AreEqual(75.0f, golem.CurrentHealth, 0.1f);

            golem.ApplyElementalStrike(EssenceType.Venom, 20.0f);
            Assert.Less(golem.ArmorFactor, 2.5f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void InventoryModel_BuildStackedGroups_StacksIdenticalReagents()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            SubstanceProfile emberA = MakeHerb("emberleaf", EssenceType.Ignis, 25.0f, 15.0f, 70.0f);
            SubstanceProfile emberB = MakeHerb("emberleaf", EssenceType.Ignis, 25.0f, 15.0f, 70.0f);
            SubstanceProfile water = MakeHerb("spring_water", EssenceType.Vitalis, 10.0f, 15.0f, 88.0f);
            water.Tags.Add("Solvent");

            inv.AddReagent(emberA);
            inv.AddReagent(emberB);
            inv.AddReagent(water);

            List<ReagentStackGroup> reagentGroups = inv.BuildStackedGroups(requireSolvent: false);
            Assert.AreEqual(1, reagentGroups.Count);
            Assert.AreEqual(2, reagentGroups[0].Count);
            Assert.AreEqual(0, reagentGroups[0].FirstIndex);

            List<ReagentStackGroup> solventGroups = inv.BuildStackedGroups(requireSolvent: true);
            Assert.AreEqual(1, solventGroups.Count);
            Assert.AreEqual(1, solventGroups[0].Count);
            Assert.AreEqual(2, solventGroups[0].FirstIndex);
        }

        [Test]
        public void InventoryModel_AppraisedHashes_PreventsDuplicateFirstDiscoveryBonus()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult potion = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile>
                {
                    MakeHerb("dew", EssenceType.Vitalis, 28.0f, 30.0f, 82.0f)
                }
            });

            AppraisalQuote firstQuote = MerchantAppraisalEngine.Appraise(potion, inv.AppraisedHashes, null);
            Assert.IsTrue(firstQuote.IsFirstDiscovery);
            Assert.Greater(firstQuote.DiscoveryBonus, 0);

            inv.AppraisedHashes.Add(potion.SignatureHash);
            AppraisalQuote repeatQuote = MerchantAppraisalEngine.Appraise(potion, inv.AppraisedHashes, null);
            Assert.IsFalse(repeatQuote.IsFirstDiscovery);
            Assert.AreEqual(0, repeatQuote.DiscoveryBonus);
        }

        [Test]
        public void QuestController_FourChapterProgression_ReachesMasterVictoryAndGrantsRewards()
        {
            GameObject go = new GameObject("TestQuestManager");
            GameStateHub hub = go.AddComponent<GameStateHub>();
            AlchemyQuestController quest = go.AddComponent<AlchemyQuestController>();

            MethodInfo questAwake = typeof(AlchemyQuestController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            questAwake?.Invoke(quest, null);

            bool victoryTriggered = false;
            quest.OnVictoryUnlocked += () => victoryTriggered = true;

            Assert.AreEqual(0, quest.CurrentChapterIndex);
            int goldBefore = hub.Inventory.Gold;

            quest.RecordPotionDrunk(new BrewedPotionResult { DisplayName = "Healing Tonic" });
            Assert.AreEqual(1, quest.CurrentChapterIndex);
            Assert.Greater(hub.Inventory.Gold, goldBefore);

            quest.RecordEnemyDefeated(CreatureSpecies.SporeSlime);
            Assert.AreEqual(1, quest.CurrentChapterIndex);
            Assert.AreEqual(1, quest.CurrentProgress);
            quest.RecordEnemyDefeated(CreatureSpecies.ShadowWolf);
            Assert.AreEqual(2, quest.CurrentChapterIndex);

            quest.RecordEnemyDefeated(CreatureSpecies.StoneGolem);
            Assert.AreEqual(3, quest.CurrentChapterIndex);
            Assert.GreaterOrEqual(hub.Inventory.PickaxeTier, 2);

            quest.RecordContractFulfilled(1);
            Assert.IsTrue(victoryTriggered);
            Assert.IsTrue(quest.IsMasterVictory);
            Assert.AreEqual(4, quest.CurrentChapterIndex);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerStatus_KnockoutAndRecoverAtBed_RestoresFullHealthCozyFirst()
        {
            GameObject go = new GameObject("TestCozyKnockout");
            PlayerStatusController status = go.AddComponent<PlayerStatusController>();
            status.MaxHealth = 100.0f;
            status.Health = 30.0f;

            bool knockedOutEvent = false;
            status.OnPlayerKnockedOut += () => knockedOutEvent = true;

            status.TakeDamage(50.0f);
            Assert.IsTrue(knockedOutEvent);
            Assert.IsTrue(status.IsKnockedOut);
            Assert.AreEqual(0.0f, status.Health, 0.01f);

            status.RecoverFromKnockoutAtBed();
            Assert.IsFalse(status.IsKnockedOut);
            Assert.AreEqual(100.0f, status.Health, 0.01f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void SaveSystem_SerializeAndDeserialize_RoundTripsFullGameState()
        {
            GameObject goA = new GameObject("TestSaveSource");
            GameStateHub hubA = goA.AddComponent<GameStateHub>();
            AlchemyQuestController questA = goA.AddComponent<AlchemyQuestController>();
            DayNightCycleController dayA = goA.AddComponent<DayNightCycleController>();
            AlchemySaveSystem saveA = goA.AddComponent<AlchemySaveSystem>();

            typeof(AlchemyQuestController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(questA, null);
            typeof(AlchemySaveSystem).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(saveA, null);

            hubA.Inventory.Gold = 345;
            hubA.Inventory.PickaxeTier = 2;
            hubA.Inventory.EmptyVials = 5;
            hubA.Inventory.ContractsCompleted = 2;
            hubA.Inventory.AddUpgrade("SilverMortar");
            hubA.Inventory.AddReagent(MakeHerb("emberleaf", EssenceType.Ignis, 26.0f, 15.0f, 70.0f));
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult brewed = resolver.Resolve(new CauldronSession
            {
                Reagents = new List<SubstanceProfile> { MakeHerb("dewberry", EssenceType.Vitalis, 28.0f, 45.0f, 80.0f) }
            });
            hubA.Inventory.AddPotion(brewed);
            hubA.Inventory.AppraisedHashes.Add(brewed.SignatureHash);
            questA.SetQuestState(2, 0, false);
            dayA.SetTimeState(4, 0.72f);

            string json = saveA.SerializeToJson();
            Assert.IsFalse(string.IsNullOrEmpty(json));

            GameObject goB = new GameObject("TestSaveTarget");
            GameStateHub hubB = goB.AddComponent<GameStateHub>();
            AlchemyQuestController questB = goB.AddComponent<AlchemyQuestController>();
            DayNightCycleController dayB = goB.AddComponent<DayNightCycleController>();
            AlchemySaveSystem saveB = goB.AddComponent<AlchemySaveSystem>();

            typeof(AlchemyQuestController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(questB, null);
            typeof(AlchemySaveSystem).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(saveB, null);

            Assert.IsTrue(saveB.DeserializeFromJson(json));
            Assert.AreEqual(345, hubB.Inventory.Gold);
            Assert.AreEqual(2, hubB.Inventory.PickaxeTier);
            Assert.AreEqual(5, hubB.Inventory.EmptyVials);
            Assert.AreEqual(2, hubB.Inventory.ContractsCompleted);
            Assert.IsTrue(hubB.Inventory.HasUpgrade("SilverMortar"));
            Assert.AreEqual(1, hubB.Inventory.Reagents.Count);
            Assert.AreEqual(1, hubB.Inventory.BrewedPotions.Count);
            Assert.AreEqual(brewed.SignatureHash, hubB.Inventory.BrewedPotions[0].SignatureHash);
            Assert.IsTrue(hubB.Inventory.AppraisedHashes.Contains(brewed.SignatureHash));
            Assert.AreEqual(1, hubB.Inventory.Journal.Entries.Count);
            Assert.AreEqual(2, questB.CurrentChapterIndex);
            Assert.AreEqual(4, dayB.DayNumber);
            Assert.AreEqual(0.72f, dayB.TimeOfDay01, 0.01f);

            Object.DestroyImmediate(goA);
            Object.DestroyImmediate(goB);
        }

        [Test]
        public void DayNightCycle_AdvanceToDawn_IncrementsDayAndSetsMorning()
        {
            GameObject go = new GameObject("TestDayNight");
            DayNightCycleController dn = go.AddComponent<DayNightCycleController>();
            dn.SetTimeState(1, 0.90f);
            Assert.IsTrue(dn.IsNight);

            dn.AdvanceToDawn();
            Assert.AreEqual(2, dn.DayNumber);
            Assert.AreEqual(0.26f, dn.TimeOfDay01, 0.01f);
            Assert.IsFalse(dn.IsNight);
            Assert.AreEqual("Dawn", dn.GetPhaseLabel());

            Object.DestroyImmediate(go);
        }

        [Test]
        public void GuideFormatter_NewHerbsAndMireBeetle_AllHaveHabitatsAndCombos()
        {
            var guides = AlchemyGuideFormatter.GetAllIngredientGuides();
            Assert.GreaterOrEqual(guides.Count, 16);

            string[] requiredHerbs = { "Sunbloom", "Frostmint", "Venommoss", "Nightshade", "Cinderroot", "VenomGland" };
            for (int i = 0; i < requiredHerbs.Length; i++)
            {
                IngredientGuideEntry entry = AlchemyGuideFormatter.FindIngredientGuide(requiredHerbs[i]);
                Assert.IsNotNull(entry, "Missing guide for " + requiredHerbs[i]);
                Assert.IsFalse(string.IsNullOrEmpty(entry.HabitatLocation));
                Assert.IsNotNull(entry.Combos);
                int minCombos = string.Equals(entry.Category, "Herb", System.StringComparison.OrdinalIgnoreCase) ? 2 : 1;
                Assert.GreaterOrEqual(entry.Combos.Length, minCombos, "Combos too few for " + requiredHerbs[i]);
            }

            var bestiary = AlchemyGuideFormatter.GetAllBestiaryEntries();
            Assert.AreEqual(5, bestiary.Count);
            bool foundBeetle = false;
            for (int i = 0; i < bestiary.Count; i++)
            {
                if (bestiary[i].Key == "beetle") foundBeetle = true;
            }
            Assert.IsTrue(foundBeetle);
        }

        [Test]
        public void GuideFormatter_PredictNextAddition_DetectsThermalShatterAndHeal()
        {
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            SubstanceProfile ember = MakeHerb("emberleaf", EssenceType.Ignis, 26.0f, 15.0f, 70.0f);
            SubstanceProfile frost = MakeHerb("frostmint", EssenceType.Cryo, 25.0f, 195.0f, 75.0f);
            SubstanceProfile dew = MakeHerb("dewberry", EssenceType.Vitalis, 28.0f, 45.0f, 80.0f);

            ReactionPrediction singleHeal = AlchemyGuideFormatter.PredictNextAddition(resolver, null, null, dew, HeatLevel.Simmer, StirMode.Stabilize);
            Assert.AreEqual(ReactionTagTone.Heal, singleHeal.Tone);

            List<SubstanceProfile> pot = new List<SubstanceProfile> { ember };
            ReactionPrediction boom = AlchemyGuideFormatter.PredictNextAddition(resolver, null, pot, frost, HeatLevel.Overheat, StirMode.Agitate);
            Assert.AreEqual(ReactionTagTone.Explosive, boom.Tone);
            Assert.IsTrue(boom.BadgeText.Contains("BOOM"));
        }

        [Test]
        public void QuestController_Chapter2_CountsMireBeetleDefeat()
        {
            GameObject go = new GameObject("TestQuestBeetle");
            GameStateHub hub = go.AddComponent<GameStateHub>();
            AlchemyQuestController quest = go.AddComponent<AlchemyQuestController>();
            typeof(AlchemyQuestController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(quest, null);

            quest.SetQuestState(1, 0, false);
            quest.RecordEnemyDefeated(CreatureSpecies.MireBeetle);
            Assert.AreEqual(1, quest.CurrentProgress);
            Assert.AreEqual(1, quest.CurrentChapterIndex);

            quest.RecordEnemyDefeated(CreatureSpecies.SporeSlime);
            Assert.AreEqual(2, quest.CurrentChapterIndex);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyAI_LethalDamageBeforeCryoFreeze_StaysDissolvingAndColliderDisabled()
        {
            GameObject go = new GameObject("TestEnemyLethalCryo");
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            EnemyCreatureAI ai = go.AddComponent<EnemyCreatureAI>();
            ai.Species = CreatureSpecies.SporeSlime;
            ai.MaxHealth = 15.0f;

            typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ai, null);

            BrewedPotionResult potion = new BrewedPotionResult
            {
                DisplayName = "Thermal Cryo Flask",
                Effects = new List<PotionEffectEntry>
                {
                    new PotionEffectEntry { EffectId = "ThermalShatter", DisplayName = "Thermal Shatter", Potency = 12.0f, DurationSeconds = 8.0f },
                    new PotionEffectEntry { EffectId = "CryoFreeze", DisplayName = "Frost Chill", Potency = 10.0f, DurationSeconds = 10.0f }
                }
            };

            ai.ApplyPotionEffects(potion);
            Assert.AreEqual(EnemyAiState.Dissolving, ai.CurrentState);
            Assert.LessOrEqual(ai.CurrentHealth, 0.0f);
            Assert.IsFalse(col.enabled);

            typeof(EnemyCreatureAI).GetMethod("ExitControlState", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ai, null);
            Assert.AreEqual(EnemyAiState.Dissolving, ai.CurrentState);
            Assert.IsFalse(col.enabled);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyAI_ExitControlState_AtZeroHealth_DissolvesInsteadOfResurrecting()
        {
            GameObject go = new GameObject("TestEnemyZeroHealthControl");
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            EnemyCreatureAI ai = go.AddComponent<EnemyCreatureAI>();
            ai.Species = CreatureSpecies.ShadowWolf;
            ai.MaxHealth = 40.0f;

            typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ai, null);

            BrewedPotionResult cryo = new BrewedPotionResult
            {
                DisplayName = "Freeze Flask",
                Effects = new List<PotionEffectEntry>
                {
                    new PotionEffectEntry { EffectId = "CryoFreeze", DisplayName = "Frost Chill", Potency = 10.0f, DurationSeconds = 10.0f }
                }
            };
            ai.ApplyPotionEffects(cryo);
            Assert.AreEqual(EnemyAiState.Frozen, ai.CurrentState);

            FieldInfo healthField = typeof(EnemyCreatureAI).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(healthField);
            healthField.SetValue(ai, 0.0f);

            typeof(EnemyCreatureAI).GetMethod("ExitControlState", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ai, null);
            Assert.AreEqual(EnemyAiState.Dissolving, ai.CurrentState);
            Assert.AreNotEqual(EnemyAiState.Patrol, ai.CurrentState);
            Assert.IsFalse(col.enabled);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyAI_VenomDot_BuffersOverTimeAndRespawnRestoresMireBeetleArmor()
        {
            GameObject go = new GameObject("TestMireBeetleDotRespawn");
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            EnemyCreatureAI beetle = go.AddComponent<EnemyCreatureAI>();
            beetle.Species = CreatureSpecies.MireBeetle;
            beetle.MaxHealth = 48.0f;

            typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(beetle, null);
            Assert.AreEqual(2.0f, beetle.ArmorFactor, 0.001f);

            beetle.ApplyElementalStrike(EssenceType.Venom, 20.0f);

            FieldInfo dotTimerField = typeof(EnemyCreatureAI).GetField("_dotTimer", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo dotDpsField = typeof(EnemyCreatureAI).GetField("_dotDps", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(dotTimerField);
            Assert.IsNotNull(dotDpsField);
            Assert.Greater((float)dotTimerField.GetValue(beetle), 0.0f);
            Assert.Greater((float)dotDpsField.GetValue(beetle), 0.0f);
            Assert.Less(beetle.ArmorFactor, 2.0f);

            col.enabled = false;
            typeof(EnemyCreatureAI).GetMethod("Respawn", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(beetle, null);

            Assert.AreEqual(2.0f, beetle.ArmorFactor, 0.001f);
            Assert.AreEqual(0.0f, (float)dotTimerField.GetValue(beetle), 0.001f);
            Assert.AreEqual(0.0f, (float)dotDpsField.GetValue(beetle), 0.001f);
            Assert.IsTrue(col.enabled);
            Assert.AreEqual(EnemyAiState.Patrol, beetle.CurrentState);
            Assert.AreEqual(48.0f, beetle.CurrentHealth, 0.001f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerStatus_KnockoutStopsRegen_AndBedRecoveryClearsFrogAndBuffs()
        {
            GameObject go = new GameObject("TestPlayerKnockoutRecovery");
            PlayerStatusController status = go.AddComponent<PlayerStatusController>();
            status.MaxHealth = 100.0f;
            status.Health = 100.0f;
            typeof(PlayerStatusController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(status, null);

            bool knockedOutEvent = false;
            status.OnPlayerKnockedOut += () => knockedOutEvent = true;

            BrewedPotionResult potion = new BrewedPotionResult
            {
                DisplayName = "Toad Vitality Brew",
                Effects = new List<PotionEffectEntry>
                {
                    new PotionEffectEntry { EffectId = "Regeneration", DisplayName = "Vital Renewal", Potency = 20.0f, DurationSeconds = 12.0f },
                    new PotionEffectEntry { EffectId = "PolymorphFrog", DisplayName = "Polymorph: Frog", Potency = 18.0f, DurationSeconds = 12.0f },
                    new PotionEffectEntry { EffectId = "TitanStrength", DisplayName = "Titan Strength", Potency = 18.0f, DurationSeconds = 12.0f }
                }
            };
            status.ApplyPotionToPlayer(potion);

            EssenceSpectrum coatSpec = new EssenceSpectrum();
            coatSpec.Set(EssenceType.Ignis, 28.0f);
            status.ApplyToolCoat(new BrewedPotionResult
            {
                DisplayName = "Ember Coat",
                DeliveryForm = DeliveryForm.ToolCoat,
                FinalSpectrum = coatSpec
            });

            Assert.IsTrue(status.IsPolymorphedFrog);
            Assert.GreaterOrEqual(status.ActiveBuffs.Count, 2);
            Assert.Greater(status.JumpMultiplier, 1.0f);
            Assert.Greater(status.AttackDamageMultiplier, 1.0f);
            Assert.IsTrue(status.HasBladeCoating);

            status.TakeDamage(999.0f);
            Assert.IsTrue(knockedOutEvent);
            Assert.IsTrue(status.IsKnockedOut);
            Assert.AreEqual(0.0f, status.Health, 0.001f);

            typeof(PlayerStatusController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(status, null);
            Assert.AreEqual(0.0f, status.Health, 0.001f);
            Assert.IsTrue(status.IsKnockedOut);

            status.RecoverFromKnockoutAtBed();
            Assert.IsFalse(status.IsKnockedOut);
            Assert.AreEqual(status.MaxHealth, status.Health, 0.001f);
            Assert.AreEqual(0, status.ActiveBuffs.Count);
            Assert.IsFalse(status.IsPolymorphedFrog);
            Assert.AreEqual(1.0f, status.JumpMultiplier, 0.001f);
            Assert.AreEqual(1.0f, status.AttackDamageMultiplier, 0.001f);
            Assert.IsFalse(status.HasBladeCoating);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void HarmonicBrewResolver_SixReagents_PreservesUpToThreeBaselineEffects()
        {
            SubstanceProfile baseWater = MakeSolvent("pure_water", "PureWater", EssenceType.Vitalis, 6.0f, 20.0f);
            baseWater.ProcessHistory.Add("Spring");

            List<SubstanceProfile> reagents = new List<SubstanceProfile>();
            EssenceType[] essences =
            {
                EssenceType.Ignis,
                EssenceType.Ignis,
                EssenceType.Cryo,
                EssenceType.Cryo,
                EssenceType.Venom,
                EssenceType.Venom
            };
            float[] amounts = { 28.0f, 28.0f, 26.0f, 26.0f, 24.0f, 24.0f };
            for (int i = 0; i < 6; i++)
            {
                SubstanceProfile r = MakeHerb("reagent_" + i, essences[i], amounts[i], 20.0f, 82.0f);
                r.ProcessHistory.Add("Prepared");
                reagents.Add(r);
            }

            HarmonicBrewResolver resolver = new HarmonicBrewResolver();
            BrewedPotionResult result = resolver.Resolve(new CauldronSession
            {
                BaseLiquid = baseWater,
                Reagents = reagents,
                Heat = HeatLevel.Simmer,
                Stir = StirMode.Stabilize
            });

            Assert.IsNotNull(result);
            Assert.AreEqual(7, result.StepSummary.Count);
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "PyroBlast"));
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "CryoFreeze"));
            Assert.IsTrue(result.Effects.Exists(e => e.EffectId == "ToxicCloud"));
            Assert.GreaterOrEqual(result.Effects.Count, 3);
        }

        [Test]
        public void GameStateHub_CauldronToBookReturnFlow_KeepsModalOpenTrueAndRestoresCauldron()
        {
            GameObject go = new GameObject("TestHubModalReturn");
            GameStateHub hub = go.AddComponent<GameStateHub>();

            bool hideFired = false;
            bool restoreFired = false;
            hub.OnHideWorkstationsPreservingState += () => hideFired = true;
            hub.OnRestoreCauldronAfterBook += () => restoreFired = true;

            hub.SetModalOpen("Cauldron", true);
            Assert.IsTrue(hub.IsModalOpen("Cauldron"));
            Assert.IsTrue(hub.IsModalUiOpen);

            hub.PendingReturnToCauldron = true;
            hub.RequestHideWorkstationsPreservingState();
            Assert.IsTrue(hideFired);

            hub.SetModalOpen("Cauldron", false);
            hub.SetModalOpen("Grimoire", true);
            Assert.IsFalse(hub.IsModalOpen("Cauldron"));
            Assert.IsTrue(hub.IsModalOpen("Grimoire"));
            Assert.IsTrue(hub.IsModalUiOpen);

            hub.SetModalOpen("Grimoire", false);
            bool restored = hub.RequestRestoreAfterBookIfPending();
            Assert.IsTrue(restored);
            Assert.IsTrue(restoreFired);
            Assert.IsFalse(hub.PendingReturnToCauldron);

            hub.SetModalOpen("Cauldron", true);
            Assert.IsTrue(hub.IsModalOpen("Cauldron"));
            Assert.IsTrue(hub.IsModalUiOpen);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyAI_HeavyFinisherDuringAttackWindup_InterruptsAttackStateCleanly()
        {
            GameObject go = new GameObject("TestShadowWolfInterrupt");
            go.AddComponent<CapsuleCollider>();
            EnemyCreatureAI wolf = go.AddComponent<EnemyCreatureAI>();
            wolf.Species = CreatureSpecies.ShadowWolf;
            wolf.MaxHealth = 100.0f;

            typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(wolf, null);

            FieldInfo stateField = typeof(EnemyCreatureAI).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo healthField = typeof(EnemyCreatureAI).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(stateField);
            Assert.IsNotNull(healthField);
            stateField.SetValue(wolf, EnemyAiState.AttackWindup);
            healthField.SetValue(wolf, 100.0f);

            wolf.TakeMeleeDamage(25.0f, Vector3.forward, true);

            Assert.Greater(wolf.CurrentHealth, 0.0f);
            Assert.AreNotEqual(EnemyAiState.AttackWindup, wolf.CurrentState);
            Assert.AreEqual(EnemyAiState.AttackRecovery, wolf.CurrentState);
            Assert.IsFalse(wolf.IsWindupTelegraphing);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerStatus_KnockoutAndBedRecovery_SetsAndClearsKnockoutState()
        {
            GameObject go = new GameObject("TestPlayerKnockoutAndBedRecovery");
            PlayerStatusController status = go.AddComponent<PlayerStatusController>();
            status.MaxHealth = 100.0f;
            status.Health = 100.0f;
            typeof(PlayerStatusController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(status, null);

            bool knockedOutEvent = false;
            status.OnPlayerKnockedOut += () => knockedOutEvent = true;

            status.TakeDamage(999.0f);
            Assert.IsTrue(knockedOutEvent);
            Assert.IsTrue(status.IsKnockedOut);
            Assert.AreEqual(0.0f, status.Health, 0.001f);

            status.RecoverFromKnockoutAtBed();
            Assert.IsFalse(status.IsKnockedOut);
            Assert.AreEqual(status.MaxHealth, status.Health, 0.001f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerAlchemist_DashProperties_ExposeValidNormalizedBounds()
        {
            GameObject go = new GameObject("TestPlayerDashProperties");
            PlayerAlchemistController player = go.AddComponent<PlayerAlchemistController>();
            typeof(PlayerAlchemistController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(player, null);

            Assert.IsTrue(player.IsDashReady);
            Assert.AreEqual(1.0f, player.DashReadyProgress01, 0.001f);
            Assert.AreEqual(0.0f, player.DashStrikeWindow01, 0.001f);

            FieldInfo dashCooldownTimerField = typeof(PlayerAlchemistController).GetField("_dashCooldownTimer", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo dashStrikeWindowTimerField = typeof(PlayerAlchemistController).GetField("_dashStrikeWindowTimer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(dashCooldownTimerField);
            Assert.IsNotNull(dashStrikeWindowTimerField);

            dashCooldownTimerField.SetValue(player, player.DashCooldown * 0.5f);
            dashStrikeWindowTimerField.SetValue(player, player.DashStrikeWindow * 0.5f);

            Assert.IsFalse(player.IsDashReady);
            Assert.GreaterOrEqual(player.DashReadyProgress01, 0.0f);
            Assert.LessOrEqual(player.DashReadyProgress01, 1.0f);
            Assert.Greater(player.DashStrikeWindow01, 0.0f);
            Assert.LessOrEqual(player.DashStrikeWindow01, 1.0f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void CombatVfxShaders_ExistAndArePresentInProject()
        {
            string shadersDir = Path.Combine(Application.dataPath, "Shaders");
            string[] expectedShaders =
            {
                "EnemyDissolve.shader",
                "GroundRingAura.shader",
                "SlashArcVfx.shader"
            };

            for (int i = 0; i < expectedShaders.Length; i++)
            {
                string shaderPath = Path.Combine(shadersDir, expectedShaders[i]);
                Assert.IsTrue(File.Exists(shaderPath), "Expected shader missing: " + shaderPath);
            }
        }

        [Test]
        public void Phase2VisualShaders_ExistAndArePresentInProject()
        {
            string shadersDir = Path.Combine(Application.dataPath, "Shaders");
            string[] expectedShaders =
            {
                "StylizedTerrain.shader",
                "StylizedWater.shader",
                "StylizedFoliage.shader",
                "ParticleSoftGlow.shader",
                "SunlitGradientSky.shader",
                "AlchemyStylizedPhong.shader",
                "MutatedHerbPulse.shader",
                "PotionLiquidWobble.shader"
            };

            string lineCommentToken = "/" + "/";
            string blockCommentToken = "/" + "*";

            for (int i = 0; i < expectedShaders.Length; i++)
            {
                string shaderPath = Path.Combine(shadersDir, expectedShaders[i]);
                Assert.IsTrue(File.Exists(shaderPath), "Expected Phase 2 shader missing: " + shaderPath);
                string source = File.ReadAllText(shaderPath);
                Assert.IsFalse(source.Contains(lineCommentToken), "Shader contains line comment: " + expectedShaders[i]);
                Assert.IsFalse(source.Contains(blockCommentToken), "Shader contains block comment: " + expectedShaders[i]);
            }
        }

        [Test]
        public void AlchemyVfxHelper_BiomeFootstepColors_ReturnDistinctTintsAndValidMaterials()
        {
            Color meadow = AlchemyVfxHelper.SampleGroundColorForPosition(new Vector3(0.0f, 0.0f, -8.0f));
            Color cottage = AlchemyVfxHelper.SampleGroundColorForPosition(new Vector3(0.0f, 0.0f, 3.0f));
            Color mire = AlchemyVfxHelper.SampleGroundColorForPosition(new Vector3(15.5f, 0.0f, -13.5f));
            Color shadow = AlchemyVfxHelper.SampleGroundColorForPosition(new Vector3(-16.5f, 0.0f, 14.0f));
            Color quarry = AlchemyVfxHelper.SampleGroundColorForPosition(new Vector3(21.5f, 0.0f, 18.0f));

            Color[] samples = { meadow, cottage, mire, shadow, quarry };
            for (int i = 0; i < samples.Length; i++)
            {
                Assert.AreNotEqual(Color.clear, samples[i]);
                Assert.Greater(samples[i].a, 0.0f);
                Assert.Greater(samples[i].r + samples[i].g + samples[i].b, 0.0f);
            }

            Assert.AreNotEqual(mire, shadow);
            Assert.AreNotEqual(cottage, mire);
            Assert.AreNotEqual(meadow, cottage);
            Assert.AreNotEqual(meadow, mire);
            Assert.AreNotEqual(meadow, quarry);
            Assert.AreNotEqual(shadow, quarry);

            Texture2D glowTex = AlchemyVfxHelper.GetSoftGlowTexture();
            Texture2D smokeTex = AlchemyVfxHelper.GetSoftSmokeTexture();
            Assert.IsNotNull(glowTex);
            Assert.IsNotNull(smokeTex);
            Assert.AreEqual(64, glowTex.width);
            Assert.AreEqual(64, glowTex.height);
            Assert.AreEqual(64, smokeTex.width);
            Assert.AreEqual(64, smokeTex.height);

            Material additiveMat = AlchemyVfxHelper.GetParticleMaterial(true);
            Material alphaMat = AlchemyVfxHelper.GetParticleMaterial(false);
            Material trailMat = AlchemyVfxHelper.GetCleanUnlitTrailMaterial();
            Assert.IsNotNull(additiveMat);
            Assert.IsNotNull(alphaMat);
            Assert.IsNotNull(trailMat);
            Assert.IsNotNull(additiveMat.shader);
            Assert.IsNotNull(alphaMat.shader);
            Assert.IsNotNull(trailMat.shader);
        }

        [Test]
        public void DayNightCycleController_TimeOfDayCycle_WrapsAndTransitionsCleanly()
        {
            Color prevSky = RenderSettings.ambientSkyColor;
            Color prevEquator = RenderSettings.ambientEquatorColor;
            Color prevGround = RenderSettings.ambientGroundColor;
            Color prevFog = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;

            GameObject go = new GameObject("TestDayNightCyclePhase2");
            try
            {
                DayNightCycleController dn = go.AddComponent<DayNightCycleController>();

                Assert.DoesNotThrow(() => dn.SetTimeState(1, 0.5f));
                Assert.AreEqual(1, dn.DayNumber);
                Assert.AreEqual(0.5f, dn.TimeOfDay01, 0.001f);
                Assert.IsFalse(dn.IsNight);
                Assert.AreEqual("Day", dn.GetPhaseLabel());

                Assert.DoesNotThrow(() => dn.SetTimeState(1, 0.85f));
                Assert.AreEqual(0.85f, dn.TimeOfDay01, 0.001f);
                Assert.IsTrue(dn.IsNight);
                Assert.AreEqual("Night", dn.GetPhaseLabel());

                Assert.DoesNotThrow(() => dn.SetTimeState(2, 1.5f));
                Assert.AreEqual(2, dn.DayNumber);
                Assert.AreEqual(0.5f, dn.TimeOfDay01, 0.001f);
                Assert.IsFalse(dn.IsNight);

                Assert.DoesNotThrow(() => dn.SetTimeState(2, 1.85f));
                Assert.AreEqual(0.85f, dn.TimeOfDay01, 0.001f);
                Assert.IsTrue(dn.IsNight);

                Assert.DoesNotThrow(() => dn.EvaluateDayNightVisuals());
            }
            finally
            {
                Object.DestroyImmediate(go);
                RenderSettings.ambientSkyColor = prevSky;
                RenderSettings.ambientEquatorColor = prevEquator;
                RenderSettings.ambientGroundColor = prevGround;
                RenderSettings.fogColor = prevFog;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }

        [Test]
        public void AlchemicalOperators_SilverMortarAndStationMastery_ProvideMeasuredBonuses()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();

            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 20.0f, 15.0f, 60.0f);
            SubstanceOperationResult tritBase = registry.Execute(
                ProcessStationType.Trituration,
                herb,
                new OperatorContext { Intensity = 0.5f, HasSilverMortar = false, HasStationMastery = false }
            );
            SubstanceOperationResult tritSilver = registry.Execute(
                ProcessStationType.Trituration,
                herb,
                new OperatorContext { Intensity = 0.5f, HasSilverMortar = true, HasStationMastery = false }
            );

            float baseIgnis = tritBase.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Ignis);
            float silverIgnis = tritSilver.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Ignis);
            Assert.Greater(baseIgnis, 0.0f);
            Assert.AreEqual(baseIgnis * 1.18f, silverIgnis, 0.01f);
            Assert.AreEqual(tritBase.PrimaryOutput.Coherence + 8.0f, tritSilver.PrimaryOutput.Coherence, 0.01f);
            Assert.IsFalse(tritBase.PrimaryOutput.Tags.Contains("SilverMortar"));
            Assert.IsTrue(tritSilver.PrimaryOutput.Tags.Contains("SilverMortar"));

            SubstanceProfile ablutionHerb = MakeHerb("emberleaf", EssenceType.Ignis, 20.0f, 10.0f, 50.0f);
            SubstanceProfile pureWater = MakeSolvent("pure_water", "PureWater", EssenceType.Vitalis, 6.0f, 10.0f);
            SubstanceOperationResult ablBase = registry.Execute(
                ProcessStationType.Ablution,
                ablutionHerb,
                new OperatorContext { Solvent = pureWater, HasStationMastery = false }
            );
            SubstanceOperationResult ablMastery = registry.Execute(
                ProcessStationType.Ablution,
                ablutionHerb,
                new OperatorContext { Solvent = pureWater, HasStationMastery = true }
            );

            Assert.AreEqual(
                ablBase.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Ignis) * 1.08f,
                ablMastery.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Ignis),
                0.01f
            );
            Assert.AreEqual(
                ablBase.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Vitalis) * 1.08f,
                ablMastery.PrimaryOutput.ActiveSpectrum.Get(EssenceType.Vitalis),
                0.01f
            );
            Assert.AreEqual(ablBase.PrimaryOutput.Coherence + 5.0f, ablMastery.PrimaryOutput.Coherence, 0.01f);
        }

        [Test]
        public void DiscoveryJournalModel_RecordsCompositionFavoritesAndPinCleanly()
        {
            PlayerInventoryModel inventory = new PlayerInventoryModel();
            HarmonicBrewResolver resolver = new HarmonicBrewResolver();

            SubstanceProfile baseLiquid = MakeSolvent("PureWater", "PureWater", EssenceType.Vitalis, 8.0f, 15.0f);
            SubstanceProfile ember = MakeHerb("Emberleaf", EssenceType.Ignis, 26.0f, 15.0f, 72.0f);
            SubstanceProfile frost = MakeHerb("Frostmint", EssenceType.Cryo, 22.0f, 195.0f, 74.0f);

            CauldronSession session = new CauldronSession
            {
                BaseLiquid = baseLiquid,
                Reagents = new List<SubstanceProfile> { ember, frost },
                Heat = HeatLevel.Overheat,
                Stir = StirMode.Agitate
            };

            BrewedPotionResult res = resolver.Resolve(session);
            inventory.AddPotion(res, session);

            DiscoveryEntry entry = inventory.Journal.GetEntry(res.SignatureHash);
            Assert.IsNotNull(entry);
            Assert.AreEqual("PureWater", entry.BaseLiquidId);
            Assert.AreEqual(2, entry.ReagentIds.Count);
            Assert.AreEqual("Emberleaf", entry.ReagentIds[0]);
            Assert.AreEqual("Frostmint", entry.ReagentIds[1]);
            Assert.AreEqual(HeatLevel.Overheat, entry.Heat);
            Assert.AreEqual(StirMode.Agitate, entry.Stir);
            Assert.IsFalse(entry.IsFavorite);

            Assert.IsTrue(inventory.Journal.ToggleFavorite(res.SignatureHash));
            Assert.IsTrue(entry.IsFavorite);
            Assert.IsFalse(inventory.Journal.ToggleFavorite(res.SignatureHash));
            Assert.IsFalse(entry.IsFavorite);

            inventory.Journal.PinnedRecipeSignature = res.SignatureHash;
            Assert.AreEqual(res.SignatureHash, inventory.Journal.PinnedRecipeSignature);
            inventory.Journal.PinnedRecipeSignature = string.Empty;
            Assert.AreEqual(string.Empty, inventory.Journal.PinnedRecipeSignature);
        }

        [Test]
        public void PlayerInventoryModel_BandolierSwapDiscardAndReagentSellPrice_WorkSafely()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            Assert.AreEqual(6, inv.MaxBeltSlots);

            inv.AddUpgrade("Bandolier8");
            Assert.AreEqual(8, inv.MaxBeltSlots);

            BrewedPotionResult firstPotion = new BrewedPotionResult { SignatureHash = "sig_first", DisplayName = "First Tonic" };
            BrewedPotionResult secondPotion = new BrewedPotionResult { SignatureHash = "sig_second", DisplayName = "Second Tonic" };
            inv.AddPotion(firstPotion);
            inv.AddPotion(secondPotion);

            Assert.IsTrue(inv.SwapPotions(0, 1));
            Assert.AreEqual("sig_second", inv.BrewedPotions[0].SignatureHash);
            Assert.AreEqual("sig_first", inv.BrewedPotions[1].SignatureHash);
            Assert.IsFalse(inv.SwapPotions(0, 0));
            Assert.IsFalse(inv.SwapPotions(-1, 1));

            Assert.IsTrue(inv.DiscardPotionAt(0));
            Assert.AreEqual(1, inv.BrewedPotions.Count);
            Assert.AreEqual("sig_first", inv.BrewedPotions[0].SignatureHash);
            Assert.IsFalse(inv.DiscardPotionAt(5));

            SubstanceProfile herb = MakeHerb("Emberleaf", EssenceType.Ignis, 22.0f, 15.0f, 60.0f);
            SubstanceProfile berry = MakeHerb("Dewberry", EssenceType.Vitalis, 20.0f, 35.0f, 65.0f);
            inv.AddReagent(herb);
            inv.AddReagent(herb);
            inv.AddReagent(herb);
            inv.AddReagent(berry);

            List<ReagentStackGroup> groups = inv.BuildStackedGroups();
            ReagentStackGroup emberGroup = groups.Find(g => g.Representative != null && g.Representative.Id == "Emberleaf");
            Assert.IsNotNull(emberGroup);
            Assert.AreEqual(3, emberGroup.Count);

            int removedCount = inv.RemoveReagentsByGroup(emberGroup, 2);
            Assert.AreEqual(2, removedCount);
            Assert.AreEqual(1, inv.CountById("Emberleaf"));
            Assert.AreEqual(1, inv.CountById("Dewberry"));
            Assert.AreEqual(2, inv.Reagents.Count);

            SubstanceProfile diamond = MakeHerb("RoughDiamond", EssenceType.Aether, 18.0f, 0.0f, 80.0f);
            diamond.Tags.Add("RoughDiamond");

            int herbPrice = PlayerInventoryModel.GetReagentSellPrice(herb);
            int diamondPrice = PlayerInventoryModel.GetReagentSellPrice(diamond);
            Assert.GreaterOrEqual(herbPrice, 4);
            Assert.GreaterOrEqual(diamondPrice, 4);
            Assert.Greater(diamondPrice, herbPrice);
            Assert.AreEqual(0, PlayerInventoryModel.GetReagentSellPrice(null));
        }

        [Test]
        public void GameStateHub_PaidContractRefresh_SpendsGoldAndRotatesContract()
        {
            GameObject go = new GameObject("TestPaidContractRefresh");
            AlchemyDatabaseSO db = ScriptableObject.CreateInstance<AlchemyDatabaseSO>();
            MerchantContractSO contractA = ScriptableObject.CreateInstance<MerchantContractSO>();
            MerchantContractSO contractB = ScriptableObject.CreateInstance<MerchantContractSO>();

            try
            {
                contractA.ContractId = "contract_alpha";
                contractA.Title = "Contract Alpha";
                contractB.ContractId = "contract_beta";
                contractB.Title = "Contract Beta";
                db.StarterContracts.Add(contractA);
                db.StarterContracts.Add(contractB);

                GameStateHub hub = go.AddComponent<GameStateHub>();
                hub.Database = db;
                hub.ActiveContractIndex = 0;

                hub.Inventory.Gold = 10;
                Assert.IsFalse(hub.TryPaidRefreshContract(15));
                Assert.AreEqual(10, hub.Inventory.Gold);
                Assert.AreEqual(0, hub.ActiveContractIndex);

                hub.Inventory.Gold = 30;
                hub.DailyContractCompletedToday = true;
                bool contractChangedFired = false;
                hub.OnContractChanged += () => contractChangedFired = true;

                Assert.IsTrue(hub.TryPaidRefreshContract(15));
                Assert.AreEqual(15, hub.Inventory.Gold);
                Assert.AreEqual(1, hub.ActiveContractIndex);
                Assert.IsFalse(hub.DailyContractCompletedToday);
                Assert.IsTrue(contractChangedFired);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(contractA);
                Object.DestroyImmediate(contractB);
                Object.DestroyImmediate(db);
            }
        }

        [Test]
        public void AlchemySaveSystem_V2RoundTrip_PreservesJournalCompositionPinAndDailyContract()
        {
            GameObject go = new GameObject("TestSaveSystemV2RoundTrip");
            try
            {
                GameStateHub hub = go.AddComponent<GameStateHub>();
                AlchemySaveSystem save = go.AddComponent<AlchemySaveSystem>();
                typeof(AlchemySaveSystem).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(save, null);

                SubstanceProfile baseLiquid = MakeSolvent("PureWater", "PureWater", EssenceType.Vitalis, 8.0f, 15.0f);
                SubstanceProfile ember = MakeHerb("Emberleaf", EssenceType.Ignis, 26.0f, 15.0f, 70.0f);
                SubstanceProfile frost = MakeHerb("Frostmint", EssenceType.Cryo, 24.0f, 195.0f, 75.0f);
                CauldronSession session = new CauldronSession
                {
                    BaseLiquid = baseLiquid,
                    Reagents = new List<SubstanceProfile> { ember, frost },
                    Heat = HeatLevel.Overheat,
                    Stir = StirMode.Agitate
                };

                BrewedPotionResult brewed = hub.BrewResolver.Resolve(session);
                hub.Inventory.AddPotion(brewed, session);
                Assert.IsTrue(hub.Inventory.Journal.ToggleFavorite(brewed.SignatureHash));
                hub.SetPinnedRecipe(brewed.SignatureHash);
                hub.DailyContractCompletedToday = true;
                hub.DailyContractSeedDay = 3;

                string json = save.SerializeToJson();
                Assert.IsFalse(string.IsNullOrEmpty(json));

                hub.Inventory.Reagents.Clear();
                hub.Inventory.BrewedPotions.Clear();
                hub.Inventory.Journal.Clear();
                hub.SetPinnedRecipe(string.Empty);
                hub.DailyContractCompletedToday = false;
                hub.DailyContractSeedDay = 1;

                Assert.AreEqual(0, hub.Inventory.Journal.Entries.Count);
                Assert.AreEqual(string.Empty, hub.PinnedRecipeSignature);
                Assert.IsFalse(hub.DailyContractCompletedToday);

                Assert.IsTrue(save.DeserializeFromJson(json));

                DiscoveryEntry restored = hub.Inventory.Journal.GetEntry(brewed.SignatureHash);
                Assert.IsNotNull(restored);
                Assert.AreEqual("PureWater", restored.BaseLiquidId);
                Assert.AreEqual(2, restored.ReagentIds.Count);
                Assert.AreEqual("Emberleaf", restored.ReagentIds[0]);
                Assert.AreEqual("Frostmint", restored.ReagentIds[1]);
                Assert.AreEqual(HeatLevel.Overheat, restored.Heat);
                Assert.AreEqual(StirMode.Agitate, restored.Stir);
                Assert.IsTrue(restored.IsFavorite);
                Assert.AreEqual(brewed.SignatureHash, hub.PinnedRecipeSignature);
                Assert.AreEqual(brewed.SignatureHash, hub.Inventory.Journal.PinnedRecipeSignature);
                Assert.IsTrue(hub.DailyContractCompletedToday);
                Assert.AreEqual(3, hub.DailyContractSeedDay);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EnemyCreatureAI_ActiveEnemiesRegistryAndControlTimers_IsolateDurationAndBlindedFlag()
        {
            GameObject go = new GameObject("TestEnemyControlTimers");
            EnemyCreatureAI enemy = null;
            try
            {
                go.AddComponent<CapsuleCollider>();
                enemy = go.AddComponent<EnemyCreatureAI>();
                enemy.Species = CreatureSpecies.ShadowWolf;
                enemy.MaxHealth = 80.0f;

                MethodInfo awakeMi = typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo onEnableMi = typeof(EnemyCreatureAI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo onDisableMi = typeof(EnemyCreatureAI).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo onDestroyMi = typeof(EnemyCreatureAI).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo exitControlMi = typeof(EnemyCreatureAI).GetMethod("ExitControlState", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo stateTimerField = typeof(EnemyCreatureAI).GetField("_stateTimer", BindingFlags.Instance | BindingFlags.NonPublic);

                Assert.IsNotNull(awakeMi);
                Assert.IsNotNull(onEnableMi);
                Assert.IsNotNull(onDisableMi);
                Assert.IsNotNull(onDestroyMi);
                Assert.IsNotNull(exitControlMi);
                Assert.IsNotNull(stateTimerField);

                awakeMi.Invoke(enemy, null);
                onEnableMi.Invoke(enemy, null);
                Assert.IsTrue(EnemyCreatureAI.ActiveEnemies.Contains(enemy));

                onDisableMi.Invoke(enemy, null);
                Assert.IsFalse(EnemyCreatureAI.ActiveEnemies.Contains(enemy));

                onEnableMi.Invoke(enemy, null);
                Assert.IsTrue(EnemyCreatureAI.ActiveEnemies.Contains(enemy));

                BrewedPotionResult polyPotion = new BrewedPotionResult
                {
                    DisplayName = "Frog Polymorph",
                    Effects = new List<PotionEffectEntry>
                    {
                        new PotionEffectEntry
                        {
                            EffectId = "PolymorphFrog",
                            DisplayName = "Polymorph: Frog",
                            Potency = 18.0f,
                            DurationSeconds = 15.0f
                        }
                    }
                };
                enemy.ApplyPotionEffects(polyPotion);
                Assert.AreEqual(EnemyAiState.Polymorphed, enemy.CurrentState);
                Assert.AreEqual(9.0f, (float)stateTimerField.GetValue(enemy), 0.01f);
                Assert.IsFalse(enemy.IsBlinded);

                BrewedPotionResult cryoPotion = new BrewedPotionResult
                {
                    DisplayName = "Cryo Flask",
                    Effects = new List<PotionEffectEntry>
                    {
                        new PotionEffectEntry
                        {
                            EffectId = "CryoFreeze",
                            DisplayName = "Frost Chill",
                            Potency = 12.0f,
                            DurationSeconds = 10.0f
                        }
                    }
                };
                enemy.ApplyPotionEffects(cryoPotion);
                Assert.AreEqual(EnemyAiState.Frozen, enemy.CurrentState);
                float cryoTimer = (float)stateTimerField.GetValue(enemy);
                Assert.LessOrEqual(cryoTimer, 4.6f);
                Assert.AreEqual(4.5f, cryoTimer, 0.01f);
                Assert.IsFalse(enemy.IsBlinded);

                exitControlMi.Invoke(enemy, null);
                Assert.AreEqual(EnemyAiState.Patrol, enemy.CurrentState);
                Assert.IsFalse(enemy.IsBlinded);

                BrewedPotionResult smokePotion = new BrewedPotionResult
                {
                    DisplayName = "Smoke Bomb",
                    Effects = new List<PotionEffectEntry>
                    {
                        new PotionEffectEntry
                        {
                            EffectId = "SmokeBlind",
                            DisplayName = "Smoke Blind",
                            Potency = 10.0f,
                            DurationSeconds = 4.0f
                        }
                    }
                };
                enemy.ApplyPotionEffects(smokePotion);
                Assert.AreEqual(EnemyAiState.Frozen, enemy.CurrentState);
                Assert.IsTrue(enemy.IsBlinded);
                Assert.AreEqual(4.0f, (float)stateTimerField.GetValue(enemy), 0.01f);

                onDestroyMi.Invoke(enemy, null);
                Assert.IsFalse(EnemyCreatureAI.ActiveEnemies.Contains(enemy));
            }
            finally
            {
                if (enemy != null)
                {
                    EnemyCreatureAI.ActiveEnemies.Remove(enemy);
                }
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AuditHardenedShaders_HaveNoNegativePowOrReversedSmoothstepAndSupportSlashFlip()
        {
            string shadersDir = Path.Combine(Application.dataPath, "Shaders");

            string groundRingPath = Path.Combine(shadersDir, "GroundRingAura.shader");
            Assert.IsTrue(File.Exists(groundRingPath), "Expected shader missing: " + groundRingPath);
            string groundRingSrc = File.ReadAllText(groundRingPath);
            Assert.IsFalse(groundRingSrc.Contains("exp(-pow("), "GroundRingAura.shader must not use exp(-pow(...)).");

            string slashArcPath = Path.Combine(shadersDir, "SlashArcVfx.shader");
            Assert.IsTrue(File.Exists(slashArcPath), "Expected shader missing: " + slashArcPath);
            string slashArcSrc = File.ReadAllText(slashArcPath);
            Assert.IsTrue(slashArcSrc.Contains("_Flip"), "SlashArcVfx.shader must expose and apply _Flip.");

            string waterPath = Path.Combine(shadersDir, "StylizedWater.shader");
            Assert.IsTrue(File.Exists(waterPath), "Expected shader missing: " + waterPath);
            string waterSrc = File.ReadAllText(waterPath);
            Assert.IsFalse(waterSrc.Contains("smoothstep(0.68h, 0.08h"), "StylizedWater.shader must not use reversed smoothstep(0.68h, 0.08h).");
            Assert.IsFalse(waterSrc.Contains("smoothstep(0.11, 0.015"), "StylizedWater.shader must not use reversed smoothstep(0.11, 0.015).");
        }

        [Test]
        public void AlchemyAudioManager_VoicePoolAndAllSfxClips_InitializeAndCleanUp()
        {
            GameObject go = new GameObject("TestAudioManager");
            try
            {
                AlchemyAudioManager audio = go.AddComponent<AlchemyAudioManager>();
                MethodInfo awakeMi = typeof(AlchemyAudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(awakeMi);
                awakeMi.Invoke(audio, null);

                Assert.AreEqual(6, audio.Pool2DVoiceCount);
                Assert.AreEqual(4, audio.Pool3DVoiceCount);

                foreach (AlchemySfxType sfxType in System.Enum.GetValues(typeof(AlchemySfxType)))
                {
                    Assert.IsTrue(audio.HasClip(sfxType), "Missing procedural AudioClip for " + sfxType);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AlchemyAudioManager_BiomeAmbienceAndDucking_ResolveExpectedRegionsAndStates()
        {
            Assert.AreEqual("Cottage", AlchemyAudioManager.ResolveBiomeAmbienceName(new Vector3(0.0f, 0.0f, 3.4f), false));
            Assert.AreEqual("Creek", AlchemyAudioManager.ResolveBiomeAmbienceName(new Vector3(9.5f, 0.0f, -4.5f), false));
            Assert.AreEqual("Cavern", AlchemyAudioManager.ResolveBiomeAmbienceName(new Vector3(21.5f, 0.0f, 18.0f), false));
            Assert.AreEqual("NightMire", AlchemyAudioManager.ResolveBiomeAmbienceName(new Vector3(15.5f, 0.0f, -13.5f), true));
            Assert.AreEqual("Woodland", AlchemyAudioManager.ResolveBiomeAmbienceName(new Vector3(-6.0f, 0.0f, -12.0f), false));

            Assert.AreEqual(0.38f, AlchemyAudioManager.ResolveDuckMultiplier(GameShellState.Paused, false), 0.001f);
            Assert.AreEqual(0.38f, AlchemyAudioManager.ResolveDuckMultiplier(GameShellState.Paused, true), 0.001f);
            Assert.AreEqual(0.62f, AlchemyAudioManager.ResolveDuckMultiplier(GameShellState.Playing, true), 0.001f);
            Assert.AreEqual(1.0f, AlchemyAudioManager.ResolveDuckMultiplier(GameShellState.Playing, false), 0.001f);
        }

        [Test]
        public void AlchemyAudioManager_FootstepSurfaceSelection_MatchesBiomeZones()
        {
            Assert.AreEqual(AlchemySfxType.FootstepWood, AlchemyAudioManager.ResolveFootstepSfx(new Vector3(0.0f, 0.0f, 3.4f)));
            Assert.AreEqual(AlchemySfxType.FootstepMud, AlchemyAudioManager.ResolveFootstepSfx(new Vector3(15.5f, 0.0f, -13.5f)));
            Assert.AreEqual(AlchemySfxType.FootstepStone, AlchemyAudioManager.ResolveFootstepSfx(new Vector3(21.5f, 0.0f, 18.0f)));
            Assert.AreEqual(AlchemySfxType.Footstep, AlchemyAudioManager.ResolveFootstepSfx(new Vector3(-6.0f, 0.0f, -12.0f)));
        }

        [Test]
        public void AlchemyAudioManager_VolumeSetters_ClampAndPersistToPlayerPrefs()
        {
            bool hadMusic = PlayerPrefs.HasKey(AlchemyAudioManager.PrefMusicVolumeKey);
            float origMusic = PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, 0.35f);
            bool hadSfx = PlayerPrefs.HasKey(AlchemyAudioManager.PrefSfxVolumeKey);
            float origSfx = PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, 0.80f);

            GameObject go = new GameObject("TestAudioVolumePrefs");
            try
            {
                AlchemyAudioManager audio = go.AddComponent<AlchemyAudioManager>();
                MethodInfo awakeMi = typeof(AlchemyAudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                awakeMi?.Invoke(audio, null);

                audio.SetMusicVolume(1.65f);
                Assert.AreEqual(1.0f, audio.MusicVolume, 0.001f);
                Assert.AreEqual(1.0f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, -1.0f), 0.001f);

                audio.SetMusicVolume(-0.35f);
                Assert.AreEqual(0.0f, audio.MusicVolume, 0.001f);
                Assert.AreEqual(0.0f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, -1.0f), 0.001f);

                audio.SetMusicVolume(0.42f);
                Assert.AreEqual(0.42f, audio.MusicVolume, 0.001f);
                Assert.AreEqual(0.42f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, -1.0f), 0.001f);

                audio.SetSfxVolume(2.20f);
                Assert.AreEqual(1.0f, audio.SfxVolume, 0.001f);
                Assert.AreEqual(1.0f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, -1.0f), 0.001f);

                audio.SetSfxVolume(-0.50f);
                Assert.AreEqual(0.0f, audio.SfxVolume, 0.001f);
                Assert.AreEqual(0.0f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, -1.0f), 0.001f);

                audio.SetSfxVolume(0.67f);
                Assert.AreEqual(0.67f, audio.SfxVolume, 0.001f);
                Assert.AreEqual(0.67f, PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, -1.0f), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (hadMusic) PlayerPrefs.SetFloat(AlchemyAudioManager.PrefMusicVolumeKey, origMusic);
                else PlayerPrefs.DeleteKey(AlchemyAudioManager.PrefMusicVolumeKey);

                if (hadSfx) PlayerPrefs.SetFloat(AlchemyAudioManager.PrefSfxVolumeKey, origSfx);
                else PlayerPrefs.DeleteKey(AlchemyAudioManager.PrefSfxVolumeKey);

                PlayerPrefs.Save();
            }
        }

        [Test]
        public void AlchemySaveSystem_ApplySaveData_ClampsOutOfBoundsPositionAndFiresHealthStatusEvent()
        {
            GameObject managerGo = new GameObject("TestSaveClampManager");
            GameObject playerGo = new GameObject("TestSaveClampPlayer");
            try
            {
                GameStateHub hub = managerGo.AddComponent<GameStateHub>();
                AlchemySaveSystem save = managerGo.AddComponent<AlchemySaveSystem>();
                typeof(AlchemySaveSystem).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(save, null);

                CharacterController cc = playerGo.AddComponent<CharacterController>();
                PlayerStatusController status = playerGo.AddComponent<PlayerStatusController>();
                status.MaxHealth = 100.0f;
                PlayerAlchemistController player = playerGo.AddComponent<PlayerAlchemistController>();
                player.Hub = hub;
                player.Status = status;

                typeof(PlayerStatusController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(status, null);
                typeof(PlayerAlchemistController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(player, null);

                bool statusEventFired = false;
                status.OnStatusChanged += () => statusEventFired = true;

                AlchemySaveData data = new AlchemySaveData
                {
                    HasSavedPlayerState = true,
                    PlayerPosX = 999.0f,
                    PlayerPosY = -10.0f,
                    PlayerPosZ = 999.0f,
                    PlayerYaw = 90.0f,
                    PlayerHealth = 42.0f,
                    SelectedHotbarSlot = 0
                };

                Assert.IsTrue(save.ApplySaveData(data));
                Assert.IsTrue(statusEventFired);
                Assert.AreEqual(42.0f, status.Health, 0.01f);
                Vector2 planarPos = new Vector2(player.transform.position.x, player.transform.position.z);
                Assert.LessOrEqual(planarPos.magnitude, 43.01f);
                Assert.GreaterOrEqual(player.transform.position.y, 0.05f);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(managerGo);
            }
        }

        private static void AssertValidProceduralMesh(Mesh mesh, bool verifyOutward = false, Vector3? interiorRef = null)
        {
            Assert.IsNotNull(mesh);
            Assert.Greater(mesh.vertexCount, 0, mesh.name + " vertexCount");
            Assert.GreaterOrEqual(mesh.subMeshCount, 1, mesh.name + " subMeshCount");

            Vector3[] verts = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uvs = mesh.uv;

            Assert.AreEqual(mesh.vertexCount, normals.Length, mesh.name + " normals len");
            Assert.AreEqual(mesh.vertexCount, tangents.Length, mesh.name + " tangents len");
            Assert.AreEqual(mesh.vertexCount, uvs.Length, mesh.name + " uvs len");

            for (int i = 0; i < mesh.vertexCount; i++)
            {
                Assert.IsFalse(float.IsNaN(verts[i].x) || float.IsInfinity(verts[i].x));
                Assert.IsFalse(float.IsNaN(verts[i].y) || float.IsInfinity(verts[i].y));
                Assert.IsFalse(float.IsNaN(verts[i].z) || float.IsInfinity(verts[i].z));
                Assert.IsFalse(float.IsNaN(normals[i].x) || float.IsNaN(normals[i].y) || float.IsNaN(normals[i].z));
                Assert.AreEqual(1.0f, normals[i].magnitude, 0.05f, mesh.name + " normal len");
                Vector3 tan3 = new Vector3(tangents[i].x, tangents[i].y, tangents[i].z);
                Assert.AreEqual(1.0f, tan3.magnitude, 0.05f, mesh.name + " tangent len");
            }

            Vector3 center = interiorRef.HasValue ? interiorRef.Value : Vector3.zero;
            int totalTris = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] tris = mesh.GetTriangles(s);
                Assert.AreEqual(0, tris.Length % 3, mesh.name + " tri modulo");
                totalTris += tris.Length / 3;
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int i0 = tris[t];
                    int i1 = tris[t + 1];
                    int i2 = tris[t + 2];
                    Assert.GreaterOrEqual(i0, 0);
                    Assert.Less(i0, mesh.vertexCount);
                    Assert.GreaterOrEqual(i1, 0);
                    Assert.Less(i1, mesh.vertexCount);
                    Assert.GreaterOrEqual(i2, 0);
                    Assert.Less(i2, mesh.vertexCount);

                    Vector3 faceCross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                    if (faceCross.sqrMagnitude > 1e-10f)
                    {
                        Vector3 avgN = (normals[i0] + normals[i1] + normals[i2]).normalized;
                        Assert.Greater(Vector3.Dot(faceCross.normalized, avgN), 0.1f, mesh.name + " winding vs normal");
                        if (verifyOutward)
                        {
                            Vector3 triCenter = (verts[i0] + verts[i1] + verts[i2]) * (1.0f / 3.0f);
                            Assert.GreaterOrEqual(Vector3.Dot(faceCross, triCenter - center), -1e-4f, mesh.name + " outward");
                        }
                    }
                }
            }
            Assert.Greater(totalTris, 0, mesh.name + " triangles");
            Assert.Greater(mesh.bounds.size.sqrMagnitude, 1e-6f, mesh.name + " bounds");
        }

        [Test]
        public void ProceduralPrimitives_AllTopologiesValid()
        {
            List<Mesh> created = new List<Mesh>();
            try
            {
                ProceduralMeshBuilder bQuad = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddQuad(bQuad, 1.0f, 1.0f);
                Mesh mQuad = bQuad.BuildMesh("TestQuad");
                created.Add(mQuad);
                AssertValidProceduralMesh(mQuad);

                ProceduralMeshBuilder bBox = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBox(bBox, Vector3.zero, new Vector3(1.2f, 0.8f, 0.9f));
                Mesh mBox = bBox.BuildMesh("TestBox");
                created.Add(mBox);
                AssertValidProceduralMesh(mBox, true, Vector3.zero);

                ProceduralMeshBuilder bBevel = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBeveledBox(bBevel, Vector3.zero, new Vector3(1.0f, 1.5f, 1.0f), 0.12f);
                Mesh mBevel = bBevel.BuildMesh("TestBevelBox");
                created.Add(mBevel);
                AssertValidProceduralMesh(mBevel, true, Vector3.zero);

                ProceduralMeshBuilder bPrism = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddPrism(bPrism, Vector3.zero, 0.6f, 0.35f, 1.4f, 8, true);
                Mesh mPrism = bPrism.BuildMesh("TestPrism");
                created.Add(mPrism);
                AssertValidProceduralMesh(mPrism, true, new Vector3(0.0f, 0.7f, 0.0f));

                ProceduralMeshBuilder bCone = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddCone(bCone, Vector3.zero, 0.7f, 1.2f, 9, true);
                Mesh mCone = bCone.BuildMesh("TestCone");
                created.Add(mCone);
                AssertValidProceduralMesh(mCone, true, new Vector3(0.0f, 0.4f, 0.0f));

                ProceduralMeshBuilder bSphere = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddUvSphere(bSphere, Vector3.zero, new Vector3(0.5f, 0.6f, 0.5f), 14, 10, false);
                Mesh mSphere = bSphere.BuildMesh("TestUvSphere");
                created.Add(mSphere);
                AssertValidProceduralMesh(mSphere, true, Vector3.zero);

                ProceduralMeshBuilder bIco = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddIcosphere(bIco, Vector3.zero, Vector3.one * 0.8f, 1, 0.18f, 3.0f, true);
                Mesh mIco = bIco.BuildMesh("TestIcosphere");
                created.Add(mIco);
                AssertValidProceduralMesh(mIco, true, Vector3.zero);

                ProceduralMeshBuilder bTorus = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddTorus(bTorus, Vector3.zero, 0.6f, 0.15f, 12, 8, true);
                Mesh mTorus = bTorus.BuildMesh("TestTorus");
                created.Add(mTorus);
                AssertValidProceduralMesh(mTorus);

                ProceduralMeshBuilder bLathe = new ProceduralMeshBuilder();
                Vector2[] cauldronProfile =
                {
                    new Vector2(0.0f, 0.15f),
                    new Vector2(0.42f, 0.22f),
                    new Vector2(0.62f, 0.48f),
                    new Vector2(0.48f, 0.88f),
                    new Vector2(0.55f, 0.92f),
                    new Vector2(0.45f, 0.92f),
                    new Vector2(0.42f, 0.72f),
                    new Vector2(0.0f, 0.30f)
                };
                ProceduralGeometryPrimitives.AddLathe(bLathe, cauldronProfile, 10, true);
                Mesh mLathe = bLathe.BuildMesh("TestLathe");
                created.Add(mLathe);
                AssertValidProceduralMesh(mLathe);

                ProceduralMeshBuilder bTube = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBezierTube(
                    bTube,
                    Vector3.zero,
                    new Vector3(0.2f, 0.6f, 0.0f),
                    new Vector3(0.6f, 0.9f, 0.3f),
                    new Vector3(0.8f, 0.3f, 0.4f),
                    0.08f,
                    0.04f,
                    10,
                    8,
                    true
                );
                Mesh mTube = bTube.BuildMesh("TestBezierTube");
                created.Add(mTube);
                AssertValidProceduralMesh(mTube);

                ProceduralMeshBuilder bPatch = new ProceduralMeshBuilder();
                Vector3[,] patchCp = new Vector3[3, 3];
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        float arch = (i == 1 ? 0.35f : 0.0f) - (j == 1 ? 0.12f : 0.0f);
                        patchCp[i, j] = new Vector3(i - 1.0f, arch, j - 1.0f);
                    }
                }
                ProceduralGeometryPrimitives.AddBezierPatch(bPatch, patchCp, 6, 6, false, true);
                Mesh mPatch = bPatch.BuildMesh("TestBezierPatch");
                created.Add(mPatch);
                AssertValidProceduralMesh(mPatch);

                ProceduralMeshBuilder bLeaf = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    bLeaf,
                    Vector3.zero,
                    new Vector3(0.0f, 0.3f, 0.08f),
                    new Vector3(0.0f, 0.5f, 0.28f),
                    new Vector3(0.0f, 0.42f, 0.45f),
                    0.12f,
                    0.03f
                );
                Mesh mLeaf = bLeaf.BuildMesh("TestLeaf");
                created.Add(mLeaf);
                AssertValidProceduralMesh(mLeaf);

                ProceduralMeshBuilder bPoly = new ProceduralMeshBuilder();
                Vector2[] arrowPoly =
                {
                    new Vector2(-0.5f, -0.14f),
                    new Vector2(0.25f, -0.14f),
                    new Vector2(0.25f, -0.24f),
                    new Vector2(0.55f, 0.0f),
                    new Vector2(0.25f, 0.24f),
                    new Vector2(0.25f, 0.14f),
                    new Vector2(-0.5f, 0.14f)
                };
                ProceduralGeometryPrimitives.AddExtrudedPolygon(bPoly, arrowPoly, 0.08f);
                Mesh mPoly = bPoly.BuildMesh("TestArrowPoly");
                created.Add(mPoly);
                AssertValidProceduralMesh(mPoly);

                AssertValidProceduralMesh(ProceduralRuntimePrimitives.QuadMesh);
                AssertValidProceduralMesh(ProceduralRuntimePrimitives.UnitSphereMesh, true, Vector3.zero);
                AssertValidProceduralMesh(ProceduralRuntimePrimitives.UnitCylinderMesh, true, Vector3.zero);
                AssertValidProceduralMesh(ProceduralRuntimePrimitives.ShowcaseFlaskBodyMesh);
                AssertValidProceduralMesh(ProceduralRuntimePrimitives.ShowcaseFlaskNeckMesh);
                AssertValidProceduralMesh(ProceduralRuntimePrimitives.ShowcaseFlaskCorkMesh);
            }
            finally
            {
                for (int i = 0; i < created.Count; i++)
                {
                    if (created[i] != null) Object.DestroyImmediate(created[i]);
                }
            }
        }

        [Test]
        public void ProceduralTextureFactory_GeneratesValidAlchemistMaps()
        {
            ProceduralTextureSet set = ProceduralTextureFactory.GenerateAlchemistTextures();
            try
            {
                Assert.IsNotNull(set.BaseColor);
                Assert.IsNotNull(set.NormalMap);
                Assert.IsNotNull(set.MetallicSmoothness);
                Assert.AreEqual(1024, set.BaseColor.width);
                Assert.AreEqual(1024, set.BaseColor.height);
                Assert.AreEqual(1024, set.NormalMap.width);
                Assert.AreEqual(1024, set.MetallicSmoothness.width);

                Color eyeSample = set.BaseColor.GetPixel(182, 761);
                Color cheekSample = set.BaseColor.GetPixel(256, 761);
                Assert.Less(eyeSample.r, 0.25f);
                Assert.Greater(cheekSample.r, 0.85f);

                Rect goldRect = ProceduralTextureFactory.GetAlchemistAtlasRect(AlchemistAtlasTile.GoldBuckle);
                Color goldMs = set.MetallicSmoothness.GetPixelBilinear(goldRect.center.x, goldRect.center.y);
                Rect skinRect = ProceduralTextureFactory.GetAlchemistAtlasRect(AlchemistAtlasTile.SkinCream);
                Color skinMs = set.MetallicSmoothness.GetPixelBilinear(skinRect.center.x, skinRect.center.y);
                Assert.Greater(goldMs.r, 0.7f);
                Assert.Less(skinMs.r, 0.05f);

                Color nSample = set.NormalMap.GetPixel(640, 640);
                Assert.Greater(nSample.b, 0.55f);
            }
            finally
            {
                if (set.BaseColor != null) Object.DestroyImmediate(set.BaseColor);
                if (set.NormalMap != null) Object.DestroyImmediate(set.NormalMap);
                if (set.MetallicSmoothness != null) Object.DestroyImmediate(set.MetallicSmoothness);
            }
        }

        [Test]
        public void ProceduralPhaseK2_All35FactoriesBuildValidMeshesAndHooks()
        {
            string[] envNames =
            {
                "Env_AlchemistHut", "Env_AlchemyTree_A", "Env_AlchemyTree_B", "Env_CrystalMineCave",
                "Env_FernCluster", "Env_GrassClump", "Env_MineArch", "Env_MossRock",
                "Env_MushroomLog", "Env_SlimeSporePatch", "Env_WolfDenRocks", "Node_OreVein"
            };
            string[] herbNames =
            {
                "Herb_Emberleaf", "Herb_Mooncap", "Herb_Dewberry", "Herb_Sunbloom",
                "Herb_Frostmint", "Herb_Venommoss", "Herb_Nightshade", "Herb_Cinderroot"
            };
            string[] propNames =
            {
                "Prop_AblutionBasin", "Prop_AlchemistStaffBlade", "Prop_AlchemyTable", "Prop_AlembicStill",
                "Prop_BiomeSignpost", "Prop_Cauldron", "Prop_CrucibleFurnace", "Prop_CrystallizerPress",
                "Prop_HutDoor", "Prop_LanternPost", "Prop_MacerationRack", "Prop_MerchantCart",
                "Prop_MineCart", "Prop_SteppingStone", "Prop_ThrownPotion"
            };

            List<Mesh> created = new List<Mesh>();
            try
            {
                for (int i = 0; i < envNames.Length; i++)
                {
                    ProceduralModelBlueprint bp = ProceduralEnvironmentFactory.Build(envNames[i]);
                    ValidateBlueprintMeshes(bp, envNames[i], created);
                    if (envNames[i] == "Node_OreVein")
                    {
                        AssertHasPart(bp, "OreVein_Crystals");
                    }
                }
                for (int i = 0; i < herbNames.Length; i++)
                {
                    ProceduralModelBlueprint bp = ProceduralHerbFactory.Build(herbNames[i]);
                    ValidateBlueprintMeshes(bp, herbNames[i], created);
                }
                for (int i = 0; i < propNames.Length; i++)
                {
                    ProceduralModelBlueprint bp = ProceduralPropFactory.Build(propNames[i]);
                    ValidateBlueprintMeshes(bp, propNames[i], created);
                    if (propNames[i] == "Prop_Cauldron") AssertHasPart(bp, "Cauldron_Liquid");
                    if (propNames[i] == "Prop_AblutionBasin") AssertHasPart(bp, "Basin_Liquid");
                    if (propNames[i] == "Prop_ThrownPotion") AssertHasPart(bp, "Potion_Liquid");
                    if (propNames[i] == "Prop_HutDoor")
                    {
                        Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
                        bool hasB = false;
                        for (int p = 0; p < bp.Parts.Count; p++)
                        {
                            if (bp.Parts[p].Mesh == null) continue;
                            if (!hasB)
                            {
                                combined = bp.Parts[p].Mesh.bounds;
                                hasB = true;
                            }
                            else
                            {
                                combined.Encapsulate(bp.Parts[p].Mesh.bounds);
                            }
                        }
                        Assert.IsTrue(hasB);
                        Assert.GreaterOrEqual(combined.min.x, -1.78f);
                        Assert.LessOrEqual(combined.max.x, 0.05f);
                    }
                }
            }
            finally
            {
                for (int i = 0; i < created.Count; i++)
                {
                    if (created[i] != null) Object.DestroyImmediate(created[i]);
                }
            }
        }

        [Test]
        public void ProceduralPhaseK3_All7CharactersBuildValidRigsAndHooks()
        {
            string[] charNames =
            {
                "Alchemist",
                "Morph_Frog",
                "NPC_Merchant",
                "Enemy_SporeSlime",
                "Enemy_MireBeetle",
                "Enemy_ShadowWolf",
                "Enemy_StoneGolem"
            };
            string[] expectedEnemyKeys = { "enemy_slime", "enemy_beetle", "enemy_wolf", "enemy_golem" };

            List<Mesh> created = new List<Mesh>();
            try
            {
                for (int i = 0; i < charNames.Length; i++)
                {
                    ProceduralModelBlueprint bp = ProceduralCharacterFactory.Build(charNames[i]);
                    ValidateBlueprintMeshes(bp, charNames[i], created);

                    if (charNames[i] == "Alchemist")
                    {
                        AssertHasPart(bp, "Hand.L");
                        AssertHasPart(bp, "Spine");
                        AssertHasPart(bp, "WaistVial");
                        AssertHasPart(bp, "Vial_Glass");
                        AssertHasPart(bp, "Vial_Emissive");
                        AssertHasPart(bp, "HatTip");
                        AssertHasPart(bp, "ScarfTail");
                    }
                }

                for (int e = 0; e < 4; e++)
                {
                    ProceduralModelBlueprint ebp = ProceduralCharacterFactory.Build(charNames[3 + e]);
                    bool foundMat = false;
                    for (int p = 0; p < ebp.Parts.Count; p++)
                    {
                        if (ebp.Parts[p].MaterialKey == expectedEnemyKeys[e])
                        {
                            foundMat = true;
                            break;
                        }
                    }
                    Assert.IsTrue(foundMat, charNames[3 + e] + " dissolve mat key");
                }
            }
            finally
            {
                for (int i = 0; i < created.Count; i++)
                {
                    if (created[i] != null) Object.DestroyImmediate(created[i]);
                }
            }
        }

        private static void ValidateBlueprintMeshes(ProceduralModelBlueprint bp, string expectedName, List<Mesh> cleanup)
        {
            Assert.IsNotNull(bp, expectedName);
            Assert.AreEqual(expectedName, bp.ModelName);
            Assert.Greater(bp.Parts.Count, 0, expectedName + " parts");
            int meshPartCount = 0;
            for (int p = 0; p < bp.Parts.Count; p++)
            {
                ProceduralPartSpec spec = bp.Parts[p];
                if (spec.Mesh == null) continue;
                cleanup.Add(spec.Mesh);
                meshPartCount++;
                AssertValidProceduralMesh(spec.Mesh);
                Assert.Greater(spec.Mesh.bounds.size.sqrMagnitude, 1e-6f, expectedName + "/" + spec.Name + " bounds");
                Assert.IsFalse(string.IsNullOrEmpty(spec.MaterialKey), expectedName + "/" + spec.Name + " materialKey");
            }
            Assert.Greater(meshPartCount, 0, expectedName + " meshPartCount");
        }

        private static void AssertHasPart(ProceduralModelBlueprint bp, string partName)
        {
            for (int i = 0; i < bp.Parts.Count; i++)
            {
                if (bp.Parts[i].Name == partName) return;
            }
            Assert.Fail(bp.ModelName + " missing required part: " + partName);
        }

        [Test]
        public void Project_HasZeroBlenderAssets()
        {
            string[] allFiles = Directory.GetFiles(Application.dataPath, "*.*", SearchOption.AllDirectories);
            string[] bannedExts = { ".fbx", ".blend", ".obj", ".glb", ".gltf", ".dae" };
            List<string> hits = new List<string>();
            for (int i = 0; i < allFiles.Length; i++)
            {
                string ext = Path.GetExtension(allFiles[i]);
                for (int e = 0; e < bannedExts.Length; e++)
                {
                    if (string.Equals(ext, bannedExts[e], System.StringComparison.OrdinalIgnoreCase))
                    {
                        hits.Add(allFiles[i]);
                    }
                }
                string name = Path.GetFileName(allFiles[i]);
                if (name.StartsWith("T_Alchemist_", System.StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(ext, ".png", System.StringComparison.OrdinalIgnoreCase))
                {
                    hits.Add(allFiles[i]);
                }
            }
            Assert.AreEqual(0, hits.Count, "Remaining Blender assets: " + string.Join(", ", hits));
        }

        [Test]
        public void Ablution_WithSolvent_DoesNotTagHerbAsSolvent()
        {
            AlchemicalOperatorRegistry registry = new AlchemicalOperatorRegistry();
            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 24.0f, 15.0f, 55.0f);
            herb.Tags.Add("Muddy");
            SubstanceProfile solvent = MakeSolvent("pure_water", "PureWater", EssenceType.Vitalis, 6.0f, 15.0f);
            solvent.Tags.Add("Solvent");

            SubstanceOperationResult res = registry.Execute(
                ProcessStationType.Ablution,
                herb,
                new OperatorContext { Solvent = solvent }
            );

            Assert.IsNotNull(res.PrimaryOutput);
            Assert.IsFalse(res.PrimaryOutput.Tags.Contains("Solvent"));

            PlayerInventoryModel inv = new PlayerInventoryModel();
            inv.AddReagent(res.PrimaryOutput);
            inv.AddReagent(solvent);

            List<int> solventIndices = inv.GetSolventIndices();
            Assert.AreEqual(1, solventIndices.Count);
            Assert.AreEqual(1, solventIndices[0]);
        }

        [Test]
        public void InventoryModel_StackedSolventsAndConsumption_DepletesToZero()
        {
            PlayerInventoryModel inv = new PlayerInventoryModel();
            SubstanceProfile waterA = MakeSolvent("spring_water", "PureWater", EssenceType.Vitalis, 8.0f, 15.0f);
            waterA.Tags.Add("Solvent");
            SubstanceProfile waterB = MakeSolvent("spring_water", "PureWater", EssenceType.Vitalis, 8.0f, 15.0f);
            waterB.Tags.Add("Solvent");
            SubstanceProfile herb = MakeHerb("emberleaf", EssenceType.Ignis, 24.0f, 15.0f, 70.0f);

            inv.AddReagent(waterA);
            inv.AddReagent(waterB);
            inv.AddReagent(herb);

            List<ReagentStackGroup> initialSolvents = inv.BuildStackedGroups(requireSolvent: true);
            Assert.AreEqual(1, initialSolvents.Count);
            Assert.AreEqual(2, initialSolvents[0].Count);

            Assert.IsTrue(inv.RemoveReagentsByIndices(new[] { initialSolvents[0].FirstIndex }));
            Assert.AreEqual(1, inv.GetSolventIndices().Count);

            List<ReagentStackGroup> remainingSolvents = inv.BuildStackedGroups(requireSolvent: true);
            Assert.AreEqual(1, remainingSolvents.Count);
            Assert.AreEqual(1, remainingSolvents[0].Count);

            Assert.IsTrue(inv.RemoveReagentsByIndices(new[] { remainingSolvents[0].FirstIndex }));
            Assert.AreEqual(0, inv.GetSolventIndices().Count);
            Assert.AreEqual(0, inv.BuildStackedGroups(requireSolvent: true).Count);
        }

        [Test]
        public void RitualTimingGauge_BouncesPingPongAndShiftsSweetSpotDynamically()
        {
            RitualTimingGaugeState gauge = new RitualTimingGaugeState();
            gauge.ResetAndRollTarget(ProcessStationType.Calcination, false, 12345);
            float initialCenter = (gauge.SweetMin + gauge.SweetMax) * 0.5f;

            gauge.BeginHoldSweep();
            for (int i = 0; i < 40; i++)
            {
                gauge.Tick(0.05f);
                Assert.GreaterOrEqual(gauge.Needle01, 0.0f);
                Assert.LessOrEqual(gauge.Needle01, 1.0f);
            }

            float finalCenter = (gauge.SweetMin + gauge.SweetMax) * 0.5f;
            Assert.GreaterOrEqual(gauge.BounceCount, 1);
            Assert.Greater(Mathf.Abs(finalCenter - initialCenter), 0.01f);
            RitualGaugeEvaluation eval = gauge.Evaluate(finalCenter);
            Assert.AreEqual(RitualHitZone.Bullseye, eval.Zone);
        }

        [Test]
        public void CombatRebalance_UnbuffedMeleeWeakVsStrengthPotionEmpowered()
        {
            GameObject enemyAGo = new GameObject("TestBeetleUnbuffed");
            GameObject enemyBGo = new GameObject("TestBeetleEmpowered");
            GameObject playerGo = new GameObject("TestPlayerStrength");
            try
            {
                EnemyCreatureAI beetleA = enemyAGo.AddComponent<EnemyCreatureAI>();
                beetleA.Species = CreatureSpecies.MireBeetle;
                beetleA.MaxHealth = 125.0f;
                typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(beetleA, null);

                EnemyCreatureAI beetleB = enemyBGo.AddComponent<EnemyCreatureAI>();
                beetleB.Species = CreatureSpecies.MireBeetle;
                beetleB.MaxHealth = 125.0f;
                typeof(EnemyCreatureAI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(beetleB, null);

                PlayerStatusController status = playerGo.AddComponent<PlayerStatusController>();
                status.MaxHealth = 100.0f;
                typeof(PlayerStatusController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(status, null);

                beetleA.TakeMeleeDamage(6.5f, Vector3.forward, false, 0.0f);
                float unbuffedDamage = 125.0f - beetleA.CurrentHealth;

                BrewedPotionResult strengthTonic = new BrewedPotionResult
                {
                    DisplayName = "Titan Strength Tonic",
                    Effects = new List<PotionEffectEntry>
                    {
                        new PotionEffectEntry
                        {
                            EffectId = "TitanStrength",
                            DisplayName = "Titan Strength",
                            Potency = 20.0f,
                            DurationSeconds = 20.0f
                        }
                    }
                };
                status.ApplyPotionToPlayer(strengthTonic);

                Assert.Greater(status.AttackDamageMultiplier, 2.5f);
                Assert.Greater(status.ArmorPenetration, 0.30f);

                beetleB.TakeMeleeDamage(6.5f * status.AttackDamageMultiplier, Vector3.forward, false, status.ArmorPenetration);
                float empoweredDamage = 125.0f - beetleB.CurrentHealth;

                Assert.GreaterOrEqual(empoweredDamage, unbuffedDamage * 4.0f);
            }
            finally
            {
                Object.DestroyImmediate(enemyAGo);
                Object.DestroyImmediate(enemyBGo);
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void ThrowMechanics_ConstantsAllowExtendedRange()
        {
            Assert.GreaterOrEqual(PlayerAlchemistController.MaxThrowRange, 20.0f);
            Assert.Greater(PlayerAlchemistController.MinThrowRange, 0.0f);
            Assert.Less(PlayerAlchemistController.MinThrowRange, PlayerAlchemistController.MaxThrowRange);
        }

        [Test]
        public void GameShellUi_CreditsOverlay_DisplaysAllThreeCreatorsAndNims()
        {
            System.Type shellType = System.Type.GetType("AlchemyForest.UI.GameShellUi, AlchemyForest.UI");
            System.Type tmpType = System.Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro");
            Assert.IsNotNull(shellType);
            Assert.IsNotNull(tmpType);

            GameObject go = new GameObject("TestCreditsShellUi");
            try
            {
                Component shell = go.AddComponent(shellType);
                shellType.GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(shell, null);

                Transform titleCreditsBtn = go.transform.Find("AlchemyCanvas/TitleOverlay/TitleCreditsBtn");
                Transform pauseCreditsBtn = go.transform.Find("AlchemyCanvas/PauseScrim/PauseCard/InnerParchment/PauseCreditsBtn");
                Transform creditsScrim = go.transform.Find("AlchemyCanvas/CreditsScrim");

                Assert.IsNotNull(titleCreditsBtn);
                Assert.IsNotNull(pauseCreditsBtn);
                Assert.IsNotNull(creditsScrim);
                Assert.IsFalse(creditsScrim.gameObject.activeSelf);

                shellType.GetMethod("ShowCreditsPreview", BindingFlags.Instance | BindingFlags.Public)?.Invoke(shell, new object[] { true });
                Assert.IsTrue(creditsScrim.gameObject.activeSelf);

                PropertyInfo textProp = tmpType.GetProperty("text");
                Assert.IsNotNull(textProp);
                Component[] tmps = creditsScrim.GetComponentsInChildren(tmpType, true);
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < tmps.Length; i++)
                {
                    string t = textProp.GetValue(tmps[i]) as string;
                    if (!string.IsNullOrEmpty(t))
                    {
                        sb.Append(t).Append('\n');
                    }
                }
                string allText = sb.ToString();

                Assert.IsTrue(allText.Contains("Zuhdi Arif Azizi"));
                Assert.IsTrue(allText.Contains("245150207111095"));
                Assert.IsTrue(allText.Contains("Jason Manuel"));
                Assert.IsTrue(allText.Contains("245150201111050"));
                Assert.IsTrue(allText.IndexOf("Joshua Nathanael Purba", System.StringComparison.OrdinalIgnoreCase) >= 0);
                Assert.IsTrue(allText.Contains("245150201111001"));

                shellType.GetMethod("ShowCreditsPreview", BindingFlags.Instance | BindingFlags.Public)?.Invoke(shell, new object[] { false });
                Assert.IsFalse(creditsScrim.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
