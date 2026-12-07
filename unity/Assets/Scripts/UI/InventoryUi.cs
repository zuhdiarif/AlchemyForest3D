using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Data;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public enum BagCategory
    {
        All = 0,
        Raw = 1,
        Processed = 2,
        Solvents = 3,
        Potions = 4,
        Upgrades = 5
    }

    public sealed class InventoryUi : MonoBehaviour
    {
        private GameStateHub _hub;
        private PlayerAlchemistController _player;

        private GameObject _backdrop;
        private GameObject _panel;
        private Transform _itemListContent;
        private Transform _inspectorRoot;
        private TextMeshProUGUI _summaryHeader;
        private readonly UnityEngine.UI.Button[] _filterBtns = new UnityEngine.UI.Button[6];

        private BagCategory _category = BagCategory.All;
        private bool _selectedIsPotion;
        private int _selectedIndex = -1;
        private int _confirmDiscardPotionIndex = -1;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            _player = FindFirstObjectByType<PlayerAlchemistController>();
            BuildUi();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnToggleInventory += ToggleInventory;
                _hub.OnInventoryChanged += RefreshIfOpen;
                _hub.OnCloseAllPanels += ClosePanel;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnToggleInventory -= ToggleInventory;
                _hub.OnInventoryChanged -= RefreshIfOpen;
                _hub.OnCloseAllPanels -= ClosePanel;
            }
        }

        public void ShowInventoryForPreview()
        {
            if (_hub != null)
            {
                _hub.RequestCloseAllPanels();
                _hub.SetModalOpen("Inventory", true);
            }
            _category = BagCategory.All;
            _selectedIsPotion = false;
            _selectedIndex = _hub != null && _hub.Inventory.Reagents.Count > 0 ? 0 : -1;
            _confirmDiscardPotionIndex = -1;
            if (_backdrop != null) _backdrop.SetActive(true);
            RefreshUi();
        }

        public void ShowInventoryToolsForPreview()
        {
            if (_hub != null)
            {
                _hub.RequestCloseAllPanels();
                _hub.SetModalOpen("Inventory", true);
            }
            _category = BagCategory.Upgrades;
            _confirmDiscardPotionIndex = -1;
            if (_backdrop != null) _backdrop.SetActive(true);
            RefreshUi();
        }

        private void BuildUi()
        {
            Canvas canvas = UiFactory.EnsureMainCanvas(transform);

            _backdrop = UiFactory.CreatePanel(
                "InventoryBackdrop",
                canvas.transform,
                new Color(0.05f, 0.04f, 0.03f, 0.64f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false
            );

            _panel = UiFactory.CreateCedarFramedPanel(
                "InventoryBookPanel",
                _backdrop.transform,
                new Vector2(0.08f, 0.06f),
                new Vector2(0.92f, 0.94f)
            );
            Transform inner = _panel.transform.Find("InnerParchment");

            UnityEngine.UI.Image bagRing = UiFactory.CreateIcon("BagRing", inner, UiSprites.PortraitRing, Color.white, new Vector2(0.02f, 0.86f), new Vector2(0.10f, 0.98f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("BagIco", bagRing.transform, UiSprites.BagIcon, Color.white, Vector2.zero, Vector2.one, new Vector2(8.0f, 8.0f), new Vector2(-8.0f, -8.0f));

            UiFactory.CreateRibbonHeader("BagTitle", inner, "Alchemist Satchel & Equipment", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.11f, 0.89f), new Vector2(0.54f, 0.97f), 28);

            _summaryHeader = UiFactory.CreateTmpText("BagStats", inner, "", 20.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            _summaryHeader.enableAutoSizing = true;
            _summaryHeader.fontSizeMin = 14.5f;
            _summaryHeader.fontSizeMax = 20.0f;
            RectTransform shRt = _summaryHeader.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.55f, 0.89f);
            shRt.anchorMax = new Vector2(0.848f, 0.97f);
            shRt.offsetMin = Vector2.zero;
            shRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button closeBtn = UiFactory.CreateButton("CloseBag", inner, "Close [I]", AlchemyPalette.CoralAlert, Color.white, () => _hub?.RequestCloseAllPanels(), 48.0f, 20.0f);
            RectTransform cbRt = closeBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.855f, 0.895f);
            cbRt.anchorMax = new Vector2(0.978f, 0.968f);
            cbRt.offsetMin = Vector2.zero;
            cbRt.offsetMax = Vector2.zero;

            string[] tabs = { "All Items", "Raw", "Processed", "Solvents", "Potions", "Tools" };
            for (int i = 0; i < tabs.Length; i++)
            {
                BagCategory cat = (BagCategory)i;
                float x0 = 0.02f + i * 0.16f;
                UnityEngine.UI.Button fb = UiFactory.CreateButton(
                    "Filter_" + cat,
                    inner,
                    tabs[i],
                    AlchemyPalette.ParchmentDark,
                    AlchemyPalette.InkDark,
                    () =>
                    {
                        _category = cat;
                        _selectedIndex = -1;
                        _confirmDiscardPotionIndex = -1;
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
                        RefreshUi();
                    },
                    44.0f,
                    20.0f
                );
                RectTransform fRt = fb.GetComponent<RectTransform>();
                fRt.anchorMin = new Vector2(x0, 0.795f);
                fRt.anchorMax = new Vector2(x0 + 0.152f, 0.865f);
                fRt.offsetMin = Vector2.zero;
                fRt.offsetMax = Vector2.zero;
                _filterBtns[i] = fb;
            }

            RectTransform listScroll = UiFactory.CreateScrollColumn("BagListScroll", inner, out _itemListContent);
            listScroll.anchorMin = new Vector2(0.02f, 0.04f);
            listScroll.anchorMax = new Vector2(0.56f, 0.775f);
            listScroll.offsetMin = Vector2.zero;
            listScroll.offsetMax = Vector2.zero;

            GameObject inspector = UiFactory.CreatePanel("BagInspector", inner, AlchemyPalette.ParchmentDark, new Vector2(0.58f, 0.04f), new Vector2(0.98f, 0.775f), Vector2.zero, Vector2.zero, true);
            _inspectorRoot = inspector.transform;

            _backdrop.SetActive(false);
        }

        private void ToggleInventory()
        {
            if (_backdrop != null && _backdrop.activeSelf)
            {
                _hub?.RequestCloseAllPanels();
                return;
            }
            if (_hub != null && (_hub.ShellState != GameShellState.Playing || _hub.IsCutsceneActive || _hub.IsNonClosableShellModalOpen))
            {
                return;
            }
            _confirmDiscardPotionIndex = -1;
            _hub?.RequestCloseAllPanels();
            _hub?.SetModalOpen("Inventory", true);
            if (_backdrop != null) _backdrop.SetActive(true);
            RefreshUi();
        }

        private void ClosePanel()
        {
            _confirmDiscardPotionIndex = -1;
            if (_backdrop != null) _backdrop.SetActive(false);
            _hub?.SetModalOpen("Inventory", false);
        }

        private void RefreshIfOpen()
        {
            if (_backdrop != null && _backdrop.activeSelf) RefreshUi();
        }

        private void RefreshUi()
        {
            if (_hub == null) return;

            for (int i = 0; i < _filterBtns.Length; i++)
            {
                if (_filterBtns[i] == null) continue;
                bool active = (int)_category == i;
                UnityEngine.UI.Image img = _filterBtns[i].GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _filterBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.EmeraldAction : AlchemyPalette.ParchmentDark;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.InkDark;
            }

            int maxBelt = _hub.Inventory.MaxBeltSlots;
            int potCount = _hub.Inventory.BrewedPotions.Count;
            int overflow = Math.Max(0, potCount - maxBelt);
            _summaryHeader.text = overflow > 0
                ? string.Format(
                    "Gold: {0}g  •  Vials: {1}  •  Belt: 1-{2} • Reserve Bag: +{3}",
                    _hub.Inventory.Gold,
                    _hub.Inventory.EmptyVials,
                    maxBelt,
                    overflow
                )
                : string.Format(
                    "Gold: {0}g  •  Vials: {1}  •  Belt: {2}/{3}  •  Pick T{4}",
                    _hub.Inventory.Gold,
                    _hub.Inventory.EmptyVials,
                    potCount,
                    maxBelt,
                    _hub.Inventory.PickaxeTier
                );

            UiFactory.ClearChildren(_itemListContent);
            UiFactory.ClearChildren(_inspectorRoot);

            if (_category == BagCategory.Upgrades)
            {
                PopulateUpgradesList();
                return;
            }

            if (_selectedIsPotion && _selectedIndex >= potCount)
            {
                _selectedIndex = potCount > 0 ? potCount - 1 : -1;
                _confirmDiscardPotionIndex = -1;
            }
            else if (!_selectedIsPotion && _selectedIndex >= _hub.Inventory.Reagents.Count)
            {
                _selectedIndex = -1;
            }

            bool showReagents = _category != BagCategory.Potions;
            bool showPotions = _category == BagCategory.All || _category == BagCategory.Potions;

            if (showReagents)
            {
                List<ReagentStackGroup> stacks = _hub.Inventory.BuildStackedGroups();
                for (int g = 0; g < stacks.Count; g++)
                {
                    ReagentStackGroup grp = stacks[g];
                    SubstanceProfile sub = grp.Representative;
                    bool isProc = sub.ProcessHistory != null && sub.ProcessHistory.Count > 0;
                    bool isSol = sub.Tags != null && sub.Tags.Contains("Solvent");

                    if (_category == BagCategory.Raw && (isProc || isSol)) continue;
                    if (_category == BagCategory.Processed && !isProc) continue;
                    if (_category == BagCategory.Solvents && !isSol) continue;

                    if (_selectedIndex < 0)
                    {
                        _selectedIsPotion = false;
                        _selectedIndex = grp.FirstIndex;
                    }

                    bool isSel = !_selectedIsPotion && grp.Indices.Contains(_selectedIndex);
                    int idx = grp.FirstIndex;
                    string role = AlchemyGuideFormatter.GetPlainRoleLabel(sub);
                    string habitat = AlchemyGuideFormatter.GetShortHabitatTag(sub.Id);
                    string statusTag = isProc ? "[REFINED]" : (isSol ? "[SOLVENT]" : "[RAW]");
                    string procChain = isProc ? string.Join(" > ", sub.ProcessHistory) : ("Habitat: " + habitat);
                    string countPrefix = grp.Count > 1 ? string.Format("x{0} ", grp.Count) : string.Empty;

                    UnityEngine.UI.Button btn = UiFactory.CreateButton(
                        "BagReag_" + g,
                        _itemListContent,
                        string.Format("{0}{1}   {2}\n{3}  •  {4}", countPrefix, sub.DisplayName, statusTag, role, procChain),
                        isSel ? AlchemyPalette.ArcaneTeal : AlchemyPalette.Parchment,
                        isSel ? Color.white : AlchemyPalette.InkDark,
                        () =>
                        {
                            _selectedIsPotion = false;
                            _selectedIndex = idx;
                            _confirmDiscardPotionIndex = -1;
                            RefreshUi();
                        },
                        78.0f,
                        20.0f,
                        UiSprites.GetSubstanceIcon(sub)
                    );

                    Color badgeCol = isProc ? AlchemyPalette.EmeraldAction : (isSol ? AlchemyPalette.ArcaneTeal : AlchemyPalette.GoldDeep);
                    string badgeTxt = grp.Count > 1
                        ? string.Format("{0} x{1}", isProc ? "PROC" : (isSol ? "SOLV" : "RAW"), grp.Count)
                        : (isProc ? "PROCESSED" : (isSol ? "SOLVENT" : "RAW"));
                    UiFactory.CreateStatusPill("StatusPill", btn.transform, badgeTxt, badgeCol, Color.white, new Vector2(0.73f, 0.56f), new Vector2(0.98f, 0.90f), 16.5f);
                }
            }

            if (showPotions)
            {
                if (_category == BagCategory.Potions || potCount > 0)
                {
                    GameObject beltBanner = UiFactory.CreatePanel("BeltCapacityBanner", _itemListContent, overflow > 0 ? AlchemyPalette.CedarFrame : AlchemyPalette.Parchment, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, false);
                    beltBanner.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 40.0f);
                    LayoutElement bLe = beltBanner.AddComponent<LayoutElement>();
                    bLe.minHeight = 40.0f;
                    bLe.preferredHeight = 40.0f;
                    string bannerText = overflow > 0
                        ? string.Format("Belt: 1-{0} • Reserve Bag: +{1}   (Select & Move Up/Down to Reorder)", maxBelt, overflow)
                        : string.Format("Active Potion Belt: {0}/{1} Slots   (Keys 1-{1} • Select to Reorder)", potCount, maxBelt);
                    TextMeshProUGUI bTxt = UiFactory.CreateTmpText("BeltBannerTxt", beltBanner.transform, bannerText, 17.5f, overflow > 0 ? AlchemyPalette.GoldAccent : AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
                    bTxt.enableAutoSizing = true;
                    bTxt.fontSizeMin = 13.5f;
                    bTxt.fontSizeMax = 17.5f;
                    RectTransform bRt = bTxt.GetComponent<RectTransform>();
                    bRt.anchorMin = Vector2.zero;
                    bRt.anchorMax = Vector2.one;
                    bRt.offsetMin = new Vector2(10.0f, 2.0f);
                    bRt.offsetMax = new Vector2(-10.0f, -2.0f);
                }

                if (_category == BagCategory.Potions && potCount == 0)
                {
                    TextMeshProUGUI emptyPot = UiFactory.CreateTmpText("NoPotionsHint", _itemListContent, "No brewed potions in belt yet. Visit your Cottage Cauldron [E] to brew!", 19.0f, AlchemyPalette.InkMuted, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                    emptyPot.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 64.0f);
                    LayoutElement epLe = emptyPot.gameObject.AddComponent<LayoutElement>();
                    epLe.minHeight = 64.0f;
                    epLe.preferredHeight = 64.0f;
                }

                for (int i = 0; i < potCount; i++)
                {
                    BrewedPotionResult pot = _hub.Inventory.BrewedPotions[i];
                    if (_selectedIndex < 0)
                    {
                        _selectedIsPotion = true;
                        _selectedIndex = i;
                    }

                    int idx = i;
                    bool inBelt = idx < maxBelt;
                    bool isSel = _selectedIsPotion && _selectedIndex == idx;
                    string slotTag = inBelt ? string.Format("[SLOT #{0}]", idx + 1) : "[RESERVE]";
                    Color liquidCol = Color.HSVToRGB(pot.DominantHue01, 0.85f, 1.0f);
                    UnityEngine.UI.Button btn = UiFactory.CreateButton(
                        "BagPot_" + i,
                        _itemListContent,
                        string.Format("{0}   {1}\n{2}  •  Coh {3:0}  •  Ent {4:0}", pot.DisplayName, slotTag, pot.DeliveryForm, pot.Coherence, pot.Entropy),
                        isSel ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                        AlchemyPalette.InkDark,
                        () =>
                        {
                            if (!_selectedIsPotion || _selectedIndex != idx)
                            {
                                _confirmDiscardPotionIndex = -1;
                            }
                            _selectedIsPotion = true;
                            _selectedIndex = idx;
                            RefreshUi();
                        },
                        78.0f,
                        19.5f,
                        UiSprites.FlaskLiquid,
                        liquidCol
                    );
                    UiFactory.CreateStatusPill(
                        "PotPill",
                        btn.transform,
                        inBelt ? ("SLOT #" + (idx + 1)) : "RESERVE",
                        inBelt ? AlchemyPalette.CedarFrame : AlchemyPalette.InkMuted,
                        inBelt ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                        new Vector2(0.75f, 0.56f),
                        new Vector2(0.98f, 0.90f),
                        16.0f
                    );
                }
            }

            RenderInspector();
        }

        private void PopulateUpgradesList()
        {
            TextMeshProUGUI hdr = UiFactory.CreateTmpText("ToolHdr", _itemListContent, "Equipped Tools & Workshop Upgrades", 24.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 40.0f);
            LayoutElement hdrLe = hdr.gameObject.AddComponent<LayoutElement>();
            hdrLe.minHeight = 40.0f;
            hdrLe.preferredHeight = 40.0f;

            bool hasRunedBlade = _hub.Inventory.HasUpgrade("RunedBlade");
            CreateToolCard(
                _itemListContent,
                UiSprites.StaffBladeIcon,
                hasRunedBlade ? "Runed Staff-Blade [UPGRADED]" : "Pedang Tongkat (Staff-Blade) [EQUIPPED]",
                hasRunedBlade
                    ? "3-Hit Arcane Combo [LMB]  •  +35% Runed Damage & Heavy Stagger  •  Scales with Strength Buffs."
                    : "3-Hit Arcane Combo [LMB]  •  6.5 / 8.5 / 13.5 Base DMG (Weak vs Armor — Brew Strength Potions!)"
            );

            int pickTier = _hub.Inventory.PickaxeTier;
            string pickTitle = pickTier >= 3
                ? "Tier 3: Astral Pickaxe [MAX TIER]"
                : (pickTier >= 2 ? "Tier 2: Arcane Pickaxe [EQUIPPED]" : "Mining Pickaxe Tier 1 [EQUIPPED]");
            string pickDesc = pickTier >= 3
                ? "Shatters Iron, Brimstone Sulfur, Moon Quartz & Rough Diamond veins rapidly."
                : (pickTier >= 2
                    ? "Can mine Brimstone Sulfur, Moon Quartz & Rough Diamond veins. Upgrade to Tier 3 at Caravan!"
                    : "Mines Quarry Iron veins. Upgrade to Tier 2 or Tier 3 Pickaxe at Merchant Caravan!");
            CreateToolCard(_itemListContent, UiSprites.PickaxeIcon, pickTitle, pickDesc);

            bool hasBandolier = _hub.Inventory.HasUpgrade("Bandolier8");
            CreateToolCard(
                _itemListContent,
                UiSprites.BagIcon,
                hasBandolier ? "Master Alchemist Bandolier [8 SLOTS]" : "Alchemist Potion Belt [6 SLOTS]",
                hasBandolier
                    ? "Active quick-belt expanded to 8 potion slots (Keys 1-8). Excess potions stay safe in Reserve."
                    : "Holds 6 active quick-slots (Keys 1-6). Upgrade to 8-Slot Bandolier at Merchant Caravan!"
            );

            CreateToolCard(_itemListContent, UiSprites.VialIcon, "Empty Crystal Vials: " + _hub.Inventory.EmptyVials, "Consumed 1 per potion brewed at your Cottage Cauldron.");

            if (_hub.Inventory.OwnedUpgrades.Count > 0)
            {
                TextMeshProUGUI upgHdr = UiFactory.CreateTmpText("UpgHdr", _itemListContent, "Purchased Caravan Upgrades (" + _hub.Inventory.OwnedUpgrades.Count + ")", 21.0f, AlchemyPalette.GoldDeep, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
                upgHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 34.0f);
                LayoutElement uLe = upgHdr.gameObject.AddComponent<LayoutElement>();
                uLe.minHeight = 34.0f;
                uLe.preferredHeight = 34.0f;

                foreach (string upg in _hub.Inventory.OwnedUpgrades)
                {
                    ResolveUpgradeDisplay(upg, out string upgTitle, out string upgDesc, out Sprite upgIcon);
                    CreateToolCard(_itemListContent, upgIcon, upgTitle + " [OWNED]", upgDesc);
                }
            }

            UiFactory.CreateStatusPill("ToolsGuidePill", _inspectorRoot, "CARAVAN UPGRADE GUIDE", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.95f), 18.0f);

            string summary = string.Format(
                "Visit the Wandering Alchemist Caravan west of your cottage to upgrade your workshop:\n\n" +
                "• Pickaxe T2 / T3: {0}\n" +
                "• Silver Mortar: {1}\n" +
                "• Runed Staff-Blade: {2}\n" +
                "• 8-Slot Bandolier: {3}\n" +
                "• Master Still & Mortar: {4}",
                pickTier >= 3 ? "[TIER 3 MAX]" : (pickTier >= 2 ? "[TIER 2 OWNED -> T3 AT CARAVAN]" : "[TIER 1 -> T2/T3 AT CARAVAN]"),
                _hub.Inventory.HasUpgrade("SilverMortar") ? "[OWNED] +18% Mortar Potency" : "[CARAVAN] +18% Mortar Potency",
                hasRunedBlade ? "[OWNED] +35% Melee DMG & Stagger" : "[CARAVAN] +35% Melee DMG & Stagger",
                hasBandolier ? "[OWNED] 8 Active Belt Slots" : "[CARAVAN] Expands Belt 6 -> 8",
                _hub.Inventory.HasUpgrade("StationMastery") ? "[OWNED] +8% All-Station Mastery" : "[CARAVAN] +8% All-Station Potency"
            );
            TextMeshProUGUI insp = UiFactory.CreateTmpText("InspTools", _inspectorRoot, summary, 18.5f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
            insp.enableAutoSizing = true;
            insp.fontSizeMin = 14.5f;
            insp.fontSizeMax = 18.5f;
            RectTransform iRt = insp.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0.06f, 0.06f);
            iRt.anchorMax = new Vector2(0.94f, 0.83f);
            iRt.offsetMin = Vector2.zero;
            iRt.offsetMax = Vector2.zero;
        }

        private void ResolveUpgradeDisplay(string upgradeId, out string title, out string desc, out Sprite icon)
        {
            string key = upgradeId ?? string.Empty;
            if (string.Equals(key, "ArcanePickaxe", StringComparison.OrdinalIgnoreCase))
            {
                title = "Tier 2: Arcane Pickaxe";
                desc = "Allows mining Brimstone Sulfur, Moon Quartz & Rough Diamond veins.";
                icon = UiSprites.PickaxeIcon;
                return;
            }
            if (string.Equals(key, "PickaxeT3", StringComparison.OrdinalIgnoreCase))
            {
                title = "Tier 3: Astral Pickaxe";
                desc = "Shatters Moon Quartz & Rough Diamond veins rapidly with astral edge.";
                icon = UiSprites.PickaxeIcon;
                return;
            }
            if (string.Equals(key, "SilverMortar", StringComparison.OrdinalIgnoreCase))
            {
                title = "Silver Mortar Upgrade";
                desc = "+18% Trituration potency & +8% Purity when grinding reagents at Mortar.";
                icon = UiSprites.GetStationIcon(ProcessStationType.Trituration);
                return;
            }
            if (string.Equals(key, "RunedBlade", StringComparison.OrdinalIgnoreCase))
            {
                title = "Runed Staff-Blade";
                desc = "Inscribed arcane rune edge (+35% melee damage & stronger armor stagger).";
                icon = UiSprites.StaffBladeIcon;
                return;
            }
            if (string.Equals(key, "Bandolier8", StringComparison.OrdinalIgnoreCase))
            {
                title = "Master Alchemist Bandolier";
                desc = "Expands active quick-potion belt from 6 to 8 slots (Keys 1-8).";
                icon = UiSprites.BagIcon;
                return;
            }
            if (string.Equals(key, "StationMastery", StringComparison.OrdinalIgnoreCase))
            {
                title = "Master Still & Mortar Set";
                desc = "Permanent +8% potency & +5% purity across all 6 cottage workstations.";
                icon = UiSprites.CauldronIcon;
                return;
            }
            if (string.Equals(key, "CrystalLens", StringComparison.OrdinalIgnoreCase))
            {
                title = "Harmonic Crystal Lens";
                desc = "Enhances spectrum harmonics and sharpens precision alembic distillation.";
                icon = UiSprites.LoadIcon("icon_ore_diamond");
                return;
            }

            if (_hub != null && _hub.Database != null && _hub.Database.ShopItems != null)
            {
                for (int i = 0; i < _hub.Database.ShopItems.Count; i++)
                {
                    ShopItemSO item = _hub.Database.ShopItems[i];
                    if (item != null && string.Equals(item.ItemId, key, StringComparison.OrdinalIgnoreCase))
                    {
                        title = string.IsNullOrEmpty(item.DisplayName) ? key : item.DisplayName;
                        desc = string.IsNullOrEmpty(item.Description) ? "Permanently active workshop enhancement." : item.Description;
                        icon = UiSprites.WaxSeal;
                        return;
                    }
                }
            }

            title = "Upgrade: " + key;
            desc = "Permanently active workshop enhancement.";
            icon = UiSprites.WaxSeal;
        }

        private static void CreateToolCard(Transform parent, Sprite icon, string title, string desc)
        {
            GameObject card = UiFactory.CreatePanel("ToolCard_" + title, parent, AlchemyPalette.Parchment, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, true);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(0.0f, 92.0f);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.minHeight = 92.0f;
            le.preferredHeight = 92.0f;
            UiFactory.CreateIcon("Ico", card.transform, icon, Color.white, new Vector2(0.02f, 0.12f), new Vector2(0.14f, 0.88f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txt = UiFactory.CreateTmpText("Txt", card.transform, title + "\n" + desc, 18.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 14.0f;
            txt.fontSizeMax = 18.5f;
            RectTransform rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.16f, 0.06f);
            rt.anchorMax = new Vector2(0.97f, 0.94f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void RenderInspector()
        {
            if (_selectedIsPotion && _selectedIndex >= 0 && _selectedIndex < _hub.Inventory.BrewedPotions.Count)
            {
                int idx = _selectedIndex;
                int potCount = _hub.Inventory.BrewedPotions.Count;
                int maxBelt = _hub.Inventory.MaxBeltSlots;
                bool inBelt = idx < maxBelt;
                BrewedPotionResult pot = _hub.Inventory.BrewedPotions[idx];
                Color pCol = Color.HSVToRGB(pot.DominantHue01, 0.85f, 1.0f);
                GameObject flask = UiFactory.CreateLayeredPotionFlask("InspFlask", _inspectorRoot, pCol, true);
                RectTransform fRt = flask.GetComponent<RectTransform>();
                fRt.anchorMin = new Vector2(0.33f, 0.65f);
                fRt.anchorMax = new Vector2(0.67f, 0.94f);
                fRt.offsetMin = Vector2.zero;
                fRt.offsetMax = Vector2.zero;

                UiFactory.CreateStatusPill(
                    "InspSlotPill",
                    _inspectorRoot,
                    inBelt ? ("SLOT #" + (idx + 1)) : "RESERVE",
                    inBelt ? AlchemyPalette.CedarFrame : AlchemyPalette.InkMuted,
                    inBelt ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                    new Vector2(0.68f, 0.86f),
                    new Vector2(0.95f, 0.94f),
                    16.0f
                );

                TextMeshProUGUI title = UiFactory.CreateTmpText("PTitle", _inspectorRoot, pot.DisplayName, 26.0f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.Display);
                title.enableAutoSizing = true;
                title.fontSizeMin = 18.0f;
                title.fontSizeMax = 26.0f;
                RectTransform tRt = title.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.06f, 0.52f);
                tRt.anchorMax = new Vector2(0.94f, 0.63f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;

                string steps = pot.StepSummary != null && pot.StepSummary.Count > 0 ? string.Join(" -> ", pot.StepSummary) : "Direct Cauldron Blend";
                TextMeshProUGUI info = UiFactory.CreateTmpText("PInfo", _inspectorRoot, string.Format("{0}\nPurity: {1:0}%   •   Formula: {2}", AlchemyGuideFormatter.DescribePotionPlainSummary(pot), pot.Coherence, steps), 18.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
                info.enableAutoSizing = true;
                info.fontSizeMin = 14.0f;
                info.fontSizeMax = 18.5f;
                RectTransform inRt = info.GetComponent<RectTransform>();
                inRt.anchorMin = new Vector2(0.07f, 0.25f);
                inRt.anchorMax = new Vector2(0.93f, 0.51f);
                inRt.offsetMin = Vector2.zero;
                inRt.offsetMax = Vector2.zero;

                bool canMoveUp = idx > 0;
                UnityEngine.UI.Button upBtn = UiFactory.CreateButton(
                    "MoveUpBtn",
                    _inspectorRoot,
                    "Move Up (^)",
                    canMoveUp ? AlchemyPalette.ArcaneTeal : AlchemyPalette.Parchment,
                    canMoveUp ? Color.white : AlchemyPalette.InkMuted,
                    () =>
                    {
                        if (_hub.Inventory.SwapPotions(idx, idx - 1))
                        {
                            _selectedIndex = idx - 1;
                            _confirmDiscardPotionIndex = -1;
                            _hub.NotifyInventoryChanged();
                            RefreshUi();
                        }
                    },
                    42.0f,
                    16.5f
                );
                upBtn.interactable = canMoveUp;
                RectTransform uRt = upBtn.GetComponent<RectTransform>();
                uRt.anchorMin = new Vector2(0.06f, 0.145f);
                uRt.anchorMax = new Vector2(0.33f, 0.230f);
                uRt.offsetMin = Vector2.zero;
                uRt.offsetMax = Vector2.zero;

                bool canMoveDown = idx < potCount - 1;
                UnityEngine.UI.Button downBtn = UiFactory.CreateButton(
                    "MoveDownBtn",
                    _inspectorRoot,
                    "Move Down (v)",
                    canMoveDown ? AlchemyPalette.ArcaneTeal : AlchemyPalette.Parchment,
                    canMoveDown ? Color.white : AlchemyPalette.InkMuted,
                    () =>
                    {
                        if (_hub.Inventory.SwapPotions(idx, idx + 1))
                        {
                            _selectedIndex = idx + 1;
                            _confirmDiscardPotionIndex = -1;
                            _hub.NotifyInventoryChanged();
                            RefreshUi();
                        }
                    },
                    42.0f,
                    16.5f
                );
                downBtn.interactable = canMoveDown;
                RectTransform dRt = downBtn.GetComponent<RectTransform>();
                dRt.anchorMin = new Vector2(0.35f, 0.145f);
                dRt.anchorMax = new Vector2(0.62f, 0.230f);
                dRt.offsetMin = Vector2.zero;
                dRt.offsetMax = Vector2.zero;

                bool confirmingDiscard = _confirmDiscardPotionIndex == idx;
                UnityEngine.UI.Button discardBtn = UiFactory.CreateButton(
                    "DiscardPotionBtn",
                    _inspectorRoot,
                    confirmingDiscard ? "Confirm Discard?" : "Discard",
                    confirmingDiscard ? AlchemyPalette.CoralAlert : AlchemyPalette.CedarDark,
                    Color.white,
                    () =>
                    {
                        if (_confirmDiscardPotionIndex != idx)
                        {
                            _confirmDiscardPotionIndex = idx;
                            RefreshUi();
                            return;
                        }
                        if (_hub.Inventory.DiscardPotionAt(idx))
                        {
                            _confirmDiscardPotionIndex = -1;
                            _selectedIndex = _hub.Inventory.BrewedPotions.Count > 0
                                ? Math.Min(idx, _hub.Inventory.BrewedPotions.Count - 1)
                                : -1;
                            _hub.PostToast("Discarded " + pot.DisplayName);
                            _hub.NotifyInventoryChanged();
                            RefreshUi();
                        }
                    },
                    42.0f,
                    confirmingDiscard ? 15.5f : 16.5f
                );
                RectTransform discRt = discardBtn.GetComponent<RectTransform>();
                discRt.anchorMin = new Vector2(0.64f, 0.145f);
                discRt.anchorMax = new Vector2(0.94f, 0.230f);
                discRt.offsetMin = Vector2.zero;
                discRt.offsetMax = Vector2.zero;

                string equipLabel = inBelt
                    ? string.Format("Select in Belt (Slot #{0})", idx + 1)
                    : string.Format("Move to Belt (Slot #{0})", maxBelt);
                UnityEngine.UI.Button selBtn = UiFactory.CreateButton(
                    "EquipBtn",
                    _inspectorRoot,
                    equipLabel,
                    inBelt ? AlchemyPalette.EmeraldAction : AlchemyPalette.GoldDeep,
                    Color.white,
                    () =>
                    {
                        _confirmDiscardPotionIndex = -1;
                        if (inBelt)
                        {
                            _player?.SelectHotbarIndex(idx);
                            _hub?.PostToast("Equipped " + pot.DisplayName);
                        }
                        else
                        {
                            int targetSlot = Math.Max(0, maxBelt - 1);
                            if (_hub.Inventory.SwapPotions(idx, targetSlot))
                            {
                                _selectedIndex = targetSlot;
                                _player?.SelectHotbarIndex(targetSlot);
                                _hub?.PostToast("Moved " + pot.DisplayName + " to Belt Slot #" + (targetSlot + 1));
                                _hub?.NotifyInventoryChanged();
                                RefreshUi();
                            }
                        }
                    },
                    48.0f,
                    19.0f
                );
                RectTransform sbRt = selBtn.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(0.06f, 0.035f);
                sbRt.anchorMax = new Vector2(0.94f, 0.125f);
                sbRt.offsetMin = Vector2.zero;
                sbRt.offsetMax = Vector2.zero;
                return;
            }

            if (!_selectedIsPotion && _selectedIndex >= 0 && _selectedIndex < _hub.Inventory.Reagents.Count)
            {
                SubstanceProfile sub = _hub.Inventory.Reagents[_selectedIndex];
                bool isProc = sub.ProcessHistory != null && sub.ProcessHistory.Count > 0;
                bool isSol = sub.Tags != null && sub.Tags.Contains("Solvent");

                UiFactory.CreateIcon("InspRing", _inspectorRoot, UiSprites.PortraitRing, Color.white, new Vector2(0.06f, 0.68f), new Vector2(0.32f, 0.94f), Vector2.zero, Vector2.zero);
                UiFactory.CreateIcon("InspItem", _inspectorRoot, UiSprites.GetSubstanceIcon(sub), Color.white, new Vector2(0.09f, 0.71f), new Vector2(0.29f, 0.91f), Vector2.zero, Vector2.zero);

                UiFactory.CreateStatusPill(
                    "InspState",
                    _inspectorRoot,
                    isProc ? "PROCESSED" : (isSol ? "SOLVENT FLUID" : "RAW MATERIAL"),
                    isProc ? AlchemyPalette.EmeraldAction : (isSol ? AlchemyPalette.ArcaneTeal : AlchemyPalette.GoldDeep),
                    Color.white,
                    new Vector2(0.36f, 0.85f),
                    new Vector2(0.92f, 0.94f),
                    19.0f
                );

                TextMeshProUGUI title = UiFactory.CreateTmpText("ITitle", _inspectorRoot, sub.DisplayName, 28.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.Display);
                RectTransform tRt = title.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.36f, 0.69f);
                tRt.anchorMax = new Vector2(0.95f, 0.83f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;

                IngredientGuideEntry guide = AlchemyGuideFormatter.FindIngredientGuide(sub.Id);
                string roleSummary = AlchemyGuideFormatter.GetPlainRoleLabel(sub);
                string habitatLine = guide != null ? guide.HabitatLocation : AlchemyGuideFormatter.GetShortHabitatTag(sub.Id);
                string usesLine = guide != null ? guide.PotionUses : "Blend with solvents and herbs in your Cauldron.";
                string historyText = isProc
                    ? "Processed: " + string.Join(" -> ", sub.ProcessHistory)
                    : "Raw State: Refine at Ablution, Mortar, Furnace, Macerator, Alembic, or Crystallizer.";

                TextMeshProUGUI body = UiFactory.CreateTmpText(
                    "IBody",
                    _inspectorRoot,
                    string.Format("Role: {0}\nHabitat: {1}\n\nUses: {2}\nPurity: {3:0}%   •   Volatility: {4:0}%\n\n{5}", roleSummary, habitatLine, usesLine, sub.Coherence, sub.Entropy, historyText),
                    19.0f,
                    AlchemyPalette.InkDark,
                    TextAlignmentOptions.TopLeft,
                    AlchemyFontStyle.BodyBold
                );
                RectTransform bRt = body.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.06f, 0.16f);
                bRt.anchorMax = new Vector2(0.94f, 0.65f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                UnityEngine.UI.Button dropBtn = UiFactory.CreateButton("DropBtn", _inspectorRoot, "Discard 1x Item", AlchemyPalette.CoralAlert, Color.white, () =>
                {
                    if (_hub.Inventory.RemoveReagentAt(_selectedIndex))
                    {
                        _selectedIndex = Math.Min(_selectedIndex, _hub.Inventory.Reagents.Count - 1);
                        _hub.NotifyInventoryChanged();
                        RefreshUi();
                    }
                }, 48.0f, 20.0f);
                RectTransform dbRt = dropBtn.GetComponent<RectTransform>();
                dbRt.anchorMin = new Vector2(0.18f, 0.04f);
                dbRt.anchorMax = new Vector2(0.82f, 0.14f);
                dbRt.offsetMin = Vector2.zero;
                dbRt.offsetMax = Vector2.zero;
                return;
            }

            TextMeshProUGUI empty = UiFactory.CreateTmpText("EmptyInsp", _inspectorRoot, "Select any herb, ore, solvent, or brewed potion on the left to inspect its status (RAW vs PROCESSED), Essence spectrum, and processing chain.", 21.0f, AlchemyPalette.InkMuted, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
            RectTransform eRt = empty.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.10f, 0.25f);
            eRt.anchorMax = new Vector2(0.90f, 0.75f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;
        }
    }
}
