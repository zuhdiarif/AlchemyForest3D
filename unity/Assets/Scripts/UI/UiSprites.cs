using System.Collections.Generic;
using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.UI
{
    public static class UiSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite _fallbackSolid;

        public static Sprite CedarFrame => LoadArt("ui_frame_cedar");
        public static Sprite ParchmentFrame => LoadArt("ui_frame_parchment");
        public static Sprite GlossButton => LoadArt("ui_button_gloss");
        public static Sprite RibbonBanner => LoadArt("ui_ribbon_banner");
        public static Sprite BookSpread => LoadArt("ui_book_spread");
        public static Sprite PortraitRing => LoadArt("ui_portrait_ring");
        public static Sprite WaxSeal => LoadArt("ui_wax_seal");
        public static Sprite PhaseWheel => LoadArt("ui_phase_wheel");
        public static Sprite GlowHalo => LoadArt("ui_glow_halo");
        public static Sprite SparkleStar => LoadArt("ui_sparkle_star");

        public static Sprite WaveInPhase => LoadArt("ui_wave_inphase");
        public static Sprite WaveHybrid => LoadArt("ui_wave_hybrid");
        public static Sprite WaveAntiPhase => LoadArt("ui_wave_antiphase");

        public static Sprite HeartIcon => LoadArt("ui_heart");
        public static Sprite CoinIcon => LoadArt("ui_coin");
        public static Sprite VialIcon => LoadArt("ui_vial");
        public static Sprite PickaxeIcon => LoadArt("ui_pickaxe");
        public static Sprite BookIcon => LoadArt("ui_book");
        public static Sprite BagIcon => LoadArt("ui_bag");
        public static Sprite DropletIcon => LoadArt("ui_droplet");
        public static Sprite PrismIcon => LoadArt("ui_prism");
        public static Sprite FlaskLiquid => LoadArt("ui_flask_liquid");
        public static Sprite FlaskGlass => LoadArt("ui_flask_glass");

        public static Sprite AlchemistPortrait => LoadIcon("icon_alchemist_portrait");
        public static Sprite MerchantPortrait => LoadIcon("icon_merchant");
        public static Sprite CauldronIcon => LoadIcon("icon_cauldron");
        public static Sprite Potion3DIcon => LoadIcon("icon_potion_3d");
        public static Sprite StaffBladeIcon => LoadIcon("icon_staff_blade");

        public static Sprite ProgressFill
        {
            get
            {
                if (_fallbackSolid == null) _fallbackSolid = CreateSolidSprite();
                return _fallbackSolid;
            }
        }

        public static Sprite GetEssenceEmblem(EssenceType essence)
        {
            switch (essence)
            {
                case EssenceType.Ignis: return LoadArt("emblem_ignis");
                case EssenceType.Cryo: return LoadArt("emblem_cryo");
                case EssenceType.Terra: return LoadArt("emblem_terra");
                case EssenceType.Vitalis: return LoadArt("emblem_vitalis");
                case EssenceType.Aether: return LoadArt("emblem_aether");
                case EssenceType.Venom: return LoadArt("emblem_venom");
                case EssenceType.Feral: return LoadArt("emblem_feral");
                case EssenceType.Flux: return LoadArt("emblem_flux");
                default: return LoadArt("emblem_aether");
            }
        }

        public static Sprite GetDeliveryFormIcon(DeliveryForm form)
        {
            switch (form)
            {
                case DeliveryForm.Drink: return LoadArt("ui_form_drink");
                case DeliveryForm.ThrowSplash: return LoadArt("ui_form_splash");
                case DeliveryForm.GasCloud: return LoadArt("ui_form_cloud");
                case DeliveryForm.ClusterBomb: return LoadArt("ui_form_bomb");
                default: return LoadArt("ui_form_splash");
            }
        }

        public static Sprite GetStationIcon(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Trituration: return LoadIcon("icon_station_trituration");
                case ProcessStationType.Ablution: return LoadIcon("icon_station_ablution");
                case ProcessStationType.Calcination: return LoadIcon("icon_station_calcination");
                case ProcessStationType.Maceration: return LoadIcon("icon_station_maceration");
                case ProcessStationType.Distillation: return LoadIcon("icon_station_distillation");
                case ProcessStationType.Crystallization: return LoadIcon("icon_station_crystallization");
                default: return CauldronIcon;
            }
        }

        public static Sprite GetCreatureIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return LoadIcon("icon_creature_slime");
            string key = id.ToLowerInvariant();
            if (key.Contains("wolf")) return LoadIcon("icon_creature_wolf");
            if (key.Contains("golem")) return LoadIcon("icon_creature_golem");
            if (key.Contains("beetle")) return LoadIcon("icon_creature_beetle");
            if (key.Contains("frog")) return LoadIcon("icon_creature_frog");
            if (key.Contains("merchant")) return MerchantPortrait;
            if (key.Contains("alchemist")) return AlchemistPortrait;
            return LoadIcon("icon_creature_slime");
        }

        public static Sprite GetSubstanceIcon(SubstanceProfile sub)
        {
            if (sub == null) return DropletIcon;
            bool isMutated = sub.Tags != null && sub.Tags.Contains("Mutated");
            return GetResourceIconById(sub.Id, sub.DisplayName, isMutated);
        }

        public static Sprite GetResourceIconById(string id, string displayName = "", bool mutated = false)
        {
            string probe = ((id ?? "") + " " + (displayName ?? "")).ToLowerInvariant();
            if (probe.Contains("ember")) return LoadIcon("icon_emberleaf");
            if (probe.Contains("mooncap")) return mutated ? LoadIcon("icon_mooncap_mutated") : LoadIcon("icon_mooncap");
            if (probe.Contains("dewberry")) return LoadIcon("icon_dewberry");
            if (probe.Contains("sunbloom")) return LoadIcon("icon_sunbloom");
            if (probe.Contains("frostmint")) return LoadIcon("icon_frostmint");
            if (probe.Contains("venommoss") || probe.Contains("moss")) return LoadIcon("icon_venommoss");
            if (probe.Contains("nightshade")) return LoadIcon("icon_nightshade");
            if (probe.Contains("cinderroot") || probe.Contains("cinder")) return LoadIcon("icon_cinderroot");
            if (probe.Contains("iron")) return LoadIcon("icon_ore_iron");
            if (probe.Contains("sulfur") || probe.Contains("brimstone")) return LoadIcon("icon_ore_sulfur");
            if (probe.Contains("quartz")) return LoadIcon("icon_ore_quartz");
            if (probe.Contains("diamond")) return LoadIcon("icon_ore_diamond");
            if (probe.Contains("prism")) return PrismIcon;
            if (probe.Contains("spore") || probe.Contains("gel")) return LoadIcon("icon_creature_slime");
            if (probe.Contains("gland") || probe.Contains("beetle") || probe.Contains("chitin")) return LoadIcon("icon_creature_beetle");
            if (probe.Contains("wolf") || probe.Contains("blood")) return LoadIcon("icon_creature_wolf");
            if (probe.Contains("toad") || probe.Contains("mucus") || probe.Contains("frog")) return LoadIcon("icon_creature_frog");
            if (probe.Contains("water") || probe.Contains("dew") || probe.Contains("oil") || probe.Contains("spirit")) return DropletIcon;
            return Potion3DIcon;
        }

        public static Sprite LoadArt(string fileNameNoExt)
        {
            return LoadCached("UI/Art/" + fileNameNoExt);
        }

        public static Sprite LoadIcon(string fileNameNoExt)
        {
            return LoadCached("UI/Icons/" + fileNameNoExt);
        }

        private static Sprite LoadCached(string resourcePath)
        {
            if (Cache.TryGetValue(resourcePath, out Sprite cached) && cached != null)
            {
                return cached;
            }
            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded == null)
            {
                loaded = ProgressFill;
            }
            Cache[resourcePath] = loaded;
            return loaded;
        }

        private static Sprite CreateSolidSprite()
        {
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            Color[] cols = new Color[64];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0.0f, 0.0f, 8.0f, 8.0f), new Vector2(0.5f, 0.5f), 100.0f);
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }
    }
}
