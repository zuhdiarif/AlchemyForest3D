using System;
using System.Collections.Generic;
using System.Text;

namespace AlchemyForest.Core
{
    public sealed class StarterRecipeEntry
    {
        public string Title;
        public string BaseFluidId;
        public string IngredientA;
        public string IngredientB;
        public string IngredientC;
        public HeatLevel TargetHeat;
        public StirMode TargetStir;
        public string PrepNote;
        public string PlainOutcome;
        public string CombatTip;
    }

    public sealed class ComboHintEntry
    {
        public string PartnerId;
        public string PartnerName;
        public string ResultName;
        public string OutcomeSummary;
        public HeatLevel TargetHeat;
        public StirMode TargetStir;
        public string BaseFluidId;
    }

    public sealed class IngredientGuideEntry
    {
        public string Id;
        public string DisplayName;
        public string Category;
        public EssenceType PrimaryEssence;
        public string RoleBadge;
        public string HabitatLocation;
        public string ShortHabitatTag;
        public string PotionUses;
        public string StationTip;
        public bool IsMutatedIcon;
        public ComboHintEntry[] Combos;
    }

    public sealed class BestiaryEntry
    {
        public string Key;
        public string Name;
        public string StatsSummary;
        public string HabitatLocation;
        public string DropsSummary;
        public string BehaviorAndWeakness;
        public EssenceType AccentEssence;
    }

    public enum ReactionTagTone
    {
        Neutral = 0,
        Synergy = 1,
        Explosive = 2,
        Poison = 3,
        Frost = 4,
        Morph = 5,
        Heal = 6
    }

    public readonly struct ReactionPrediction
    {
        public readonly string BadgeText;
        public readonly ReactionTagTone Tone;

        public ReactionPrediction(string badgeText, ReactionTagTone tone)
        {
            BadgeText = badgeText;
            Tone = tone;
        }
    }

    public static class AlchemyGuideFormatter
    {
        private static readonly StarterRecipeEntry[] StarterRecipes =
        {
            new StarterRecipeEntry
            {
                Title = "Forest Healing Tonic",
                BaseFluidId = "PureWater",
                IngredientA = "Dewberry",
                IngredientB = string.Empty,
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Simmer,
                TargetStir = StirMode.Stabilize,
                PrepNote = "Heal [F]",
                PlainOutcome = "Drinkable tonic: steadily restores HP & calms burns.",
                CombatTip = "Keep in slot [1] and press [F] after taking monster hits."
            },
            new StarterRecipeEntry
            {
                Title = "Sunfire Antidote Tonic",
                BaseFluidId = "PureWater",
                IngredientA = "Sunbloom",
                IngredientB = "Dewberry",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Simmer,
                TargetStir = StirMode.Stabilize,
                PrepNote = "Dual Heal",
                PlainOutcome = "Sunny Harmony: restores high HP & guards against Mire poison.",
                CombatTip = "Must-have before venturing into the Slime Mire!"
            },
            new StarterRecipeEntry
            {
                Title = "Molten Aegis Draught",
                BaseFluidId = "PureWater",
                IngredientA = "Emberleaf",
                IngredientB = "IronOre",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Boil,
                TargetStir = StirMode.Stabilize,
                PrepNote = "Shield Buff",
                PlainOutcome = "Shield buff: coats body in fiery armor that cuts damage.",
                CombatTip = "Drink [F] before charging Stone Golems or Slime Packs."
            },
            new StarterRecipeEntry
            {
                Title = "Thermal Shatter Flask",
                BaseFluidId = "PureWater",
                IngredientA = "Emberleaf",
                IngredientB = "Mooncap",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Overheat,
                TargetStir = StirMode.Agitate,
                PrepNote = "Boss Breaker",
                PlainOutcome = "Explosive shock: cracks heavy Stone Golem armor!",
                CombatTip = "Throw [Hold RMB / R] right when Golem enters windup!"
            },
            new StarterRecipeEntry
            {
                Title = "Frostbite Trap Vial",
                BaseFluidId = "PureWater",
                IngredientA = "Frostmint",
                IngredientB = "Mooncap",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Boil,
                TargetStir = StirMode.None,
                PrepNote = "Freeze AoE",
                PlainOutcome = "Freezing mist: locks Shadow Wolves & Slimes in ice.",
                CombatTip = "Freeze fast packs then cleave with Pedang Tongkat combos."
            },
            new StarterRecipeEntry
            {
                Title = "Acid Armor Melt Cloud",
                BaseFluidId = "ForestOil",
                IngredientA = "Venommoss",
                IngredientB = "VenomGland",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Overheat,
                TargetStir = StirMode.Agitate,
                PrepNote = "Poison DoT",
                PlainOutcome = "Lingering toxic cloud: melts Beetle & Golem armor over time.",
                CombatTip = "Toss at choke points inside Crystal Mine or Mire."
            },
            new StarterRecipeEntry
            {
                Title = "Quicksilver Dash Brew",
                BaseFluidId = "PureWater",
                IngredientA = "Dewberry",
                IngredientB = "RoughDiamond",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Simmer,
                TargetStir = StirMode.Stabilize,
                PrepNote = "Calcine Diamond",
                PlainOutcome = "Drinkable boost: faster sprint, smoother dodge + heal.",
                CombatTip = "Great for kiting wolves and gathering distant herbs."
            },
            new StarterRecipeEntry
            {
                Title = "Titan Strength Elixir",
                BaseFluidId = "WolfBlood",
                IngredientA = "IronOre",
                IngredientB = "RoughDiamond",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Boil,
                TargetStir = StirMode.Stabilize,
                PrepNote = "Calcine Diamond",
                PlainOutcome = "Power surge: boosts melee & potion impact dramatically.",
                CombatTip = "Allows mining T2 crystal veins even with a T1 pickaxe!"
            },
            new StarterRecipeEntry
            {
                Title = "Cinder Quarry Bomb",
                BaseFluidId = "PureSpirit",
                IngredientA = "Cinderroot",
                IngredientB = "Sulfur",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Overheat,
                TargetStir = StirMode.Agitate,
                PrepNote = "Cluster Bomb",
                PlainOutcome = "Triple fire blast: shatters crystal veins & burns Mire Beetles!",
                CombatTip = "Deals huge bonus damage to armored Mire Beetles."
            },
            new StarterRecipeEntry
            {
                Title = "Frog Polymorph Vial",
                BaseFluidId = "WolfBlood",
                IngredientA = "Nightshade",
                IngredientB = "RoughDiamond",
                IngredientC = string.Empty,
                TargetHeat = HeatLevel.Boil,
                TargetStir = StirMode.Agitate,
                PrepNote = "Chaos Morph",
                PlainOutcome = "Chaotic splash: transforms monsters into helpless frogs!",
                CombatTip = "Neutralizes tough Wolves & Golems instantly!"
            }
        };

