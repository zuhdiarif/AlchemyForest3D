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
    public sealed class GrimoireAndMerchantUi : MonoBehaviour
    {
        private GameStateHub _hub;

        private GameObject _grimoireBackdrop;
        private GameObject _grimoireBook;
        private readonly GameObject[] _tabViews = new GameObject[5];
        private readonly UnityEngine.UI.Button[] _tabButtons = new UnityEngine.UI.Button[5];
        private int _activeGrimoireTab;

        private int _recipeFilterMode;
        private Transform _recipesListContent;
        private readonly UnityEngine.UI.Button[] _recipeFilterBtns = new UnityEngine.UI.Button[3];

        private Transform _journalListContent;
        private Transform _journalShowcaseRoot;
        private string _selectedJournalHash;

        private int _fieldGuideCategory;
        private string _selectedFieldGuideKey = "Emberleaf";
        private Transform _fieldGuideListContent;
        private Transform _fieldGuideDetailRoot;
        private readonly UnityEngine.UI.Button[] _fieldGuideCatBtns = new UnityEngine.UI.Button[3];

        private GameObject _merchantPanel;
        private TextMeshProUGUI _merchantGoldText;
        private TextMeshProUGUI _merchantVialText;
        private TextMeshProUGUI _contractTitleText;
        private TextMeshProUGUI _contractReqText;
        private UnityEngine.UI.Image _contractEssenceImg;
        private UnityEngine.UI.Button _refreshContractBtn;
        private UnityEngine.UI.Button _sellPotionsTabBtn;
        private UnityEngine.UI.Button _sellReagentsTabBtn;
        private int _merchantSellTab;
        private Transform _sellListContent;
        private Transform _shopListContent;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            BuildUi();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnToggleGrimoire += ToggleGrimoire;
                _hub.OnOpenMerchant += OpenMerchant;
                _hub.OnCloseAllPanels += CloseAll;
                _hub.OnPinnedRecipeChanged += RefreshIfOpen;
                _hub.OnContractChanged += RefreshIfOpen;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnToggleGrimoire -= ToggleGrimoire;
                _hub.OnOpenMerchant -= OpenMerchant;
                _hub.OnCloseAllPanels -= CloseAll;
                _hub.OnPinnedRecipeChanged -= RefreshIfOpen;
                _hub.OnContractChanged -= RefreshIfOpen;
            }
        }

        private void RefreshIfOpen()
        {
            if (_grimoireBackdrop != null && _grimoireBackdrop.activeSelf)
            {
                if (_activeGrimoireTab == 0) RefreshRecipesPage();
                else if (_activeGrimoireTab == 3) RefreshFieldGuidePage();
                else if (_activeGrimoireTab == 4) RefreshJournalList();
            }
            if (_merchantPanel != null && _merchantPanel.activeSelf)
            {
                RefreshMerchantUi();
            }
        }

        public void ShowGrimoireTabForPreview(int tabIndex)
        {
            _hub?.RequestCloseAllPanels();
            _hub?.SetModalOpen("Grimoire", true);
            if (_merchantPanel != null) _merchantPanel.SetActive(false);
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(true);
            SelectGrimoireTab(Mathf.Clamp(tabIndex, 0, _tabViews.Length - 1), false);
        }

        public void ShowMerchantForPreview(int sellTab = 0)
        {
            _hub?.RequestCloseAllPanels();
            _hub?.SetModalOpen("Merchant", true);
            _merchantSellTab = Mathf.Clamp(sellTab, 0, 1);
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
            if (_merchantPanel != null) _merchantPanel.SetActive(true);
            RefreshMerchantUi();
        }

        private void BuildUi()
        {
            Canvas canvas = UiFactory.EnsureMainCanvas(transform);

            _grimoireBackdrop = UiFactory.CreatePanel(
                "GrimoireBackdrop",
                canvas.transform,
                new Color(0.05f, 0.04f, 0.03f, 0.62f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false
            );

            _grimoireBook = UiFactory.CreatePanel(
                "GrimoireOpenBook",
                _grimoireBackdrop.transform,
                Color.white,
                new Vector2(0.055f, 0.05f),
                new Vector2(0.945f, 0.945f),
                Vector2.zero,
                Vector2.zero,
                true,
                UiSprites.BookSpread,
                false
            );
            _grimoireBook.AddComponent<UiPanelPopIn>();
            UiFactory.CreateSparkleField(_grimoireBook.transform, 10, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            string[] tabLabels = { "Recipes", "Essences", "Stations", "Field Guide", "Discoveries" };
            Color[] tabColors =
            {
                AlchemyPalette.EmeraldAction,
                AlchemyPalette.ArcaneTeal,
                AlchemyPalette.GoldDeep,
                AlchemyPalette.CedarDark,
                AlchemyPalette.CedarFrame
            };
            Sprite[] tabIcons =
            {
                UiSprites.Potion3DIcon,
                UiSprites.GetEssenceEmblem(EssenceType.Aether),
                UiSprites.CauldronIcon,
                UiSprites.LoadIcon("icon_emberleaf"),
                UiSprites.FlaskGlass
            };

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                float xMin = 0.050f + i * 0.157f;
                UnityEngine.UI.Button btn = UiFactory.CreateButton(
                    "Tab_" + i,
                    _grimoireBook.transform,
                    tabLabels[i],
                    tabColors[i],
                    Color.white,
                    () => SelectGrimoireTab(idx),
                    52.0f,
                    17.5f,
                    tabIcons[i]
                );
                RectTransform bRt = btn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(xMin, 0.875f);
                bRt.anchorMax = new Vector2(xMin + 0.151f, 0.945f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;
                _tabButtons[i] = btn;
            }

            UnityEngine.UI.Button gClose = UiFactory.CreateButton("CloseGrimoire", _grimoireBook.transform, "Close [G]", AlchemyPalette.CoralAlert, Color.white, CloseGrimoireAndRestoreIfPending, 52.0f, 18.0f, UiSprites.WaxSeal);
            RectTransform gcRt = gClose.GetComponent<RectTransform>();
            gcRt.anchorMin = new Vector2(0.845f, 0.878f);
            gcRt.anchorMax = new Vector2(0.955f, 0.945f);
            gcRt.offsetMin = Vector2.zero;
            gcRt.offsetMax = Vector2.zero;

            _tabViews[0] = BuildRecipesAndGuidePage(_grimoireBook.transform);
            _tabViews[1] = BuildEssencesAndWavesPage(_grimoireBook.transform);
            _tabViews[2] = BuildStationsPage(_grimoireBook.transform);
            _tabViews[3] = BuildFieldGuidePage(_grimoireBook.transform);
            _tabViews[4] = BuildDiscoveriesPage(_grimoireBook.transform);

            _grimoireBackdrop.SetActive(false);

            BuildMerchantPanel(canvas.transform);
        }

        private GameObject BuildRecipesAndGuidePage(Transform bookRoot)
        {
            GameObject root = CreateSpreadPageContainer("Page_RecipesGuide", bookRoot);

            UiFactory.CreateRibbonHeader("LeftGuideHdr", root.transform, "How Alchemy Works (3 Steps)", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.06f, 0.78f), new Vector2(0.46f, 0.855f), 22);
            UiFactory.CreateRibbonHeader("RightRecipesHdr", root.transform, "Starter Recipes (Try These!)", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.54f, 0.78f), new Vector2(0.94f, 0.855f), 22);

            BuildStepGuideCard(root.transform, UiSprites.StaffBladeIcon, "Step 1: Gather in Biomes", "Explore habitats & pick herbs/ores [E].\nUse Pedang Tongkat [LMB] to hunt Slimes, Mire Beetles & Wolves for drops.", 0.548f, AlchemyPalette.EmeraldAction);
            BuildStepGuideCard(root.transform, UiSprites.GetStationIcon(ProcessStationType.Calcination), "Step 2: Refine (Optional)", "Wash dirt at Basin = higher Purity.\nCalcine Rough Diamond at Furnace = Harmony Prism! Crush = strong bombs.", 0.340f, AlchemyPalette.GoldDeep);
            BuildStepGuideCard(root.transform, UiSprites.CauldronIcon, "Step 3: Brew & Watch Tags", "In Cauldron, check live Bag reaction pills (+ -> SYNERGY / BOOM! / ACID).\nPress [F] to Drink/Coat or [Hold RMB / R] to Throw flasks!", 0.132f, AlchemyPalette.ArcaneTeal);

            GameObject ruleStrip = UiFactory.CreatePanel("HarmonyLegend", root.transform, AlchemyPalette.ParchmentDark, new Vector2(0.055f, 0.062f), new Vector2(0.465f, 0.118f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI ruleTxt = UiFactory.CreateTmpText("RuleTxt", ruleStrip.transform, "Watch Cauldron Badges: Matching Elements = x1.45 Buffs   |   Opposing = BOOM!", 14.5f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, true);
            RectTransform rt = ruleTxt.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10.0f, 2.0f);
            rt.offsetMax = new Vector2(-10.0f, -2.0f);

            string[] filterLabels = { "All", "Brewed", "Undiscovered" };
            for (int f = 0; f < 3; f++)
            {
                int capFilter = f;
                float fx0 = 0.535f + f * 0.139f;
                UnityEngine.UI.Button fb = UiFactory.CreateButton("RecFilter_" + f, root.transform, filterLabels[f], f == 0 ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark, Color.white, () =>
                {
                    _recipeFilterMode = capFilter;
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
                    RefreshRecipesPage();
                }, 40.0f, 15.0f);
                RectTransform fbRt = fb.GetComponent<RectTransform>();
                fbRt.anchorMin = new Vector2(fx0, 0.716f);
                fbRt.anchorMax = new Vector2(fx0 + 0.132f, 0.768f);
                fbRt.offsetMin = Vector2.zero;
                fbRt.offsetMax = Vector2.zero;
                _recipeFilterBtns[f] = fb;
            }

            RectTransform recScroll = UiFactory.CreateScrollColumn("RecipesScroll", root.transform, out _recipesListContent);
            recScroll.anchorMin = new Vector2(0.535f, 0.062f);
            recScroll.anchorMax = new Vector2(0.945f, 0.704f);
            recScroll.offsetMin = Vector2.zero;
            recScroll.offsetMax = Vector2.zero;

            RefreshRecipesPage();

            return root;
        }

        private void RefreshRecipesPage()
        {
            if (_recipesListContent == null) return;
            for (int f = 0; f < _recipeFilterBtns.Length; f++)
            {
                if (_recipeFilterBtns[f] == null) continue;
                bool activeFilter = f == _recipeFilterMode;
                UnityEngine.UI.Image img = _recipeFilterBtns[f].GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.color = activeFilter ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark;
                _recipeFilterBtns[f].transform.localScale = activeFilter ? new Vector3(1.03f, 1.05f, 1.0f) : Vector3.one;
            }

            UiFactory.ClearChildren(_recipesListContent);

            var recipes = AlchemyGuideFormatter.GetStarterRecipes();
            int shownCount = 0;
            for (int i = 0; i < recipes.Count; i++)
            {
                StarterRecipeEntry rec = recipes[i];
                int brewCount = GetStarterRecipeBrewCount(rec);
                if (_recipeFilterMode == 1 && brewCount <= 0) continue;
                if (_recipeFilterMode == 2 && brewCount > 0) continue;
                BuildStarterRecipeCard(_recipesListContent, rec, brewCount);
                shownCount++;
            }

            if (shownCount == 0)
            {
                string emptyMsg = _recipeFilterMode == 1
                    ? "No starter recipes brewed yet!\nClick 'Load in Pot' on any recipe in All to brew it."
                    : "All curated starter recipes discovered!\nExperiment in the Cauldron for hidden formulas.";
                TextMeshProUGUI emptyTxt = UiFactory.CreateTmpText("RecEmpty", _recipesListContent, emptyMsg, 18.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                emptyTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 88.0f);
                emptyTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 88.0f;
            }
        }

        private int GetStarterRecipeBrewCount(StarterRecipeEntry recipe)
        {
            if (_hub == null || recipe == null || _hub.Inventory.Journal.Entries.Count == 0) return 0;

            List<string> requiredIds = new List<string>();
            if (!string.IsNullOrEmpty(recipe.IngredientA) && !string.Equals(recipe.IngredientA, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
            {
                requiredIds.Add(recipe.IngredientA);
            }
            if (!string.IsNullOrEmpty(recipe.IngredientB) && !string.Equals(recipe.IngredientB, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
            {
                requiredIds.Add(recipe.IngredientB);
            }
            if (!string.IsNullOrEmpty(recipe.IngredientC) && !string.Equals(recipe.IngredientC, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
            {
                requiredIds.Add(recipe.IngredientC);
            }
            if (requiredIds.Count == 0 && !string.IsNullOrEmpty(recipe.IngredientA))
            {
                requiredIds.Add(recipe.IngredientA);
            }

            BrewedPotionResult simulated = SimulateStarterRecipeOutcome(recipe);
            string simSig = simulated != null ? simulated.SignatureHash : string.Empty;
            string simName = simulated != null ? simulated.DisplayName : string.Empty;
            string simEffectPrefix = (simulated != null && simulated.Effects != null && simulated.Effects.Count > 0)
                ? simulated.Effects[0].DisplayName
                : string.Empty;

            int totalBrews = 0;
            foreach (KeyValuePair<string, DiscoveryEntry> kvp in _hub.Inventory.Journal.Entries)
            {
                DiscoveryEntry entry = kvp.Value;
                if (entry == null) continue;

                bool matched = false;
                if (entry.ReagentIds != null && entry.ReagentIds.Count > 0 && requiredIds.Count > 0)
                {
                    if (entry.ReagentIds.Count == requiredIds.Count)
                    {
                        bool allPresent = true;
                        for (int r = 0; r < requiredIds.Count; r++)
                        {
                            bool found = false;
                            for (int e = 0; e < entry.ReagentIds.Count; e++)
                            {
                                if (string.Equals(entry.ReagentIds[e], requiredIds[r], StringComparison.OrdinalIgnoreCase))
                                {
                                    found = true;
                                    break;
                                }
                            }
                            if (!found)
                            {
                                allPresent = false;
                                break;
                            }
                        }
                        if (allPresent) matched = true;
                    }
                }
                else
                {
                    if (!string.IsNullOrEmpty(simSig) && string.Equals(entry.SignatureHash, simSig, StringComparison.Ordinal))
                    {
                        matched = true;
                    }
                    else if (!string.IsNullOrEmpty(simName) && string.Equals(entry.DisplayName, simName, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = true;
                    }
                    else if (string.Equals(entry.DisplayName, recipe.Title, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = true;
                    }
                    else if (!string.IsNullOrEmpty(simEffectPrefix)
                        && !string.IsNullOrEmpty(entry.DisplayName)
                        && entry.DisplayName.StartsWith(simEffectPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = true;
                    }
                }

                if (matched)
                {
                    totalBrews += Math.Max(1, entry.BrewCount);
                }
            }

            return totalBrews;
        }

        private BrewedPotionResult SimulateStarterRecipeOutcome(StarterRecipeEntry recipe)
        {
            if (_hub == null || recipe == null) return null;
            CauldronSession session = new CauldronSession
            {
                BaseLiquid = _hub.CreateSubstanceById(recipe.BaseFluidId),
                Heat = recipe.TargetHeat,
                Stir = recipe.TargetStir
            };
            bool preferCalcined = !string.IsNullOrEmpty(recipe.PrepNote)
                && recipe.PrepNote.IndexOf("Calcine", StringComparison.OrdinalIgnoreCase) >= 0;

            string[] ids = { recipe.IngredientA, recipe.IngredientB, recipe.IngredientC };
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                if (i > 0 && string.Equals(ids[i], recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase)) continue;
                SubstanceProfile sub = _hub.CreateSubstanceById(ids[i]);
                if (sub == null) continue;
                if (preferCalcined && string.Equals(sub.Id, "RoughDiamond", StringComparison.OrdinalIgnoreCase))
                {
                    SubstanceOperationResult calc = _hub.Operators.Execute(ProcessStationType.Calcination, sub, new OperatorContext { Duration = 0.60f });
                    if (calc != null && calc.PrimaryOutput != null) sub = calc.PrimaryOutput;
                }
                session.Reagents.Add(sub);
            }

            if (session.Reagents.Count == 0) return null;
            return _hub.BrewResolver.Resolve(session, _hub.GetExtraRules());
        }

        private static void BuildStepGuideCard(Transform parent, Sprite icon, string title, string bodyText, float yMin, Color pillColor)
        {
            GameObject card = UiFactory.CreatePanel("Step_" + title, parent, AlchemyPalette.Parchment, new Vector2(0.055f, yMin), new Vector2(0.465f, yMin + 0.192f), Vector2.zero, Vector2.zero, true);
            UnityEngine.UI.Image ring = UiFactory.CreateIcon("Ring", card.transform, UiSprites.PortraitRing, Color.white, new Vector2(0.025f, 0.14f), new Vector2(0.24f, 0.86f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("Ico", ring.transform, icon, Color.white, Vector2.zero, Vector2.one, new Vector2(8.0f, 8.0f), new Vector2(-8.0f, -8.0f));

            UiFactory.CreateStatusPill("Badge", card.transform, title, pillColor, Color.white, new Vector2(0.26f, 0.65f), new Vector2(0.96f, 0.90f), 17.0f);

            TextMeshProUGUI body = UiFactory.CreateTmpText("Body", card.transform, bodyText, 16.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.26f, 0.06f);
            bRt.anchorMax = new Vector2(0.96f, 0.62f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
        }

        private void BuildStarterRecipeCard(Transform parent, StarterRecipeEntry recipe, int brewCount)
        {
            GameObject card = UiFactory.CreatePanel("Rec_" + recipe.Title, parent, AlchemyPalette.Parchment, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, true);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(0.0f, 100.0f);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.minHeight = 100.0f;
            le.preferredHeight = 100.0f;

            UiFactory.CreateIcon("IcoA", card.transform, UiSprites.GetResourceIconById(recipe.IngredientA), Color.white, new Vector2(0.015f, 0.36f), new Vector2(0.115f, 0.94f), Vector2.zero, Vector2.zero);
            if (!string.IsNullOrEmpty(recipe.IngredientB))
            {
                UiFactory.CreateIcon("IcoB", card.transform, UiSprites.GetResourceIconById(recipe.IngredientB), Color.white, new Vector2(0.115f, 0.36f), new Vector2(0.215f, 0.94f), Vector2.zero, Vector2.zero);
            }
            UiFactory.CreateStatusPill("HeatPill", card.transform, recipe.PrepNote, AlchemyPalette.GoldDeep, Color.white, new Vector2(0.015f, 0.06f), new Vector2(0.215f, 0.33f), 12.5f);

            TextMeshProUGUI titleTxt = UiFactory.CreateTmpText("Title", card.transform, recipe.Title, 17.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform tRt = titleTxt.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.23f, 0.63f);
            tRt.anchorMax = new Vector2(0.745f, 0.95f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button loadBtn = UiFactory.CreateButton("Load_" + recipe.Title, card.transform, "Load in Pot", AlchemyPalette.EmeraldAction, Color.white, () =>
            {
                _hub?.ClearPendingReturnToBrewing();
                if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
                _hub?.SetModalOpen("Grimoire", false);
                _hub?.RequestQuickLoadRecipe(recipe);
            }, 30.0f, 13.5f);
            RectTransform lbRt = loadBtn.GetComponent<RectTransform>();
            lbRt.anchorMin = new Vector2(0.76f, 0.64f);
            lbRt.anchorMax = new Vector2(0.985f, 0.95f);
            lbRt.offsetMin = Vector2.zero;
            lbRt.offsetMax = Vector2.zero;

            if (brewCount > 0)
            {
                UiFactory.CreateStatusPill(
                    "BrewedBadge",
                    card.transform,
                    "BREWED x" + brewCount,
                    AlchemyPalette.EmeraldAction,
                    Color.white,
                    new Vector2(0.76f, 0.32f),
                    new Vector2(0.985f, 0.59f),
                    12.5f
                );
            }

            string ingLine = string.IsNullOrEmpty(recipe.IngredientB)
                ? string.Format("{0} + {1}  ({2})", recipe.BaseFluidId, recipe.IngredientA, recipe.TargetHeat)
                : string.Format("{0} + {1} + {2}  ({3})", recipe.BaseFluidId, recipe.IngredientA, recipe.IngredientB, recipe.TargetHeat);

            TextMeshProUGUI descTxt = UiFactory.CreateTmpText("Desc", card.transform, ingLine + "\n" + recipe.PlainOutcome, 13.0f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform dRt = descTxt.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.23f, 0.05f);
            dRt.anchorMax = new Vector2(brewCount > 0 ? 0.745f : 0.975f, 0.62f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;
        }

        private GameObject BuildEssencesAndWavesPage(Transform bookRoot)
        {
            GameObject root = CreateSpreadPageContainer("Page_Essences", bookRoot);

            UiFactory.CreateRibbonHeader("LeftHdr", root.transform, "The 8 Alchemical Essences", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.06f, 0.78f), new Vector2(0.46f, 0.855f), 24);

            (EssenceType ess, string role, string sourceHint)[] essenceInfo =
            {
                (EssenceType.Ignis, "Heat & Blast", "Emberleaf • Sulfur"),
                (EssenceType.Cryo, "Freeze & Slow", "Mooncap • Quartz"),
                (EssenceType.Terra, "Armor & Mass", "Iron Ore • Muddy"),
                (EssenceType.Vitalis, "Heal & Regrow", "Dewberry • Spring"),
                (EssenceType.Aether, "Speed & Levitate", "Moondew • Mutated"),
                (EssenceType.Venom, "Acid & Decay", "Toad Mucus • Spores"),
                (EssenceType.Feral, "Leap & Power", "Shadow Wolf Blood"),
                (EssenceType.Flux, "Chaos & Morph", "Crushed Prisms")
            };

            for (int i = 0; i < essenceInfo.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.055f + col * 0.21f;
                float y1 = 0.755f - row * 0.168f;
                float y0 = y1 - 0.152f;

                var info = essenceInfo[i];
                Color accent = AlchemyPalette.ForEssence(info.ess);
                GameObject card = UiFactory.CreatePanel("EssCard_" + info.ess, root.transform, AlchemyPalette.Parchment, new Vector2(x0, y0), new Vector2(x0 + 0.198f, y1), Vector2.zero, Vector2.zero, true);

                UiFactory.CreateIcon("Emblem", card.transform, UiSprites.GetEssenceEmblem(info.ess), Color.white, new Vector2(0.05f, 0.14f), new Vector2(0.35f, 0.86f), Vector2.zero, Vector2.zero);

                TextMeshProUGUI nameTxt = UiFactory.CreateTmpText("Name", card.transform, info.ess.ToString(), 24.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
                RectTransform nRt = nameTxt.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.38f, 0.56f);
                nRt.anchorMax = new Vector2(0.96f, 0.90f);
                nRt.offsetMin = Vector2.zero;
                nRt.offsetMax = Vector2.zero;

                GameObject bar = UiFactory.CreatePanel("AccentBar", card.transform, accent, new Vector2(0.38f, 0.48f), new Vector2(0.92f, 0.53f), Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
                bar.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                TextMeshProUGUI subTxt = UiFactory.CreateTmpText("Role", card.transform, info.role + "\n" + info.sourceHint, 18.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
                RectTransform sRt = subTxt.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.38f, 0.06f);
                sRt.anchorMax = new Vector2(0.96f, 0.45f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
            }

            UiFactory.CreateRibbonHeader("RightHdr", root.transform, "Harmonic Phase Laws", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.54f, 0.78f), new Vector2(0.94f, 0.855f), 24);

            UnityEngine.UI.Image wheelGlow = UiFactory.CreateIcon("WheelHalo", root.transform, UiSprites.GlowHalo, new Color(0.94f, 0.76f, 0.30f, 0.45f), new Vector2(0.61f, 0.635f), new Vector2(0.61f, 0.635f), new Vector2(-115.0f, -115.0f), new Vector2(115.0f, 115.0f));
            wheelGlow.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 12.0f;

            UnityEngine.UI.Image wheelImg = UiFactory.CreateIcon("AstrolabeWheel", root.transform, UiSprites.PhaseWheel, Color.white, new Vector2(0.61f, 0.635f), new Vector2(0.61f, 0.635f), new Vector2(-96.0f, -96.0f), new Vector2(96.0f, 96.0f));
            wheelImg.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 6.0f;

            GameObject meterBox = UiFactory.CreatePanel("MeterKeyBox", root.transform, AlchemyPalette.Parchment, new Vector2(0.715f, 0.515f), new Vector2(0.945f, 0.760f), Vector2.zero, Vector2.zero, true);
            TextMeshProUGUI mkTitle = UiFactory.CreateTmpText("MkTitle", meterBox.transform, "Delivery Form by Entropy", 20.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform mkRt = mkTitle.GetComponent<RectTransform>();
            mkRt.anchorMin = new Vector2(0.06f, 0.78f);
            mkRt.anchorMax = new Vector2(0.94f, 0.94f);
            mkRt.offsetMin = Vector2.zero;
            mkRt.offsetMax = Vector2.zero;

            BuildDeliveryRow(meterBox.transform, DeliveryForm.Drink, "Ent < 42 • Drink Buff", 0.56f);
            BuildDeliveryRow(meterBox.transform, DeliveryForm.ThrowSplash, "Ent 42-69 • Splash AoE", 0.32f);
            BuildDeliveryRow(meterBox.transform, DeliveryForm.ClusterBomb, "Ent 70+ • Cloud / Bomb", 0.08f);

            BuildWaveLawCard(root.transform, UiSprites.WaveInPhase, "IN-PHASE (< 45 deg)", "x1.45 Potency + Frog Morph / Shield!", AlchemyPalette.EmeraldAction, 0.365f);
            BuildWaveLawCard(root.transform, UiSprites.WaveHybrid, "QUARTER-PHASE (45-135 deg)", "Dual Hybrid Effects Run Together", AlchemyPalette.ArcaneTeal, 0.220f);
            BuildWaveLawCard(root.transform, UiSprites.WaveAntiPhase, "ANTI-PHASE (135-180 deg)", "Paradox Inversion (Float / Withering)", AlchemyPalette.CoralAlert, 0.075f);

            return root;
        }

        private static void BuildDeliveryRow(Transform parent, DeliveryForm form, string label, float yMin)
        {
            Color icoTint = form == DeliveryForm.Drink ? AlchemyPalette.EmeraldAction : Color.white;
            UiFactory.CreateIcon("Ico_" + form, parent, UiSprites.GetDeliveryFormIcon(form), icoTint, new Vector2(0.05f, yMin), new Vector2(0.21f, yMin + 0.20f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txt = UiFactory.CreateTmpText("Lbl_" + form, parent, label, 18.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.24f, yMin);
            rt.anchorMax = new Vector2(0.96f, yMin + 0.20f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void BuildWaveLawCard(Transform parent, Sprite diagram, string title, string subtitle, Color badgeCol, float yMin)
        {
            GameObject card = UiFactory.CreatePanel("Wave_" + title, parent, AlchemyPalette.Parchment, new Vector2(0.535f, yMin), new Vector2(0.945f, yMin + 0.132f), Vector2.zero, Vector2.zero, true);
            UiFactory.CreateIcon("Diagram", card.transform, diagram, Color.white, new Vector2(0.03f, 0.10f), new Vector2(0.38f, 0.90f), Vector2.zero, Vector2.zero, false);

            GameObject badge = UiFactory.CreatePanel("Badge", card.transform, badgeCol, new Vector2(0.41f, 0.56f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true);
            TextMeshProUGUI bTxt = UiFactory.CreateTmpText("Title", badge.transform, title, 18.5f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform btRt = bTxt.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = Vector2.zero;
            btRt.offsetMax = Vector2.zero;

            TextMeshProUGUI sub = UiFactory.CreateTmpText("Sub", card.transform, subtitle, 18.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold);
            RectTransform sRt = sub.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.41f, 0.08f);
            sRt.anchorMax = new Vector2(0.97f, 0.52f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
        }

        private GameObject BuildStationsPage(Transform bookRoot)
        {
            GameObject root = CreateSpreadPageContainer("Page_Stations", bookRoot);

            UiFactory.CreateRibbonHeader("LeftStHdr", root.transform, "Hut Stations (Purify & Grind)", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.06f, 0.78f), new Vector2(0.46f, 0.855f), 22);
            UiFactory.CreateRibbonHeader("RightStHdr", root.transform, "Hut Stations (Distill & Press)", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.54f, 0.78f), new Vector2(0.94f, 0.855f), 22);

            BuildStationCard(root.transform, ProcessStationType.Ablution, "Ablution Basin", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Ablution), EssenceType.Vitalis, true, 0.545f);
            BuildStationCard(root.transform, ProcessStationType.Trituration, "Mortar & Pestle", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Trituration), EssenceType.Feral, true, 0.305f);
            BuildStationCard(root.transform, ProcessStationType.Calcination, "Crucible Furnace", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Calcination), EssenceType.Ignis, true, 0.065f);

            BuildStationCard(root.transform, ProcessStationType.Maceration, "Maceration Rack", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Maceration), EssenceType.Venom, false, 0.545f);
            BuildStationCard(root.transform, ProcessStationType.Distillation, "Alembic Still", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Distillation), EssenceType.Aether, false, 0.305f);
            BuildStationCard(root.transform, ProcessStationType.Crystallization, "Crystallizer Press", AlchemyGuideFormatter.GetStationPurposeTagline(ProcessStationType.Crystallization), EssenceType.Cryo, false, 0.065f);

            return root;
        }

        private static void BuildStationCard(Transform parent, ProcessStationType st, string title, string formula, EssenceType badgeEss, bool leftPage, float yMin)
        {
            float x0 = leftPage ? 0.055f : 0.535f;
            float x1 = leftPage ? 0.465f : 0.945f;
            GameObject card = UiFactory.CreatePanel("StCard_" + st, parent, AlchemyPalette.Parchment, new Vector2(x0, yMin), new Vector2(x1, yMin + 0.215f), Vector2.zero, Vector2.zero, true);

            UnityEngine.UI.Image ring = UiFactory.CreateIcon("Ring", card.transform, UiSprites.PortraitRing, Color.white, new Vector2(0.03f, 0.12f), new Vector2(0.28f, 0.88f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("St3D", ring.transform, UiSprites.GetStationIcon(st), Color.white, Vector2.zero, Vector2.one, new Vector2(8.0f, 8.0f), new Vector2(-8.0f, -8.0f));
            UiFactory.CreateIcon("Emblem", card.transform, UiSprites.GetEssenceEmblem(badgeEss), Color.white, new Vector2(0.22f, 0.10f), new Vector2(0.30f, 0.34f), Vector2.zero, Vector2.zero);

            TextMeshProUGUI t = UiFactory.CreateTmpText("Title", card.transform, title, 25.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform tRt = t.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.32f, 0.62f);
            tRt.anchorMax = new Vector2(0.96f, 0.90f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            TextMeshProUGUI body = UiFactory.CreateTmpText("Desc", card.transform, formula, 19.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
            RectTransform bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.32f, 0.08f);
            bRt.anchorMax = new Vector2(0.96f, 0.60f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
        }

        private GameObject BuildFieldGuidePage(Transform bookRoot)
        {
            GameObject root = CreateSpreadPageContainer("Page_FieldGuide", bookRoot);

            UiFactory.CreateRibbonHeader("LeftFgHdr", root.transform, "Herbarium & Bestiary", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.06f, 0.78f), new Vector2(0.46f, 0.855f), 22);
            UiFactory.CreateRibbonHeader("RightFgHdr", root.transform, "Habitat, Uses & Combos", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.54f, 0.78f), new Vector2(0.94f, 0.855f), 22);

            string[] catLabels = { "Herbs (8)", "Ores & Drops", "Monsters (5)" };
            for (int c = 0; c < 3; c++)
            {
                int capCat = c;
                float cx0 = 0.055f + c * 0.138f;
                UnityEngine.UI.Button cb = UiFactory.CreateButton("FgCat_" + c, root.transform, catLabels[c], c == 0 ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark, Color.white, () =>
                {
                    _fieldGuideCategory = capCat;
                    if (capCat == 0) _selectedFieldGuideKey = "Emberleaf";
                    else if (capCat == 1) _selectedFieldGuideKey = "IronOre";
                    else _selectedFieldGuideKey = "slime";
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
                    RefreshFieldGuidePage();
                }, 42.0f, 15.0f);
                RectTransform cbRt = cb.GetComponent<RectTransform>();
                cbRt.anchorMin = new Vector2(cx0, 0.695f);
                cbRt.anchorMax = new Vector2(cx0 + 0.132f, 0.758f);
                cbRt.offsetMin = Vector2.zero;
                cbRt.offsetMax = Vector2.zero;
                _fieldGuideCatBtns[c] = cb;
            }

            RectTransform fgScroll = UiFactory.CreateScrollColumn("FgScroll", root.transform, out _fieldGuideListContent);
            fgScroll.anchorMin = new Vector2(0.055f, 0.062f);
            fgScroll.anchorMax = new Vector2(0.465f, 0.680f);
            fgScroll.offsetMin = Vector2.zero;
            fgScroll.offsetMax = Vector2.zero;

            GameObject detailCard = UiFactory.CreatePanel("FgDetail", root.transform, AlchemyPalette.Parchment, new Vector2(0.535f, 0.062f), new Vector2(0.945f, 0.760f), Vector2.zero, Vector2.zero, true);
            _fieldGuideDetailRoot = detailCard.transform;

            RefreshFieldGuidePage();
            return root;
        }

        private void RefreshFieldGuidePage()
        {
            if (_fieldGuideListContent == null || _fieldGuideDetailRoot == null) return;

            for (int c = 0; c < _fieldGuideCatBtns.Length; c++)
            {
                if (_fieldGuideCatBtns[c] == null) continue;
                bool activeCat = c == _fieldGuideCategory;
                UnityEngine.UI.Image img = _fieldGuideCatBtns[c].GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.color = activeCat ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark;
                _fieldGuideCatBtns[c].transform.localScale = activeCat ? new Vector3(1.03f, 1.05f, 1.0f) : Vector3.one;
            }

            UiFactory.ClearChildren(_fieldGuideListContent);
            UiFactory.ClearChildren(_fieldGuideDetailRoot);

            if (_fieldGuideCategory == 2)
            {
                var beasts = AlchemyGuideFormatter.GetAllBestiaryEntries();
                BestiaryEntry selectedBeast = null;
                for (int i = 0; i < beasts.Count; i++)
                {
                    BestiaryEntry b = beasts[i];
                    if (selectedBeast == null || string.Equals(b.Key, _selectedFieldGuideKey, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedBeast = b;
                    }
                    bool isSel = string.Equals(b.Key, _selectedFieldGuideKey, StringComparison.OrdinalIgnoreCase);
                    UiFactory.CreateButton(
                        "BeastBtn_" + b.Key,
                        _fieldGuideListContent,
                        string.Format("{0}\n{1}", b.Name, b.StatsSummary),
                        isSel ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                        AlchemyPalette.InkDark,
                        () =>
                        {
                            _selectedFieldGuideKey = b.Key;
                            RefreshFieldGuidePage();
                        },
                        72.0f,
                        17.0f,
                        UiSprites.GetCreatureIcon(b.Key)
                    );
                }
                if (selectedBeast != null) RenderBestiaryDetail(selectedBeast);
                return;
            }

            var guides = AlchemyGuideFormatter.GetAllIngredientGuides();
            IngredientGuideEntry selectedIng = null;
            for (int i = 0; i < guides.Count; i++)
            {
                IngredientGuideEntry entry = guides[i];
                bool isHerb = string.Equals(entry.Category, "Herb", StringComparison.OrdinalIgnoreCase);
                if (_fieldGuideCategory == 0 && !isHerb) continue;
                if (_fieldGuideCategory == 1 && isHerb) continue;

                if (selectedIng == null || string.Equals(entry.Id, _selectedFieldGuideKey, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIng = entry;
                }
                bool isSel = string.Equals(entry.Id, _selectedFieldGuideKey, StringComparison.OrdinalIgnoreCase);
                UiFactory.CreateButton(
                    "IngBtn_" + entry.Id,
                    _fieldGuideListContent,
                    string.Format("{0}\n{1}  •  {2}", entry.DisplayName, entry.RoleBadge, entry.ShortHabitatTag),
                    isSel ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                    AlchemyPalette.InkDark,
                    () =>
                    {
                        _selectedFieldGuideKey = entry.Id;
                        RefreshFieldGuidePage();
                    },
                    72.0f,
                    16.5f,
                    UiSprites.GetResourceIconById(entry.Id, entry.DisplayName, entry.IsMutatedIcon)
                );
            }

            if (selectedIng != null) RenderIngredientGuideDetail(selectedIng);
        }

        private void RenderIngredientGuideDetail(IngredientGuideEntry entry)
        {
            UnityEngine.UI.Image ring = UiFactory.CreateIcon("DetRing", _fieldGuideDetailRoot, UiSprites.PortraitRing, Color.white, new Vector2(0.03f, 0.72f), new Vector2(0.24f, 0.96f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("DetIcon", ring.transform, UiSprites.GetResourceIconById(entry.Id, entry.DisplayName, entry.IsMutatedIcon), Color.white, Vector2.zero, Vector2.one, new Vector2(8.0f, 8.0f), new Vector2(-8.0f, -8.0f));
            UiFactory.CreateIcon("DetEss", _fieldGuideDetailRoot, UiSprites.GetEssenceEmblem(entry.PrimaryEssence), Color.white, new Vector2(0.18f, 0.71f), new Vector2(0.26f, 0.82f), Vector2.zero, Vector2.zero);

            TextMeshProUGUI titleTxt = UiFactory.CreateTmpText("DetTitle", _fieldGuideDetailRoot, entry.DisplayName, 25.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform tRt = titleTxt.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.27f, 0.83f);
            tRt.anchorMax = new Vector2(0.96f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            UiFactory.CreateStatusPill("DetRole", _fieldGuideDetailRoot, entry.RoleBadge, AlchemyPalette.ForEssence(entry.PrimaryEssence), Color.white, new Vector2(0.27f, 0.72f), new Vector2(0.96f, 0.81f), 15.5f);

            GameObject habCard = UiFactory.CreatePanel("HabCard", _fieldGuideDetailRoot, AlchemyPalette.ParchmentDark, new Vector2(0.03f, 0.545f), new Vector2(0.97f, 0.695f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI habTxt = UiFactory.CreateTmpText("HabTxt", habCard.transform, "Habitat: " + entry.HabitatLocation, 16.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform hRt = habTxt.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.03f, 0.05f);
            hRt.anchorMax = new Vector2(0.97f, 0.95f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            GameObject useCard = UiFactory.CreatePanel("UseCard", _fieldGuideDetailRoot, new Color(0.95f, 0.90f, 0.78f, 1.0f), new Vector2(0.03f, 0.355f), new Vector2(0.97f, 0.530f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI useTxt = UiFactory.CreateTmpText("UseTxt", useCard.transform, "Potion Uses: " + entry.PotionUses + "\nTip: " + entry.StationTip, 15.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform uRt = useTxt.GetComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0.03f, 0.05f);
            uRt.anchorMax = new Vector2(0.97f, 0.95f);
            uRt.offsetMin = Vector2.zero;
            uRt.offsetMax = Vector2.zero;

            TextMeshProUGUI comboHdr = UiFactory.CreateTmpText("ComboHdr", _fieldGuideDetailRoot, "If Combined With... (1-Click Cauldron Combo)", 17.5f, AlchemyPalette.GoldDeep, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform chRt = comboHdr.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.03f, 0.288f);
            chRt.anchorMax = new Vector2(0.97f, 0.345f);
            chRt.offsetMin = Vector2.zero;
            chRt.offsetMax = Vector2.zero;

            if (entry.Combos == null || entry.Combos.Length == 0) return;
            int count = Math.Min(2, entry.Combos.Length);
            for (int i = 0; i < count; i++)
            {
                ComboHintEntry combo = entry.Combos[i];
                float y1 = 0.278f - i * 0.132f;
                float y0 = y1 - 0.120f;
                GameObject cCard = UiFactory.CreatePanel("Combo_" + i, _fieldGuideDetailRoot, AlchemyPalette.ParchmentDark, new Vector2(0.03f, y0), new Vector2(0.97f, y1), Vector2.zero, Vector2.zero, true);

                UiFactory.CreateIcon("PartIco", cCard.transform, UiSprites.GetResourceIconById(combo.PartnerId), Color.white, new Vector2(0.015f, 0.12f), new Vector2(0.13f, 0.88f), Vector2.zero, Vector2.zero);

                TextMeshProUGUI cTxt = UiFactory.CreateTmpText("CTxt", cCard.transform, string.Format("+ {0} -> {1}\n{2}", combo.PartnerName, combo.ResultName, combo.OutcomeSummary), 15.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
                RectTransform cRt = cTxt.GetComponent<RectTransform>();
                cRt.anchorMin = new Vector2(0.15f, 0.06f);
                cRt.anchorMax = new Vector2(0.73f, 0.94f);
                cRt.offsetMin = Vector2.zero;
                cRt.offsetMax = Vector2.zero;

                string resolvedBase = string.IsNullOrEmpty(combo.BaseFluidId) ? "PureWater" : combo.BaseFluidId;
                bool entryIsBaseFluid = string.Equals(entry.Id, resolvedBase, StringComparison.OrdinalIgnoreCase);
                StarterRecipeEntry quickRecipe = new StarterRecipeEntry
                {
                    Title = combo.ResultName,
                    BaseFluidId = resolvedBase,
                    IngredientA = entryIsBaseFluid ? combo.PartnerId : entry.Id,
                    IngredientB = entryIsBaseFluid ? string.Empty : combo.PartnerId,
                    IngredientC = string.Empty,
                    TargetHeat = combo.TargetHeat,
                    TargetStir = combo.TargetStir,
                    PrepNote = combo.ResultName,
                    PlainOutcome = combo.OutcomeSummary,
                    CombatTip = combo.OutcomeSummary
                };
                UnityEngine.UI.Button loadBtn = UiFactory.CreateButton("LoadCombo_" + i, cCard.transform, "Load Combo", AlchemyPalette.EmeraldAction, Color.white, () =>
                {
                    _hub?.ClearPendingReturnToBrewing();
                    if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
                    _hub?.SetModalOpen("Grimoire", false);
                    _hub?.RequestQuickLoadRecipe(quickRecipe);
                }, 36.0f, 14.0f);
                RectTransform lbRt = loadBtn.GetComponent<RectTransform>();
                lbRt.anchorMin = new Vector2(0.75f, 0.16f);
                lbRt.anchorMax = new Vector2(0.985f, 0.84f);
                lbRt.offsetMin = Vector2.zero;
                lbRt.offsetMax = Vector2.zero;
            }
        }

        private void RenderBestiaryDetail(BestiaryEntry beast)
        {
            UnityEngine.UI.Image ring = UiFactory.CreateIcon("BeastRing", _fieldGuideDetailRoot, UiSprites.PortraitRing, Color.white, new Vector2(0.03f, 0.69f), new Vector2(0.26f, 0.95f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("BeastIcon", ring.transform, UiSprites.GetCreatureIcon(beast.Key), Color.white, Vector2.zero, Vector2.one, new Vector2(8.0f, 8.0f), new Vector2(-8.0f, -8.0f));
            UiFactory.CreateIcon("BeastEss", _fieldGuideDetailRoot, UiSprites.GetEssenceEmblem(beast.AccentEssence), Color.white, new Vector2(0.87f, 0.82f), new Vector2(0.97f, 0.96f), Vector2.zero, Vector2.zero);

            TextMeshProUGUI titleTxt = UiFactory.CreateTmpText("BeastName", _fieldGuideDetailRoot, beast.Name, 26.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform tRt = titleTxt.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.29f, 0.82f);
            tRt.anchorMax = new Vector2(0.85f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            UiFactory.CreateStatusPill("BeastStats", _fieldGuideDetailRoot, beast.StatsSummary, AlchemyPalette.ForEssence(beast.AccentEssence), Color.white, new Vector2(0.29f, 0.70f), new Vector2(0.96f, 0.80f), 16.0f);

            GameObject habCard = UiFactory.CreatePanel("BeastHab", _fieldGuideDetailRoot, AlchemyPalette.ParchmentDark, new Vector2(0.03f, 0.49f), new Vector2(0.97f, 0.66f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI habTxt = UiFactory.CreateTmpText("HT", habCard.transform, beast.HabitatLocation, 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform hRt = habTxt.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.03f, 0.06f);
            hRt.anchorMax = new Vector2(0.97f, 0.94f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            GameObject dropCard = UiFactory.CreatePanel("BeastDrop", _fieldGuideDetailRoot, new Color(0.95f, 0.90f, 0.78f, 1.0f), new Vector2(0.03f, 0.29f), new Vector2(0.97f, 0.46f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI dropTxt = UiFactory.CreateTmpText("DT", dropCard.transform, beast.DropsSummary, 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform dRt = dropTxt.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.03f, 0.06f);
            dRt.anchorMax = new Vector2(0.97f, 0.94f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;

            GameObject stratCard = UiFactory.CreatePanel("BeastStrat", _fieldGuideDetailRoot, AlchemyPalette.ParchmentDark, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.26f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI stratTxt = UiFactory.CreateTmpText("ST", stratCard.transform, "Combat Strategy & Weakness:\n" + beast.BehaviorAndWeakness, 17.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform sRt = stratTxt.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.03f, 0.06f);
            sRt.anchorMax = new Vector2(0.97f, 0.94f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
        }

        private GameObject BuildDiscoveriesPage(Transform bookRoot)
        {
            GameObject root = CreateSpreadPageContainer("Page_Discoveries", bookRoot);

            UiFactory.CreateRibbonHeader("LeftDiscHdr", root.transform, "Discovered Formulas", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.06f, 0.78f), new Vector2(0.46f, 0.855f), 24);
            UiFactory.CreateRibbonHeader("RightDiscHdr", root.transform, "Formula Showcase", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.54f, 0.78f), new Vector2(0.94f, 0.855f), 24);

            RectTransform jScroll = UiFactory.CreateScrollColumn("JournalScroll", root.transform, out _journalListContent);
            jScroll.anchorMin = new Vector2(0.055f, 0.065f);
            jScroll.anchorMax = new Vector2(0.465f, 0.76f);
            jScroll.offsetMin = Vector2.zero;
            jScroll.offsetMax = Vector2.zero;

            GameObject showcase = UiFactory.CreatePanel("ShowcaseCard", root.transform, AlchemyPalette.Parchment, new Vector2(0.535f, 0.065f), new Vector2(0.945f, 0.76f), Vector2.zero, Vector2.zero, true);
            _journalShowcaseRoot = showcase.transform;

            return root;
        }

        private static GameObject CreateSpreadPageContainer(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private void BuildMerchantPanel(Transform canvasTransform)
        {
            _merchantPanel = UiFactory.CreateCedarFramedPanel(
                "MerchantDock",
                canvasTransform,
                new Vector2(0.45f, 0.04f),
                new Vector2(0.985f, 0.96f)
            );
            Transform mInner = _merchantPanel.transform.Find("InnerParchment");

            UnityEngine.UI.Image mRing = UiFactory.CreateIcon("MerchantRing", mInner, UiSprites.PortraitRing, Color.white, new Vector2(0.025f, 0.86f), new Vector2(0.14f, 0.98f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("MerchantPort", mRing.transform, UiSprites.MerchantPortrait, Color.white, Vector2.zero, Vector2.one, new Vector2(7.0f, 7.0f), new Vector2(-7.0f, -7.0f));

            UiFactory.CreateRibbonHeader("MerchRibbon", mInner, "Wandering Alchemist Caravan", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.15f, 0.905f), new Vector2(0.76f, 0.975f), 26);

            UiFactory.CreateIcon("CoinIco", mInner, UiSprites.CoinIcon, Color.white, new Vector2(0.16f, 0.855f), new Vector2(0.21f, 0.898f), Vector2.zero, Vector2.zero);
            _merchantGoldText = UiFactory.CreateTmpText("MerchGold", mInner, "80g", 21.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform mgRt = _merchantGoldText.GetComponent<RectTransform>();
            mgRt.anchorMin = new Vector2(0.22f, 0.855f);
            mgRt.anchorMax = new Vector2(0.38f, 0.898f);
            mgRt.offsetMin = Vector2.zero;
            mgRt.offsetMax = Vector2.zero;

            UiFactory.CreateIcon("VialIco", mInner, UiSprites.VialIcon, Color.white, new Vector2(0.40f, 0.855f), new Vector2(0.45f, 0.898f), Vector2.zero, Vector2.zero);
            _merchantVialText = UiFactory.CreateTmpText("MerchVials", mInner, "Vials: 8", 21.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform mvRt = _merchantVialText.GetComponent<RectTransform>();
            mvRt.anchorMin = new Vector2(0.46f, 0.855f);
            mvRt.anchorMax = new Vector2(0.74f, 0.898f);
            mvRt.offsetMin = Vector2.zero;
            mvRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button mClose = UiFactory.CreateButton("CloseMerchant", mInner, "Close", AlchemyPalette.CoralAlert, Color.white, CloseAll, 48.0f, 20.0f);
            RectTransform mcRt = mClose.GetComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0.78f, 0.905f);
            mcRt.anchorMax = new Vector2(0.975f, 0.975f);
            mcRt.offsetMin = Vector2.zero;
            mcRt.offsetMax = Vector2.zero;

            GameObject contractBox = UiFactory.CreatePanel("ContractBox", mInner, AlchemyPalette.ParchmentDark, new Vector2(0.025f, 0.675f), new Vector2(0.975f, 0.845f), Vector2.zero, Vector2.zero, true);
            _contractEssenceImg = UiFactory.CreateIcon("ContractEss", contractBox.transform, UiSprites.GetEssenceEmblem(EssenceType.Aether), Color.white, new Vector2(0.02f, 0.18f), new Vector2(0.14f, 0.82f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("ContractSeal", contractBox.transform, UiSprites.WaxSeal, Color.white, new Vector2(0.10f, 0.10f), new Vector2(0.18f, 0.44f), Vector2.zero, Vector2.zero);

            _contractTitleText = UiFactory.CreateTmpText("ContractTitle", contractBox.transform, "Day 1 Daily Request", 20.5f, AlchemyPalette.GoldDeep, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            _contractTitleText.enableAutoSizing = true;
            _contractTitleText.fontSizeMin = 13.5f;
            _contractTitleText.fontSizeMax = 19.5f;
            RectTransform ctRt = _contractTitleText.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0.19f, 0.58f);
            ctRt.anchorMax = new Vector2(0.725f, 0.92f);
            ctRt.offsetMin = Vector2.zero;
            ctRt.offsetMax = Vector2.zero;

            _contractReqText = UiFactory.CreateTmpText("ContractReq", contractBox.transform, "", 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
            RectTransform crRt = _contractReqText.GetComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0.19f, 0.08f);
            crRt.anchorMax = new Vector2(0.725f, 0.56f);
            crRt.offsetMin = Vector2.zero;
            crRt.offsetMax = Vector2.zero;

            _refreshContractBtn = UiFactory.CreateButton("RefreshContract", contractBox.transform, "Refresh (15g)", AlchemyPalette.ArcaneTeal, Color.white, () =>
            {
                if (_hub != null && _hub.TryPaidRefreshContract(15))
                {
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CoinClink, 0.06f);
                    RefreshMerchantUi();
                }
                else
                {
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                }
            }, 54.0f, 16.5f);
            RectTransform ncbRt = _refreshContractBtn.GetComponent<RectTransform>();
            ncbRt.anchorMin = new Vector2(0.74f, 0.20f);
            ncbRt.anchorMax = new Vector2(0.975f, 0.80f);
            ncbRt.offsetMin = Vector2.zero;
            ncbRt.offsetMax = Vector2.zero;

            _sellPotionsTabBtn = UiFactory.CreateButton("SellTabPotions", mInner, "Sell Potions", AlchemyPalette.EmeraldAction, Color.white, () =>
            {
                _merchantSellTab = 0;
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
                RefreshMerchantUi();
            }, 42.0f, 16.0f);
            RectTransform spRt = _sellPotionsTabBtn.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.025f, 0.610f);
            spRt.anchorMax = new Vector2(0.253f, 0.662f);
            spRt.offsetMin = Vector2.zero;
            spRt.offsetMax = Vector2.zero;

            _sellReagentsTabBtn = UiFactory.CreateButton("SellTabReagents", mInner, "Sell Reagents", AlchemyPalette.CedarDark, AlchemyPalette.Parchment, () =>
            {
                _merchantSellTab = 1;
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
                RefreshMerchantUi();
            }, 42.0f, 16.0f);
            RectTransform srTabRt = _sellReagentsTabBtn.GetComponent<RectTransform>();
            srTabRt.anchorMin = new Vector2(0.262f, 0.610f);
            srTabRt.anchorMax = new Vector2(0.490f, 0.662f);
            srTabRt.offsetMin = Vector2.zero;
            srTabRt.offsetMax = Vector2.zero;

            RectTransform sellScroll = UiFactory.CreateScrollColumn("SellPotions", mInner, out _sellListContent);
            sellScroll.anchorMin = new Vector2(0.025f, 0.03f);
            sellScroll.anchorMax = new Vector2(0.49f, 0.600f);
            sellScroll.offsetMin = Vector2.zero;
            sellScroll.offsetMax = Vector2.zero;

            RectTransform shopScroll = UiFactory.CreateScrollColumn("BuyShop", mInner, out _shopListContent);
            shopScroll.anchorMin = new Vector2(0.51f, 0.03f);
            shopScroll.anchorMax = new Vector2(0.975f, 0.662f);
            shopScroll.offsetMin = Vector2.zero;
            shopScroll.offsetMax = Vector2.zero;

            _merchantPanel.SetActive(false);
        }

        private void ToggleGrimoire()
        {
            if (_grimoireBackdrop != null && _grimoireBackdrop.activeSelf)
            {
                CloseGrimoireAndRestoreIfPending();
                return;
            }
            if (_hub != null && (_hub.ShellState != GameShellState.Playing || _hub.IsCutsceneActive || _hub.IsNonClosableShellModalOpen))
            {
                return;
            }
            OpenGrimoire();
        }

        private void OpenGrimoire()
        {
            if (_hub != null && _hub.IsModalOpen("Cauldron"))
            {
                _hub.PendingReturnToCauldron = true;
                _hub.PendingReturnToStation = false;
                _hub.RequestHideWorkstationsPreservingState();
            }
            else if (_hub != null && _hub.IsModalOpen("Station"))
            {
                _hub.PendingReturnToStation = true;
                _hub.PendingReturnToCauldron = false;
                _hub.RequestHideWorkstationsPreservingState();
            }
            else
            {
                _hub?.RequestCloseAllPanels();
            }
            _hub?.SetModalOpen("Grimoire", true);
            if (_merchantPanel != null) _merchantPanel.SetActive(false);
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(true);
            SelectGrimoireTab(0);
        }

        private void CloseGrimoireAndRestoreIfPending()
        {
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
            _hub?.SetModalOpen("Grimoire", false);

            if (_hub != null && _hub.RequestRestoreAfterBookIfPending())
            {
                return;
            }

            if (_hub == null || !_hub.IsModalUiOpen)
            {
                ThirdPersonOrbitCamera cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
                cam?.ExitFocus();
            }
        }

        private void SelectGrimoireTab(int tabIdx, bool playSfx = true)
        {
            _activeGrimoireTab = tabIdx;
            if (playSfx)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PageFlip, 0.06f);
            }
            for (int i = 0; i < _tabViews.Length; i++)
            {
                if (_tabViews[i] != null) _tabViews[i].SetActive(i == tabIdx);
                if (_tabButtons[i] != null)
                {
                    _tabButtons[i].transform.localScale = i == tabIdx ? new Vector3(1.04f, 1.07f, 1.0f) : Vector3.one;
                }
            }
            if (tabIdx == 0) RefreshRecipesPage();
            if (tabIdx == 3) RefreshFieldGuidePage();
            if (tabIdx == 4) RefreshJournalList();
        }

        private void RefreshJournalList()
        {
            UiFactory.ClearChildren(_journalListContent);
            UiFactory.ClearChildren(_journalShowcaseRoot);

            if (_hub == null || _hub.Inventory.Journal.Entries.Count == 0)
            {
                TextMeshProUGUI emptyJ = UiFactory.CreateTmpText("EmptyJ", _journalListContent, "No formulas discovered yet!\nBrew any combination at your Cauldron.", 21.0f, AlchemyPalette.InkMuted, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                emptyJ.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 84.0f);
                emptyJ.gameObject.AddComponent<LayoutElement>().preferredHeight = 84.0f;
                UiFactory.CreateIcon("ShowcaseCauldron", _journalShowcaseRoot, UiSprites.CauldronIcon, Color.white, new Vector2(0.25f, 0.36f), new Vector2(0.75f, 0.84f), Vector2.zero, Vector2.zero);
                TextMeshProUGUI tip = UiFactory.CreateTmpText("EmptyTip", _journalShowcaseRoot, "Each unique phase relation & potion formula appears here with its flask crest and seal.", 20.5f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                RectTransform tRt = tip.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.10f, 0.10f);
                tRt.anchorMax = new Vector2(0.90f, 0.34f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                return;
            }

            List<DiscoveryEntry> sortedEntries = new List<DiscoveryEntry>();
            foreach (KeyValuePair<string, DiscoveryEntry> kvp in _hub.Inventory.Journal.Entries)
            {
                if (kvp.Value != null) sortedEntries.Add(kvp.Value);
            }
            sortedEntries.Sort((a, b) =>
            {
                int favCmp = b.IsFavorite.CompareTo(a.IsFavorite);
                if (favCmp != 0) return favCmp;
                int brewCmp = b.BrewCount.CompareTo(a.BrewCount);
                if (brewCmp != 0) return brewCmp;
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });

            DiscoveryEntry selectedEntry = null;
            for (int i = 0; i < sortedEntries.Count; i++)
            {
                if (sortedEntries[i].SignatureHash == _selectedJournalHash)
                {
                    selectedEntry = sortedEntries[i];
                    break;
                }
            }
            if (selectedEntry == null && sortedEntries.Count > 0)
            {
                selectedEntry = sortedEntries[0];
                _selectedJournalHash = selectedEntry.SignatureHash;
            }

            string pinnedSig = _hub.PinnedRecipeSignature ?? string.Empty;
            for (int i = 0; i < sortedEntries.Count; i++)
            {
                DiscoveryEntry entry = sortedEntries[i];
                bool isSel = selectedEntry == entry;
                bool isPinned = !string.IsNullOrEmpty(pinnedSig) && string.Equals(pinnedSig, entry.SignatureHash, StringComparison.Ordinal);
                string favPrefix = entry.IsFavorite ? "* " : string.Empty;
                string pinTag = isPinned ? "  [PIN]" : string.Empty;

                UnityEngine.UI.Button btn = UiFactory.CreateButton(
                    "Entry_" + entry.SignatureHash,
                    _journalListContent,
                    string.Format("{0}{1}{2}\nBrewed x{3}  •  {4}", favPrefix, entry.DisplayName, pinTag, entry.BrewCount, entry.DeliveryForm),
                    isSel ? AlchemyPalette.GoldAccent : AlchemyPalette.Parchment,
                    AlchemyPalette.InkDark,
                    () =>
                    {
                        _selectedJournalHash = entry.SignatureHash;
                        RefreshJournalList();
                    },
                    78.0f,
                    18.0f,
                    UiSprites.FlaskLiquid,
                    AlchemyPalette.ForEssence(entry.PrimaryEssence)
                );
                UiFactory.CreateIcon("GlassOverlay", btn.transform, UiSprites.FlaskGlass, Color.white, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f), new Vector2(8.0f, -31.0f), new Vector2(70.0f, 31.0f));
            }

            if (selectedEntry != null)
            {
                RenderJournalShowcase(selectedEntry);
            }
        }

        private void RenderJournalShowcase(DiscoveryEntry entry)
        {
            Color essCol = AlchemyPalette.ForEssence(entry.PrimaryEssence);
            GameObject flask = UiFactory.CreateLayeredPotionFlask("BigFlask", _journalShowcaseRoot, essCol, true);
            RectTransform fRt = flask.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.34f, 0.58f);
            fRt.anchorMax = new Vector2(0.66f, 0.94f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            UiFactory.CreateIcon("Seal", _journalShowcaseRoot, UiSprites.WaxSeal, Color.white, new Vector2(0.78f, 0.72f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("Ess", _journalShowcaseRoot, UiSprites.GetEssenceEmblem(entry.PrimaryEssence), Color.white, new Vector2(0.05f, 0.72f), new Vector2(0.22f, 0.94f), Vector2.zero, Vector2.zero);

            bool isPinned = _hub != null && string.Equals(_hub.PinnedRecipeSignature, entry.SignatureHash, StringComparison.Ordinal);
            if (isPinned || entry.IsFavorite)
            {
                string statusText = isPinned && entry.IsFavorite ? "* PINNED" : (isPinned ? "PINNED" : "* FAVORITE");
                Color statusCol = isPinned ? AlchemyPalette.ArcaneTeal : AlchemyPalette.GoldDeep;
                UiFactory.CreateStatusPill("DiscStatusPill", _journalShowcaseRoot, statusText, statusCol, Color.white, new Vector2(0.70f, 0.59f), new Vector2(0.96f, 0.68f), 13.5f);
            }

            TextMeshProUGUI title = UiFactory.CreateTmpText("Title", _journalShowcaseRoot, entry.DisplayName, 24.0f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.Display, false);
            RectTransform tRt = title.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.05f, 0.46f);
            tRt.anchorMax = new Vector2(0.95f, 0.57f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            GameObject compBox = UiFactory.CreatePanel("CompositionBox", _journalShowcaseRoot, AlchemyPalette.ParchmentDark, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.45f), Vector2.zero, Vector2.zero, false);
            string compSummary;
            bool hasComp = !string.IsNullOrEmpty(entry.BaseLiquidId) || (entry.ReagentIds != null && entry.ReagentIds.Count > 0);
            if (hasComp)
            {
                string basePart = string.IsNullOrEmpty(entry.BaseLiquidId) ? "Any Base" : entry.BaseLiquidId;
                string reagPart = entry.ReagentIds != null && entry.ReagentIds.Count > 0
                    ? string.Join(" + ", entry.ReagentIds)
                    : "None";
                compSummary = string.Format("Formula: {0} + {1}\n{2}  •  {3}  •  {4}", basePart, reagPart, entry.Heat, entry.Stir, entry.DeliveryForm);
            }
            else
            {
                compSummary = string.Format("Formula: Legacy Discovery (brew once to save ingredients)\nDelivery Form: {0}", entry.DeliveryForm);
            }
            TextMeshProUGUI compTxt = UiFactory.CreateTmpText("CompTxt", compBox.transform, compSummary, 16.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform compRt = compTxt.GetComponent<RectTransform>();
            compRt.anchorMin = Vector2.zero;
            compRt.anchorMax = Vector2.one;
            compRt.offsetMin = new Vector2(12.0f, 4.0f);
            compRt.offsetMax = new Vector2(-12.0f, -4.0f);

            string steps = entry.ProcessLog != null && entry.ProcessLog.Count > 0 ? string.Join(" -> ", entry.ProcessLog) : "Raw Blend";
            TextMeshProUGUI details = UiFactory.CreateTmpText(
                "Details",
                _journalShowcaseRoot,
                string.Format("Dominant Essence: {0}  •  Brewed x{1}\nProcess Chain: {2}", entry.PrimaryEssence, entry.BrewCount, steps),
                16.0f,
                AlchemyPalette.InkMuted,
                TextAlignmentOptions.TopLeft,
                AlchemyFontStyle.BodyBold,
                true
            );
            RectTransform dRt = details.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.06f, 0.16f);
            dRt.anchorMax = new Vector2(0.94f, 0.29f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button loadBtn = UiFactory.CreateButton("LoadDiscBtn", _journalShowcaseRoot, "Load in Pot", AlchemyPalette.EmeraldAction, Color.white, () =>
            {
                _hub?.ClearPendingReturnToBrewing();
                if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
                _hub?.SetModalOpen("Grimoire", false);
                _hub?.RequestLoadDiscoveryRecipe(entry);
            }, 46.0f, 16.5f);
            RectTransform ldRt = loadBtn.GetComponent<RectTransform>();
            ldRt.anchorMin = new Vector2(0.05f, 0.03f);
            ldRt.anchorMax = new Vector2(0.43f, 0.14f);
            ldRt.offsetMin = Vector2.zero;
            ldRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pinBtn = UiFactory.CreateButton("PinDiscBtn", _journalShowcaseRoot, isPinned ? "Pinned" : "Pin", isPinned ? AlchemyPalette.ArcaneTeal : AlchemyPalette.CedarFrame, Color.white, () =>
            {
                _hub?.TogglePinRecipe(entry.SignatureHash);
                RefreshJournalList();
            }, 46.0f, 16.5f);
            RectTransform pnRt = pinBtn.GetComponent<RectTransform>();
            pnRt.anchorMin = new Vector2(0.45f, 0.03f);
            pnRt.anchorMax = new Vector2(0.70f, 0.14f);
            pnRt.offsetMin = Vector2.zero;
            pnRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button favBtn = UiFactory.CreateButton("FavDiscBtn", _journalShowcaseRoot, entry.IsFavorite ? "* Fav" : "Fav", entry.IsFavorite ? AlchemyPalette.GoldDeep : AlchemyPalette.CedarDark, Color.white, () =>
            {
                _hub?.Inventory.Journal.ToggleFavorite(entry.SignatureHash);
                RefreshJournalList();
            }, 46.0f, 16.5f);
            RectTransform fvRt = favBtn.GetComponent<RectTransform>();
            fvRt.anchorMin = new Vector2(0.72f, 0.03f);
            fvRt.anchorMax = new Vector2(0.95f, 0.14f);
            fvRt.offsetMin = Vector2.zero;
            fvRt.offsetMax = Vector2.zero;
        }

        private void OpenMerchant(Transform focusTarget)
        {
            _hub?.RequestClosePanelsPreservingFocus();
            _hub?.SetModalOpen("Merchant", true);
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
            if (_merchantPanel != null) _merchantPanel.SetActive(true);
            RefreshMerchantUi();
        }

        private void RefreshMerchantUi()
        {
            if (_hub == null) return;
            _merchantGoldText.text = _hub.Inventory.Gold + "g";
            _merchantVialText.text = "Vials: " + _hub.Inventory.EmptyVials;

            int boardDay = Math.Max(1, _hub.DailyContractSeedDay);
            bool completedToday = _hub.DailyContractCompletedToday;
            MerchantContractSO contractSo = _hub.GetActiveContractAsset();
            MerchantContractCriteria criteria = completedToday ? null : _hub.GetActiveContractCriteria();

            if (completedToday)
            {
                _contractEssenceImg.sprite = UiSprites.WaxSeal;
                _contractTitleText.text = string.Format("Day {0} Daily Request — Completed!", boardDay);
                _contractTitleText.color = AlchemyPalette.EmeraldAction;
                _contractReqText.text = "Completed Today - Refresh for 15g or sleep for tomorrow's board.";
            }
            else if (contractSo != null && criteria != null)
            {
                _contractEssenceImg.sprite = UiSprites.GetEssenceEmblem(criteria.RequiredEssence);
                _contractTitleText.text = string.Format("Day {0} Request: {1} (+{2}g)", boardDay, contractSo.Title, contractSo.RewardBonusGold);
                _contractTitleText.color = AlchemyPalette.GoldDeep;
                _contractReqText.text = string.Format(
                    "\"{0}\"\nNeeds >= {1:0} {2}, Coh >= {3:0}{4}",
                    contractSo.RequestDescription,
                    criteria.MinEssenceAmount,
                    criteria.RequiredEssence,
                    criteria.MinCoherence,
                    criteria.EnforceDeliveryForm ? ", " + criteria.RequiredForm : ""
                );
            }
            else
            {
                _contractEssenceImg.sprite = UiSprites.CoinIcon;
                _contractTitleText.text = string.Format("Day {0} Open Appraisal", boardDay);
                _contractTitleText.color = AlchemyPalette.GoldDeep;
                _contractReqText.text = "Sell any custom potion for Dynamic Appraisal + First-Discovery x2 Bonus!";
            }

            if (_refreshContractBtn != null)
            {
                bool canAffordRefresh = _hub.Inventory.Gold >= 15;
                UnityEngine.UI.Image rcImg = _refreshContractBtn.GetComponent<UnityEngine.UI.Image>();
                if (rcImg != null) rcImg.color = canAffordRefresh ? AlchemyPalette.ArcaneTeal : AlchemyPalette.CedarDark;
            }

            UpdateMerchantSellTabsVisuals();

            UiFactory.ClearChildren(_sellListContent);
            if (_merchantSellTab == 0)
            {
                RenderMerchantSellPotions(criteria);
            }
            else
            {
                RenderMerchantSellReagents();
            }

            UiFactory.ClearChildren(_shopListContent);
            TextMeshProUGUI shopHdr = UiFactory.CreateTmpText("ShopHdr", _shopListContent, "Upgrades & Supplies", 21.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            shopHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 32.0f);
            shopHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 32.0f;
            if (_hub.Database != null && _hub.Database.ShopItems != null)
            {
                foreach (ShopItemSO item in _hub.Database.ShopItems)
                {
                    if (item == null) continue;
                    ShopItemSO shopItem = item;
                    bool ownedUpgrade = IsShopUpgradeOwned(shopItem);
                    string btnLabel = ownedUpgrade
                        ? "[OWNED] " + shopItem.DisplayName
                        : string.Format("{0} ({1}g)\n{2}", shopItem.DisplayName, shopItem.PriceGold, shopItem.Description);

                    Sprite itemIcon = GetShopItemIcon(shopItem);
                    UnityEngine.UI.Button buyBtn = UiFactory.CreateButton(
                        "Buy_" + shopItem.ItemId,
                        _shopListContent,
                        btnLabel,
                        ownedUpgrade ? AlchemyPalette.EmeraldAction : AlchemyPalette.Parchment,
                        ownedUpgrade ? Color.white : AlchemyPalette.InkDark,
                        () => PurchaseShopItem(shopItem),
                        78.0f,
                        17.5f,
                        itemIcon
                    );
                    if (ownedUpgrade)
                    {
                        ColorBlock cb = buyBtn.colors;
                        cb.disabledColor = new Color(0.86f, 0.94f, 0.88f, 0.95f);
                        buyBtn.colors = cb;
                        buyBtn.interactable = false;
                    }
                }
            }
        }

        private void UpdateMerchantSellTabsVisuals()
        {
            if (_sellPotionsTabBtn != null)
            {
                bool active = _merchantSellTab == 0;
                UnityEngine.UI.Image img = _sellPotionsTabBtn.GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _sellPotionsTabBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.Parchment;
            }
            if (_sellReagentsTabBtn != null)
            {
                bool active = _merchantSellTab == 1;
                UnityEngine.UI.Image img = _sellReagentsTabBtn.GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _sellReagentsTabBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.Parchment;
            }
        }

        private void RenderMerchantSellPotions(MerchantContractCriteria criteria)
        {
            TextMeshProUGUI sellHdr = UiFactory.CreateTmpText("SellHdr", _sellListContent, "Sell Brewed Potions", 20.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            sellHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 30.0f);
            sellHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 30.0f;
            if (_hub.Inventory.BrewedPotions.Count == 0)
            {
                TextMeshProUGUI noPot = UiFactory.CreateTmpText("NoPotions", _sellListContent, "No potions in belt.", 18.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
                noPot.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 46.0f);
                noPot.gameObject.AddComponent<LayoutElement>().preferredHeight = 46.0f;
                return;
            }

            for (int i = 0; i < _hub.Inventory.BrewedPotions.Count; i++)
            {
                int idx = i;
                BrewedPotionResult potion = _hub.Inventory.BrewedPotions[i];
                AppraisalQuote quote = MerchantAppraisalEngine.Appraise(potion, _hub.Inventory.AppraisedHashes, criteria);
                string bonusTag = quote.MatchesContract ? " [CONTRACT]" : (quote.IsFirstDiscovery ? " [NEW x2]" : "");
                string label = string.Format("{0}\nSell for {1}g{2}", potion.DisplayName, quote.TotalGold, bonusTag);
                Color liquidCol = Color.HSVToRGB(potion.DominantHue01, 0.85f, 1.0f);
                UnityEngine.UI.Button btn = UiFactory.CreateButton(
                    "Sell_" + i,
                    _sellListContent,
                    label,
                    quote.MatchesContract ? AlchemyPalette.EmeraldAction : AlchemyPalette.Parchment,
                    quote.MatchesContract ? Color.white : AlchemyPalette.InkDark,
                    () =>
                    {
                        BrewedPotionResult sold = _hub.Inventory.ConsumePotionAt(idx);
                        if (sold != null)
                        {
                            if (!string.IsNullOrEmpty(sold.SignatureHash))
                            {
                                _hub.Inventory.AppraisedHashes.Add(sold.SignatureHash);
                            }
                            _hub.Inventory.AddGold(quote.TotalGold);
                            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CoinClink, 0.06f);
                            _hub.PostToast("Sold " + sold.DisplayName + " for " + quote.TotalGold + "g!");
                            if (quote.MatchesContract)
                            {
                                _hub.Inventory.ContractsCompleted++;
                                _hub.NotifyContractFulfilled(quote.ContractBonus, _hub.Inventory.ContractsCompleted == 1);
                            }
                            _hub.NotifyInventoryChanged();
                            RefreshMerchantUi();
                        }
                    },
                    78.0f,
                    18.0f,
                    UiSprites.FlaskLiquid,
                    liquidCol
                );
                UiFactory.CreateIcon("GlassOverlay", btn.transform, UiSprites.FlaskGlass, Color.white, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f), new Vector2(8.0f, -31.0f), new Vector2(70.0f, 31.0f));
            }
        }

        private void RenderMerchantSellReagents()
        {
            TextMeshProUGUI sellHdr = UiFactory.CreateTmpText("SellReagHdr", _sellListContent, "Sell Gathered & Refined Reagents", 20.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            sellHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 30.0f);
            sellHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 30.0f;

            List<ReagentStackGroup> groups = _hub.Inventory.BuildStackedGroups();
            if (groups.Count == 0)
            {
                TextMeshProUGUI noReag = UiFactory.CreateTmpText("NoReagents", _sellListContent, "No reagents in Bag.", 18.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
                noReag.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 46.0f);
                noReag.gameObject.AddComponent<LayoutElement>().preferredHeight = 46.0f;
                return;
            }

            for (int g = 0; g < groups.Count; g++)
            {
                ReagentStackGroup grp = groups[g];
                SubstanceProfile rep = grp.Representative;
                int unitPrice = PlayerInventoryModel.GetReagentSellPrice(rep);
                int totalPrice = unitPrice * grp.Count;
                string repName = rep.DisplayName;

                GameObject row = UiFactory.CreatePanel("SellReag_" + g, _sellListContent, AlchemyPalette.Parchment, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, true);
                RectTransform rowRt = row.GetComponent<RectTransform>();
                rowRt.sizeDelta = new Vector2(0.0f, 78.0f);
                LayoutElement le = row.AddComponent<LayoutElement>();
                le.minHeight = 78.0f;
                le.preferredHeight = 78.0f;

                UiFactory.CreateIcon("Ico", row.transform, UiSprites.GetSubstanceIcon(rep), Color.white, new Vector2(0.015f, 0.12f), new Vector2(0.155f, 0.88f), Vector2.zero, Vector2.zero);

                bool isProc = rep.ProcessHistory != null && rep.ProcessHistory.Count > 0;
                string infoLine = string.Format("x{0} {1}\n{2}g ea • {3}", grp.Count, repName, unitPrice, isProc ? "Refined" : "Raw");
                TextMeshProUGUI infoTxt = UiFactory.CreateTmpText("Info", row.transform, infoLine, 15.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, true);
                RectTransform iRt = infoTxt.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0.17f, 0.06f);
                iRt.anchorMax = new Vector2(0.58f, 0.94f);
                iRt.offsetMin = Vector2.zero;
                iRt.offsetMax = Vector2.zero;

                UnityEngine.UI.Button sellOneBtn = UiFactory.CreateButton("SellOne_" + g, row.transform, string.Format("Sell x1 (+{0}g)", unitPrice), AlchemyPalette.EmeraldAction, Color.white, () =>
                {
                    int removed = _hub.Inventory.RemoveReagentsByGroup(grp, 1);
                    if (removed > 0)
                    {
                        int earned = unitPrice * removed;
                        _hub.Inventory.AddGold(earned);
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CoinClink, 0.05f);
                        _hub.PostToast(string.Format("Sold x{0} {1} (+{2}g)", removed, repName, earned));
                        _hub.NotifyInventoryChanged();
                        RefreshMerchantUi();
                    }
                }, 30.0f, 13.5f);
                RectTransform s1Rt = sellOneBtn.GetComponent<RectTransform>();
                s1Rt.anchorMin = new Vector2(0.595f, 0.53f);
                s1Rt.anchorMax = new Vector2(0.985f, 0.93f);
                s1Rt.offsetMin = Vector2.zero;
                s1Rt.offsetMax = Vector2.zero;

                UnityEngine.UI.Button sellAllBtn = UiFactory.CreateButton("SellAll_" + g, row.transform, string.Format("Sell All (+{0}g)", totalPrice), AlchemyPalette.GoldDeep, Color.white, () =>
                {
                    int removed = _hub.Inventory.RemoveReagentsByGroup(grp, grp.Count);
                    if (removed > 0)
                    {
                        int earned = unitPrice * removed;
                        _hub.Inventory.AddGold(earned);
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CoinClink, 0.06f);
                        _hub.PostToast(string.Format("Sold x{0} {1} (+{2}g)", removed, repName, earned));
                        _hub.NotifyInventoryChanged();
                        RefreshMerchantUi();
                    }
                }, 30.0f, 13.5f);
                RectTransform sAllRt = sellAllBtn.GetComponent<RectTransform>();
                sAllRt.anchorMin = new Vector2(0.595f, 0.07f);
                sAllRt.anchorMax = new Vector2(0.985f, 0.47f);
                sAllRt.offsetMin = Vector2.zero;
                sAllRt.offsetMax = Vector2.zero;
            }
        }

        private bool IsShopUpgradeOwned(ShopItemSO item)
        {
            if (_hub == null || item == null) return false;
            if (item.Category == ShopItemCategory.Tool)
            {
                return _hub.Inventory.HasUpgrade(item.ItemId) || _hub.Inventory.PickaxeTier >= item.Tier;
            }
            if (item.Category == ShopItemCategory.StationUpgrade)
            {
                return _hub.Inventory.HasUpgrade(item.ItemId);
            }
            return false;
        }

        private static Sprite GetShopItemIcon(ShopItemSO item)
        {
            if (item == null) return UiSprites.DropletIcon;
            if (item.Category == ShopItemCategory.Vial) return UiSprites.VialIcon;
            if (item.Category == ShopItemCategory.Tool) return UiSprites.PickaxeIcon;
            if (item.Category == ShopItemCategory.StationUpgrade)
            {
                if (string.Equals(item.ItemId, "RunedBlade", StringComparison.OrdinalIgnoreCase)) return UiSprites.StaffBladeIcon;
                if (string.Equals(item.ItemId, "Bandolier8", StringComparison.OrdinalIgnoreCase)) return UiSprites.BagIcon;
                if (string.Equals(item.ItemId, "StationMastery", StringComparison.OrdinalIgnoreCase)) return UiSprites.GetStationIcon(ProcessStationType.Distillation);
                return UiSprites.GetStationIcon(ProcessStationType.Trituration);
            }
            if (item.Category == ShopItemCategory.Catalyst) return UiSprites.LoadIcon("icon_ore_diamond");
            return UiSprites.DropletIcon;
        }

        private void PurchaseShopItem(ShopItemSO item)
        {
            if (_hub == null || item == null) return;
            if (IsShopUpgradeOwned(item))
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                _hub.PostToast("Already owned: " + item.DisplayName);
                return;
            }
            if (!_hub.Inventory.TrySpendGold(item.PriceGold))
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                _hub.PostToast("Need " + item.PriceGold + "g!");
                return;
            }

            if (item.Category == ShopItemCategory.Vial)
            {
                _hub.Inventory.EmptyVials += 5;
            }
            else if (item.Category == ShopItemCategory.Tool)
            {
                _hub.Inventory.PickaxeTier = Math.Max(_hub.Inventory.PickaxeTier, item.Tier);
                _hub.Inventory.AddUpgrade(item.ItemId);
            }
            else if (item.Category == ShopItemCategory.StationUpgrade)
            {
                _hub.Inventory.AddUpgrade(item.ItemId);
            }
            else if (item.Category == ShopItemCategory.Solvent)
            {
                int qty = !string.IsNullOrEmpty(item.DisplayName) && item.DisplayName.StartsWith("2x", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
                SubstanceProfile sol = _hub.CreateSubstanceById(item.ItemId) ?? _hub.CreateSubstanceById("Moondew");
                if (sol != null)
                {
                    for (int q = 0; q < qty; q++)
                    {
                        _hub.Inventory.AddReagent(sol);
                    }
                }
            }
            else if (item.Category == ShopItemCategory.Catalyst)
            {
                SubstanceProfile cat = _hub.CreateSubstanceById(item.ItemId) ?? _hub.CreateSubstanceById("RoughDiamond");
                if (cat != null) _hub.Inventory.AddReagent(cat);
            }

            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CoinClink, 0.05f);
            _hub.PostToast("Purchased " + item.DisplayName + "!");
            _hub.NotifyInventoryChanged();
            RefreshMerchantUi();
        }

        private void CloseAll()
        {
            if (_grimoireBackdrop != null) _grimoireBackdrop.SetActive(false);
            if (_merchantPanel != null) _merchantPanel.SetActive(false);
            if (_hub != null)
            {
                _hub.SetModalOpen("Grimoire", false);
                _hub.SetModalOpen("Merchant", false);
            }
            if (_hub == null || (!_hub.PreserveFocusOnClose && !_hub.IsModalUiOpen))
            {
                ThirdPersonOrbitCamera cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
                cam?.ExitFocus();
            }
        }
    }
}
