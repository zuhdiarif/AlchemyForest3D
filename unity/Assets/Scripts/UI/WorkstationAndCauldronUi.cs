using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public sealed class WorkstationAndCauldronUi : MonoBehaviour
    {
        public const int MaxCauldronReagents = 6;
        private static readonly int[] BatchSizes = { 1, 5, 99 };
        private static readonly string[] BatchLabels = { "x1", "x5", "All" };

        private GameStateHub _hub;

        private GameObject _stationPanel;
        private UnityEngine.UI.Image _stationRingImg;
        private UnityEngine.UI.Image _stationRibbonImg;
        private UnityEngine.UI.Image _stationIconImg;
        private TextMeshProUGUI _stationTitle;
        private TextMeshProUGUI _stationTaglineText;
        private TextMeshProUGUI _stationPreviewBanner;
        private TextMeshProUGUI _stationUpgradeBadgeText;
        private Transform _stationReagentContent;
        private Transform _stationControlsContent;
        private UnityEngine.UI.Image _ritualGaugeFill;
        private RectTransform _ritualNeedleRt;
        private RectTransform _sweetSpotBandRt;
        private RectTransform _bullseyeCoreRt;
        private RectTransform _sweetSpotBadgeRt;
        private TextMeshProUGUI _sweetSpotLabel;
        private TextMeshProUGUI _zoneCoarseTxt;
        private TextMeshProUGUI _zoneSweetTxt;
        private TextMeshProUGUI _zoneOverTxt;
        private readonly RitualTimingGaugeState _ritualGauge = new RitualTimingGaugeState();
        private int _ritualRollCounter;
        private UnityEngine.UI.Button _processBtn;
        private TextMeshProUGUI _ritualHoldLabel;
        private readonly UnityEngine.UI.Button[] _batchBtns = new UnityEngine.UI.Button[3];
        private int _batchCount = 1;
        private ProcessStationType _currentStation;
        private Transform _currentStationWorldTr;
        private int _selectedReagentIdx = -1;
        private int _selectedSolventInvIdx = -1;
        private DeliveryForm _targetForm = DeliveryForm.ThrowSplash;
        private bool _isHoldingRitual;
        private bool _ritualHeldBySpace;
        private float _ritualCharge01;
        private float _ritualHoldTime;
        private float _chargePulseTimer;

        private GameObject _cauldronPanel;
        private Transform _cauldronBaseContent;
        private Transform _cauldronInventoryContent;
        private Transform _cauldronSlotsContent;
        private RectTransform _phaseWheelRt;
        private readonly List<GameObject> _phaseMarkers = new List<GameObject>();
        private TextMeshProUGUI _phaseVerdictText;
        private TextMeshProUGUI _cauldronPreview;
        private TextMeshProUGUI _cauldronCostText;
        private UnityEngine.UI.Button _clearPotBtn;
        private UnityEngine.UI.Button _repeatLastBtn;
        private UnityEngine.UI.Button _brewBtn;
        private UnityEngine.UI.Image _previewFlaskLiquid;
        private UnityEngine.UI.Image _previewFormIcon;
        private UnityEngine.UI.Image _previewCohFill;
        private UnityEngine.UI.Image _previewEntFill;
        private int _selectedCauldronBaseIdx = -1;
        private readonly List<int> _chosenReagentIndices = new List<int>();
        private HeatLevel _heat = HeatLevel.Boil;
        private StirMode _stir = StirMode.None;
        private readonly UnityEngine.UI.Button[] _heatBtns = new UnityEngine.UI.Button[3];
        private readonly UnityEngine.UI.Button[] _stirBtns = new UnityEngine.UI.Button[3];
        private string _lastBrewBaseId = string.Empty;
        private readonly List<string> _lastBrewReagentIds = new List<string>();
        private HeatLevel _lastBrewHeat = HeatLevel.Boil;
        private StirMode _lastBrewStir = StirMode.None;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            BuildPanels();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnOpenStation += OpenStationPanel;
                _hub.OnOpenCauldron += OpenCauldronPanel;
                _hub.OnCloseAllPanels += ClosePanels;
                _hub.OnQuickLoadRecipeRequested += HandleQuickLoadRecipe;
                _hub.OnLoadDiscoveryRecipeRequested += HandleLoadDiscoveryRecipe;
                _hub.OnHideWorkstationsPreservingState += HidePanelsPreservingBrewState;
                _hub.OnRestoreCauldronAfterBook += RestoreCauldronAfterBook;
                _hub.OnRestoreStationAfterBook += RestoreStationAfterBook;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnOpenStation -= OpenStationPanel;
                _hub.OnOpenCauldron -= OpenCauldronPanel;
                _hub.OnCloseAllPanels -= ClosePanels;
                _hub.OnQuickLoadRecipeRequested -= HandleQuickLoadRecipe;
                _hub.OnLoadDiscoveryRecipeRequested -= HandleLoadDiscoveryRecipe;
                _hub.OnHideWorkstationsPreservingState -= HidePanelsPreservingBrewState;
                _hub.OnRestoreCauldronAfterBook -= RestoreCauldronAfterBook;
                _hub.OnRestoreStationAfterBook -= RestoreStationAfterBook;
            }
        }

        public void ShowStationForPreview(ProcessStationType stationType)
        {
            _hub?.RequestCloseAllPanels();
            _currentStation = stationType;
            _selectedReagentIdx = _hub != null && _hub.Inventory.Reagents.Count > 0 ? 0 : -1;
            PickDefaultSolventSlot(excludingIndex: _selectedReagentIdx);
            _isHoldingRitual = false;
            _ritualHeldBySpace = false;
            bool mastery = _hub != null && _hub.Inventory.HasUpgrade("StationMastery");
            _ritualGauge.ResetAndRollTarget(_currentStation, mastery, 421 + (int)_currentStation * 137);
            _ritualCharge01 = _ritualGauge.Needle01;
            _chargePulseTimer = 0.0f;
            _hub?.SetModalOpen("Station", true);
            if (_stationPanel != null) _stationPanel.SetActive(true);
            RefreshStationUi();
            UpdateRitualGaugeVisuals();
        }

        public void ShowCauldronForPreview()
        {
            _hub?.RequestCloseAllPanels();
            _chosenReagentIndices.Clear();
            if (_hub != null)
            {
                List<int> solIndices = _hub.Inventory.GetSolventIndices();
                _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
                for (int i = 0; i < _hub.Inventory.Reagents.Count && _chosenReagentIndices.Count < 2; i++)
                {
                    if (i != _selectedCauldronBaseIdx) _chosenReagentIndices.Add(i);
                }
                _hub.SetModalOpen("Cauldron", true);
            }
            if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
            RefreshCauldronUi();
        }

        private void Update()
        {
            if (_stationPanel == null || !_stationPanel.activeSelf)
            {
                return;
            }
            if (_hub != null && _hub.IsCutsceneActive)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (!_isHoldingRitual && kb.spaceKey.wasPressedThisFrame)
                {
                    BeginRitualHold(bySpace: true);
                }
                else if (_isHoldingRitual && _ritualHeldBySpace && (kb.spaceKey.wasReleasedThisFrame || !kb.spaceKey.isPressed))
                {
                    FinishRitualHold();
                    return;
                }
            }

            if (_isHoldingRitual && !_ritualHeldBySpace && _ritualHoldTime > 0.04f)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && !mouse.leftButton.isPressed)
                {
                    FinishRitualHold();
                    return;
                }
            }

            if (_isHoldingRitual)
            {
                float dt = Time.unscaledDeltaTime;
                _ritualHoldTime += dt;
                bool bounced = _ritualGauge.Tick(dt);
                _ritualCharge01 = _ritualGauge.Needle01;
                if (bounced)
                {
                    AlchemyAudioManager.Instance?.PlaySfxPitched(AlchemySfxType.MineClink, _ritualGauge.NeedleDirection < 0 ? 1.24f : 0.90f, 0.05f);
                }
                _chargePulseTimer += dt;
                if (_chargePulseTimer >= 0.14f)
                {
                    _chargePulseTimer %= 0.14f;
                    AlchemyAudioManager.Instance?.PlaySfxPitched(AlchemySfxType.ChargePulse, Mathf.Lerp(0.82f, 1.55f, _ritualCharge01), 0.50f);
                }
                UpdateRitualGaugeVisuals();
                UpdateDynamicZoneCardsText();
                UpdateStationPreviewBanner();
            }
        }

        private void BuildPanels()
        {
            Canvas canvas = UiFactory.EnsureMainCanvas(transform);

            _stationPanel = UiFactory.CreateCedarFramedPanel(
                "StationDock",
                canvas.transform,
                new Vector2(0.45f, 0.04f),
                new Vector2(0.985f, 0.96f)
            );
            Transform sInner = _stationPanel.transform.Find("InnerParchment");

            _stationRingImg = UiFactory.CreateIcon("StRing", sInner, UiSprites.PortraitRing, Color.white, new Vector2(0.025f, 0.865f), new Vector2(0.135f, 0.98f), Vector2.zero, Vector2.zero);
            _stationIconImg = UiFactory.CreateIcon("StIcon", _stationRingImg.transform, UiSprites.CauldronIcon, Color.white, Vector2.zero, Vector2.one, new Vector2(6.0f, 6.0f), new Vector2(-6.0f, -6.0f));

            GameObject stRibbon = UiFactory.CreatePanel("StationRibbon", sInner, AlchemyPalette.CedarFrame, new Vector2(0.145f, 0.89f), new Vector2(0.79f, 0.97f), Vector2.zero, Vector2.zero, true, UiSprites.RibbonBanner, true);
            _stationRibbonImg = stRibbon.GetComponent<UnityEngine.UI.Image>();
            _stationTitle = UiFactory.CreateTmpText("StationTitle", stRibbon.transform, "Workstation", 26.0f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.Display, false);
            _stationTitle.enableAutoSizing = true;
            _stationTitle.fontSizeMin = 17.0f;
            _stationTitle.fontSizeMax = 26.0f;
            RectTransform stRt = _stationTitle.GetComponent<RectTransform>();
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(18.0f, 2.0f);
            stRt.offsetMax = new Vector2(-18.0f, -2.0f);

            UnityEngine.UI.Button stClose = UiFactory.CreateButton("CloseStation", sInner, "Close", AlchemyPalette.CoralAlert, Color.white, () => _hub?.RequestCloseAllPanels(), 48.0f, 20.0f);
            RectTransform scRt = stClose.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.81f, 0.895f);
            scRt.anchorMax = new Vector2(0.975f, 0.968f);
            scRt.offsetMin = Vector2.zero;
            scRt.offsetMax = Vector2.zero;

            GameObject tagBox = UiFactory.CreatePanel("StationTaglineBox", sInner, AlchemyPalette.ParchmentDark, new Vector2(0.145f, 0.832f), new Vector2(0.975f, 0.882f), Vector2.zero, Vector2.zero, false);
            _stationTaglineText = UiFactory.CreateTmpText("StationTaglineTxt", tagBox.transform, "", 16.5f, AlchemyPalette.EmeraldAction, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform stgRt = _stationTaglineText.GetComponent<RectTransform>();
            stgRt.anchorMin = Vector2.zero;
            stgRt.anchorMax = Vector2.one;
            stgRt.offsetMin = new Vector2(12.0f, 2.0f);
            stgRt.offsetMax = new Vector2(-12.0f, -2.0f);

            RectTransform leftScroll = UiFactory.CreateScrollColumn("StationReagents", sInner, out _stationReagentContent);
            leftScroll.anchorMin = new Vector2(0.025f, 0.305f);
            leftScroll.anchorMax = new Vector2(0.515f, 0.822f);
            leftScroll.offsetMin = Vector2.zero;
            leftScroll.offsetMax = Vector2.zero;

            RectTransform rightScroll = UiFactory.CreateScrollColumn("StationControls", sInner, out _stationControlsContent);
            rightScroll.anchorMin = new Vector2(0.53f, 0.305f);
            rightScroll.anchorMax = new Vector2(0.975f, 0.822f);
            rightScroll.offsetMin = Vector2.zero;
            rightScroll.offsetMax = Vector2.zero;

            GameObject bannerBox = UiFactory.CreatePanel("PreviewBox", sInner, AlchemyPalette.ParchmentDark, new Vector2(0.025f, 0.168f), new Vector2(0.975f, 0.295f), Vector2.zero, Vector2.zero, true);
            _stationPreviewBanner = UiFactory.CreateTmpText("StationPreview", bannerBox.transform, "Select a reagent to inspect live Before -> After outcome.", 18.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold);
            RectTransform srRt = _stationPreviewBanner.GetComponent<RectTransform>();
            srRt.anchorMin = Vector2.zero;
            srRt.anchorMax = Vector2.one;
            srRt.offsetMin = new Vector2(14.0f, 4.0f);
            srRt.offsetMax = new Vector2(-14.0f, -4.0f);

            GameObject batchRow = UiFactory.CreatePanel("StationBatchRow", sInner, AlchemyPalette.ParchmentDark, new Vector2(0.025f, 0.128f), new Vector2(0.975f, 0.162f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI batchLbl = UiFactory.CreateTmpText("BatchLbl", batchRow.transform, "Batch:", 15.0f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform blRt = batchLbl.GetComponent<RectTransform>();
            blRt.anchorMin = new Vector2(0.012f, 0.05f);
            blRt.anchorMax = new Vector2(0.105f, 0.95f);
            blRt.offsetMin = Vector2.zero;
            blRt.offsetMax = Vector2.zero;

            for (int bi = 0; bi < BatchSizes.Length; bi++)
            {
                int capturedCount = BatchSizes[bi];
                float bx = 0.110f + bi * 0.098f;
                UnityEngine.UI.Button bb = UiFactory.CreateButton("BatchBtn_" + BatchLabels[bi], batchRow.transform, BatchLabels[bi], AlchemyPalette.Parchment, AlchemyPalette.InkDark, () =>
                {
                    _batchCount = capturedCount;
                    UpdateBatchButtonVisuals();
                    UpdateStationPreviewBanner();
                }, 28.0f, 14.5f);
                RectTransform bRt = bb.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(bx, 0.10f);
                bRt.anchorMax = new Vector2(bx + 0.090f, 0.90f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;
                _batchBtns[bi] = bb;
            }

            _stationUpgradeBadgeText = UiFactory.CreateTmpText("StationUpgradeBadge", batchRow.transform, "", 14.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.MidlineRight, AlchemyFontStyle.BodyBold, false);
            RectTransform upRt = _stationUpgradeBadgeText.GetComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0.415f, 0.05f);
            upRt.anchorMax = new Vector2(0.988f, 0.95f);
            upRt.offsetMin = Vector2.zero;
            upRt.offsetMax = Vector2.zero;

            _ritualGaugeFill = UiFactory.CreateProgressBar("RitualGauge", sInner, AlchemyPalette.CedarDark, AlchemyPalette.EmeraldAction, new Vector2(0.025f, 0.086f), new Vector2(0.975f, 0.122f));
            _ritualGaugeFill.fillAmount = 0.60f;
            Transform gaugeRoot = _ritualGaugeFill.transform.parent;

            GameObject sweetBand = UiFactory.CreatePanel(
                "WorkstationSweetSpotBand",
                gaugeRoot,
                new Color(0.18f, 0.85f, 0.48f, 0.34f),
                new Vector2(0.35f, 0.0f),
                new Vector2(0.78f, 1.0f),
                new Vector2(0.0f, 2.0f),
                new Vector2(0.0f, -2.0f),
                false,
                UiSprites.ProgressFill,
                false,
                false
            );
            _sweetSpotBandRt = sweetBand.GetComponent<RectTransform>();
            Color bracketCol = new Color(0.32f, 0.98f, 0.60f, 0.96f);
            UiFactory.CreatePanel("BandLeftEdge", sweetBand.transform, bracketCol, new Vector2(0.0f, 0.0f), new Vector2(0.0f, 1.0f), Vector2.zero, new Vector2(3.0f, 0.0f), false, UiSprites.ProgressFill, false, false);
            UiFactory.CreatePanel("BandRightEdge", sweetBand.transform, bracketCol, new Vector2(1.0f, 0.0f), new Vector2(1.0f, 1.0f), new Vector2(-3.0f, 0.0f), Vector2.zero, false, UiSprites.ProgressFill, false, false);
            UiFactory.CreatePanel("BandTopEdge", sweetBand.transform, bracketCol, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), new Vector2(0.0f, -2.0f), Vector2.zero, false, UiSprites.ProgressFill, false, false);
            UiFactory.CreatePanel("BandBottomEdge", sweetBand.transform, bracketCol, new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.0f), Vector2.zero, new Vector2(0.0f, 2.0f), false, UiSprites.ProgressFill, false, false);

            GameObject bullseyeGo = UiFactory.CreatePanel(
                "BullseyeCoreBand",
                gaugeRoot,
                new Color(1.0f, 0.84f, 0.22f, 0.56f),
                new Vector2(0.45f, 0.06f),
                new Vector2(0.55f, 0.94f),
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false,
                false
            );
            _bullseyeCoreRt = bullseyeGo.GetComponent<RectTransform>();

            GameObject needleGo = UiFactory.CreatePanel(
                "RitualNeedle",
                gaugeRoot,
                new Color(1.0f, 0.98f, 0.85f, 0.98f),
                new Vector2(0.60f, 0.0f),
                new Vector2(0.60f, 1.0f),
                new Vector2(-3.0f, -2.0f),
                new Vector2(3.0f, 2.0f),
                false,
                UiSprites.ProgressFill,
                false,
                false
            );
            _ritualNeedleRt = needleGo.GetComponent<RectTransform>();

            GameObject sweetBadge = UiFactory.CreatePanel(
                "SweetSpotBadge",
                gaugeRoot,
                new Color(0.05f, 0.22f, 0.13f, 0.92f),
                new Vector2(0.485f, 0.12f),
                new Vector2(0.645f, 0.88f),
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.GlossButton,
                true,
                false
            );
            _sweetSpotBadgeRt = sweetBadge.GetComponent<RectTransform>();
            _sweetSpotLabel = UiFactory.CreateTmpText("SweetSpotLabel", sweetBadge.transform, "SWEET SPOT", 12.0f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform swlRt = _sweetSpotLabel.GetComponent<RectTransform>();
            swlRt.anchorMin = Vector2.zero;
            swlRt.anchorMax = Vector2.one;
            swlRt.offsetMin = Vector2.zero;
            swlRt.offsetMax = Vector2.zero;

            _processBtn = UiFactory.CreateButton("HoldProcessBtn", sInner, "HOLD [CLICK] OR [SPACE] -> RELEASE IN SWEET SPOT", AlchemyPalette.EmeraldAction, Color.white, null, 58.0f, 18.5f, UiSprites.GlowHalo);
            RectTransform pbRt = _processBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.025f, 0.016f);
            pbRt.anchorMax = new Vector2(0.975f, 0.078f);
            pbRt.offsetMin = Vector2.zero;
            pbRt.offsetMax = Vector2.zero;
            _ritualHoldLabel = _processBtn.GetComponentInChildren<TextMeshProUGUI>();
            UiFactory.AttachHoldTrigger(_processBtn.gameObject, OnRitualHoldStart, OnRitualHoldRelease);
            _processBtn.onClick.RemoveAllListeners();

            _stationPanel.SetActive(false);

            _cauldronPanel = UiFactory.CreateCedarFramedPanel(
                "CauldronDock",
                canvas.transform,
                new Vector2(0.44f, 0.04f),
                new Vector2(0.985f, 0.96f)
            );
            Transform cInner = _cauldronPanel.transform.Find("InnerParchment");

            UnityEngine.UI.Image cRing = UiFactory.CreateIcon("CauldronRing", cInner, UiSprites.PortraitRing, Color.white, new Vector2(0.025f, 0.865f), new Vector2(0.135f, 0.985f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("CauldronIco", cRing.transform, UiSprites.CauldronIcon, Color.white, Vector2.zero, Vector2.one, new Vector2(6.0f, 6.0f), new Vector2(-6.0f, -6.0f));

            UiFactory.CreateRibbonHeader("CauldronRibbon", cInner, "Harmonic Phase Cauldron", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.145f, 0.895f), new Vector2(0.64f, 0.975f), 24);

            UnityEngine.UI.Button cRecipes = UiFactory.CreateButton("OpenRecipesBtn", cInner, "Recipes [G]", AlchemyPalette.EmeraldAction, Color.white, () => _hub?.RequestToggleGrimoire(), 48.0f, 16.5f);
            RectTransform crRt = cRecipes.GetComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0.65f, 0.90f);
            crRt.anchorMax = new Vector2(0.80f, 0.97f);
            crRt.offsetMin = Vector2.zero;
            crRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button cClose = UiFactory.CreateButton("CloseCauldron", cInner, "Close", AlchemyPalette.CoralAlert, Color.white, () => _hub?.RequestCloseAllPanels(), 48.0f, 20.0f);
            RectTransform ccRt = cClose.GetComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(0.81f, 0.90f);
            ccRt.anchorMax = new Vector2(0.975f, 0.97f);
            ccRt.offsetMin = Vector2.zero;
            ccRt.offsetMax = Vector2.zero;

            RectTransform cBaseScroll = UiFactory.CreateScrollColumn("CauldronBaseScroll", cInner, out _cauldronBaseContent);
            cBaseScroll.anchorMin = new Vector2(0.025f, 0.545f);
            cBaseScroll.anchorMax = new Vector2(0.38f, 0.880f);
            cBaseScroll.offsetMin = Vector2.zero;
            cBaseScroll.offsetMax = Vector2.zero;

            RectTransform cInvScroll = UiFactory.CreateScrollColumn("CauldronInvScroll", cInner, out _cauldronInventoryContent);
            cInvScroll.anchorMin = new Vector2(0.395f, 0.545f);
            cInvScroll.anchorMax = new Vector2(0.975f, 0.880f);
            cInvScroll.offsetMin = Vector2.zero;
            cInvScroll.offsetMax = Vector2.zero;

            GameObject heatStirBar = UiFactory.CreatePanel("HeatStirBar", cInner, AlchemyPalette.ParchmentDark, new Vector2(0.025f, 0.472f), new Vector2(0.975f, 0.535f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI heatLbl = UiFactory.CreateTmpText("HeatLbl", heatStirBar.transform, "Heat:", 16.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform hlRt = heatLbl.GetComponent<RectTransform>();
            hlRt.anchorMin = new Vector2(0.01f, 0.08f);
            hlRt.anchorMax = new Vector2(0.095f, 0.92f);
            hlRt.offsetMin = Vector2.zero;
            hlRt.offsetMax = Vector2.zero;

            HeatLevel[] heats = { HeatLevel.Simmer, HeatLevel.Boil, HeatLevel.Overheat };
            for (int hi = 0; hi < heats.Length; hi++)
            {
                HeatLevel hv = heats[hi];
                float hx = 0.095f + hi * 0.138f;
                UnityEngine.UI.Button hb = UiFactory.CreateButton("BarHeat_" + hv, heatStirBar.transform, hv.ToString(), AlchemyPalette.Parchment, AlchemyPalette.InkDark, () =>
                {
                    _heat = hv;
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.BellowsWhoosh, 0.08f);
                    RefreshCauldronUi();
                }, 40.0f, 15.0f);
                RectTransform hbRt = hb.GetComponent<RectTransform>();
                hbRt.anchorMin = new Vector2(hx, 0.12f);
                hbRt.anchorMax = new Vector2(hx + 0.130f, 0.88f);
                hbRt.offsetMin = Vector2.zero;
                hbRt.offsetMax = Vector2.zero;
                _heatBtns[hi] = hb;
            }

            TextMeshProUGUI stirLbl = UiFactory.CreateTmpText("StirLbl", heatStirBar.transform, "Stir:", 16.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform slRt = stirLbl.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0.52f, 0.08f);
            slRt.anchorMax = new Vector2(0.59f, 0.92f);
            slRt.offsetMin = Vector2.zero;
            slRt.offsetMax = Vector2.zero;

            StirMode[] stirs = { StirMode.None, StirMode.Stabilize, StirMode.Agitate };
            string[] stirNames = { "No Stir", "Stabilize", "Agitate" };
            for (int si = 0; si < stirs.Length; si++)
            {
                StirMode sv = stirs[si];
                float sx = 0.59f + si * 0.134f;
                UnityEngine.UI.Button sb = UiFactory.CreateButton("BarStir_" + sv, heatStirBar.transform, stirNames[si], AlchemyPalette.Parchment, AlchemyPalette.InkDark, () =>
                {
                    _stir = sv;
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CauldronBubble, 0.08f);
                    RefreshCauldronUi();
                }, 40.0f, 15.0f);
                RectTransform sbRt = sb.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(sx, 0.12f);
                sbRt.anchorMax = new Vector2(sx + 0.126f, 0.88f);
                sbRt.offsetMin = Vector2.zero;
                sbRt.offsetMax = Vector2.zero;
                _stirBtns[si] = sb;
            }

            RectTransform cSlotsScroll = UiFactory.CreateScrollColumn("CauldronSlotsScroll", cInner, out _cauldronSlotsContent);
            cSlotsScroll.anchorMin = new Vector2(0.025f, 0.142f);
            cSlotsScroll.anchorMax = new Vector2(0.445f, 0.460f);
            cSlotsScroll.offsetMin = Vector2.zero;
            cSlotsScroll.offsetMax = Vector2.zero;

            GameObject wheelBox = UiFactory.CreatePanel("PhaseWheelBox", cInner, AlchemyPalette.ParchmentDark, new Vector2(0.46f, 0.142f), new Vector2(0.975f, 0.460f), Vector2.zero, Vector2.zero, true);

            UnityEngine.UI.Image wheelGlow = UiFactory.CreateIcon("WheelGlow", wheelBox.transform, UiSprites.GlowHalo, new Color(0.94f, 0.76f, 0.30f, 0.36f), new Vector2(0.18f, 0.50f), new Vector2(0.18f, 0.50f), new Vector2(-84.0f, -84.0f), new Vector2(84.0f, 84.0f));
            wheelGlow.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 14.0f;

            GameObject wheelGo = new GameObject("PhaseWheelDisc");
            wheelGo.transform.SetParent(wheelBox.transform, false);
            _phaseWheelRt = wheelGo.AddComponent<RectTransform>();
            _phaseWheelRt.anchorMin = new Vector2(0.18f, 0.50f);
            _phaseWheelRt.anchorMax = new Vector2(0.18f, 0.50f);
            _phaseWheelRt.sizeDelta = new Vector2(150.0f, 150.0f);
            UnityEngine.UI.Image wheelImg = wheelGo.AddComponent<UnityEngine.UI.Image>();
            wheelImg.sprite = UiSprites.PhaseWheel;
            wheelImg.raycastTarget = false;

            _phaseVerdictText = UiFactory.CreateTmpText("PhaseVerdict", wheelBox.transform, "", 21.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold);
            RectTransform pvRt = _phaseVerdictText.GetComponent<RectTransform>();
            pvRt.anchorMin = new Vector2(0.38f, 0.68f);
            pvRt.anchorMax = new Vector2(0.97f, 0.94f);
            pvRt.offsetMin = Vector2.zero;
            pvRt.offsetMax = Vector2.zero;

            _previewFlaskLiquid = UiFactory.CreateIcon("PrevFlaskLiq", wheelBox.transform, UiSprites.FlaskLiquid, AlchemyPalette.ArcaneTeal, new Vector2(0.38f, 0.25f), new Vector2(0.51f, 0.65f), Vector2.zero, Vector2.zero);
            UiFactory.CreateIcon("PrevFlaskGlass", wheelBox.transform, UiSprites.FlaskGlass, Color.white, new Vector2(0.38f, 0.25f), new Vector2(0.51f, 0.65f), Vector2.zero, Vector2.zero);
            _previewFormIcon = UiFactory.CreateIcon("PrevFormIco", wheelBox.transform, UiSprites.GetDeliveryFormIcon(DeliveryForm.ThrowSplash), Color.white, new Vector2(0.86f, 0.28f), new Vector2(0.97f, 0.60f), Vector2.zero, Vector2.zero);

            _cauldronPreview = UiFactory.CreateTmpText("CauldronPreview", wheelBox.transform, "", 13.5f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, true);
            RectTransform cpRt = _cauldronPreview.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.50f, 0.24f);
            cpRt.anchorMax = new Vector2(0.86f, 0.70f);
            cpRt.offsetMin = Vector2.zero;
            cpRt.offsetMax = Vector2.zero;

            _previewCohFill = UiFactory.CreateProgressBar("PrevCoh", wheelBox.transform, AlchemyPalette.CedarDark, AlchemyPalette.EmeraldAction, new Vector2(0.38f, 0.14f), new Vector2(0.66f, 0.22f));
            _previewEntFill = UiFactory.CreateProgressBar("PrevEnt", wheelBox.transform, AlchemyPalette.CedarDark, AlchemyPalette.CoralAlert, new Vector2(0.68f, 0.14f), new Vector2(0.96f, 0.22f));

            TextMeshProUGUI barHint = UiFactory.CreateTmpText("BarHint", wheelBox.transform, "Purity (Clean)       Blast / Throw", 16.5f, AlchemyPalette.InkMuted, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform bhRt = barHint.GetComponent<RectTransform>();
            bhRt.anchorMin = new Vector2(0.38f, 0.01f);
            bhRt.anchorMax = new Vector2(0.96f, 0.13f);
            bhRt.offsetMin = Vector2.zero;
            bhRt.offsetMax = Vector2.zero;

            _cauldronCostText = UiFactory.CreateTmpText("CostText", cInner, "", 20.0f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform costRt = _cauldronCostText.GetComponent<RectTransform>();
            costRt.anchorMin = new Vector2(0.04f, 0.096f);
            costRt.anchorMax = new Vector2(0.96f, 0.136f);
            costRt.offsetMin = Vector2.zero;
            costRt.offsetMax = Vector2.zero;

            _clearPotBtn = UiFactory.CreateButton("ClearPotBtn", cInner, "Clear Pot", AlchemyPalette.CoralAlert, Color.white, ClearPot, 58.0f, 17.5f);
            RectTransform clpRt = _clearPotBtn.GetComponent<RectTransform>();
            clpRt.anchorMin = new Vector2(0.025f, 0.02f);
            clpRt.anchorMax = new Vector2(0.195f, 0.090f);
            clpRt.offsetMin = Vector2.zero;
            clpRt.offsetMax = Vector2.zero;

            _repeatLastBtn = UiFactory.CreateButton("RepeatLastBtn", cInner, "Repeat Last", AlchemyPalette.GoldDeep, Color.white, RepeatLastBrew, 58.0f, 17.5f);
            RectTransform rlbRt = _repeatLastBtn.GetComponent<RectTransform>();
            rlbRt.anchorMin = new Vector2(0.205f, 0.02f);
            rlbRt.anchorMax = new Vector2(0.405f, 0.090f);
            rlbRt.offsetMin = Vector2.zero;
            rlbRt.offsetMax = Vector2.zero;

            _brewBtn = UiFactory.CreateButton("BrewBtn", cInner, "BREW HARMONIC POTION", AlchemyPalette.ArcaneTeal, Color.white, ExecuteBrewPotion, 58.0f, 21.0f, UiSprites.Potion3DIcon);
            RectTransform bbRt = _brewBtn.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(0.415f, 0.02f);
            bbRt.anchorMax = new Vector2(0.975f, 0.090f);
            bbRt.offsetMin = Vector2.zero;
            bbRt.offsetMax = Vector2.zero;
            EventTrigger brewDeniedTrigger = _brewBtn.gameObject.GetComponent<EventTrigger>();
            if (brewDeniedTrigger == null) brewDeniedTrigger = _brewBtn.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry brewDeniedClick = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            brewDeniedClick.callback.AddListener(_ =>
            {
                if (_brewBtn != null && !_brewBtn.interactable)
                {
                    ExecuteBrewPotion();
                }
            });
            brewDeniedTrigger.triggers.Add(brewDeniedClick);

            _cauldronPanel.SetActive(false);
        }

        private void UpdateHeatStirBarVisuals()
        {
            HeatLevel[] heats = { HeatLevel.Simmer, HeatLevel.Boil, HeatLevel.Overheat };
            for (int i = 0; i < _heatBtns.Length; i++)
            {
                if (_heatBtns[i] == null) continue;
                bool active = _heat == heats[i];
                UnityEngine.UI.Image img = _heatBtns[i].GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _heatBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.CoralAlert : AlchemyPalette.Parchment;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.InkDark;
            }
            StirMode[] stirs = { StirMode.None, StirMode.Stabilize, StirMode.Agitate };
            for (int i = 0; i < _stirBtns.Length; i++)
            {
                if (_stirBtns[i] == null) continue;
                bool active = _stir == stirs[i];
                UnityEngine.UI.Image img = _stirBtns[i].GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _stirBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.ArcaneTeal : AlchemyPalette.Parchment;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.InkDark;
            }
        }

        private void HandleQuickLoadRecipe(StarterRecipeEntry recipe)
        {
            if (_hub == null || recipe == null) return;
            _hub.RequestClosePanelsPreservingFocus();
            _chosenReagentIndices.Clear();
            _heat = recipe.TargetHeat;
            _stir = recipe.TargetStir;

            List<int> solIndices = _hub.Inventory.GetSolventIndices();
            _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
            bool matchedExactBase = false;
            for (int i = 0; i < solIndices.Count; i++)
            {
                if (string.Equals(_hub.Inventory.Reagents[solIndices[i]].Id, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedCauldronBaseIdx = solIndices[i];
                    matchedExactBase = true;
                    break;
                }
            }

            List<string> missing = new List<string>();
            if (!matchedExactBase && !string.IsNullOrEmpty(recipe.BaseFluidId))
            {
                missing.Add(recipe.BaseFluidId);
            }
            bool preferCalcined = !string.IsNullOrEmpty(recipe.PrepNote) && recipe.PrepNote.IndexOf("Calcine", StringComparison.OrdinalIgnoreCase) >= 0;

            bool skipDuplicateSolventA = string.Equals(recipe.IngredientA, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(recipe.IngredientB);
            if (!skipDuplicateSolventA)
            {
                TryPickReagentById(recipe.IngredientA, false, missing);
            }
            if (!string.IsNullOrEmpty(recipe.IngredientB)
                && !string.Equals(recipe.IngredientB, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
            {
                TryPickReagentById(recipe.IngredientB, preferCalcined, missing);
            }
            if (!string.IsNullOrEmpty(recipe.IngredientC)
                && !string.Equals(recipe.IngredientC, recipe.BaseFluidId, StringComparison.OrdinalIgnoreCase))
            {
                TryPickReagentById(recipe.IngredientC, false, missing);
            }

            _hub.SetModalOpen("Cauldron", true);
            if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
            RefreshCauldronUi();

            if (missing.Count > 0)
            {
                _hub.PostToast("Partial load (" + recipe.Title + ") — Missing: " + string.Join(", ", missing));
            }
            else if (preferCalcined && !_chosenReagentIndices.Exists(idx => _hub.Inventory.Reagents[idx].Tags.Contains("HarmonicPrism")))
            {
                _hub.PostToast("Loaded! Tip: Calcine Rough Diamond at Furnace for x1.45 Harmony!");
            }
            else
            {
                _hub.PostToast("Loaded Recipe: " + recipe.Title);
            }
        }

        private void HandleLoadDiscoveryRecipe(DiscoveryEntry entry)
        {
            if (_hub == null || entry == null) return;
            if (entry.ReagentIds == null || entry.ReagentIds.Count == 0)
            {
                _hub.RequestClosePanelsPreservingFocus();
                _chosenReagentIndices.Clear();
                _heat = entry.Heat;
                _stir = entry.Stir;
                List<int> solIndices = _hub.Inventory.GetSolventIndices();
                _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
                _hub.SetModalOpen("Cauldron", true);
                if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
                RefreshCauldronUi();
                _hub.PostToast("No saved ingredients for " + entry.DisplayName + " — brew once to record!");
                return;
            }

            LoadCompositionIntoPot(entry.BaseLiquidId, entry.ReagentIds, entry.Heat, entry.Stir, entry.DisplayName, openCauldronPanel: true);
        }

        private void ClearPot()
        {
            if (_chosenReagentIndices.Count == 0) return;
            _chosenReagentIndices.Clear();
            RefreshCauldronUi();
            _hub?.PostToast("Cauldron pot cleared.");
        }

        private void RepeatLastBrew()
        {
            if (_hub == null) return;
            if (_lastBrewReagentIds.Count == 0)
            {
                _hub.PostToast("No previous brew recorded yet.");
                return;
            }
            LoadCompositionIntoPot(_lastBrewBaseId, _lastBrewReagentIds, _lastBrewHeat, _lastBrewStir, "Last Brew", openCauldronPanel: false);
        }

        private void LoadCompositionIntoPot(string baseFluidId, IList<string> reagentIds, HeatLevel heat, StirMode stir, string label, bool openCauldronPanel)
        {
            if (_hub == null) return;
            if (openCauldronPanel)
            {
                _hub.RequestClosePanelsPreservingFocus();
            }
            _chosenReagentIndices.Clear();
            _heat = heat;
            _stir = stir;

            List<int> solIndices = _hub.Inventory.GetSolventIndices();
            _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
            bool matchedExactBase = false;
            if (!string.IsNullOrEmpty(baseFluidId))
            {
                for (int i = 0; i < solIndices.Count; i++)
                {
                    if (string.Equals(_hub.Inventory.Reagents[solIndices[i]].Id, baseFluidId, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedCauldronBaseIdx = solIndices[i];
                        matchedExactBase = true;
                        break;
                    }
                }
            }

            List<string> missing = new List<string>();
            if (!matchedExactBase && !string.IsNullOrEmpty(baseFluidId))
            {
                missing.Add(baseFluidId);
            }

            if (reagentIds != null)
            {
                for (int i = 0; i < reagentIds.Count && _chosenReagentIndices.Count < MaxCauldronReagents; i++)
                {
                    TryPickReagentById(reagentIds[i], false, missing);
                }
            }

            if (openCauldronPanel)
            {
                _hub.SetModalOpen("Cauldron", true);
                if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
            }
            RefreshCauldronUi();

            if (missing.Count > 0)
            {
                _hub.PostToast("Partial load (" + label + ") — Missing: " + string.Join(", ", missing));
            }
            else
            {
                _hub.PostToast("Loaded into Cauldron: " + label);
            }
        }

        private void TryPickReagentById(string resourceId, bool preferPrism, List<string> missing)
        {
            if (string.IsNullOrEmpty(resourceId) || _hub == null) return;
            int foundIdx = -1;
            for (int i = 0; i < _hub.Inventory.Reagents.Count; i++)
            {
                if (i == _selectedCauldronBaseIdx || _chosenReagentIndices.Contains(i)) continue;
                SubstanceProfile sub = _hub.Inventory.Reagents[i];
                if (!string.Equals(sub.Id, resourceId, StringComparison.OrdinalIgnoreCase)) continue;
                if (preferPrism && sub.Tags != null && sub.Tags.Contains("HarmonicPrism"))
                {
                    foundIdx = i;
                    break;
                }
                if (foundIdx < 0) foundIdx = i;
            }
            if (foundIdx >= 0) _chosenReagentIndices.Add(foundIdx);
            else missing.Add(resourceId);
        }

        private void ResetRitualTargetForCurrentStation(int extraSalt = 0)
        {
            _ritualRollCounter++;
            bool mastery = _hub != null && _hub.Inventory.HasUpgrade("StationMastery");
            int seed = (int)DateTime.UtcNow.Ticks ^ (_ritualRollCounter * 977) ^ extraSalt ^ ((int)_currentStation * 313);
            _ritualGauge.ResetAndRollTarget(_currentStation, mastery, seed);
            _ritualCharge01 = _ritualGauge.Needle01;
        }

        private void OpenStationPanel(ProcessStationType stationType, Transform focusTarget)
        {
            _hub?.RequestClosePanelsPreservingFocus();
            _currentStation = stationType;
            _currentStationWorldTr = focusTarget;
            _selectedReagentIdx = _hub != null && _hub.Inventory.Reagents.Count > 0 ? 0 : -1;
            PickDefaultSolventSlot(excludingIndex: _selectedReagentIdx);
            _isHoldingRitual = false;
            _ritualHeldBySpace = false;
            ResetRitualTargetForCurrentStation(Time.frameCount * 31 + _selectedReagentIdx * 7);
            _chargePulseTimer = 0.0f;
            _hub?.SetModalOpen("Station", true);
            if (_stationPanel != null) _stationPanel.SetActive(true);
            RefreshStationUi();
            UpdateRitualGaugeVisuals();
        }

        private void PickDefaultSolventSlot(int excludingIndex, string preferredSolventId = null)
        {
            _selectedSolventInvIdx = -1;
            if (_hub == null) return;
            List<int> solIndices = _hub.Inventory.GetSolventIndices();
            if (!string.IsNullOrEmpty(preferredSolventId))
            {
                for (int i = 0; i < solIndices.Count; i++)
                {
                    int si = solIndices[i];
                    if (si != excludingIndex && string.Equals(_hub.Inventory.Reagents[si].Id, preferredSolventId, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedSolventInvIdx = si;
                        return;
                    }
                }
            }
            foreach (int si in solIndices)
            {
                if (si != excludingIndex)
                {
                    _selectedSolventInvIdx = si;
                    return;
                }
            }
        }

        private bool StationRequiresSolvent => _currentStation == ProcessStationType.Ablution || _currentStation == ProcessStationType.Maceration;

        private bool CanExecuteStation()
        {
            if (_hub == null || _selectedReagentIdx < 0 || _selectedReagentIdx >= _hub.Inventory.Reagents.Count) return false;
            if (!StationRequiresSolvent) return true;
            return _selectedSolventInvIdx >= 0
                && _selectedSolventInvIdx < _hub.Inventory.Reagents.Count
                && _selectedSolventInvIdx != _selectedReagentIdx;
        }

        private void RefreshStationUi()
        {
            if (_hub == null) return;
            bool isCryst = _currentStation == ProcessStationType.Crystallization;
            if (_stationIconImg != null) _stationIconImg.sprite = UiSprites.GetStationIcon(_currentStation);
            if (_stationRibbonImg != null)
            {
                _stationRibbonImg.color = isCryst ? new Color(0.08f, 0.44f, 0.48f, 1.0f) : AlchemyPalette.CedarFrame;
            }
            if (_stationRingImg != null)
            {
                _stationRingImg.color = isCryst ? new Color(0.55f, 0.98f, 0.95f, 1.0f) : Color.white;
            }
            _stationTitle.text = GetStationDisplayTitle(_currentStation);
            if (_stationTaglineText != null)
            {
                _stationTaglineText.text = isCryst
                    ? "HERO STATION: Lock Potion Form (Drink / Splash / Cloud / Pool / Cluster / Coat) + +6% Purity!"
                    : AlchemyGuideFormatter.GetStationPurposeTagline(_currentStation);
                _stationTaglineText.color = isCryst ? new Color(0.06f, 0.42f, 0.46f, 1.0f) : AlchemyPalette.EmeraldAction;
            }
            if (_ritualHoldLabel != null) _ritualHoldLabel.text = GetHoldActionLabel(_currentStation);

            UiFactory.ClearChildren(_stationReagentContent);
            CreateScrollHeader("ReagHdr", _stationReagentContent, "1. Select Reagent from Bag", 22.0f, 34.0f);

            List<ReagentStackGroup> stStacks = _hub.Inventory.BuildStackedGroups();
            if (_selectedReagentIdx < 0 || _selectedReagentIdx >= _hub.Inventory.Reagents.Count)
            {
                _selectedReagentIdx = stStacks.Count > 0 ? stStacks[0].FirstIndex : -1;
            }
            for (int g = 0; g < stStacks.Count; g++)
            {
                ReagentStackGroup grp = stStacks[g];
                int idx = grp.FirstIndex;
                SubstanceProfile sub = grp.Representative;
                bool selected = grp.Indices.Contains(_selectedReagentIdx);
                bool isProc = sub.ProcessHistory != null && sub.ProcessHistory.Count > 0;
                Color bg = selected ? AlchemyPalette.ArcaneTeal : AlchemyPalette.Parchment;
                Color fg = selected ? Color.white : AlchemyPalette.InkDark;
                string countPrefix = grp.Count > 1 ? string.Format("x{0} ", grp.Count) : string.Empty;
                UnityEngine.UI.Button btn = UiFactory.CreateButton("Reagent_" + g, _stationReagentContent, countPrefix + FormatSubstanceButton(sub), bg, fg, () =>
                {
                    _selectedReagentIdx = idx;
                    if (_selectedSolventInvIdx == idx) PickDefaultSolventSlot(excludingIndex: idx);
                    ResetRitualTargetForCurrentStation(idx * 17);
                    RefreshStationUi();
                }, 84.0f, 15.5f, UiSprites.GetSubstanceIcon(sub));

                string stateLabel = grp.Count > 1
                    ? string.Format("{0} x{1}", isProc ? "PROC" : "RAW", grp.Count)
                    : (isProc ? "PROCESSED" : "RAW");
                UiFactory.CreateStatusPill(
                    "StatePill",
                    btn.transform,
                    stateLabel,
                    isProc ? AlchemyPalette.EmeraldAction : AlchemyPalette.GoldDeep,
                    Color.white,
                    new Vector2(0.72f, 0.56f),
                    new Vector2(0.98f, 0.90f),
                    16.5f
                );
            }

            _zoneCoarseTxt = null;
            _zoneSweetTxt = null;
            _zoneOverTxt = null;
            UiFactory.ClearChildren(_stationControlsContent);
            if (StationRequiresSolvent)
            {
                HashSet<int> solExclude = new HashSet<int>();
                if (_selectedReagentIdx >= 0) solExclude.Add(_selectedReagentIdx);
                List<ReagentStackGroup> solStacks = _hub.Inventory.BuildStackedGroups(requireSolvent: true, excludedIndices: solExclude);

                bool stillValid = false;
                for (int i = 0; i < solStacks.Count; i++)
                {
                    if (solStacks[i].Indices.Contains(_selectedSolventInvIdx))
                    {
                        stillValid = true;
                        break;
                    }
                }
                if (!stillValid)
                {
                    _selectedSolventInvIdx = solStacks.Count > 0 ? solStacks[0].FirstIndex : -1;
                }

                CreateScrollHeader("SolHdr", _stationControlsContent, "2. Owned Solvent (1x Stacked)", 22.0f, 34.0f);

                for (int sg = 0; sg < solStacks.Count; sg++)
                {
                    ReagentStackGroup grp = solStacks[sg];
                    int capturedIdx = grp.FirstIndex;
                    SubstanceProfile sol = grp.Representative;
                    bool active = grp.Indices.Contains(_selectedSolventInvIdx);
                    string label = grp.Count > 1
                        ? string.Format("x{0} {1}", grp.Count, sol.DisplayName)
                        : sol.DisplayName;
                    UnityEngine.UI.Button solBtn = UiFactory.CreateButton(
                        "Sol_" + sg,
                        _stationControlsContent,
                        label,
                        active ? AlchemyPalette.EmeraldAction : AlchemyPalette.Parchment,
                        active ? Color.white : AlchemyPalette.InkDark,
                        () =>
                        {
                            _selectedSolventInvIdx = capturedIdx;
                            RefreshStationUi();
                        },
                        58.0f,
                        19.5f,
                        UiSprites.DropletIcon
                    );
                    UiFactory.CreateStatusPill(
                        "SolCountPill",
                        solBtn.transform,
                        "x" + grp.Count,
                        active ? new Color(0.08f, 0.42f, 0.28f, 1.0f) : AlchemyPalette.ArcaneTeal,
                        Color.white,
                        new Vector2(0.76f, 0.22f),
                        new Vector2(0.98f, 0.78f),
                        16.0f
                    );
                }

                if (solStacks.Count == 0)
                {
                    GameObject warn = UiFactory.CreatePanel("NoSolventWarn", _stationControlsContent, AlchemyPalette.CoralAlert, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, false);
                    warn.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 104.0f);
                    LayoutElement wLe = warn.AddComponent<LayoutElement>();
                    wLe.minHeight = 104.0f;
                    wLe.preferredHeight = 104.0f;
                    TextMeshProUGUI wt = UiFactory.CreateTmpText("W", warn.transform, "No owned Solvent in Bag!\nGather Clear/Muddy Water at Misty Creek or buy from Caravan.", 19.0f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                    RectTransform wRt = wt.GetComponent<RectTransform>();
                    wRt.anchorMin = Vector2.zero;
                    wRt.anchorMax = Vector2.one;
                    wRt.offsetMin = new Vector2(10.0f, 6.0f);
                    wRt.offsetMax = new Vector2(-10.0f, -6.0f);
                }
            }
            else if (isCryst)
            {
                CreateScrollHeader("FormHdr", _stationControlsContent, "2. HERO: Lock Potion Form", 22.0f, 34.0f);
                foreach (DeliveryForm form in Enum.GetValues(typeof(DeliveryForm)))
                {
                    DeliveryForm fVal = form;
                    bool active = _targetForm == fVal;
                    UnityEngine.UI.Button fBtn = UiFactory.CreateButton(
                        "Form_" + fVal,
                        _stationControlsContent,
                        FormatDeliveryFormCard(fVal),
                        active ? new Color(0.08f, 0.48f, 0.52f, 1.0f) : AlchemyPalette.Parchment,
                        active ? Color.white : AlchemyPalette.InkDark,
                        () =>
                        {
                            _targetForm = fVal;
                            RefreshStationUi();
                        },
                        68.0f,
                        15.5f,
                        UiSprites.GetDeliveryFormIcon(fVal)
                    );
                    if (active)
                    {
                        UiFactory.CreateStatusPill(
                            "FormLockPill",
                            fBtn.transform,
                            "LOCKED",
                            AlchemyPalette.GoldDeep,
                            Color.white,
                            new Vector2(0.75f, 0.56f),
                            new Vector2(0.98f, 0.90f),
                            13.5f
                        );
                    }
                }
                SyncCrystallizerHeroFxTint();
            }
            else
            {
                CreateScrollHeader("TipHdr", _stationControlsContent, "Dynamic Timing Zones", 22.0f, 34.0f);
                _zoneCoarseTxt = CreateZoneCard(_stationControlsContent, "Coarse", "Under-Processed", AlchemyPalette.GoldDeep);
                _zoneSweetTxt = CreateZoneCard(_stationControlsContent, "Sweet", "Sweet Spot & Gold Bullseye", AlchemyPalette.EmeraldAction);
                _zoneOverTxt = CreateZoneCard(_stationControlsContent, "Over", "Volatile Overcharge", AlchemyPalette.CoralAlert);
                UpdateDynamicZoneCardsText();
            }

            UpdateBatchButtonVisuals();
            UpdateStationUpgradeBadge();
            UpdateRitualGaugeVisuals();
            UpdateStationPreviewBanner();
        }

        private void UpdateBatchButtonVisuals()
        {
            for (int i = 0; i < _batchBtns.Length; i++)
            {
                if (_batchBtns[i] == null) continue;
                bool active = _batchCount == BatchSizes[i];
                UnityEngine.UI.Image img = _batchBtns[i].GetComponent<UnityEngine.UI.Image>();
                TextMeshProUGUI txt = _batchBtns[i].GetComponentInChildren<TextMeshProUGUI>();
                if (img != null) img.color = active ? AlchemyPalette.EmeraldAction : AlchemyPalette.Parchment;
                if (txt != null) txt.color = active ? Color.white : AlchemyPalette.InkDark;
            }
        }

        private void UpdateStationUpgradeBadge()
        {
            if (_stationUpgradeBadgeText == null || _hub == null) return;
            bool hasSilverMortar = _hub.Inventory.HasUpgrade("SilverMortar");
            bool hasStationMastery = _hub.Inventory.HasUpgrade("StationMastery");
            List<string> activeBuffs = new List<string>();
            if (hasSilverMortar && _currentStation == ProcessStationType.Trituration)
            {
                activeBuffs.Add("Silver Mortar (+18% Pot, +8% Pur)");
            }
            if (hasStationMastery)
            {
                activeBuffs.Add("Station Mastery (+8% Pot, +5% Pur)");
            }

            if (activeBuffs.Count > 0)
            {
                _stationUpgradeBadgeText.text = "ACTIVE: " + string.Join("  •  ", activeBuffs);
                _stationUpgradeBadgeText.color = AlchemyPalette.EmeraldAction;
            }
            else if (hasSilverMortar)
            {
                _stationUpgradeBadgeText.text = "Owned: Silver Mortar (Mortar) • Unlock Mastery at Caravan";
                _stationUpgradeBadgeText.color = AlchemyPalette.InkMuted;
            }
            else
            {
                _stationUpgradeBadgeText.text = "Upgrades: Silver Mortar & Station Mastery at Caravan";
                _stationUpgradeBadgeText.color = AlchemyPalette.InkMuted;
            }
        }

        private void UpdateRitualGaugeVisuals()
        {
            float charge = Mathf.Clamp01(_ritualCharge01);
            float swMin = _ritualGauge.SweetMin;
            float swMax = _ritualGauge.SweetMax;
            float bMin = _ritualGauge.BullseyeMin;
            float bMax = _ritualGauge.BullseyeMax;

            RitualGaugeEvaluation eval = _ritualGauge.Evaluate(charge);
            bool inBullseye = eval.Zone == RitualHitZone.Bullseye;
            bool inSweetSpot = eval.Zone == RitualHitZone.SweetSpot || inBullseye;
            bool isUnder = eval.Zone == RitualHitZone.Coarse;

            if (_sweetSpotBandRt != null)
            {
                _sweetSpotBandRt.anchorMin = new Vector2(swMin, 0.0f);
                _sweetSpotBandRt.anchorMax = new Vector2(swMax, 1.0f);
            }
            if (_bullseyeCoreRt != null)
            {
                _bullseyeCoreRt.anchorMin = new Vector2(bMin, 0.06f);
                _bullseyeCoreRt.anchorMax = new Vector2(bMax, 0.94f);
            }
            if (_sweetSpotBadgeRt != null)
            {
                float mid = (swMin + swMax) * 0.5f;
                float minX = Mathf.Clamp(mid - 0.085f, 0.02f, 0.81f);
                _sweetSpotBadgeRt.anchorMin = new Vector2(minX, 0.12f);
                _sweetSpotBadgeRt.anchorMax = new Vector2(minX + 0.17f, 0.88f);
            }
            if (_sweetSpotLabel != null)
            {
                _sweetSpotLabel.text = inBullseye ? "GOLD ZONE!" : "SWEET SPOT";
                _sweetSpotLabel.color = inBullseye ? AlchemyPalette.GoldAccent : Color.white;
            }

            if (_ritualGaugeFill != null)
            {
                _ritualGaugeFill.fillAmount = charge;
                _ritualGaugeFill.color = inBullseye
                    ? AlchemyPalette.GoldAccent
                    : (inSweetSpot ? AlchemyPalette.EmeraldAction : (isUnder ? AlchemyPalette.GoldDeep : AlchemyPalette.CoralAlert));
            }
            if (_ritualNeedleRt != null)
            {
                _ritualNeedleRt.anchorMin = new Vector2(charge, 0.0f);
                _ritualNeedleRt.anchorMax = new Vector2(charge, 1.0f);
            }
            if (_processBtn != null)
            {
                bool ready = CanExecuteStation();
                _processBtn.interactable = ready;
                UnityEngine.UI.Image pImg = _processBtn.GetComponent<UnityEngine.UI.Image>();
                if (_isHoldingRitual)
                {
                    if (pImg != null)
                    {
                        pImg.color = inBullseye
                            ? AlchemyPalette.GoldDeep
                            : (inSweetSpot ? new Color(0.14f, 0.76f, 0.44f, 1.0f) : (isUnder ? AlchemyPalette.CedarFrame : AlchemyPalette.CoralAlert));
                    }
                    if (_ritualHoldLabel != null)
                    {
                        _ritualHoldLabel.text = inBullseye
                            ? "RELEASE NOW! [GOLD BULLSEYE +22%]"
                            : (inSweetSpot
                                ? "RELEASE NOW! [SWEET SPOT]"
                                : (isUnder ? "PING-PONG SWEEP... CATCH MOVING ZONE!" : "VOLATILE ZONE! WAIT FOR RETURN OR RELEASE!"));
                    }
                }
                else
                {
                    if (pImg != null) pImg.color = ready ? (_currentStation == ProcessStationType.Crystallization ? new Color(0.08f, 0.48f, 0.52f, 1.0f) : AlchemyPalette.EmeraldAction) : AlchemyPalette.CedarDark;
                    if (_ritualHoldLabel != null) _ritualHoldLabel.text = "HOLD [CLICK] OR [SPACE] -> RELEASE ON MOVING SWEET SPOT";
                }
            }
        }

        private void UpdateDynamicZoneCardsText()
        {
            int pMin = Mathf.RoundToInt(_ritualGauge.SweetMin * 100.0f);
            int pMax = Mathf.RoundToInt(_ritualGauge.SweetMax * 100.0f);
            int bMin = Mathf.RoundToInt(_ritualGauge.BullseyeMin * 100.0f);
            int bMax = Mathf.RoundToInt(_ritualGauge.BullseyeMax * 100.0f);
            if (_zoneCoarseTxt != null)
            {
                _zoneCoarseTxt.text = string.Format("Coarse (< {0}%)\nGentle yield, longer buff duration", pMin);
            }
            if (_zoneSweetTxt != null)
            {
                _zoneSweetTxt.text = string.Format("Sweet ({0}-{1}%) • Gold ({2}-{3}%)\n+7/+12% Purity & +14/+22% Power!", pMin, pMax, bMin, bMax);
            }
            if (_zoneOverTxt != null)
            {
                _zoneOverTxt.text = string.Format("Volatile Overcharge (> {0}%)\n+16% Raw Power, -10% Purity, +Chaos", pMax);
            }
        }

        private int ComputePlannedBatchCount(out int matchingStackCount)
        {
            matchingStackCount = 0;
            if (!CanExecuteStation()) return 0;
            List<ReagentStackGroup> groups = _hub.Inventory.BuildStackedGroups();
            ReagentStackGroup targetGrp = null;
            ReagentStackGroup solventGrp = null;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Indices.Contains(_selectedReagentIdx)) targetGrp = groups[i];
                if (StationRequiresSolvent && groups[i].Indices.Contains(_selectedSolventInvIdx)) solventGrp = groups[i];
            }
            matchingStackCount = targetGrp != null ? targetGrp.Count : 1;
            if (!StationRequiresSolvent)
            {
                return Mathf.Min(_batchCount, matchingStackCount);
            }
            if (solventGrp == null) return 1;
            if (targetGrp == solventGrp)
            {
                return Mathf.Min(_batchCount, matchingStackCount / 2);
            }
            return Mathf.Min(_batchCount, Mathf.Min(matchingStackCount, solventGrp.Count));
        }

        private void UpdateStationPreviewBanner()
        {
            if (_stationPreviewBanner == null || _hub == null) return;
            if (_selectedReagentIdx < 0 || _selectedReagentIdx >= _hub.Inventory.Reagents.Count)
            {
                _stationPreviewBanner.text = "No reagent selected. Gather herbs, ores, or monster drops from the forest.";
                return;
            }

            SubstanceProfile input = _hub.Inventory.Reagents[_selectedReagentIdx];
            string stateStr = (input.ProcessHistory != null && input.ProcessHistory.Count > 0)
                ? "PROCESSED (" + string.Join(" > ", input.ProcessHistory) + ")"
                : "RAW (Unrefined)";

            if (StationRequiresSolvent && !CanExecuteStation())
            {
                _stationPreviewBanner.text = string.Format("Selected: {0} [{1}]\nMISSING SOLVENT: Collect Pure/Muddy Water at Misty Creek or Wolf Blood first!", input.DisplayName, stateStr);
                return;
            }

            float previewParam = _isHoldingRitual ? _ritualCharge01 : Mathf.Clamp01((_ritualGauge.SweetMin + _ritualGauge.SweetMax) * 0.5f);
            RitualGaugeEvaluation eval = _ritualGauge.Evaluate(previewParam);
            string zoneTag = _currentStation == ProcessStationType.Crystallization
                ? string.Format("{0} | LOCK {1}", eval.ZoneLabel, _targetForm)
                : eval.ZoneLabel;
            SubstanceProfile solvent = StationRequiresSolvent && _selectedSolventInvIdx >= 0 && _selectedSolventInvIdx < _hub.Inventory.Reagents.Count
                ? _hub.Inventory.Reagents[_selectedSolventInvIdx]
                : null;

            SubstanceOperationResult sim = _hub.Operators.Execute(_currentStation, input.Clone(), new OperatorContext
            {
                Solvent = solvent != null ? solvent.Clone() : null,
                Intensity = eval.MappedOperatorParam,
                Duration = eval.MappedOperatorParam,
                TargetForm = _targetForm,
                HasSilverMortar = _hub.Inventory.HasUpgrade("SilverMortar"),
                HasStationMastery = _hub.Inventory.HasUpgrade("StationMastery")
            });

            SubstanceProfile outSub = sim.PrimaryOutput;
            RitualTimingGaugeState.ApplyEvaluationBonuses(outSub, eval);

            int planned = ComputePlannedBatchCount(out int _);
            int displayCount = Mathf.Max(1, planned);
            string costText = solvent != null
                ? string.Format("Consumes: x{0} {1} + x{0} {2}", displayCount, input.DisplayName, solvent.DisplayName)
                : string.Format("Transforms: x{0} {1}", displayCount, input.DisplayName);
            _stationPreviewBanner.text = string.Format(
                "INPUT: {0} [{1}]   |   {2}\nLIVE [{3}] -> {4}  (Purity {5:0}%->{6:0}%  •  Chaos {7:0}%->{8:0}%)",
                input.DisplayName,
                stateStr,
                costText,
                zoneTag,
                outSub.DisplayName,
                input.Coherence,
                outSub.Coherence,
                input.Entropy,
                outSub.Entropy
            );
        }

        private static TextMeshProUGUI CreateZoneCard(Transform parent, string title, string desc, Color pillColor)
        {
            GameObject card = UiFactory.CreatePanel("Zone_" + title, parent, AlchemyPalette.Parchment, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(0.0f, 72.0f);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.minHeight = 72.0f;
            le.preferredHeight = 72.0f;
            UiFactory.CreatePanel("Stripe", card.transform, pillColor, new Vector2(0.0f, 0.08f), new Vector2(0.04f, 0.92f), Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
            TextMeshProUGUI txt = UiFactory.CreateTmpText("Txt", card.transform, title + "\n" + desc, 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold);
            RectTransform rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.07f, 0.05f);
            rt.anchorMax = new Vector2(0.96f, 0.95f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return txt;
        }

        private void BeginRitualHold(bool bySpace)
        {
            if (_isHoldingRitual) return;
            if (!CanExecuteStation())
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                return;
            }
            _isHoldingRitual = true;
            _ritualHeldBySpace = bySpace;
            _ritualHoldTime = 0.0f;
            _ritualGauge.BeginHoldSweep();
            _ritualCharge01 = _ritualGauge.Needle01;
            _chargePulseTimer = 0.0f;
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.05f);
            UpdateRitualGaugeVisuals();
            UpdateDynamicZoneCardsText();
            UpdateStationPreviewBanner();
        }

        private void OnRitualHoldStart()
        {
            BeginRitualHold(bySpace: false);
        }

        private void OnRitualHoldRelease()
        {
            if (!_isHoldingRitual || _ritualHeldBySpace) return;
            FinishRitualHold();
        }

        private void FinishRitualHold()
        {
            if (!_isHoldingRitual) return;
            _isHoldingRitual = false;
            _ritualHeldBySpace = false;
            _chargePulseTimer = 0.0f;
            float param = Mathf.Clamp(_ritualCharge01, 0.04f, 1.0f);
            UpdateRitualGaugeVisuals();
            ExecuteCurrentStation(param);
        }

        private void ExecuteCurrentStation(float param)
        {
            if (!CanExecuteStation())
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                return;
            }

            SubstanceProfile firstTarget = _hub.Inventory.Reagents[_selectedReagentIdx];
            string targetId = firstTarget.Id;
            string targetDisplayName = firstTarget.DisplayName;
            string preferredSolventId = StationRequiresSolvent && _selectedSolventInvIdx >= 0 && _selectedSolventInvIdx < _hub.Inventory.Reagents.Count
                ? _hub.Inventory.Reagents[_selectedSolventInvIdx].Id
                : null;

            List<ReagentStackGroup> groups = _hub.Inventory.BuildStackedGroups();
            ReagentStackGroup targetGrp = null;
            ReagentStackGroup solventGrp = null;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Indices.Contains(_selectedReagentIdx)) targetGrp = groups[i];
                if (StationRequiresSolvent && groups[i].Indices.Contains(_selectedSolventInvIdx)) solventGrp = groups[i];
            }

            List<int> candidateTargets = new List<int> { _selectedReagentIdx };
            if (targetGrp != null)
            {
                for (int i = 0; i < targetGrp.Indices.Count; i++)
                {
                    if (targetGrp.Indices[i] != _selectedReagentIdx) candidateTargets.Add(targetGrp.Indices[i]);
                }
            }

            List<int> candidateSolvents = new List<int>();
            if (StationRequiresSolvent)
            {
                candidateSolvents.Add(_selectedSolventInvIdx);
                if (solventGrp != null)
                {
                    for (int i = 0; i < solventGrp.Indices.Count; i++)
                    {
                        if (solventGrp.Indices[i] != _selectedSolventInvIdx) candidateSolvents.Add(solventGrp.Indices[i]);
                    }
                }
            }

            int desiredCount = Mathf.Min(_batchCount, candidateTargets.Count);
            HashSet<int> usedIndices = new HashSet<int>();
            List<int> batchTargets = new List<int>();
            List<int> batchSolvents = new List<int>();
            int tCursor = 0;
            int sCursor = 0;

            while (batchTargets.Count < desiredCount)
            {
                while (tCursor < candidateTargets.Count && usedIndices.Contains(candidateTargets[tCursor])) tCursor++;
                if (tCursor >= candidateTargets.Count) break;
                int tIdx = candidateTargets[tCursor];
                usedIndices.Add(tIdx);

                if (StationRequiresSolvent)
                {
                    while (sCursor < candidateSolvents.Count && usedIndices.Contains(candidateSolvents[sCursor])) sCursor++;
                    if (sCursor >= candidateSolvents.Count)
                    {
                        usedIndices.Remove(tIdx);
                        break;
                    }
                    int sIdx = candidateSolvents[sCursor];
                    usedIndices.Add(sIdx);
                    batchTargets.Add(tIdx);
                    batchSolvents.Add(sIdx);
                }
                else
                {
                    batchTargets.Add(tIdx);
                }
            }

            if (batchTargets.Count == 0)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                return;
            }

            bool hasSilverMortar = _hub.Inventory.HasUpgrade("SilverMortar");
            bool hasStationMastery = _hub.Inventory.HasUpgrade("StationMastery");
            RitualGaugeEvaluation eval = _ritualGauge.Evaluate(param);
            bool sweetSpot = eval.Zone == RitualHitZone.SweetSpot || eval.Zone == RitualHitZone.Bullseye;

            List<SubstanceProfile> producedOutputs = new List<SubstanceProfile>();
            List<SubstanceProfile> producedByproducts = new List<SubstanceProfile>();
            List<int> toRemove = new List<int>();

            for (int b = 0; b < batchTargets.Count; b++)
            {
                int tIdx = batchTargets[b];
                SubstanceProfile target = _hub.Inventory.Reagents[tIdx];
                SubstanceProfile solvent = StationRequiresSolvent ? _hub.Inventory.Reagents[batchSolvents[b]] : null;

                SubstanceOperationResult res = _hub.Operators.Execute(_currentStation, target, new OperatorContext
                {
                    Solvent = solvent != null ? solvent.Clone() : null,
                    Intensity = eval.MappedOperatorParam,
                    Duration = eval.MappedOperatorParam,
                    TargetForm = _targetForm,
                    HasSilverMortar = hasSilverMortar,
                    HasStationMastery = hasStationMastery
                });

                toRemove.Add(tIdx);
                if (StationRequiresSolvent) toRemove.Add(batchSolvents[b]);

                if (res.PrimaryOutput != null)
                {
                    RitualTimingGaugeState.ApplyEvaluationBonuses(res.PrimaryOutput, eval);
                    producedOutputs.Add(res.PrimaryOutput);
                }
                if (res.ByproductOutput != null) producedByproducts.Add(res.ByproductOutput);
            }

            _hub.Inventory.RemoveReagentsByIndices(toRemove);
            int remainingRawCount = 0;
            for (int i = 0; i < _hub.Inventory.Reagents.Count; i++)
            {
                SubstanceProfile r = _hub.Inventory.Reagents[i];
                bool isRaw = r.ProcessHistory == null || r.ProcessHistory.Count == 0;
                if (isRaw && string.Equals(r.Id, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    remainingRawCount++;
                }
            }

            int firstOutputIdx = -1;
            for (int i = 0; i < producedOutputs.Count; i++)
            {
                _hub.Inventory.AddReagent(producedOutputs[i]);
                if (firstOutputIdx < 0) firstOutputIdx = _hub.Inventory.Reagents.Count - 1;
            }
            for (int i = 0; i < producedByproducts.Count; i++)
            {
                _hub.Inventory.AddReagent(producedByproducts[i]);
            }

            SelectNextAvailableReagent(targetId, firstOutputIdx);
            PickDefaultSolventSlot(excludingIndex: _selectedReagentIdx, preferredSolventId: preferredSolventId);
            ResetRitualTargetForCurrentStation(batchTargets.Count * 17 + Time.frameCount);

            if (producedOutputs.Count > 0)
            {
                PlayStationJuice(producedOutputs[0]);
            }
            if (sweetSpot)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CrystalChime, 0.05f);
            }

            string remainNote = remainingRawCount > 0
                ? string.Format(" ({0} raw left)", remainingRawCount)
                : " (Raw stack depleted!)";
            string solventCapNote = (StationRequiresSolvent && batchTargets.Count < desiredCount) ? " [Solvents Depleted]" : string.Empty;
            _hub.PostToast(string.Format("Processed x{0} {1} [{2}]{3}{4}", batchTargets.Count, targetDisplayName, eval.ZoneLabel, remainNote, solventCapNote));

            _hub.NotifyInventoryChanged();
            RefreshStationUi();
        }

        private void SelectNextAvailableReagent(string previousId, int fallbackOutputIdx)
        {
            _selectedReagentIdx = -1;
            if (_hub == null || _hub.Inventory.Reagents.Count == 0) return;

            for (int i = 0; i < _hub.Inventory.Reagents.Count; i++)
            {
                SubstanceProfile sub = _hub.Inventory.Reagents[i];
                bool isRaw = sub.ProcessHistory == null || sub.ProcessHistory.Count == 0;
                if (isRaw && string.Equals(sub.Id, previousId, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedReagentIdx = i;
                    return;
                }
            }

            for (int i = 0; i < _hub.Inventory.Reagents.Count; i++)
            {
                SubstanceProfile sub = _hub.Inventory.Reagents[i];
                bool isRaw = sub.ProcessHistory == null || sub.ProcessHistory.Count == 0;
                bool isSolvent = sub.Tags != null && sub.Tags.Contains("Solvent");
                if (isRaw && !isSolvent)
                {
                    _selectedReagentIdx = i;
                    return;
                }
            }

            for (int i = 0; i < _hub.Inventory.Reagents.Count; i++)
            {
                SubstanceProfile sub = _hub.Inventory.Reagents[i];
                bool isRaw = sub.ProcessHistory == null || sub.ProcessHistory.Count == 0;
                if (isRaw)
                {
                    _selectedReagentIdx = i;
                    return;
                }
            }

            if (fallbackOutputIdx >= 0 && fallbackOutputIdx < _hub.Inventory.Reagents.Count)
            {
                _selectedReagentIdx = fallbackOutputIdx;
            }
            else
            {
                _selectedReagentIdx = 0;
            }
        }

        private void PlayStationJuice(SubstanceProfile output)
        {
            AlchemySfxType sfx = AlchemySfxType.MortarThud;
            if (_currentStation == ProcessStationType.Ablution || _currentStation == ProcessStationType.Maceration) sfx = AlchemySfxType.WaterSplash;
            else if (_currentStation == ProcessStationType.Calcination) sfx = AlchemySfxType.BellowsWhoosh;
            else if (_currentStation == ProcessStationType.Crystallization || _currentStation == ProcessStationType.Distillation) sfx = AlchemySfxType.CrystalChime;

            AlchemyAudioManager.Instance?.PlaySfx(sfx, 0.07f);
            if (_currentStationWorldTr != null)
            {
                GameFeelManager.Instance?.PopScale(_currentStationWorldTr, 1.08f, 0.16f);
                List<EssenceChannelValue> ch = output.ActiveSpectrum.GetSortedChannels();
                Color burstCol = ch.Count > 0 ? AlchemyPalette.ForEssence(ch[0].Essence) : AlchemyPalette.GoldAccent;
                GameFeelManager.Instance?.EmitBurst(_currentStationWorldTr.position + Vector3.up * 0.75f, burstCol, 14, 2.6f);
            }
        }

        private static void CreateScrollHeader(string name, Transform parent, string text, float fontSize, float height)
        {
            TextMeshProUGUI hdr = UiFactory.CreateTmpText(name, parent, text, fontSize, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            hdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, height);
            LayoutElement le = hdr.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
        }

        private void OpenCauldronPanel(Transform focusTarget)
        {
            _hub?.RequestClosePanelsPreservingFocus();
            _chosenReagentIndices.Clear();
            List<int> solIndices = _hub != null ? _hub.Inventory.GetSolventIndices() : new List<int>();
            _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
            _hub?.SetModalOpen("Cauldron", true);
            if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
            RefreshCauldronUi();
        }

        private void RefreshCauldronUi()
        {
            if (_hub == null) return;

            UiFactory.ClearChildren(_cauldronBaseContent);
            CreateScrollHeader("BaseHdr", _cauldronBaseContent, "1. Owned Base Fluid", 21.0f, 30.0f);

            List<int> solIndices = _hub.Inventory.GetSolventIndices();
            if (_selectedCauldronBaseIdx >= _hub.Inventory.Reagents.Count || !solIndices.Contains(_selectedCauldronBaseIdx))
            {
                _selectedCauldronBaseIdx = solIndices.Count > 0 ? solIndices[0] : -1;
            }

            if (solIndices.Count == 0)
            {
                GameObject warn = UiFactory.CreatePanel("NoBaseWarn", _cauldronBaseContent, AlchemyPalette.CoralAlert, new Vector2(0.0f, 1.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, false);
                warn.GetComponent<RectTransform>().sizeDelta = new Vector2(0.0f, 84.0f);
                LayoutElement wLe = warn.AddComponent<LayoutElement>();
                wLe.minHeight = 84.0f;
                wLe.preferredHeight = 84.0f;
                TextMeshProUGUI wt = UiFactory.CreateTmpText("W", warn.transform, "0 Solvents Owned!\nDraw Spring/Muddy Water at Creek.", 18.5f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
                RectTransform wRt = wt.GetComponent<RectTransform>();
                wRt.anchorMin = Vector2.zero;
                wRt.anchorMax = Vector2.one;
                wRt.offsetMin = new Vector2(6.0f, 4.0f);
                wRt.offsetMax = new Vector2(-6.0f, -4.0f);
            }
            else
            {
                List<ReagentStackGroup> solStacks = _hub.Inventory.BuildStackedGroups(requireSolvent: true);
                for (int sg = 0; sg < solStacks.Count; sg++)
                {
                    ReagentStackGroup grp = solStacks[sg];
                    int capIdx = grp.FirstIndex;
                    SubstanceProfile sol = grp.Representative;
                    bool active = grp.Indices.Contains(_selectedCauldronBaseIdx);
                    string prefix = grp.Count > 1 ? string.Format("x{0} ", grp.Count) : string.Empty;
                    UiFactory.CreateButton("Base_" + sg, _cauldronBaseContent, prefix + sol.DisplayName, active ? AlchemyPalette.EmeraldAction : AlchemyPalette.Parchment, active ? Color.white : AlchemyPalette.InkDark, () =>
                    {
                        _selectedCauldronBaseIdx = capIdx;
                        _chosenReagentIndices.Remove(capIdx);
                        RefreshCauldronUi();
                    }, 54.0f, 18.5f, UiSprites.DropletIcon);
                }
            }

            UpdateHeatStirBarVisuals();

            UiFactory.ClearChildren(_cauldronInventoryContent);
            CreateScrollHeader("InvHdr", _cauldronInventoryContent, "2. Owned Bag Items (Max " + MaxCauldronReagents + ")", 21.0f, 30.0f);
            SubstanceProfile activeBase = (_selectedCauldronBaseIdx >= 0 && _selectedCauldronBaseIdx < _hub.Inventory.Reagents.Count)
                ? _hub.Inventory.Reagents[_selectedCauldronBaseIdx]
                : null;
            List<SubstanceProfile> currentPotList = new List<SubstanceProfile>();
            for (int p = 0; p < _chosenReagentIndices.Count; p++)
            {
                int ci = _chosenReagentIndices[p];
                if (ci >= 0 && ci < _hub.Inventory.Reagents.Count)
                {
                    currentPotList.Add(_hub.Inventory.Reagents[ci]);
                }
            }
            HashSet<int> excluded = new HashSet<int>(_chosenReagentIndices);
            if (_selectedCauldronBaseIdx >= 0) excluded.Add(_selectedCauldronBaseIdx);
            List<ReagentStackGroup> bagStacks = _hub.Inventory.BuildStackedGroups(excludedIndices: excluded);
            for (int bgIdx = 0; bgIdx < bagStacks.Count; bgIdx++)
            {
                ReagentStackGroup grp = bagStacks[bgIdx];
                int idx = grp.FirstIndex;
                SubstanceProfile sub = grp.Representative;
                string prefix = grp.Count > 1 ? string.Format("x{0} ", grp.Count) : string.Empty;
                UnityEngine.UI.Button btn = UiFactory.CreateButton("InvAdd_" + bgIdx, _cauldronInventoryContent, prefix + FormatSubstanceButton(sub), AlchemyPalette.Parchment, AlchemyPalette.InkDark, () =>
                {
                    if (_chosenReagentIndices.Count < MaxCauldronReagents)
                    {
                        _chosenReagentIndices.Add(idx);
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CauldronBubble, 0.09f);
                        RefreshCauldronUi();
                    }
                    else
                    {
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                        _hub.PostToast("Cauldron pot is full (Max " + MaxCauldronReagents + " reagents)!");
                    }
                }, 86.0f, 17.5f, UiSprites.GetSubstanceIcon(sub));
                ReactionPrediction pred = AlchemyGuideFormatter.PredictNextAddition(
                    _hub.BrewResolver,
                    activeBase,
                    currentPotList,
                    sub,
                    _heat,
                    _stir,
                    _hub.GetExtraRules()
                );
                Color pillCol = GetReactionPillColor(pred.Tone);
                UiFactory.CreateStatusPill("ReactionPill", btn.transform, pred.BadgeText, pillCol, Color.white, new Vector2(0.58f, 0.56f), new Vector2(0.98f, 0.90f), 14.5f);
            }

            UiFactory.ClearChildren(_cauldronSlotsContent);
            CreateScrollHeader("SlotHdr", _cauldronSlotsContent, string.Format("3. Inside Pot ({0}/{1})", _chosenReagentIndices.Count, MaxCauldronReagents), 20.0f, 28.0f);
            const float filledSlotHeight = 50.0f;
            const float emptySlotHeight = 36.0f;
            for (int s = 0; s < _chosenReagentIndices.Count; s++)
            {
                int slotPos = s;
                int invIdx = _chosenReagentIndices[s];
                if (invIdx < 0 || invIdx >= _hub.Inventory.Reagents.Count) continue;
                SubstanceProfile sub = _hub.Inventory.Reagents[invIdx];
                string slotLabel = string.Format("#{0} {1}\n{2}", s + 1, sub.DisplayName, AlchemyGuideFormatter.GetPlainRoleLabel(sub));
                UnityEngine.UI.Button slotBtn = UiFactory.CreateButton("SlotRemove_" + s, _cauldronSlotsContent, slotLabel, AlchemyPalette.GoldAccent, AlchemyPalette.InkDark, () =>
                {
                    _chosenReagentIndices.RemoveAt(slotPos);
                    RefreshCauldronUi();
                }, filledSlotHeight, 14.5f, UiSprites.GetSubstanceIcon(sub));
                RectTransform slotBtnRt = slotBtn.GetComponent<RectTransform>();
                slotBtnRt.sizeDelta = new Vector2(0.0f, filledSlotHeight);
                LayoutElement slotLe = slotBtn.GetComponent<LayoutElement>();
                if (slotLe != null)
                {
                    slotLe.minHeight = filledSlotHeight;
                    slotLe.preferredHeight = filledSlotHeight;
                }
                Transform lblTf = slotBtn.transform.Find("Label");
                if (lblTf != null)
                {
                    RectTransform lblRt = lblTf.GetComponent<RectTransform>();
                    lblRt.offsetMax = new Vector2(-104.0f, -3.0f);
                }
                UiFactory.CreateStatusPill("RemovePill", slotBtn.transform, "Remove", AlchemyPalette.CoralAlert, Color.white, new Vector2(0.75f, 0.22f), new Vector2(0.98f, 0.78f), 13.5f);
            }
            for (int s = _chosenReagentIndices.Count; s < MaxCauldronReagents; s++)
            {
                GameObject emptySlot = UiFactory.CreatePanel(
                    "SlotEmpty_" + s,
                    _cauldronSlotsContent,
                    new Color(0.86f, 0.79f, 0.64f, 0.52f),
                    new Vector2(0.0f, 1.0f),
                    new Vector2(1.0f, 1.0f),
                    Vector2.zero,
                    new Vector2(0.0f, emptySlotHeight),
                    false,
                    UiSprites.ParchmentFrame,
                    true,
                    false
                );
                RectTransform esRt = emptySlot.GetComponent<RectTransform>();
                esRt.sizeDelta = new Vector2(0.0f, emptySlotHeight);
                LayoutElement esLe = emptySlot.AddComponent<LayoutElement>();
                esLe.minHeight = emptySlotHeight;
                esLe.preferredHeight = emptySlotHeight;

                TextMeshProUGUI esTxt = UiFactory.CreateTmpText(
                    "EmptySlotText",
                    emptySlot.transform,
                    "Slot " + (s + 1) + " • Empty (Click a bag item ->)",
                    14.5f,
                    AlchemyPalette.InkMuted,
                    TextAlignmentOptions.MidlineLeft,
                    AlchemyFontStyle.BodyBold,
                    false
                );
                RectTransform estRt = esTxt.GetComponent<RectTransform>();
                estRt.anchorMin = Vector2.zero;
                estRt.anchorMax = Vector2.one;
                estRt.offsetMin = new Vector2(12.0f, 2.0f);
                estRt.offsetMax = new Vector2(-10.0f, -2.0f);
            }

            bool hasBase = _selectedCauldronBaseIdx >= 0 && _selectedCauldronBaseIdx < _hub.Inventory.Reagents.Count;
            bool hasVial = _hub.Inventory.EmptyVials > 0;
            bool canBrew = hasBase && hasVial && _chosenReagentIndices.Count > 0;

            if (_cauldronCostText != null)
            {
                if (!hasVial) _cauldronCostText.text = "CANNOT BREW: 0 Empty Crystal Vials left! Buy more at Merchant Caravan.";
                else if (!hasBase) _cauldronCostText.text = "CANNOT BREW: No Solvent owned! Draw Spring or Muddy Water at Misty Creek.";
                else _cauldronCostText.text = string.Format("Cost: 1x Base Fluid + {0}x Reagent(s) + 1x Empty Vial (Owned: {1})", _chosenReagentIndices.Count, _hub.Inventory.EmptyVials);
                _cauldronCostText.color = canBrew ? AlchemyPalette.InkDark : AlchemyPalette.CoralAlert;
            }
            if (_clearPotBtn != null)
            {
                bool hasItems = _chosenReagentIndices.Count > 0;
                _clearPotBtn.interactable = hasItems;
                UnityEngine.UI.Image clImg = _clearPotBtn.GetComponent<UnityEngine.UI.Image>();
                if (clImg != null) clImg.color = hasItems ? AlchemyPalette.CoralAlert : AlchemyPalette.CedarDark;
            }
            if (_repeatLastBtn != null)
            {
                bool hasLast = _lastBrewReagentIds.Count > 0;
                _repeatLastBtn.interactable = hasLast;
                UnityEngine.UI.Image rlImg = _repeatLastBtn.GetComponent<UnityEngine.UI.Image>();
                if (rlImg != null) rlImg.color = hasLast ? AlchemyPalette.GoldDeep : AlchemyPalette.CedarDark;
            }
            if (_brewBtn != null)
            {
                _brewBtn.interactable = canBrew;
                UnityEngine.UI.Image bImg = _brewBtn.GetComponent<UnityEngine.UI.Image>();
                if (bImg != null) bImg.color = canBrew ? AlchemyPalette.ArcaneTeal : AlchemyPalette.CedarDark;
            }

            BrewedPotionResult preview = BuildSessionPreview();
            UpdatePhaseWheelMarkers();
            if (preview != null && _chosenReagentIndices.Count > 0)
            {
                Color pCol = Color.HSVToRGB(preview.DominantHue01, 0.85f, 1.0f);
                Color sCol = Color.HSVToRGB(preview.VfxProfile != null ? preview.VfxProfile.SecondaryHue01 : preview.DominantHue01, 0.85f, 1.0f);
                float liveWobble = _heat == HeatLevel.Overheat ? 0.042f : (_heat == HeatLevel.Simmer ? 0.014f : 0.026f);
                _hub.BroadcastLiveCauldronPreview(pCol, sCol, liveWobble);

                _phaseVerdictText.text = preview.DominantPhaseRelation == PhaseRelation.InPhase
                    ? "HARMONY SYNERGY (x1.45!)"
                    : (preview.DominantPhaseRelation == PhaseRelation.AntiPhase ? "CLASH PARADOX (EXPLOSIVE!)" : "DUAL HYBRID BLEND");
                _phaseVerdictText.color = preview.DominantPhaseRelation == PhaseRelation.InPhase
                    ? AlchemyPalette.EmeraldAction
                    : (preview.DominantPhaseRelation == PhaseRelation.AntiPhase ? AlchemyPalette.CoralAlert : AlchemyPalette.InkDark);

                _previewFlaskLiquid.color = pCol;
                _previewFormIcon.sprite = UiSprites.GetDeliveryFormIcon(preview.DeliveryForm);
                _previewCohFill.fillAmount = Mathf.Clamp01(preview.Coherence / 100.0f);
                _previewEntFill.fillAmount = Mathf.Clamp01(preview.Entropy / 100.0f);

                _cauldronPreview.text = string.Format("{0}\n{1}", preview.DisplayName, AlchemyGuideFormatter.DescribePotionPlainSummary(preview));
            }
            else
            {
                _phaseVerdictText.text = "LIVE POTION PREVIEW";
                _phaseVerdictText.color = AlchemyPalette.InkDark;
                _previewFlaskLiquid.color = AlchemyPalette.ArcaneTeal;
                _previewFormIcon.sprite = UiSprites.GetDeliveryFormIcon(DeliveryForm.ThrowSplash);
                _previewCohFill.fillAmount = 0.7f;
                _previewEntFill.fillAmount = 0.3f;
                _cauldronPreview.text = "Add a Base Fluid + 1-" + MaxCauldronReagents + " reagents to preview effects & usage.";
            }
        }

        private void UpdatePhaseWheelMarkers()
        {
            for (int i = 0; i < _phaseMarkers.Count; i++)
            {
                GameObject m = _phaseMarkers[i];
                if (m == null) continue;
                m.transform.SetParent(null);
                if (Application.isPlaying) Destroy(m);
                else DestroyImmediate(m);
            }
            _phaseMarkers.Clear();

            if (_phaseWheelRt == null || _hub == null) return;

            for (int i = 0; i < _chosenReagentIndices.Count; i++)
            {
                int idx = _chosenReagentIndices[i];
                if (idx < 0 || idx >= _hub.Inventory.Reagents.Count) continue;
                SubstanceProfile sub = _hub.Inventory.Reagents[idx];
                float rad = sub.PhaseAngle * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 52.0f;

                GameObject marker = new GameObject("Marker_" + i);
                marker.transform.SetParent(_phaseWheelRt, false);
                RectTransform rt = marker.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(30.0f, 30.0f);
                UnityEngine.UI.Image img = marker.AddComponent<UnityEngine.UI.Image>();
                List<EssenceChannelValue> ch = sub.ActiveSpectrum.GetSortedChannels();
                img.sprite = ch.Count > 0 ? UiSprites.GetEssenceEmblem(ch[0].Essence) : UiSprites.WaxSeal;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _phaseMarkers.Add(marker);
            }
        }

        private CauldronSession BuildCauldronSession()
        {
            if (_hub == null || _chosenReagentIndices.Count == 0) return null;
            SubstanceProfile baseFluid = _selectedCauldronBaseIdx >= 0 && _selectedCauldronBaseIdx < _hub.Inventory.Reagents.Count
                ? _hub.Inventory.Reagents[_selectedCauldronBaseIdx]
                : null;
            CauldronSession session = new CauldronSession
            {
                BaseLiquid = baseFluid,
                Heat = _heat,
                Stir = _stir
            };
            foreach (int idx in _chosenReagentIndices)
            {
                if (idx >= 0 && idx < _hub.Inventory.Reagents.Count) session.Reagents.Add(_hub.Inventory.Reagents[idx]);
            }
            return session;
        }

        private BrewedPotionResult BuildSessionPreview()
        {
            CauldronSession session = BuildCauldronSession();
            if (session == null) return null;
            return _hub.BrewResolver.Resolve(session, _hub.GetExtraRules());
        }

        private void ExecuteBrewPotion()
        {
            if (_hub == null || _chosenReagentIndices.Count == 0)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                _hub?.PostToast("Add at least 1 reagent into the cauldron!");
                return;
            }
            if (_selectedCauldronBaseIdx < 0 || _selectedCauldronBaseIdx >= _hub.Inventory.Reagents.Count)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                _hub.PostToast("Need a Base Fluid solvent in your Bag!");
                return;
            }
            if (_hub.Inventory.EmptyVials <= 0)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
                _hub.PostToast("No Empty Vials left! Buy more from the Merchant.");
                return;
            }

            CauldronSession session = BuildCauldronSession();
            if (session == null) return;
            BrewedPotionResult result = _hub.BrewResolver.Resolve(session, _hub.GetExtraRules());
            if (result == null) return;
            if (!_hub.Inventory.TryConsumeEmptyVial()) return;

            _lastBrewBaseId = session.BaseLiquid != null ? session.BaseLiquid.Id : string.Empty;
            _lastBrewReagentIds.Clear();
            for (int i = 0; i < session.Reagents.Count; i++)
            {
                if (session.Reagents[i] != null && !string.IsNullOrEmpty(session.Reagents[i].Id))
                {
                    _lastBrewReagentIds.Add(session.Reagents[i].Id);
                }
            }
            _lastBrewHeat = session.Heat;
            _lastBrewStir = session.Stir;

            bool isNewDiscovery = !_hub.Inventory.Journal.Entries.ContainsKey(result.SignatureHash);
            List<int> consumed = new List<int>(_chosenReagentIndices);
            int usedReagentCount = _chosenReagentIndices.Count;
            consumed.Add(_selectedCauldronBaseIdx);
            _hub.Inventory.RemoveReagentsByIndices(consumed);
            _chosenReagentIndices.Clear();
            _selectedCauldronBaseIdx = -1;

            _hub.Inventory.AddPotion(result, session);
            _hub.NotifyInventoryChanged();
            _hub.RequestCloseAllPanels();
            _hub.RequestBrewVisual(result, isNewDiscovery);
            _hub.PostToast(string.Format("Brewed: {0} (-1 Base, -{1} Reagents, {2} Vials left)", result.DisplayName, usedReagentCount, _hub.Inventory.EmptyVials));
        }

        private static string GetStationDisplayTitle(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Ablution: return "Ablution Basin";
                case ProcessStationType.Trituration: return "Mortar & Pestle";
                case ProcessStationType.Calcination: return "Crucible Furnace";
                case ProcessStationType.Maceration: return "Maceration Rack";
                case ProcessStationType.Distillation: return "Alembic Still";
                case ProcessStationType.Crystallization: return "CRYSTALLIZER PRESS - FORM SHAPER";
                default: return station.ToString();
            }
        }

        private static string GetHoldActionLabel(ProcessStationType station)
        {
            if (station == ProcessStationType.Crystallization)
            {
                return "HOLD [CLICK / SPACE] -> LOCK FORM ON MOVING SWEET SPOT!";
            }
            return "HOLD [CLICK / SPACE] -> RELEASE ON MOVING SWEET SPOT";
        }

        private static string FormatDeliveryFormCard(DeliveryForm form)
        {
            switch (form)
            {
                case DeliveryForm.Drink: return "Drink Elixir\n[F] Self Heal / Strength Buff";
                case DeliveryForm.ThrowSplash: return "Splash Flask\n[RMB/R] Fast Impact Blast AoE";
                case DeliveryForm.GasCloud: return "Gas Cloud\n[RMB/R] Lingering Vapor Zone";
                case DeliveryForm.StickyPool: return "Sticky Pool\n[RMB/R] Slow Trap & Ground Reaction";
                case DeliveryForm.ClusterBomb: return "Cluster Bomb\n[RMB/R] Splits into 3 Sub-Blasts";
                case DeliveryForm.ToolCoat: return "Weapon Coat\n[F] Elemental Staff-Blade Buff";
                default: return form.ToString();
            }
        }

        private void SyncCrystallizerHeroFxTint()
        {
            if (_currentStationWorldTr == null) return;
            CrystallizerHeroFx heroFx = _currentStationWorldTr.GetComponent<CrystallizerHeroFx>();
            if (heroFx != null)
            {
                heroFx.SetPreviewFormTint(_targetForm);
            }
        }

        private static string FormatSubstanceButton(SubstanceProfile sub)
        {
            string role = AlchemyGuideFormatter.GetPlainRoleLabel(sub);
            string habitat = AlchemyGuideFormatter.GetShortHabitatTag(sub.Id);
            string hist = sub.ProcessHistory != null && sub.ProcessHistory.Count > 0
                ? string.Join(" > ", sub.ProcessHistory)
                : "Raw";
            return string.Format("{0}\n{1}  •  {2}  •  {3}", sub.DisplayName, role, habitat, hist);
        }

        private static Color GetReactionPillColor(ReactionTagTone tone)
        {
            switch (tone)
            {
                case ReactionTagTone.Synergy: return AlchemyPalette.EmeraldAction;
                case ReactionTagTone.Explosive: return AlchemyPalette.CoralAlert;
                case ReactionTagTone.Poison: return new Color(0.28f, 0.54f, 0.22f, 1.0f);
                case ReactionTagTone.Frost: return AlchemyPalette.ArcaneTeal;
                case ReactionTagTone.Morph: return new Color(0.55f, 0.25f, 0.72f, 1.0f);
                case ReactionTagTone.Heal: return AlchemyPalette.EmeraldAction;
                default: return AlchemyPalette.GoldDeep;
            }
        }

        private void HidePanelsPreservingBrewState()
        {
            _isHoldingRitual = false;
            _ritualHeldBySpace = false;
            _chargePulseTimer = 0.0f;
            if (_stationPanel != null && _stationPanel.activeSelf)
            {
                if (_hub != null) _hub.PendingReturnStationType = _currentStation;
                _stationPanel.SetActive(false);
            }
            if (_cauldronPanel != null && _cauldronPanel.activeSelf)
            {
                _cauldronPanel.SetActive(false);
            }
            if (_hub != null)
            {
                _hub.SetModalOpen("Station", false);
                _hub.SetModalOpen("Cauldron", false);
            }
        }

        private void RestoreCauldronAfterBook()
        {
            if (_hub == null) return;
            if (_stationPanel != null) _stationPanel.SetActive(false);
            _hub.SetModalOpen("Station", false);
            _hub.SetModalOpen("Cauldron", true);
            if (_cauldronPanel != null) _cauldronPanel.SetActive(true);
            RefreshCauldronUi();
        }

        private void RestoreStationAfterBook(ProcessStationType stationType)
        {
            if (_hub == null) return;
            _currentStation = stationType;
            if (_cauldronPanel != null) _cauldronPanel.SetActive(false);
            _hub.SetModalOpen("Cauldron", false);
            _hub.SetModalOpen("Station", true);
            if (_stationPanel != null) _stationPanel.SetActive(true);
            RefreshStationUi();
        }

        private void ClosePanels()
        {
            _isHoldingRitual = false;
            _ritualHeldBySpace = false;
            _chargePulseTimer = 0.0f;
            if (_stationPanel != null) _stationPanel.SetActive(false);
            if (_cauldronPanel != null) _cauldronPanel.SetActive(false);
            if (_hub != null)
            {
                _hub.SetModalOpen("Station", false);
                _hub.SetModalOpen("Cauldron", false);
            }
            if (_hub == null || (!_hub.PreserveFocusOnClose && !_hub.IsModalUiOpen))
            {
                ThirdPersonOrbitCamera cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
                cam?.ExitFocus();
            }
        }
    }
}