        private static readonly IngredientGuideEntry[] IngredientGuides =
        {
            new IngredientGuideEntry
            {
                Id = "Emberleaf",
                DisplayName = "Emberleaf",
                Category = "Herb",
                PrimaryEssence = EssenceType.Ignis,
                RoleBadge = "FIRE • Blast & Shield",
                HabitatLocation = "Sunny Cottage Glade (Surrounding the warm porch & sunlit clearings)",
                ShortHabitatTag = "Sunny Glade",
                PotionUses = "Brew fiery attack bombs, Molten Shield armor, or clash against ice herbs for explosive Shatter.",
                StationTip = "Crush at Mortar -> Higher splash blast  |  Roast at Furnace -> Pure Ignis surge.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Mooncap", PartnerName = "Mooncap", ResultName = "Thermal Shatter Flask", OutcomeSummary = "Breaks Golem Armor!", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "IronOre", PartnerName = "Quarry Iron Ore", ResultName = "Molten Aegis Draught", OutcomeSummary = "Fiery Damage Shield [F]", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "Frostmint", PartnerName = "Creek Frostmint", ResultName = "Flash Vapor Shatter", OutcomeSummary = "Hot-Cold AoE Shockwave", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Sunbloom",
                DisplayName = "Sunbloom Blossom",
                Category = "Herb",
                PrimaryEssence = EssenceType.Vitalis,
                RoleBadge = "SUN • Dual Heal & Warmth",
                HabitatLocation = "Sunny Cottage Glade (Warm sunny patches near front yard & West road)",
                ShortHabitatTag = "Sunny Glade",
                PotionUses = "Radiant healing elixir that stacks cleanly with Dewberry without explosive backfire.",
                StationTip = "Wash at Ablution Basin -> Max healing purity  |  Simmer in Cauldron for safe drinks.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Dewberry", PartnerName = "Dewberry", ResultName = "Sunfire Antidote", OutcomeSummary = "Strongest Safe HP Heal", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "Emberleaf", PartnerName = "Emberleaf", ResultName = "Solar Vitality Coat", OutcomeSummary = "Warmth + Steady Regen", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Dewberry",
                DisplayName = "Dewberry",
                Category = "Herb",
                PrimaryEssence = EssenceType.Vitalis,
                RoleBadge = "HEAL • Clean HP Regen",
                HabitatLocation = "Misty Creek Banks (South-East of Cottage beside mossy water stones)",
                ShortHabitatTag = "Misty Creek",
                PotionUses = "Core ingredient for Healing Tonics, Speed Elixirs, and cleansing muddy impurities.",
                StationTip = "Simmer + Stabilize keeps potions drinkable [F] instead of splash.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Sunbloom", PartnerName = "Sunbloom Blossom", ResultName = "Sunfire Antidote", OutcomeSummary = "Super Clean HP Recovery", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "RoughDiamond", PartnerName = "Rough Diamond", ResultName = "Quicksilver Dash", OutcomeSummary = "Fast Sprint + Dodge + Heal", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Frostmint",
                DisplayName = "Creek Frostmint",
                Category = "Herb",
                PrimaryEssence = EssenceType.Cryo,
                RoleBadge = "ICE • Freeze & Slow",
                HabitatLocation = "Misty Creek Banks (Cool blue stones along SE Clear Spring Pool)",
                ShortHabitatTag = "Misty Creek",
                PotionUses = "Freezes chasing Shadow Wolves in place or reacts violently with Fire herbs for Thermal Shatter.",
                StationTip = "Macerate with Pure Water -> Unlocks even colder Cryo potency.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Mooncap", PartnerName = "Mooncap", ResultName = "Frostbite Trap Vial", OutcomeSummary = "Chills & Freezes Enemies", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.None, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "Cinderroot", PartnerName = "Mine Cinderroot", ResultName = "Thermal Cavern Bomb", OutcomeSummary = "Cracks Armored Monsters", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Venommoss",
                DisplayName = "Mire Venommoss",
                Category = "Herb",
                PrimaryEssence = EssenceType.Venom,
                RoleBadge = "POISON • Acid Cloud",
                HabitatLocation = "Slime Mire (SE Hollow ringed by giant purple spore mushrooms)",
                ShortHabitatTag = "Slime Mire",
                PotionUses = "Creates lingering toxic gas clouds that corrode armor on Stone Golems & Mire Beetles.",
                StationTip = "Mix with Forest Oil for sticky area traps or Venom Gland for Boss Poison.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "VenomGland", PartnerName = "Beetle Venom Gland", ResultName = "Acid Armor Melt Cloud", OutcomeSummary = "Melts Armor + Poison DoT", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "ForestOil" },
                    new ComboHintEntry { PartnerId = "Emberleaf", PartnerName = "Emberleaf", ResultName = "Searing Fume Flask", OutcomeSummary = "Fire Blast + Acid Cloud", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Mooncap",
                DisplayName = "Mooncap Mushroom",
                Category = "Herb",
                PrimaryEssence = EssenceType.Aether,
                RoleBadge = "LUNAR • Ice / Anti-Phase",
                HabitatLocation = "Shadow Pine Den (NW deep pine shade; mutates bright violet at Night!)",
                ShortHabitatTag = "Shadow Den",
                PotionUses = "High opposite-phase energy: triggers Anti-Phase explosions with Fire or icy Flux magic.",
                StationTip = "Rest at Cottage Bed until Dawn/Night to trigger glowing Mutated Mooncaps!",
                IsMutatedIcon = false,
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Emberleaf", PartnerName = "Emberleaf", ResultName = "Thermal Shatter Flask", OutcomeSummary = "Explosion that Cracks Armor", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "Frostmint", PartnerName = "Creek Frostmint", ResultName = "Frostbite Mist", OutcomeSummary = "Freezing + Aether Speed", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.None, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Nightshade",
                DisplayName = "Den Nightshade",
                Category = "Herb",
                PrimaryEssence = EssenceType.Flux,
                RoleBadge = "CHAOS • Frog Morph & Curse",
                HabitatLocation = "Shadow Pine Den (NW Wolf territory boulders under twilight glow)",
                ShortHabitatTag = "Shadow Den",
                PotionUses = "Brews chaotic Polymorph Frog vials and toxic dark blade coatings.",
                StationTip = "Lock shape at Crystallizer -> Convert into ToolCoat to poison on melee hits!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "RoughDiamond", PartnerName = "Rough Diamond", ResultName = "Frog Polymorph Vial", OutcomeSummary = "Turns Enemies Into Frogs!", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Agitate, BaseFluidId = "WolfBlood" },
                    new ComboHintEntry { PartnerId = "SporeGel", PartnerName = "Spore Slime Gel", ResultName = "Chaotic Spore Curser", OutcomeSummary = "Flux Burst + Armor Melt", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Cinderroot",
                DisplayName = "Mine Cinderroot",
                Category = "Herb",
                PrimaryEssence = EssenceType.Ignis,
                RoleBadge = "MAGMA • Cluster Blast",
                HabitatLocation = "Crystal Mine Cavern (Grows inside warm lantern-lit rocky walls NE)",
                ShortHabitatTag = "Crystal Mine",
                PotionUses = "Volatile cave root made for triple Cluster Bombs and burning Beetle shells.",
                StationTip = "Calcine in Crucible Furnace -> Massive Fire bomb potency boost.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Sulfur", PartnerName = "Brimstone Sulfur", ResultName = "Cinder Quarry Bomb", OutcomeSummary = "3-Way Ore & Beetle Bomb", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureSpirit" },
                    new ComboHintEntry { PartnerId = "IronOre", PartnerName = "Quarry Iron Ore", ResultName = "Magma Plating Flask", OutcomeSummary = "Strong Molten Defense", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "IronOre",
                DisplayName = "Quarry Iron Ore",
                Category = "Ore",
                PrimaryEssence = EssenceType.Terra,
                RoleBadge = "ARMOR • Shield & Strength",
                HabitatLocation = "Crystal Mine Cavern (Pickaxe Tier 1 Vein near cave entrance NE)",
                ShortHabitatTag = "Crystal Mine",
                PotionUses = "Builds Stone Skin defense, Molten Aegis shields, and Titan Strength.",
                StationTip = "Wash first if muddy -> Calcine in Furnace to awaken hidden Fire metal.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Emberleaf", PartnerName = "Emberleaf", ResultName = "Molten Aegis Draught", OutcomeSummary = "Fire Damage Shield", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "RoughDiamond", PartnerName = "Rough Diamond", ResultName = "Titan Strength Elixir", OutcomeSummary = "Massive Melee Power Boost", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Stabilize, BaseFluidId = "WolfBlood" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Sulfur",
                DisplayName = "Brimstone Sulfur",
                Category = "Ore",
                PrimaryEssence = EssenceType.Ignis,
                RoleBadge = "BOMB • Cluster Explosive",
                HabitatLocation = "Crystal Mine Cavern (Mid-tunnel vein; needs Tier 2 Pickaxe or Titan Buff)",
                ShortHabitatTag = "Crystal Mine",
                PotionUses = "Unlocks Cluster Bomb throws that shatter T2 ores & obliterate Mire Beetles.",
                StationTip = "Always combine on Boil or Overheat with Agitate for maximum blast radius.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Cinderroot", PartnerName = "Mine Cinderroot", ResultName = "Cinder Quarry Bomb", OutcomeSummary = "Triple Explosive Blast", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureSpirit" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "MoonQuartz",
                DisplayName = "Moon Quartz",
                Category = "Ore",
                PrimaryEssence = EssenceType.Cryo,
                RoleBadge = "CRYSTAL • Freeze & Clarity",
                HabitatLocation = "Crystal Mine Cavern (Deep chamber vein & Stone Golem drop)",
                ShortHabitatTag = "Crystal Mine",
                PotionUses = "Crystal-clear Ice + Aether potency for high-value Merchant contracts.",
                StationTip = "High natural Purity -> Boosts potion selling price cleanly!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Emberleaf", PartnerName = "Emberleaf", ResultName = "Crystal Shatter Flask", OutcomeSummary = "Heavy Golem Armor Break", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "RoughDiamond",
                DisplayName = "Rough Diamond",
                Category = "Ore",
                PrimaryEssence = EssenceType.Aether,
                RoleBadge = "PRISM • x1.45 Harmony Key",
                HabitatLocation = "Crystal Mine Cavern (Deepest vault vein NE; T2 Pickaxe or Titan Strength)",
                ShortHabitatTag = "Crystal Mine",
                PotionUses = "Secret alchemical keystone! Fuels Quicksilver Speed, Titan Strength & Frog Morph.",
                StationTip = "ROAST AT CRUCIBLE FURNACE -> Transforms into Harmonic Prism (forces x1.45 Synergy)!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Dewberry", PartnerName = "Dewberry", ResultName = "Quicksilver Dash", OutcomeSummary = "Turbo Move + Dodge", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" },
                    new ComboHintEntry { PartnerId = "Nightshade", PartnerName = "Den Nightshade", ResultName = "Frog Polymorph Vial", OutcomeSummary = "Turns Enemies to Frogs", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Agitate, BaseFluidId = "WolfBlood" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "SporeGel",
                DisplayName = "Spore Slime Gel",
                Category = "MonsterDrop",
                PrimaryEssence = EssenceType.Venom,
                RoleBadge = "SPORE • Poison & Flux",
                HabitatLocation = "Dropped by Spore Slimes in Slime Mire (SE Hollow)",
                ShortHabitatTag = "Monster Drop",
                PotionUses = "Balances Poison decay with chaotic Flux energy for crowd-control splash flasks.",
                StationTip = "Mix with Venommoss or Nightshade for volatile AoE flasks.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Venommoss", PartnerName = "Mire Venommoss", ResultName = "Toxic Spore Splash", OutcomeSummary = "Poisons Crowd + Slow", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "VenomGland",
                DisplayName = "Mire Beetle Venom Gland",
                Category = "MonsterDrop",
                PrimaryEssence = EssenceType.Venom,
                RoleBadge = "ACID • Blade Coat & Cloud",
                HabitatLocation = "Dropped by Mire Beetles in Slime Mire (SE Hollow)",
                ShortHabitatTag = "Monster Drop",
                PotionUses = "Potent chitin acid! Defaults to ToolCoat ([F] Coat Pedang Tongkat) or melts Boss Armor.",
                StationTip = "Keep Form as ToolCoat -> Melee attacks apply Poison DoT & shred armor!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Venommoss", PartnerName = "Mire Venommoss", ResultName = "Acid Armor Melt Cloud", OutcomeSummary = "Shreds Armored Enemies", TargetHeat = HeatLevel.Overheat, TargetStir = StirMode.Agitate, BaseFluidId = "ForestOil" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "ToadMucus",
                DisplayName = "Enchanted Toad Mucus",
                Category = "MonsterDrop",
                PrimaryEssence = EssenceType.Flux,
                RoleBadge = "AMPHIBIAN • Morph Fuel",
                HabitatLocation = "Dropped by Creek Frog beside Misty Creek SE",
                ShortHabitatTag = "Monster Drop",
                PotionUses = "Strongest natural Polymorph & Feral mutagen catalyst.",
                StationTip = "Pair with Wolf Blood or Nightshade to brew reliable Frog Morphs.",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Nightshade", PartnerName = "Den Nightshade", ResultName = "Amplified Frog Potion", OutcomeSummary = "Instant Chaos Polymorph", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Agitate, BaseFluidId = "WolfBlood" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "WolfBlood",
                DisplayName = "Shadow Wolf Blood",
                Category = "Solvent",
                PrimaryEssence = EssenceType.Feral,
                RoleBadge = "FERAL SOLVENT • Power",
                HabitatLocation = "Dropped by Shadow Wolves in Shadow Pine Den (NW)",
                ShortHabitatTag = "Wolf Den / Drop",
                PotionUses = "Base Fluid! Unlocks Titan Strength & Frog Polymorph instead of plain water.",
                StationTip = "Select as 1. Owned Base Fluid in Cauldron for combat elixirs!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "IronOre", PartnerName = "Quarry Iron Ore", ResultName = "Titan Strength Elixir", OutcomeSummary = "Supercharges Staff Strikes", TargetHeat = HeatLevel.Boil, TargetStir = StirMode.Stabilize, BaseFluidId = "WolfBlood" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "PureWater",
                DisplayName = "Clear Spring Water",
                Category = "Solvent",
                PrimaryEssence = EssenceType.Vitalis,
                RoleBadge = "CLEAN FLUID • Drink Buff",
                HabitatLocation = "Misty Creek Clear Spring Pool (SE of Cottage, unlimited [E] draw)",
                ShortHabitatTag = "Misty Creek",
                PotionUses = "Cleanest Base Fluid for healing tonics, safe self-buffs & washing muddy items at Basin.",
                StationTip = "Always carry 2+ Spring Water when refining at Ablution Basin!",
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Dewberry", PartnerName = "Dewberry", ResultName = "Forest Healing Tonic", OutcomeSummary = "Safe Daily Healing Drink", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "PureWater" }
                }
            },
            new IngredientGuideEntry
            {
                Id = "Moondew",
                DisplayName = "Luminous Moondew",
                Category = "Solvent",
                PrimaryEssence = EssenceType.Aether,
                RoleBadge = "LUNAR SOLVENT • Phase",
                HabitatLocation = "Misty Creek North Bank (SE crystal glow, mutates at Night!) & Merchant Caravan",
                ShortHabitatTag = "Misty Creek / Caravan",
                PotionUses = "Lunar solvent that shifts Phase toward 240 deg harmony for potent Aether & Flux brews.",
                StationTip = "Use at Ablution Basin or Cauldron Base Fluid to align mismatched reagent phases!",
                IsMutatedIcon = true,
                Combos = new[]
                {
                    new ComboHintEntry { PartnerId = "Mooncap", PartnerName = "Mooncap", ResultName = "Lunar Phase Elixir", OutcomeSummary = "Harmonized Aether & Flux Surge", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "Moondew" },
                    new ComboHintEntry { PartnerId = "Dewberry", PartnerName = "Dewberry", ResultName = "Starlight Vitality Tonic", OutcomeSummary = "Aether + Vitalis Clean Tonic", TargetHeat = HeatLevel.Simmer, TargetStir = StirMode.Stabilize, BaseFluidId = "Moondew" }
                }
            }
        };

        private static readonly BestiaryEntry[] BestiaryEntries =
        {
            new BestiaryEntry
            {
                Key = "slime",
                Name = "Spore Slime",
                StatsSummary = "40 HP • Light Body (1.0x Armor)",
                HabitatLocation = "Habitat: Slime Mire (SE Hollow among giant glowing purple mushrooms)",
                DropsSummary = "Drops: Spore Slime Gel (Venom & Chaos Splash Fuel)",
                BehaviorAndWeakness = "Telegraphed hop-slam with red danger ring. Weak to Pedang Tongkat combos, Fire Blasts (Emberleaf), or Frog Morph!",
                AccentEssence = EssenceType.Venom
            },
            new BestiaryEntry
            {
                Key = "beetle",
                Name = "Mire Beetle",
                StatsSummary = "48 HP • Chitin Armor (1.45x)",
                HabitatLocation = "Habitat: Slime Mire (SE Toxic Bog guarding Venommoss patches)",
                DropsSummary = "Drops: Mire Beetle Venom Gland (Blade Poison Coating & Acid Cloud!)",
                BehaviorAndWeakness = "Fast lunging acid bite! Weak to Fire (Emberleaf / Cinderroot deals x1.45 Crit Burn & breaks shell armor!).",
                AccentEssence = EssenceType.Venom
            },
            new BestiaryEntry
            {
                Key = "wolf",
                Name = "Shadow Wolf",
                StatsSummary = "58 HP • Swift Predator (1.0x Armor)",
                HabitatLocation = "Habitat: Shadow Pine Den (NW Twilight Grove around jagged rock lair)",
                DropsSummary = "Drops: Shadow Wolf Blood (Essential Base Fluid for Titan Strength & Frog Vials!)",
                BehaviorAndWeakness = "Fast dash lunge! Dodge with [Ctrl/C] Dash i-frames, then lock down with Frostmint Freeze or Frog Polymorph.",
                AccentEssence = EssenceType.Feral
            },
            new BestiaryEntry
            {
                Key = "golem",
                Name = "Stone Golem",
                StatsSummary = "85 HP • Heavy Rock Armor (2.5x!)",
                HabitatLocation = "Habitat: Crystal Mine Cavern (Deep NE Crystal Chamber guarding Diamond Veins)",
                DropsSummary = "Drops: Moon Quartz (Crystal Essence) + Unlocks Ch.3 Quarry Mastery!",
                BehaviorAndWeakness = "Shrugs off normal sword hits! Shatter its armor with Thermal Shatter (Emberleaf + Mooncap) or Acid Melt (Venommoss).",
                AccentEssence = EssenceType.Terra
            },
            new BestiaryEntry
            {
                Key = "frog",
                Name = "Creek Frog",
                StatsSummary = "25 HP • Gentle Amphibian",
                HabitatLocation = "Habitat: Misty Creek Pond (SE Clear Spring shore)",
                DropsSummary = "Drops: Enchanted Toad Mucus (Chaos & Feral Mutagen Catalyst)",
                BehaviorAndWeakness = "Friendly hopping creek dweller. Defeat quickly when seeking Toad Mucus for Polymorph Frog experiments.",
                AccentEssence = EssenceType.Vitalis
            }
        };

        public static IReadOnlyList<StarterRecipeEntry> GetStarterRecipes() => StarterRecipes;
        public static IReadOnlyList<IngredientGuideEntry> GetAllIngredientGuides() => IngredientGuides;
        public static IReadOnlyList<BestiaryEntry> GetAllBestiaryEntries() => BestiaryEntries;

        public static IngredientGuideEntry FindIngredientGuide(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < IngredientGuides.Length; i++)
            {
                if (string.Equals(IngredientGuides[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return IngredientGuides[i];
                }
            }
            return null;
        }

        public static string GetShortHabitatTag(string id)
        {
            IngredientGuideEntry guide = FindIngredientGuide(id);
            if (guide != null) return guide.ShortHabitatTag;
            string low = (id ?? string.Empty).ToLowerInvariant();
            if (low.Contains("muddy")) return "Misty Creek";
            if (low.Contains("oil") || low.Contains("spirit") || low.Contains("dew")) return "Caravan / Craft";
            return "Alchemy Forest";
        }

        public static string GetPlainRoleLabel(SubstanceProfile sub)
        {
            if (sub == null) return "Inert";
            IngredientGuideEntry g = FindIngredientGuide(sub.Id);
            if (g != null && (sub.ProcessHistory == null || sub.ProcessHistory.Count == 0))
            {
                return g.RoleBadge;
            }
            List<EssenceChannelValue> ch = sub.ActiveSpectrum != null ? sub.ActiveSpectrum.GetSortedChannels() : null;
            if (ch == null || ch.Count == 0) return "NEUTRAL • Filler";
            switch (ch[0].Essence)
            {
                case EssenceType.Ignis: return "FIRE • Blast & Shield";
                case EssenceType.Cryo: return "ICE • Freeze & Slow";
                case EssenceType.Terra: return "EARTH • Armor & Strength";
                case EssenceType.Vitalis: return "HEAL • HP Recovery";
                case EssenceType.Aether: return "SPEED • Dash & Harmony";
                case EssenceType.Venom: return "POISON • Acid & Cloud";
                case EssenceType.Feral: return "FERAL • Melee Surge";
                case EssenceType.Flux: return "CHAOS • Morph & Curse";
                default: return "ARCANE • Reagent";
            }
        }

        public static ReactionPrediction PredictNextAddition(
            HarmonicBrewResolver resolver,
            SubstanceProfile baseFluid,
            IReadOnlyList<SubstanceProfile> currentPot,
            SubstanceProfile candidate,
            HeatLevel heat,
            StirMode stir,
            IReadOnlyList<CompoundRuleDefinition> extraRules = null
        )
        {
            if (resolver == null || candidate == null)
            {
                return new ReactionPrediction("RAW", ReactionTagTone.Neutral);
            }
            if (currentPot == null || currentPot.Count == 0)
            {
                List<EssenceChannelValue> ch = candidate.ActiveSpectrum != null ? candidate.ActiveSpectrum.GetSortedChannels() : null;
                EssenceType dom = ch != null && ch.Count > 0 ? ch[0].Essence : EssenceType.Vitalis;
                switch (dom)
                {
                    case EssenceType.Ignis: return new ReactionPrediction("FIRE", ReactionTagTone.Explosive);
                    case EssenceType.Cryo: return new ReactionPrediction("ICE", ReactionTagTone.Frost);
                    case EssenceType.Vitalis: return new ReactionPrediction("HEAL", ReactionTagTone.Heal);
                    case EssenceType.Venom: return new ReactionPrediction("POISON", ReactionTagTone.Poison);
                    case EssenceType.Flux: return new ReactionPrediction("CHAOS", ReactionTagTone.Morph);
                    default: return new ReactionPrediction("BASE", ReactionTagTone.Synergy);
                }
            }

            CauldronSession sim = new CauldronSession
            {
                BaseLiquid = baseFluid != null ? baseFluid.Clone() : null,
                Heat = heat,
                Stir = stir
            };
            for (int i = 0; i < currentPot.Count; i++)
            {
                if (currentPot[i] != null) sim.Reagents.Add(currentPot[i].Clone());
            }
            sim.Reagents.Add(candidate.Clone());

            BrewedPotionResult res = resolver.Resolve(sim, extraRules);
            if (res.Effects != null)
            {
                for (int i = 0; i < res.Effects.Count; i++)
                {
                    string eid = res.Effects[i].EffectId;
                    if (eid == "ThermalShatter") return new ReactionPrediction("+ -> BOOM! Shatter", ReactionTagTone.Explosive);
                    if (eid == "PolymorphFrog") return new ReactionPrediction("+ -> FROG Morph!", ReactionTagTone.Morph);
                    if (eid == "MoltenArmor") return new ReactionPrediction("+ -> FIRE Shield!", ReactionTagTone.Synergy);
                    if (eid == "TitanStrength") return new ReactionPrediction("+ -> TITAN Power!", ReactionTagTone.Synergy);
                    if (eid == "Swiftness") return new ReactionPrediction("+ -> SWIFT Boost!", ReactionTagTone.Synergy);
                    if (eid == "AntiGravity") return new ReactionPrediction("+ -> FLOAT Curse!", ReactionTagTone.Morph);
                    if (eid == "LifeDrain") return new ReactionPrediction("+ -> WITHER Drain", ReactionTagTone.Explosive);
                }
                for (int i = 0; i < res.Effects.Count; i++)
                {
                    string eid = res.Effects[i].EffectId;
                    if (eid == "ToxicCloud") return new ReactionPrediction("+ -> ACID Melt!", ReactionTagTone.Poison);
                    if (eid == "PyroBlast") return new ReactionPrediction("+ -> FIRE Blast", ReactionTagTone.Explosive);
                    if (eid == "CryoFreeze") return new ReactionPrediction("+ -> ICE Freeze", ReactionTagTone.Frost);
                    if (eid == "Regeneration") return new ReactionPrediction("+ -> HEAL Tonic", ReactionTagTone.Heal);
                }
            }

            return res.DominantPhaseRelation == PhaseRelation.InPhase
                ? new ReactionPrediction("+ -> SYNERGY +45%", ReactionTagTone.Synergy)
                : new ReactionPrediction("+ -> HYBRID", ReactionTagTone.Neutral);
        }

        public static string DescribeEffectPlain(PotionEffectEntry effect)
        {
            if (effect == null) return string.Empty;

            string tag = effect.IsBackfire ? " (Unstable)" : string.Empty;
            switch (effect.EffectId)
            {
                case "Regeneration": return "Restores Player HP over time" + tag;
                case "MoltenArmor": return "Shields you with fiery armor" + tag;
                case "ThermalShatter": return "Blasts frost-fire shock & breaks armor" + tag;
                case "AntiGravity": return "Lifts targets & cuts gravity" + tag;
                case "LifeDrain": return "Saps vitality on contact" + tag;
                case "Swiftness": return "Boosts move & sprint speed" + tag;
                case "TitanStrength": return "Supercharges strike & throw power" + tag;
                case "PolymorphFrog": return "Turns enemies into tiny frogs!" + tag;
                case "StoneSkin": return "Hardens defense against hits" + tag;
                case "FeralSurge": return "Fierce leap & primal damage" + tag;
                case "MutagenSplash": return "Unpredictable arcane surge" + tag;
                case "CryoFreeze": return "Chills & slows enemies in frost" + tag;
                case "PyroBlast": return "Explodes in searing fire burst" + tag;
                case "ToxicCloud": return "Leaves lingering poison damage" + tag;
                default: return effect.DisplayName + tag;
            }
        }

        public static string DescribeDeliveryUsage(DeliveryForm form)
        {
            switch (form)
            {
                case DeliveryForm.Drink: return "Use: Drinkable ([F] Self-Buff)";
                case DeliveryForm.ThrowSplash: return "Use: Splash Flask ([Hold RMB / R] Throw)";
                case DeliveryForm.GasCloud: return "Use: Poison Cloud ([Hold RMB / R] Throw)";
                case DeliveryForm.StickyPool: return "Use: Trap Pool ([Hold RMB / R] Throw)";
                case DeliveryForm.ClusterBomb: return "Use: Cluster Bomb ([Hold RMB / R] 3x Blast)";
                case DeliveryForm.ToolCoat: return "Use: Blade Coat ([F] Coat Pedang Tongkat)";
                default: return form.ToString();
            }
        }

        public static string DescribePhaseHarmonyPlain(PhaseRelation relation)
        {
            switch (relation)
            {
                case PhaseRelation.InPhase: return "Harmony: SYNERGY (+45% Power & Clean Shield/Buffs)";
                case PhaseRelation.QuarterPhase: return "Harmony: HYBRID (Dual Effects Run Together)";
                case PhaseRelation.AntiPhase: return "Harmony: CLASH PARADOX (Explosive Shatter & Curses!)";
                default: return relation.ToString();
            }
        }

        public static string DescribePotionPlainSummary(BrewedPotionResult result)
        {
            if (result == null) return "Pick 1 Fluid + 1-6 Herbs/Ores to preview outcome.";
            return DescribeDeliveryUsage(result.DeliveryForm) + "\n" + DescribeEffectsAndHarmony(result);
        }

        public static string DescribeEffectsAndHarmony(BrewedPotionResult result)
        {
            if (result == null) return string.Empty;

            StringBuilder sb = new StringBuilder();
            if (result.Effects != null && result.Effects.Count > 0)
            {
                sb.Append("Effect: ");
                int count = Math.Min(2, result.Effects.Count);
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) sb.Append(" + ");
                    sb.Append(DescribeEffectPlain(result.Effects[i]));
                }
                sb.Append("\n");
            }
            sb.Append(DescribePhaseHarmonyPlain(result.DominantPhaseRelation));
            return sb.ToString();
        }

        public static string GetStationPurposeTagline(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Ablution: return "Washes dirt off -> Raises Purity so potions heal & buff cleanly.";
                case ProcessStationType.Trituration: return "Crushes solid herbs/ores -> Raises Blast/Throw power.";
                case ProcessStationType.Calcination: return "Roasts essence -> Turns Rough Diamond into a Harmony Prism!";
                case ProcessStationType.Maceration: return "Soaks in a solvent -> Unlocks hidden secret powers inside herbs.";
                case ProcessStationType.Distillation: return "Concentrates vapor -> Amplifies potency & purifies noise.";
                case ProcessStationType.Crystallization: return "Locks crystal shape -> Fixes Potion Use (Drink / Throw / Blade Coat).";
                default: return "Refines raw reagents before Cauldron brewing.";
            }
        }
    }
}
