using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public sealed class AlchemyHudPresenter : MonoBehaviour
    {
        private sealed class FloatingEntry
        {
            public GameObject Go;
            public TextMeshProUGUI TextComp;
            public Vector3 WorldStart;
            public float Elapsed;
            public Color BaseColor;
            public float LastAlpha = -1.0f;
        }

        private sealed class BeltSlotView
        {
            public GameObject RootGo;
            public RectTransform RootRt;
            public UnityEngine.UI.Image CardBg;
            public UnityEngine.UI.Image SelectionGlow;
            public UnityEngine.UI.Image FlaskLiquid;
            public UnityEngine.UI.Image FlaskGlass;
            public UnityEngine.UI.Image EssenceBadge;
            public TextMeshProUGUI KeyBadge;
            public TextMeshProUGUI Label;
            public string LastLabel;
        }

        private sealed class CompassPip
        {
            public RectTransform Root;
            public TextMeshProUGUI Label;
            public bool IsCardinal;
            public float CardinalYawDeg;
            public Vector3 WorldPos;
            public bool IsQuestTarget;
            public float LastU = -10.0f;
        }

        private static readonly Color DashCooldownSlate = new Color(0.34f, 0.43f, 0.49f, 1.0f);

        private GameStateHub _hub;
        private PlayerAlchemistController _player;
        private PlayerStatusController _status;
        private GameFeelManager _feel;
        private AlchemyQuestController _questCtrl;
        private DayNightCycleController _dayNight;
        private Camera _mainCam;

        private GameObject _hudRoot;
        private Transform _floatingTextRoot;
        private GameObject _crosshairDot;
        private UnityEngine.UI.Image _crosshairImage;
        private GameObject _hintsCard;
        private UnityEngine.UI.Image _hpFill;
        private TextMeshProUGUI _hpText;
        private TextMeshProUGUI _goldValueText;
        private TextMeshProUGUI _vialValueText;
        private TextMeshProUGUI _pickaxeValueText;
        private TextMeshProUGUI _journalValueText;
        private TextMeshProUGUI _nextStepText;
        private TextMeshProUGUI _dayClockText;
        private GameObject _pinnedRecipeCard;
        private TextMeshProUGUI _pinnedRecipeTitle;
        private TextMeshProUGUI _pinnedRecipeBody;
        private GameObject _buffsCard;
        private TextMeshProUGUI _buffsText;
        private GameObject _questCard;
        private TextMeshProUGUI _questBadgeText;
        private TextMeshProUGUI _questTitleText;
        private TextMeshProUGUI _questBodyText;
        private GameObject _heldItemCard;
        private UnityEngine.UI.Image _heldIconGlow;
        private GameObject _heldFlaskRoot;
        private UnityEngine.UI.Image _heldFlaskLiquid;
        private UnityEngine.UI.Image _heldEssenceBadge;
        private UnityEngine.UI.Image _heldWeaponIcon;
        private TextMeshProUGUI _heldBadgeText;
        private UnityEngine.UI.Image _heldDeliveryPillBg;
        private TextMeshProUGUI _heldDeliveryPillText;
        private TextMeshProUGUI _heldTitleText;
        private TextMeshProUGUI _heldDescText;
        private GameObject _dashBadge;
        private UnityEngine.UI.Image _dashBadgeBg;
        private UnityEngine.UI.Image _dashFill;
        private TextMeshProUGUI _dashText;
        private RectTransform _compassViewport;
        private TextMeshProUGUI _compassReadoutText;
        private readonly List<CompassPip> _compassPips = new List<CompassPip>();
        private TextMeshProUGUI _promptText;
        private TextMeshProUGUI _toastText;
        private GameObject _promptPanel;
        private GameObject _toastPanel;
        private GameObject _milestonePanel;
        private TextMeshProUGUI _milestoneTitle;
        private TextMeshProUGUI _milestoneSub;
        private UnityEngine.UI.Image _milestoneFlaskLiquid;
        private Coroutine _milestoneRoutine;
        private RectTransform _beltPanelRt;
        private GameObject _beltReserveBadge;
        private TextMeshProUGUI _beltReserveText;
        private readonly List<BeltSlotView> _beltSlots = new List<BeltSlotView>();
        private readonly List<FloatingEntry> _floatingTexts = new List<FloatingEntry>();
        private readonly Stack<FloatingEntry> _floatingPool = new Stack<FloatingEntry>();
        private readonly StringBuilder _sharedSb = new StringBuilder(160);
        private readonly List<int> _lastBuffSeconds = new List<int>();
        private readonly List<string> _pinnedReqIds = new List<string>(8);
        private readonly List<int> _pinnedReqCounts = new List<int>(8);
        private float _toastTimer;
        private float _displayedHpRatio = 1.0f;
        private float _lastAssignedHpFill = -1.0f;
        private bool _previewOverride;
        private int _lastObservedHotbarIdx = -1;
        private int _lastObservedBladeCoatSec = -1;
        private int _lastBeltCapacity = -1;
        private string _lastBeltReserveText;
        private string _lastPinnedTitle;
        private string _lastPinnedBody;
        private int _lastDashState = -1;
        private float _lastDashFill = -1.0f;
        private string _lastDashText;
        private int _lastHpInt = -1;
        private int _lastMaxHpInt = -1;
        private string _lastHpText;
        private int _lastGold = int.MinValue;
        private int _lastVials = int.MinValue;
        private int _lastPickTier = int.MinValue;
        private int _lastJournalCount = int.MinValue;
        private string _lastGoldText;
        private string _lastVialText;
        private string _lastPickText;
        private string _lastJournalText;
        private string _lastNextStepText;
        private string _lastBuffsText;
        private int _lastBuffCoatSec = -2;
        private int _lastBuffActiveCount = -1;
        private string _lastPromptText;
        private string _lastToastText;
        private string _lastDayClockText;
        private int _lastDayNightState = -1;
        private string _lastQuestBadge;
        private string _lastQuestTitle;
        private string _lastQuestBody;
        private string _lastHeldBadge;
        private string _lastHeldTitle;
        private string _lastHeldDelivery;
        private string _lastHeldDesc;
        private string _lastCompassGoalLabel;
        private int _lastCompassDist = int.MinValue;
        private string _lastCompassReadout;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            _player = FindFirstObjectByType<PlayerAlchemistController>();
            _status = _player != null ? _player.Status : FindFirstObjectByType<PlayerStatusController>();
            _feel = FindFirstObjectByType<GameFeelManager>();
            _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            _dayNight = FindFirstObjectByType<DayNightCycleController>();
            _mainCam = Camera.main;
            BuildHudUi();
        }

        private Camera ResolveMainCamera()
        {
            if (_mainCam == null || !_mainCam.isActiveAndEnabled)
            {
                _mainCam = Camera.main;
            }
            return _mainCam;
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnInventoryChanged += RefreshStats;
                _hub.OnPinnedRecipeChanged += RefreshPinnedRecipeCard;
                _hub.OnToastMessage += ShowToast;
                _hub.OnDiscoveryMilestone += ShowDiscoveryMilestone;
                _hub.OnShellStateChanged += HandleShellChanged;
                _hub.OnOpenStation += HandleAnyOpen;
                _hub.OnOpenCauldron += HandleCauldronOpen;
                _hub.OnOpenMerchant += HandleCauldronOpen;
                _hub.OnToggleGrimoire += RefreshHudVisibility;
                _hub.OnToggleInventory += RefreshHudVisibility;
                _hub.OnCloseAllPanels += RefreshHudVisibility;
            }
            if (_status != null) _status.OnStatusChanged += RefreshStats;
            if (_feel != null) _feel.OnFloatingText += SpawnWorldPopup;
            if (_questCtrl != null) _questCtrl.OnQuestChanged += RefreshQuestCard;
            if (_dayNight != null) _dayNight.OnClockChanged += RefreshDayClock;
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnInventoryChanged -= RefreshStats;
                _hub.OnPinnedRecipeChanged -= RefreshPinnedRecipeCard;
                _hub.OnToastMessage -= ShowToast;
                _hub.OnDiscoveryMilestone -= ShowDiscoveryMilestone;
                _hub.OnShellStateChanged -= HandleShellChanged;
                _hub.OnOpenStation -= HandleAnyOpen;
                _hub.OnOpenCauldron -= HandleCauldronOpen;
                _hub.OnOpenMerchant -= HandleCauldronOpen;
                _hub.OnToggleGrimoire -= RefreshHudVisibility;
                _hub.OnToggleInventory -= RefreshHudVisibility;
                _hub.OnCloseAllPanels -= RefreshHudVisibility;
            }
            if (_status != null) _status.OnStatusChanged -= RefreshStats;
            if (_feel != null) _feel.OnFloatingText -= SpawnWorldPopup;
            if (_questCtrl != null) _questCtrl.OnQuestChanged -= RefreshQuestCard;
            if (_dayNight != null) _dayNight.OnClockChanged -= RefreshDayClock;

            if (_milestoneRoutine != null)
            {
                StopCoroutine(_milestoneRoutine);
                _milestoneRoutine = null;
            }
            if (_milestonePanel != null)
            {
                _milestonePanel.SetActive(false);
                _milestonePanel.transform.localScale = Vector3.one;
            }
        }

        private void HandleShellChanged(GameShellState _) => RefreshHudVisibility();
        private void HandleAnyOpen(ProcessStationType _, Transform __) => RefreshHudVisibility();
        private void HandleCauldronOpen(Transform _) => RefreshHudVisibility();

        private void Start()
        {
            RefreshStats();
            RefreshPinnedRecipeCard();
            RefreshQuestCard();
            RefreshDayClock();
            RefreshHudVisibility();
        }

        public void SetPreviewVisible(bool visible)
        {
            _previewOverride = visible;
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            if (_dayNight == null) _dayNight = FindFirstObjectByType<DayNightCycleController>();
            RefreshStats();
            RefreshPinnedRecipeCard();
            RefreshQuestCard();
            RefreshDayClock();
            if (_hudRoot != null) _hudRoot.SetActive(visible);
            if (visible)
            {
                ForceRefreshCompass(ResolveMainCamera());
                if (_promptPanel != null)
                {
                    _promptPanel.SetActive(true);
                    SetTextIfChanged(_promptText, "[E] Open Cottage Door", ref _lastPromptText);
                }
            }
            else if (_promptPanel != null)
            {
                _promptPanel.SetActive(false);
            }
        }

        public void ForceRefreshCompass(Camera cam)
        {
            RefreshCompassBar(cam != null ? cam : ResolveMainCamera());
        }

        private void Update()
        {
            if (!_previewOverride)
            {
                RefreshHudVisibility();
            }

            if (_toastPanel != null && _toastPanel.activeSelf)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0.0f)
                {
                    _toastPanel.SetActive(false);
                }
            }

            UpdateFloatingPopups();

            if (_hudRoot != null && !_hudRoot.activeSelf)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && _hintsCard != null && _hub != null && _hub.IsPlaying)
            {
                _hintsCard.SetActive(!_hintsCard.activeSelf);
            }

            if (_crosshairDot != null)
            {
                bool isAiming = _player != null && _player.IsAimingThrow;
                bool showCrosshair = (Cursor.lockState == CursorLockMode.Locked || isAiming) && _hub != null && _hub.IsPlaying;
                if (_crosshairDot.activeSelf != showCrosshair)
                {
                    _crosshairDot.SetActive(showCrosshair);
                }
                if (showCrosshair && _crosshairImage != null)
                {
                    int aimedCount = isAiming ? _player.AimedEnemyCount : 0;
                    float targetScale = isAiming ? (aimedCount > 0 ? 1.85f : 1.38f) : 1.0f;
                    _crosshairDot.transform.localScale = Vector3.Lerp(_crosshairDot.transform.localScale, Vector3.one * targetScale, Time.deltaTime * 16.0f);
                    _crosshairImage.color = !isAiming
                        ? new Color(1.0f, 0.96f, 0.80f, 0.72f)
                        : (aimedCount > 0 ? new Color(1.0f, 0.82f, 0.24f, 0.98f) : new Color(0.32f, 0.96f, 0.88f, 0.92f));
                }
            }

            if (_status != null && _hpFill != null)
            {
                float target = _status.MaxHealth > 0.0f ? Mathf.Clamp01(_status.Health / _status.MaxHealth) : 1.0f;
                float nextRatio = Mathf.Abs(_displayedHpRatio - target) < 0.0005f
                    ? target
                    : Mathf.Lerp(_displayedHpRatio, target, Time.deltaTime * 10.0f);
                _displayedHpRatio = nextRatio;
                if (Mathf.Abs(nextRatio - _lastAssignedHpFill) > 0.0005f || (nextRatio <= 0.0f && _lastAssignedHpFill != 0.0f) || (nextRatio >= 1.0f && _lastAssignedHpFill != 1.0f) || (nextRatio == target && _lastAssignedHpFill != target))
                {
                    _lastAssignedHpFill = nextRatio;
                    _hpFill.fillAmount = nextRatio;
                }
            }

            if (!_previewOverride && _player != null && _promptPanel != null && _promptText != null)
            {
                IInteractable interactable = _player.NearestInteractable;
                bool showPrompt = interactable != null && _hub != null && _hub.IsPlaying;
                if (_promptPanel.activeSelf != showPrompt)
                {
                    _promptPanel.SetActive(showPrompt);
                }
                if (showPrompt)
                {
                    SetTextIfChanged(_promptText, interactable.InteractionPrompt, ref _lastPromptText);
                }
            }

            RefreshDashMeter();
            RefreshBuffsCard(false);

            if (_player != null)
            {
                int currentIdx = _player.SelectedHotbarIndex;
                int coatSec = (_status != null && _status.HasBladeCoating && (_hub == null || _hub.Inventory.BrewedPotions.Count == 0))
                    ? Mathf.CeilToInt(Mathf.Max(0.0f, _status.BladeCoatRemaining))
                    : -1;
                if (currentIdx != _lastObservedHotbarIdx)
                {
                    RefreshBeltSlots();
                    RefreshHeldItemCard();
                }
                else if (coatSec != _lastObservedBladeCoatSec)
                {
                    RefreshHeldItemCard();
                }
            }

            RefreshCompassBar(ResolveMainCamera());
        }

        private void RefreshHudVisibility()
        {
            if (_previewOverride) return;
            if (_hudRoot == null || _hub == null) return;
            bool visible = _hub.ShellState == GameShellState.Playing && !_hub.IsModalUiOpen && !_hub.IsCutsceneActive;
            if (_hudRoot.activeSelf != visible)
            {
                _hudRoot.SetActive(visible);
            }
        }

        private void BuildHudUi()
        {
            Canvas canvas = UiFactory.EnsureMainCanvas(transform);
            _hudRoot = new GameObject("GameplayHudRoot");
            _hudRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRt = _hudRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image dot = UiFactory.CreateIcon("AimReticle", _hudRoot.transform, UiSprites.GlowHalo, new Color(1.0f, 0.96f, 0.80f, 0.72f), new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), new Vector2(-9.0f, -9.0f), new Vector2(9.0f, 9.0f));
            _crosshairDot = dot.gameObject;
            _crosshairImage = dot;
            _crosshairDot.SetActive(false);

            GameObject statsCard = UiFactory.CreatePanel(
                "HudStatsCard",
                _hudRoot.transform,
                AlchemyPalette.ParchmentTranslucent,
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(22.0f, -156.0f),
                new Vector2(560.0f, -20.0f),
                true,
                UiSprites.ParchmentFrame,
                true
            );

            UnityEngine.UI.Image portraitRing = UiFactory.CreateIcon("PortraitRing", statsCard.transform, UiSprites.PortraitRing, Color.white, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f), new Vector2(12.0f, -56.0f), new Vector2(124.0f, 56.0f));
            UiFactory.CreateIcon("PortraitImg", portraitRing.transform, UiSprites.AlchemistPortrait, Color.white, Vector2.zero, Vector2.one, new Vector2(9.0f, 9.0f), new Vector2(-9.0f, -9.0f));

            UiFactory.CreateIcon("HeartIcon", statsCard.transform, UiSprites.HeartIcon, Color.white, new Vector2(0.0f, 1.0f), new Vector2(0.0f, 1.0f), new Vector2(136.0f, -45.0f), new Vector2(170.0f, -11.0f));
            _hpFill = UiFactory.CreateProgressBar("HpBar", statsCard.transform, AlchemyPalette.CedarDark, AlchemyPalette.EmeraldAction, new Vector2(0.32f, 0.63f), new Vector2(0.96f, 0.88f));
            _hpText = UiFactory.CreateTmpText("HpText", _hpFill.transform.parent, "100 / 100", 20.0f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform hpRt = _hpText.GetComponent<RectTransform>();
            hpRt.anchorMin = Vector2.zero;
            hpRt.anchorMax = Vector2.one;
            hpRt.offsetMin = Vector2.zero;
            hpRt.offsetMax = Vector2.zero;

            _goldValueText = BuildStatPill(statsCard.transform, "GoldPill", UiSprites.CoinIcon, "80g", new Vector2(0.25f, 0.14f), new Vector2(0.42f, 0.54f));
            _vialValueText = BuildStatPill(statsCard.transform, "VialPill", UiSprites.VialIcon, "8", new Vector2(0.43f, 0.14f), new Vector2(0.59f, 0.54f));
            _pickaxeValueText = BuildStatPill(statsCard.transform, "PickPill", UiSprites.PickaxeIcon, "T1", new Vector2(0.60f, 0.14f), new Vector2(0.77f, 0.54f));
            _journalValueText = BuildStatPill(statsCard.transform, "BookPill", UiSprites.BookIcon, "0", new Vector2(0.78f, 0.14f), new Vector2(0.96f, 0.54f));

            _buffsCard = UiFactory.CreatePanel(
                "HudBuffsCard",
                _hudRoot.transform,
                new Color(AlchemyPalette.CedarFrame.r, AlchemyPalette.CedarFrame.g, AlchemyPalette.CedarFrame.b, 0.92f),
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(22.0f, -208.0f),
                new Vector2(560.0f, -166.0f),
                true,
                UiSprites.CedarFrame,
                true,
                false
            );
            UiFactory.AddSubCanvas(_buffsCard, false);
            _buffsText = UiFactory.CreateTmpText("BuffsText", _buffsCard.transform, "", 19.0f, AlchemyPalette.GoldAccent, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform bfRt = _buffsText.GetComponent<RectTransform>();
            bfRt.anchorMin = Vector2.zero;
            bfRt.anchorMax = Vector2.one;
            bfRt.offsetMin = new Vector2(18.0f, 3.0f);
            bfRt.offsetMax = new Vector2(-18.0f, -3.0f);
            _buffsCard.SetActive(false);

            _questCard = UiFactory.CreatePanel(
                "HudQuestCard",
                _hudRoot.transform,
                AlchemyPalette.ParchmentTranslucent,
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(22.0f, -310.0f),
                new Vector2(440.0f, -216.0f),
                true,
                UiSprites.ParchmentFrame,
                true
            );
            GameObject qBadgeBg = UiFactory.CreatePanel("QuestBadge", _questCard.transform, AlchemyPalette.CedarFrame, new Vector2(0.03f, 0.56f), new Vector2(0.32f, 0.88f), Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true);
            _questBadgeText = UiFactory.CreateTmpText("QBadgeTxt", qBadgeBg.transform, "CH 1/4  0/1", 15.0f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform qbRt = _questBadgeText.GetComponent<RectTransform>();
            qbRt.anchorMin = Vector2.zero;
            qbRt.anchorMax = Vector2.one;
            qbRt.offsetMin = Vector2.zero;
            qbRt.offsetMax = Vector2.zero;

            _questTitleText = UiFactory.CreateTmpText("QTitleTxt", _questCard.transform, "Ch 1: Apothecary Awakening", 17.5f, AlchemyPalette.GoldDeep, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform qtRt = _questTitleText.GetComponent<RectTransform>();
            qtRt.anchorMin = new Vector2(0.34f, 0.54f);
            qtRt.anchorMax = new Vector2(0.97f, 0.90f);
            qtRt.offsetMin = Vector2.zero;
            qtRt.offsetMax = Vector2.zero;

            _questBodyText = UiFactory.CreateTmpText("QBodyTxt", _questCard.transform, "Brew at Cauldron [E] & Drink 1 Potion [F]", 15.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.Body, false);
            RectTransform qbdRt = _questBodyText.GetComponent<RectTransform>();
            qbdRt.anchorMin = new Vector2(0.04f, 0.08f);
            qbdRt.anchorMax = new Vector2(0.96f, 0.52f);
            qbdRt.offsetMin = Vector2.zero;
            qbdRt.offsetMax = Vector2.zero;

            DisableRaycastsRecursive(statsCard);
            DisableRaycastsRecursive(_buffsCard);
            DisableRaycastsRecursive(_questCard);

            BuildHeldItemCard();

            GameObject compassBar = UiFactory.CreatePanel(
                "HudCompassBar",
                _hudRoot.transform,
                new Color(AlchemyPalette.CedarDark.r, AlchemyPalette.CedarDark.g, AlchemyPalette.CedarDark.b, 0.90f),
                new Vector2(0.5f, 1.0f),
                new Vector2(0.5f, 1.0f),
                new Vector2(-290.0f, -60.0f),
                new Vector2(290.0f, -12.0f),
                true,
                UiSprites.CedarFrame,
                true,
                false
            );
            UiFactory.AddSubCanvas(compassBar, false);
            GameObject compassTrack = new GameObject("CompassTrack");
            compassTrack.transform.SetParent(compassBar.transform, false);
            _compassViewport = compassTrack.AddComponent<RectTransform>();
            _compassViewport.anchorMin = new Vector2(0.03f, 0.08f);
            _compassViewport.anchorMax = new Vector2(0.71f, 0.92f);
            _compassViewport.offsetMin = Vector2.zero;
            _compassViewport.offsetMax = Vector2.zero;
            compassTrack.AddComponent<RectMask2D>();

            GameObject centerMarker = UiFactory.CreatePanel("CompassCenterTick", compassTrack.transform, AlchemyPalette.GoldAccent, new Vector2(0.5f, 0.0f), new Vector2(0.5f, 0.16f), new Vector2(-1.5f, 0.0f), new Vector2(1.5f, 0.0f), false, UiSprites.ProgressFill, false);
            centerMarker.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            _compassPips.Clear();
            AddCardinalCompassPip("N", 0.0f, AlchemyPalette.Parchment);
            AddCardinalCompassPip("E", 90.0f, AlchemyPalette.ParchmentDark);
            AddCardinalCompassPip("S", 180.0f, AlchemyPalette.ParchmentDark);
            AddCardinalCompassPip("W", -90.0f, AlchemyPalette.ParchmentDark);
            AddLandmarkCompassPip("HUT", new Vector3(0.0f, 0.28f, 3.40f), AlchemyPalette.GoldAccent, false);
            AddLandmarkCompassPip("PRESS", new Vector3(4.20f, 0.0f, -1.85f), new Color(0.45f, 0.96f, 0.92f), false);
            AddLandmarkCompassPip("CRK", new Vector3(9.50f, 0.0f, -4.60f), new Color(0.55f, 0.90f, 1.0f), false);
            AddLandmarkCompassPip("MIRE", new Vector3(15.50f, 0.0f, -13.50f), new Color(0.58f, 0.92f, 0.42f), false);
            AddLandmarkCompassPip("DEN", new Vector3(-16.50f, 0.0f, 14.00f), new Color(0.76f, 0.56f, 0.96f), false);
            AddLandmarkCompassPip("MINE", new Vector3(21.50f, 0.0f, 18.00f), new Color(1.0f, 0.72f, 0.26f), false);
            AddLandmarkCompassPip("SHP", new Vector3(-11.00f, 0.0f, -2.00f), AlchemyPalette.EmeraldAction, false);
            AddLandmarkCompassPip("*GOAL", Vector3.zero, new Color(1.0f, 0.92f, 0.28f), true);

            GameObject compassReadoutBg = UiFactory.CreatePanel("CompassReadoutBg", compassBar.transform, AlchemyPalette.CedarFrame, new Vector2(0.73f, 0.14f), new Vector2(0.97f, 0.86f), Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true);
            _compassReadoutText = UiFactory.CreateTmpText("CompassReadout", compassReadoutBg.transform, "CAULDRON 7m", 14.5f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform crRt = _compassReadoutText.GetComponent<RectTransform>();
            crRt.anchorMin = Vector2.zero;
            crRt.anchorMax = Vector2.one;
            crRt.offsetMin = new Vector2(4.0f, 0.0f);
            crRt.offsetMax = new Vector2(-4.0f, 0.0f);

            GameObject nextStepCard = UiFactory.CreatePanel(
                "HudNextStepCard",
                _hudRoot.transform,
                AlchemyPalette.ParchmentTranslucent,
                new Vector2(0.5f, 1.0f),
                new Vector2(0.5f, 1.0f),
                new Vector2(-290.0f, -112.0f),
                new Vector2(290.0f, -64.0f),
                true,
                UiSprites.ParchmentFrame,
                true
            );
            UiFactory.CreateIcon("GuideIco", nextStepCard.transform, UiSprites.Potion3DIcon, Color.white, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f), new Vector2(12.0f, -16.0f), new Vector2(44.0f, 16.0f));
            _nextStepText = UiFactory.CreateTmpText("NextStepTxt", nextStepCard.transform, "Next: Open [G] Recipes or Brew a Tonic at Cottage Cauldron", 15.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform nsRt = _nextStepText.GetComponent<RectTransform>();
            nsRt.anchorMin = Vector2.zero;
            nsRt.anchorMax = Vector2.one;
            nsRt.offsetMin = new Vector2(52.0f, 3.0f);
            nsRt.offsetMax = new Vector2(-12.0f, -3.0f);

            GameObject hintsCard = UiFactory.CreatePanel(
                "HudHintsCard",
                _hudRoot.transform,
                new Color(AlchemyPalette.CedarDark.r, AlchemyPalette.CedarDark.g, AlchemyPalette.CedarDark.b, 0.88f),
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-600.0f, -112.0f),
                new Vector2(-20.0f, -20.0f),
                true,
                UiSprites.CedarFrame,
                true
            );
            _hintsCard = hintsCard;
            TextMeshProUGUI hintsTxt = UiFactory.CreateTmpText(
                "HintsText",
                hintsCard.transform,
                "[LMB] Strike  •  [Ctrl/C] Dash  •  [MMB/V] Lock  •  [F] Drink\n[Hold RMB/R] Throw  •  [E] Use  •  [I/B] Bag  •  [G] Recipes  •  [H] Hints",
                15.5f,
                AlchemyPalette.Parchment,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold,
                false
            );
            RectTransform hRt = hintsTxt.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = new Vector2(14.0f, 6.0f);
            hRt.offsetMax = new Vector2(-14.0f, -6.0f);

            GameObject dayClockCard = UiFactory.CreatePanel(
                "HudDayClockCard",
                _hudRoot.transform,
                new Color(AlchemyPalette.CedarFrame.r, AlchemyPalette.CedarFrame.g, AlchemyPalette.CedarFrame.b, 0.94f),
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-280.0f, -156.0f),
                new Vector2(-20.0f, -118.0f),
                true,
                UiSprites.CedarFrame,
                true
            );
            _dayClockText = UiFactory.CreateTmpText("DayClockTxt", dayClockCard.transform, "Day 1  •  08:38 (Day)", 15.5f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform dcRt = _dayClockText.GetComponent<RectTransform>();
            dcRt.anchorMin = Vector2.zero;
            dcRt.anchorMax = Vector2.one;
            dcRt.offsetMin = new Vector2(10.0f, 2.0f);
            dcRt.offsetMax = new Vector2(-10.0f, -2.0f);

            _pinnedRecipeCard = UiFactory.CreatePanel(
                "HudPinnedRecipeCard",
                _hudRoot.transform,
                AlchemyPalette.ParchmentTranslucent,
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-295.0f, -274.0f),
                new Vector2(-20.0f, -164.0f),
                true,
                UiSprites.ParchmentFrame,
                true,
                false
            );
            UiFactory.AddSubCanvas(_pinnedRecipeCard, false);
            if (_pinnedRecipeCard.GetComponent<GraphicRaycaster>() == null)
            {
                _pinnedRecipeCard.AddComponent<GraphicRaycaster>();
            }
            _pinnedRecipeTitle = UiFactory.CreateTmpText(
                "PinnedTitleTxt",
                _pinnedRecipeCard.transform,
                "PINNED",
                14.0f,
                AlchemyPalette.GoldDeep,
                TextAlignmentOptions.MidlineLeft,
                AlchemyFontStyle.BodyBold,
                false
            );
            _pinnedRecipeTitle.enableAutoSizing = true;
            _pinnedRecipeTitle.fontSizeMin = 11.0f;
            _pinnedRecipeTitle.fontSizeMax = 14.0f;
            RectTransform ptRt = _pinnedRecipeTitle.GetComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.04f, 0.66f);
            ptRt.anchorMax = new Vector2(0.71f, 0.94f);
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button unpinBtn = UiFactory.CreateButton(
                "UnpinRecipeBtn",
                _pinnedRecipeCard.transform,
                "Unpin",
                AlchemyPalette.CoralAlert,
                Color.white,
                () => _hub?.SetPinnedRecipe(null),
                26.0f,
                12.0f
            );
            RectTransform upRt = unpinBtn.GetComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0.73f, 0.67f);
            upRt.anchorMax = new Vector2(0.96f, 0.93f);
            upRt.offsetMin = Vector2.zero;
            upRt.offsetMax = Vector2.zero;

            _pinnedRecipeBody = UiFactory.CreateTmpText(
                "PinnedBodyTxt",
                _pinnedRecipeCard.transform,
                string.Empty,
                13.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.TopLeft,
                AlchemyFontStyle.BodyBold,
                true
            );
            _pinnedRecipeBody.enableAutoSizing = true;
            _pinnedRecipeBody.fontSizeMin = 10.5f;
            _pinnedRecipeBody.fontSizeMax = 13.0f;
            RectTransform pbRt = _pinnedRecipeBody.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.04f, 0.06f);
            pbRt.anchorMax = new Vector2(0.96f, 0.63f);
            pbRt.offsetMin = Vector2.zero;
            pbRt.offsetMax = Vector2.zero;
            _pinnedRecipeCard.SetActive(false);

            UnityEngine.UI.Button bagBtn = UiFactory.CreateButton(
                "HudBagBtn",
                _hudRoot.transform,
                "Bag [I]",
                AlchemyPalette.EmeraldAction,
                Color.white,
                () => _hub?.RequestToggleInventory(),
                66.0f,
                21.0f,
                UiSprites.BagIcon
            );
            RectTransform bagRt = bagBtn.GetComponent<RectTransform>();
            bagRt.anchorMin = new Vector2(1.0f, 0.0f);
            bagRt.anchorMax = new Vector2(1.0f, 0.0f);
            bagRt.offsetMin = new Vector2(-430.0f, 24.0f);
            bagRt.offsetMax = new Vector2(-236.0f, 92.0f);

            UnityEngine.UI.Button grimoireQuickBtn = UiFactory.CreateButton(
                "HudGrimoireBtn",
                _hudRoot.transform,
                "Book [G]",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.GoldAccent,
                () => _hub?.RequestToggleGrimoire(),
                66.0f,
                21.0f,
                UiSprites.BookIcon
            );
            RectTransform gqRt = grimoireQuickBtn.GetComponent<RectTransform>();
            gqRt.anchorMin = new Vector2(1.0f, 0.0f);
            gqRt.anchorMax = new Vector2(1.0f, 0.0f);
            gqRt.offsetMin = new Vector2(-222.0f, 24.0f);
            gqRt.offsetMax = new Vector2(-22.0f, 92.0f);

            _toastPanel = UiFactory.CreatePanel(
                "ToastPanel",
                canvas.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.5f, 1.0f),
                new Vector2(0.5f, 1.0f),
                new Vector2(-320.0f, -168.0f),
                new Vector2(320.0f, -114.0f),
                true,
                UiSprites.RibbonBanner,
                true
            );
            _toastText = UiFactory.CreateTmpText("ToastText", _toastPanel.transform, "", 22.0f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform tRt = _toastText.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(26.0f, 4.0f);
            tRt.offsetMax = new Vector2(-26.0f, -4.0f);
            _toastPanel.SetActive(false);

            _promptPanel = UiFactory.CreatePanel(
                "PromptPanel",
                _hudRoot.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.5f, 0.0f),
                new Vector2(0.5f, 0.0f),
                new Vector2(-290.0f, 178.0f),
                new Vector2(290.0f, 236.0f),
                true,
                UiSprites.RibbonBanner,
                true
            );
            _promptText = UiFactory.CreateTmpText("PromptText", _promptPanel.transform, "[E] Interact", 22.0f, AlchemyPalette.GoldAccent, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform pRt = _promptText.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = new Vector2(24.0f, 3.0f);
            pRt.offsetMax = new Vector2(-24.0f, -3.0f);
            _promptPanel.SetActive(false);

            GameObject weaponBadge = UiFactory.CreatePanel(
                "HudWeaponBadge",
                _hudRoot.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.5f, 0.0f),
                new Vector2(0.5f, 0.0f),
                new Vector2(-545.0f, 18.0f),
                new Vector2(-402.0f, 162.0f),
                true,
                UiSprites.CedarFrame,
                true
            );
            GameObject weaponInner = UiFactory.CreatePanel("WeaponCard", weaponBadge.transform, AlchemyPalette.Parchment, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero, false, UiSprites.ParchmentFrame, true);
            UiFactory.CreateIcon("StaffIcon", weaponInner.transform, UiSprites.StaffBladeIcon, Color.white, new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.94f), Vector2.zero, Vector2.zero);
            UiFactory.CreateStatusPill("StrikeKey", weaponInner.transform, "[LMB] Strike", AlchemyPalette.EmeraldAction, Color.white, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.28f), 14.5f);

            _dashBadge = UiFactory.CreatePanel(
                "HudDashBadge",
                _hudRoot.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.5f, 0.0f),
                new Vector2(0.5f, 0.0f),
                new Vector2(-545.0f, 168.0f),
                new Vector2(-402.0f, 204.0f),
                true,
                UiSprites.CedarFrame,
                true,
                false
            );
            UiFactory.AddSubCanvas(_dashBadge, false);
            _dashBadgeBg = _dashBadge.GetComponent<UnityEngine.UI.Image>();
            _dashFill = UiFactory.CreateProgressBar("DashBar", _dashBadge.transform, AlchemyPalette.CedarDark, AlchemyPalette.EmeraldAction, Vector2.zero, Vector2.one);
            RectTransform dashBarRt = _dashFill.transform.parent.GetComponent<RectTransform>();
            dashBarRt.offsetMin = new Vector2(5.0f, 4.0f);
            dashBarRt.offsetMax = new Vector2(-5.0f, -4.0f);
            _dashText = UiFactory.CreateTmpText("DashText", _dashFill.transform.parent, "DASH READY", 13.0f, Color.white, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            _dashText.enableAutoSizing = true;
            _dashText.fontSizeMin = 10.0f;
            _dashText.fontSizeMax = 13.5f;
            RectTransform dashTxtRt = _dashText.GetComponent<RectTransform>();
            dashTxtRt.anchorMin = Vector2.zero;
            dashTxtRt.anchorMax = Vector2.one;
            dashTxtRt.offsetMin = new Vector2(4.0f, 0.0f);
            dashTxtRt.offsetMax = new Vector2(-4.0f, 0.0f);
            DisableRaycastsRecursive(_dashBadge);

            GameObject beltPanel = UiFactory.CreatePanel(
                "PotionBeltPanel",
                _hudRoot.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.5f, 0.0f),
                new Vector2(0.5f, 0.0f),
                new Vector2(-390.0f, 18.0f),
                new Vector2(470.0f, 162.0f),
                true,
                UiSprites.CedarFrame,
                true
            );
            _beltPanelRt = beltPanel.GetComponent<RectTransform>();
            for (int i = 0; i < PlayerInventoryModel.ExpandedBeltCapacity; i++)
            {
                int slotIdx = i;
                float xMin = 0.02f + i * 0.162f;
                GameObject slotCard = UiFactory.CreatePanel(
                    "BeltSlot_" + i,
                    beltPanel.transform,
                    AlchemyPalette.Parchment,
                    new Vector2(xMin, 0.10f),
                    new Vector2(xMin + 0.152f, 0.90f),
                    Vector2.zero,
                    Vector2.zero,
                    false,
                    UiSprites.ParchmentFrame,
                    true
                );

                UnityEngine.UI.Button slotBtn = slotCard.AddComponent<UnityEngine.UI.Button>();
                slotBtn.onClick.AddListener(() => _player?.SelectHotbarIndex(slotIdx));
                slotCard.AddComponent<UiButtonHover>();

                UnityEngine.UI.Image selGlow = UiFactory.CreateIcon("SelGlow", slotCard.transform, UiSprites.GlowHalo, AlchemyPalette.GoldAccent, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), new Vector2(-42.0f, -42.0f), new Vector2(42.0f, 42.0f));
                selGlow.enabled = false;

                UnityEngine.UI.Image liqImg = UiFactory.CreateIcon("FlaskLiquid", slotCard.transform, UiSprites.FlaskLiquid, AlchemyPalette.ArcaneTeal, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(-30.0f, -30.0f), new Vector2(30.0f, 30.0f));
                UnityEngine.UI.Image glassImg = UiFactory.CreateIcon("FlaskGlass", slotCard.transform, UiSprites.FlaskGlass, Color.white, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(-30.0f, -30.0f), new Vector2(30.0f, 30.0f));
                UnityEngine.UI.Image essImg = UiFactory.CreateIcon("EssencePin", slotCard.transform, UiSprites.GetEssenceEmblem(EssenceType.Aether), Color.white, new Vector2(1.0f, 1.0f), new Vector2(1.0f, 1.0f), new Vector2(-30.0f, -30.0f), new Vector2(-3.0f, -3.0f));

                TextMeshProUGUI keyBadge = UiFactory.CreateTmpText("KeyNum", slotCard.transform, (i + 1).ToString(), 18.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, false);
                RectTransform kRt = keyBadge.GetComponent<RectTransform>();
                kRt.anchorMin = new Vector2(0.08f, 0.70f);
                kRt.anchorMax = new Vector2(0.35f, 0.96f);
                kRt.offsetMin = Vector2.zero;
                kRt.offsetMax = Vector2.zero;

                TextMeshProUGUI lbl = UiFactory.CreateTmpText("SlotLabel", slotCard.transform, "Empty", 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.Bottom, AlchemyFontStyle.BodyBold, false);
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 11.5f;
                lbl.fontSizeMax = 17.5f;
                RectTransform lRt = lbl.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.04f, 0.04f);
                lRt.anchorMax = new Vector2(0.96f, 0.34f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;

                if (i >= PlayerInventoryModel.BaseBeltCapacity)
                {
                    slotCard.SetActive(false);
                }

                _beltSlots.Add(new BeltSlotView
                {
                    RootGo = slotCard,
                    RootRt = slotCard.GetComponent<RectTransform>(),
                    CardBg = slotCard.GetComponent<UnityEngine.UI.Image>(),
                    SelectionGlow = selGlow,
                    FlaskLiquid = liqImg,
                    FlaskGlass = glassImg,
                    EssenceBadge = essImg,
                    KeyBadge = keyBadge,
                    Label = lbl
                });
            }

            _beltReserveBadge = UiFactory.CreatePanel(
                "BeltReserveBadge",
                beltPanel.transform,
                AlchemyPalette.CedarDark,
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-72.0f, -14.0f),
                new Vector2(-6.0f, 16.0f),
                true,
                UiSprites.GlossButton,
                true,
                false
            );
            _beltReserveText = UiFactory.CreateTmpText(
                "BeltReserveTxt",
                _beltReserveBadge.transform,
                "+0",
                14.0f,
                AlchemyPalette.GoldAccent,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold,
                false
            );
            RectTransform brRt = _beltReserveText.GetComponent<RectTransform>();
            brRt.anchorMin = Vector2.zero;
            brRt.anchorMax = Vector2.one;
            brRt.offsetMin = Vector2.zero;
            brRt.offsetMax = Vector2.zero;
            DisableRaycastsRecursive(_beltReserveBadge);
            _beltReserveBadge.SetActive(false);

            _milestonePanel = UiFactory.CreateCedarFramedPanel("MilestoneBanner", canvas.transform, new Vector2(0.28f, 0.72f), new Vector2(0.72f, 0.91f), false);
            Transform mInner = _milestonePanel.transform.Find("InnerParchment");
            UiFactory.CreateSparkleField(mInner, 8, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
            UnityEngine.UI.Image halo = UiFactory.CreateIcon("MilestoneHalo", mInner, UiSprites.GlowHalo, AlchemyPalette.GoldAccent, new Vector2(0.14f, 0.50f), new Vector2(0.14f, 0.50f), new Vector2(-62.0f, -62.0f), new Vector2(62.0f, 62.0f));
            halo.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 22.0f;
            _milestoneFlaskLiquid = UiFactory.CreateIcon("MFlaskL", mInner, UiSprites.FlaskLiquid, AlchemyPalette.ArcaneTeal, new Vector2(0.14f, 0.50f), new Vector2(0.14f, 0.50f), new Vector2(-42.0f, -42.0f), new Vector2(42.0f, 42.0f));
            UiFactory.CreateIcon("MFlaskG", mInner, UiSprites.FlaskGlass, Color.white, new Vector2(0.14f, 0.50f), new Vector2(0.14f, 0.50f), new Vector2(-42.0f, -42.0f), new Vector2(42.0f, 42.0f));
            UiFactory.CreateIcon("MWax", mInner, UiSprites.WaxSeal, Color.white, new Vector2(0.91f, 0.50f), new Vector2(0.91f, 0.50f), new Vector2(-38.0f, -38.0f), new Vector2(38.0f, 38.0f));

            _milestoneTitle = UiFactory.CreateTmpText("MTitle", mInner, "NEW DISCOVERY LOGGED!", 30.0f, AlchemyPalette.GoldDeep, TextAlignmentOptions.Center, AlchemyFontStyle.Display);
            RectTransform mtRt = _milestoneTitle.GetComponent<RectTransform>();
            mtRt.anchorMin = new Vector2(0.24f, 0.50f);
            mtRt.anchorMax = new Vector2(0.84f, 0.92f);
            mtRt.offsetMin = Vector2.zero;
            mtRt.offsetMax = Vector2.zero;

            _milestoneSub = UiFactory.CreateTmpText("MSub", mInner, "", 20.0f, AlchemyPalette.InkDark, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold);
            RectTransform msRt = _milestoneSub.GetComponent<RectTransform>();
            msRt.anchorMin = new Vector2(0.24f, 0.10f);
            msRt.anchorMax = new Vector2(0.84f, 0.52f);
            msRt.offsetMin = Vector2.zero;
            msRt.offsetMax = Vector2.zero;

            DisableRaycastsRecursive(compassBar);
            DisableRaycastsRecursive(nextStepCard);
            DisableRaycastsRecursive(hintsCard);
            DisableRaycastsRecursive(dayClockCard);
            DisableRaycastsRecursive(_toastPanel);
            DisableRaycastsRecursive(_promptPanel);
            DisableRaycastsRecursive(weaponBadge);
            UnityEngine.UI.Image beltBg = beltPanel.GetComponent<UnityEngine.UI.Image>();
            if (beltBg != null) beltBg.raycastTarget = false;
            DisableRaycastsRecursive(_milestonePanel);

            GameObject floatingRoot = new GameObject("FloatingTextRoot");
            floatingRoot.transform.SetParent(_hudRoot.transform, false);
            RectTransform flRt = floatingRoot.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero;
            flRt.anchorMax = Vector2.one;
            flRt.offsetMin = Vector2.zero;
            flRt.offsetMax = Vector2.zero;
            UiFactory.AddSubCanvas(floatingRoot, false);
            _floatingTextRoot = floatingRoot.transform;

            _milestonePanel.SetActive(false);
            _hudRoot.SetActive(false);
        }

        private void BuildHeldItemCard()
        {
            _heldItemCard = UiFactory.CreatePanel(
                "HudHeldItemCard",
                _hudRoot.transform,
                new Color(AlchemyPalette.CedarFrame.r, AlchemyPalette.CedarFrame.g, AlchemyPalette.CedarFrame.b, 0.96f),
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(22.0f, -512.0f),
                new Vector2(440.0f, -318.0f),
                true,
                UiSprites.CedarFrame,
                true
            );

            GameObject inner = UiFactory.CreatePanel(
                "InnerParchment",
                _heldItemCard.transform,
                AlchemyPalette.ParchmentTranslucent,
                Vector2.zero,
                Vector2.one,
                new Vector2(6.0f, 6.0f),
                new Vector2(-6.0f, -6.0f),
                false,
                UiSprites.ParchmentFrame,
                true
            );

            GameObject iconFrame = UiFactory.CreatePanel(
                "IconFrame",
                inner.transform,
                AlchemyPalette.ParchmentDark,
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(8.0f, -72.0f),
                new Vector2(72.0f, -8.0f),
                false,
                UiSprites.ParchmentFrame,
                true
            );

            _heldIconGlow = UiFactory.CreateIcon(
                "IconGlow",
                iconFrame.transform,
                UiSprites.GlowHalo,
                AlchemyPalette.GoldAccent,
                Vector2.zero,
                Vector2.one,
                new Vector2(2.0f, 2.0f),
                new Vector2(-2.0f, -2.0f)
            );
            _heldIconGlow.enabled = false;

            _heldFlaskRoot = UiFactory.CreateLayeredPotionFlask("HeldPotionFlask", iconFrame.transform, AlchemyPalette.ArcaneTeal, false);
            RectTransform hfRt = _heldFlaskRoot.GetComponent<RectTransform>();
            hfRt.anchorMin = Vector2.zero;
            hfRt.anchorMax = Vector2.one;
            hfRt.offsetMin = new Vector2(5.0f, 5.0f);
            hfRt.offsetMax = new Vector2(-5.0f, -5.0f);
            Transform liquidTf = _heldFlaskRoot.transform.Find("Liquid");
            if (liquidTf != null)
            {
                _heldFlaskLiquid = liquidTf.GetComponent<UnityEngine.UI.Image>();
            }

            _heldWeaponIcon = UiFactory.CreateIcon(
                "HeldWeaponIcon",
                iconFrame.transform,
                UiSprites.StaffBladeIcon,
                Color.white,
                Vector2.zero,
                Vector2.one,
                new Vector2(6.0f, 6.0f),
                new Vector2(-6.0f, -6.0f)
            );
            _heldWeaponIcon.gameObject.SetActive(false);

            _heldEssenceBadge = UiFactory.CreateIcon(
                "EssencePin",
                iconFrame.transform,
                UiSprites.GetEssenceEmblem(EssenceType.Aether),
                Color.white,
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-21.0f, -21.0f),
                new Vector2(-3.0f, -3.0f)
            );
            _heldEssenceBadge.enabled = false;

            GameObject heldBadgeBg = UiFactory.CreatePanel(
                "HeldBadgePill",
                inner.transform,
                AlchemyPalette.CedarFrame,
                new Vector2(0.0f, 1.0f),
                new Vector2(0.0f, 1.0f),
                new Vector2(80.0f, -31.0f),
                new Vector2(240.0f, -8.0f),
                false,
                UiSprites.GlossButton,
                true
            );
            _heldBadgeText = UiFactory.CreateTmpText(
                "HeldBadgeTxt",
                heldBadgeBg.transform,
                "EQUIPPED  •  WEAPON",
                12.5f,
                AlchemyPalette.GoldAccent,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold,
                false
            );
            _heldBadgeText.enableAutoSizing = true;
            _heldBadgeText.fontSizeMin = 10.5f;
            _heldBadgeText.fontSizeMax = 13.0f;
            RectTransform hbRt = _heldBadgeText.GetComponent<RectTransform>();
            hbRt.anchorMin = Vector2.zero;
            hbRt.anchorMax = Vector2.one;
            hbRt.offsetMin = new Vector2(6.0f, 1.0f);
            hbRt.offsetMax = new Vector2(-6.0f, -1.0f);

            GameObject deliveryPill = UiFactory.CreatePanel(
                "HeldDeliveryPill",
                inner.transform,
                AlchemyPalette.EmeraldAction,
                new Vector2(1.0f, 1.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(-158.0f, -31.0f),
                new Vector2(-8.0f, -8.0f),
                false,
                UiSprites.GlossButton,
                true
            );
            _heldDeliveryPillBg = deliveryPill.GetComponent<UnityEngine.UI.Image>();
            _heldDeliveryPillText = UiFactory.CreateTmpText(
                "HeldDeliveryTxt",
                deliveryPill.transform,
                "[LMB] STRIKE",
                12.5f,
                Color.white,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold,
                false
            );
            _heldDeliveryPillText.enableAutoSizing = true;
            _heldDeliveryPillText.fontSizeMin = 10.5f;
            _heldDeliveryPillText.fontSizeMax = 13.0f;
            RectTransform dpRt = _heldDeliveryPillText.GetComponent<RectTransform>();
            dpRt.anchorMin = Vector2.zero;
            dpRt.anchorMax = Vector2.one;
            dpRt.offsetMin = new Vector2(6.0f, 1.0f);
            dpRt.offsetMax = new Vector2(-6.0f, -1.0f);

            _heldTitleText = UiFactory.CreateTmpText(
                "HeldTitleTxt",
                inner.transform,
                "Alchemist Staff-Blade",
                18.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.MidlineLeft,
                AlchemyFontStyle.BodyBold,
                true
            );
            _heldTitleText.enableAutoSizing = true;
            _heldTitleText.fontSizeMin = 14.0f;
            _heldTitleText.fontSizeMax = 18.0f;
            RectTransform htRt = _heldTitleText.GetComponent<RectTransform>();
            htRt.anchorMin = new Vector2(0.0f, 1.0f);
            htRt.anchorMax = new Vector2(1.0f, 1.0f);
            htRt.offsetMin = new Vector2(80.0f, -74.0f);
            htRt.offsetMax = new Vector2(-8.0f, -33.0f);

            GameObject descInset = UiFactory.CreatePanel(
                "HeldDescInset",
                inner.transform,
                new Color(0.902f, 0.847f, 0.733f, 0.94f),
                Vector2.zero,
                Vector2.one,
                new Vector2(8.0f, 8.0f),
                new Vector2(-8.0f, -78.0f),
                false,
                UiSprites.ParchmentFrame,
                true
            );
            _heldDescText = UiFactory.CreateTmpText(
                "HeldDescTxt",
                descInset.transform,
                "Hit with [LMB] Strike  •  Brew potions at Cauldron [E] or press [G] for Recipes.",
                14.5f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.TopLeft,
                AlchemyFontStyle.Body,
                true
            );
            _heldDescText.enableAutoSizing = true;
            _heldDescText.fontSizeMin = 12.5f;
            _heldDescText.fontSizeMax = 14.5f;
            RectTransform hdRt = _heldDescText.GetComponent<RectTransform>();
            hdRt.anchorMin = Vector2.zero;
            hdRt.anchorMax = Vector2.one;
            hdRt.offsetMin = new Vector2(10.0f, 6.0f);
            hdRt.offsetMax = new Vector2(-10.0f, -6.0f);

            DisableRaycastsRecursive(_heldItemCard);
        }

        private static void DisableRaycastsRecursive(GameObject root)
        {
            UiFactory.SetRaycastTarget(root, false, true);
        }

        private static void SetTextIfChanged(TextMeshProUGUI tmp, string value, ref string cache)
        {
            if (tmp == null) return;
            string safe = value ?? string.Empty;
            if (string.Equals(cache, safe, StringComparison.Ordinal)) return;
            cache = safe;
            tmp.text = safe;
        }

        private static string FormatEssenceName(EssenceType essence)
        {
            switch (essence)
            {
                case EssenceType.Ignis: return "Ignis";
                case EssenceType.Cryo: return "Cryo";
                case EssenceType.Terra: return "Terra";
                case EssenceType.Vitalis: return "Vitalis";
                case EssenceType.Aether: return "Aether";
                case EssenceType.Venom: return "Venom";
                case EssenceType.Feral: return "Feral";
                case EssenceType.Flux: return "Flux";
                default: return essence.ToString();
            }
        }

        private static TextMeshProUGUI BuildStatPill(Transform parent, string name, Sprite icon, string initialVal, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject pill = UiFactory.CreatePanel(name, parent, AlchemyPalette.ParchmentDark, anchorMin, anchorMax, Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true);
            UiFactory.CreateIcon("Icon", pill.transform, icon, Color.white, new Vector2(0.06f, 0.14f), new Vector2(0.38f, 0.86f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI val = UiFactory.CreateTmpText("Val", pill.transform, initialVal, 19.5f, AlchemyPalette.InkDark, TextAlignmentOptions.MidlineRight, AlchemyFontStyle.BodyBold, false);
            RectTransform vRt = val.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.36f, 0.05f);
            vRt.anchorMax = new Vector2(0.92f, 0.95f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            return val;
        }

        private void ShowToast(string msg)
        {
            if (_toastPanel == null || _toastText == null) return;
            SetTextIfChanged(_toastText, msg, ref _lastToastText);
            if (!_toastPanel.activeSelf) _toastPanel.SetActive(true);
            _toastTimer = 3.0f;
        }

        private void ShowDiscoveryMilestone(BrewedPotionResult result)
        {
            if (_milestonePanel == null || result == null) return;
            string ringName = result.VfxProfile != null ? result.VfxProfile.RingStyle.ToString() : "Harmonic";
            if (_milestoneTitle != null) _milestoneTitle.text = "NEW DISCOVERY LOGGED!";
            if (_milestoneSub != null) _milestoneSub.text = result.DisplayName + " (" + ringName + ")";
            if (_milestoneFlaskLiquid != null)
            {
                _milestoneFlaskLiquid.color = Color.HSVToRGB(result.DominantHue01, 0.85f, 1.0f);
            }
            if (_milestoneRoutine != null)
            {
                StopCoroutine(_milestoneRoutine);
                _milestoneRoutine = null;
            }
            if (isActiveAndEnabled)
            {
                _milestoneRoutine = StartCoroutine(MilestoneRoutine());
            }
        }

        private IEnumerator MilestoneRoutine()
        {
            _milestonePanel.SetActive(true);
            Transform tr = _milestonePanel.transform;
            tr.localScale = Vector3.zero;
            yield return Ease.Tween(0.32f, u => tr.localScale = Vector3.one * u, Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Ease.Tween(0.22f, u => tr.localScale = Vector3.one * (1.0f - u), Ease.OutCubic, true);
            _milestonePanel.SetActive(false);
            tr.localScale = Vector3.one;
            _milestoneRoutine = null;
        }

        private void SpawnWorldPopup(Vector3 worldPos, string text, Color col)
        {
            if (_hudRoot == null || !_hudRoot.activeInHierarchy || _floatingTextRoot == null) return;

            FloatingEntry entry;
            if (_floatingPool.Count > 0)
            {
                entry = _floatingPool.Pop();
                entry.TextComp.text = text ?? string.Empty;
                entry.TextComp.color = col;
                entry.WorldStart = worldPos;
                entry.Elapsed = 0.0f;
                entry.BaseColor = col;
                entry.LastAlpha = col.a;
            }
            else
            {
                TextMeshProUGUI t = UiFactory.CreateTmpText("Popup", _floatingTextRoot, text, 26.0f, col, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
                RectTransform rt = t.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(360.0f, 48.0f);
                entry = new FloatingEntry
                {
                    Go = t.gameObject,
                    TextComp = t,
                    WorldStart = worldPos,
                    Elapsed = 0.0f,
                    BaseColor = col,
                    LastAlpha = col.a
                };
            }

            Camera cam = ResolveMainCamera();
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(worldPos);
                entry.Go.transform.position = sp;
                entry.Go.SetActive(sp.z > 0.0f);
            }
            else
            {
                entry.Go.SetActive(false);
            }

            _floatingTexts.Add(entry);
        }

        private void UpdateFloatingPopups()
        {
            if (_floatingTexts.Count == 0) return;
            Camera cam = ResolveMainCamera();
            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingEntry entry = _floatingTexts[i];
                entry.Elapsed += Time.deltaTime;
                float u = entry.Elapsed / 0.95f;
                if (u >= 1.0f || cam == null)
                {
                    entry.Go.SetActive(false);
                    _floatingPool.Push(entry);
                    _floatingTexts.RemoveAt(i);
                    continue;
                }
                Vector3 wp = entry.WorldStart + Vector3.up * (u * 0.9f);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                bool vis = sp.z > 0.0f;
                if (entry.Go.activeSelf != vis)
                {
                    entry.Go.SetActive(vis);
                }
                if (vis)
                {
                    entry.Go.transform.position = sp;
                    float alpha = 1.0f - u;
                    if (Mathf.Abs(alpha - entry.LastAlpha) > 0.01f)
                    {
                        entry.LastAlpha = alpha;
                        Color c = entry.BaseColor;
                        c.a = alpha;
                        entry.TextComp.color = c;
                    }
                }
            }
        }

        private void RefreshDashMeter()
        {
            if (_dashFill == null || _dashText == null || _player == null) return;

            float strike01 = _player.DashStrikeWindow01;
            bool isReady = _player.IsDashReady;
            float ready01 = _player.DashReadyProgress01;

            int nextState;
            float nextFill;
            Color nextFillColor;
            Color nextTextColor;
            Color nextFrameColor;
            string nextLabel;

            if (strike01 > 0.0f)
            {
                nextState = 1;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 22.0f);
                nextFill = Mathf.Clamp01(strike01);
                nextFillColor = Color.Lerp(AlchemyPalette.GoldDeep, AlchemyPalette.GoldAccent, pulse);
                nextTextColor = Color.white;
                nextFrameColor = Color.Lerp(AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, pulse * 0.55f);
                nextLabel = "DASH STRIKE!";
            }
            else if (isReady)
            {
                nextState = 0;
                nextFill = 1.0f;
                nextFillColor = AlchemyPalette.EmeraldAction;
                nextTextColor = Color.white;
                nextFrameColor = AlchemyPalette.CedarFrame;
                nextLabel = "DASH READY";
            }
            else
            {
                nextState = 2;
                nextFill = Mathf.Clamp01(ready01);
                nextFillColor = DashCooldownSlate;
                nextTextColor = AlchemyPalette.Parchment;
                nextFrameColor = AlchemyPalette.CedarFrame;
                nextLabel = "DASH ...";
            }

            if (nextState != _lastDashState)
            {
                _lastDashState = nextState;
                SetTextIfChanged(_dashText, nextLabel, ref _lastDashText);
                _dashText.color = nextTextColor;
                if (nextState != 1)
                {
                    _dashFill.color = nextFillColor;
                    if (_dashBadgeBg != null) _dashBadgeBg.color = nextFrameColor;
                }
            }

            if (nextState == 1)
            {
                _dashFill.color = nextFillColor;
                if (_dashBadgeBg != null) _dashBadgeBg.color = nextFrameColor;
            }

            if (Mathf.Abs(nextFill - _lastDashFill) > 0.001f || (nextFill <= 0.0f && _lastDashFill != 0.0f) || (nextFill >= 1.0f && _lastDashFill != 1.0f))
            {
                _lastDashFill = nextFill;
                _dashFill.fillAmount = nextFill;
            }
        }

        private void RefreshStats()
        {
            if (_hub == null)
            {
                RefreshHeldItemCard();
                return;
            }
            float hp = _status != null ? _status.Health : 100.0f;
            float maxHp = _status != null ? _status.MaxHealth : 100.0f;
            int hpInt = Mathf.RoundToInt(hp);
            int maxHpInt = Mathf.RoundToInt(maxHp);
            if (_hpText != null && (hpInt != _lastHpInt || maxHpInt != _lastMaxHpInt))
            {
                _lastHpInt = hpInt;
                _lastMaxHpInt = maxHpInt;
                _sharedSb.Clear();
                _sharedSb.Append(hpInt).Append(" / ").Append(maxHpInt);
                SetTextIfChanged(_hpText, _sharedSb.ToString(), ref _lastHpText);
            }

            int gold = _hub.Inventory.Gold;
            if (_goldValueText != null && gold != _lastGold)
            {
                _lastGold = gold;
                _sharedSb.Clear();
                _sharedSb.Append(gold).Append('g');
                SetTextIfChanged(_goldValueText, _sharedSb.ToString(), ref _lastGoldText);
            }

            int vials = _hub.Inventory.EmptyVials;
            if (_vialValueText != null && vials != _lastVials)
            {
                _lastVials = vials;
                _sharedSb.Clear();
                _sharedSb.Append(vials);
                SetTextIfChanged(_vialValueText, _sharedSb.ToString(), ref _lastVialText);
            }

            int pickTier = _hub.Inventory.PickaxeTier;
            if (_pickaxeValueText != null && pickTier != _lastPickTier)
            {
                _lastPickTier = pickTier;
                _sharedSb.Clear();
                _sharedSb.Append('T').Append(pickTier);
                SetTextIfChanged(_pickaxeValueText, _sharedSb.ToString(), ref _lastPickText);
            }

            int journalCount = _hub.Inventory.Journal.Entries.Count;
            if (_journalValueText != null && journalCount != _lastJournalCount)
            {
                _lastJournalCount = journalCount;
                _sharedSb.Clear();
                _sharedSb.Append(journalCount);
                SetTextIfChanged(_journalValueText, _sharedSb.ToString(), ref _lastJournalText);
            }

            if (_nextStepText != null)
            {
                string nextStep = _hub.Inventory.BrewedPotions.Count == 0
                    ? "Next: Check [G] Recipes or Brew a Tonic at Cottage Cauldron"
                    : "[LMB] Staff-Blade  •  [F] Drink Slot  •  [Hold RMB/R] Throw Potion";
                SetTextIfChanged(_nextStepText, nextStep, ref _lastNextStepText);
            }

            RefreshBuffsCard(true);
            RefreshBeltSlots();
            RefreshHeldItemCard();
            RefreshPinnedRecipeCard();
            RefreshQuestCard();
        }

        private void RefreshBuffsCard(bool forceRebuild)
        {
            if (_buffsCard == null || _buffsText == null) return;
            bool hasCoat = _status != null && _status.HasBladeCoating;
            int buffCount = _status != null ? _status.ActiveBuffs.Count : 0;
            bool hasBuffs = hasCoat || buffCount > 0;
            if (!hasBuffs)
            {
                if (_buffsCard.activeSelf)
                {
                    _buffsCard.SetActive(false);
                }
                _lastBuffCoatSec = -2;
                _lastBuffActiveCount = -1;
                _lastBuffSeconds.Clear();
                _lastBuffsText = null;
                return;
            }

            int coatSec = hasCoat ? Mathf.CeilToInt(Mathf.Max(0.0f, _status.BladeCoatRemaining)) : -1;
            bool changed = forceRebuild
                || coatSec != _lastBuffCoatSec
                || buffCount != _lastBuffActiveCount
                || _lastBuffSeconds.Count != buffCount;

            if (!changed)
            {
                for (int i = 0; i < buffCount; i++)
                {
                    int sec = Mathf.CeilToInt(Mathf.Max(0.0f, _status.ActiveBuffs[i].RemainingSeconds));
                    if (_lastBuffSeconds[i] != sec)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (changed)
            {
                _lastBuffCoatSec = coatSec;
                _lastBuffActiveCount = buffCount;
                _lastBuffSeconds.Clear();
                _sharedSb.Clear();
                if (hasCoat)
                {
                    _sharedSb.Append("Blade: ")
                             .Append(FormatEssenceName(_status.CoatedBladeElement))
                             .Append(' ')
                             .Append(coatSec)
                             .Append('s');
                }
                for (int i = 0; i < buffCount; i++)
                {
                    ActiveBuffState buff = _status.ActiveBuffs[i];
                    int sec = Mathf.CeilToInt(Mathf.Max(0.0f, buff.RemainingSeconds));
                    _lastBuffSeconds.Add(sec);
                    if (_sharedSb.Length > 0) _sharedSb.Append("  |  ");
                    _sharedSb.Append(buff.DisplayName).Append(' ').Append(sec).Append('s');
                }
                SetTextIfChanged(_buffsText, _sharedSb.ToString(), ref _lastBuffsText);
            }

            if (!_buffsCard.activeSelf)
            {
                _buffsCard.SetActive(true);
            }
        }

        private void RefreshBeltSlots()
        {
            if (_hub == null) return;
            IReadOnlyList<BrewedPotionResult> potions = _hub.Inventory.BrewedPotions;
            int maxBelt = _hub.Inventory.MaxBeltSlots;

            if (maxBelt != _lastBeltCapacity)
            {
                _lastBeltCapacity = maxBelt;
                bool expanded = maxBelt >= PlayerInventoryModel.ExpandedBeltCapacity;
                if (_beltPanelRt != null)
                {
                    _beltPanelRt.offsetMin = new Vector2(-390.0f, 18.0f);
                    _beltPanelRt.offsetMax = new Vector2(expanded ? 518.0f : 470.0f, 162.0f);
                }
                for (int i = 0; i < _beltSlots.Count; i++)
                {
                    BeltSlotView s = _beltSlots[i];
                    bool showSlot = i < maxBelt;
                    if (s.RootGo != null && s.RootGo.activeSelf != showSlot)
                    {
                        s.RootGo.SetActive(showSlot);
                    }
                    if (showSlot && s.RootRt != null)
                    {
                        if (expanded)
                        {
                            float xMin = 0.014f + i * 0.122f;
                            s.RootRt.anchorMin = new Vector2(xMin, 0.10f);
                            s.RootRt.anchorMax = new Vector2(xMin + 0.114f, 0.90f);
                        }
                        else
                        {
                            float xMin = 0.02f + i * 0.162f;
                            s.RootRt.anchorMin = new Vector2(xMin, 0.10f);
                            s.RootRt.anchorMax = new Vector2(xMin + 0.152f, 0.90f);
                        }
                        s.RootRt.offsetMin = Vector2.zero;
                        s.RootRt.offsetMax = Vector2.zero;
                    }
                }
            }

            int rawSelected = _player != null ? _player.SelectedHotbarIndex : 0;
            int activeCount = Mathf.Min(potions.Count, maxBelt);
            int selected = activeCount > 0 ? Mathf.Clamp(rawSelected, 0, activeCount - 1) : 0;

            for (int i = 0; i < _beltSlots.Count && i < maxBelt; i++)
            {
                BeltSlotView slot = _beltSlots[i];
                bool hasPotion = i < potions.Count;
                bool isSel = i == selected && hasPotion;
                slot.CardBg.color = isSel ? new Color(1.0f, 0.94f, 0.72f, 1.0f) : (hasPotion ? AlchemyPalette.Parchment : AlchemyPalette.ParchmentDark);
                if (slot.SelectionGlow.enabled != isSel) slot.SelectionGlow.enabled = isSel;

                if (hasPotion)
                {
                    BrewedPotionResult p = potions[i];
                    Color potCol = Color.HSVToRGB(p.DominantHue01, 0.85f, 1.0f);
                    if (!slot.FlaskLiquid.enabled) slot.FlaskLiquid.enabled = true;
                    slot.FlaskLiquid.color = potCol;
                    if (!slot.FlaskGlass.enabled) slot.FlaskGlass.enabled = true;
                    slot.FlaskGlass.color = Color.white;
                    if (!slot.EssenceBadge.enabled) slot.EssenceBadge.enabled = true;
                    List<EssenceChannelValue> ch = p.FinalSpectrum != null ? p.FinalSpectrum.GetSortedChannels() : null;
                    EssenceType domEss = ch != null && ch.Count > 0 ? ch[0].Essence : EssenceType.Aether;
                    slot.EssenceBadge.sprite = UiSprites.GetEssenceEmblem(domEss);
                    string shortName = p.DisplayName.Length > 14 ? p.DisplayName.Substring(0, 12) + ".." : p.DisplayName;
                    SetTextIfChanged(slot.Label, shortName, ref slot.LastLabel);
                }
                else
                {
                    if (slot.FlaskLiquid.enabled) slot.FlaskLiquid.enabled = false;
                    if (!slot.FlaskGlass.enabled) slot.FlaskGlass.enabled = true;
                    slot.FlaskGlass.color = new Color(1.0f, 1.0f, 1.0f, 0.25f);
                    if (slot.EssenceBadge.enabled) slot.EssenceBadge.enabled = false;
                    SetTextIfChanged(slot.Label, "Empty", ref slot.LastLabel);
                }
            }

            if (_beltReserveBadge != null)
            {
                int overflow = potions.Count - maxBelt;
                bool showReserve = overflow > 0;
                if (_beltReserveBadge.activeSelf != showReserve)
                {
                    _beltReserveBadge.SetActive(showReserve);
                }
                if (showReserve)
                {
                    _sharedSb.Clear();
                    _sharedSb.Append('+').Append(overflow);
                    SetTextIfChanged(_beltReserveText, _sharedSb.ToString(), ref _lastBeltReserveText);
                }
            }
        }

        private void RefreshPinnedRecipeCard()
        {
            if (_pinnedRecipeCard == null) return;
            DiscoveryEntry entry = _hub != null ? _hub.GetPinnedRecipeEntry() : null;
            if (entry == null)
            {
                if (_pinnedRecipeCard.activeSelf)
                {
                    _pinnedRecipeCard.SetActive(false);
                }
                _lastPinnedTitle = null;
                _lastPinnedBody = null;
                return;
            }

            if (!_pinnedRecipeCard.activeSelf)
            {
                _pinnedRecipeCard.SetActive(true);
            }

            _sharedSb.Clear();
            _sharedSb.Append("PINNED: ").Append(string.IsNullOrEmpty(entry.DisplayName) ? "Formula" : entry.DisplayName);
            SetTextIfChanged(_pinnedRecipeTitle, _sharedSb.ToString(), ref _lastPinnedTitle);

            _pinnedReqIds.Clear();
            _pinnedReqCounts.Clear();
            AddPinnedRequirement(entry.BaseLiquidId);
            if (entry.ReagentIds != null)
            {
                for (int i = 0; i < entry.ReagentIds.Count; i++)
                {
                    AddPinnedRequirement(entry.ReagentIds[i]);
                }
            }

            _sharedSb.Clear();
            if (_pinnedReqIds.Count > 0)
            {
                bool twoPerLine = _pinnedReqIds.Count > 3;
                for (int i = 0; i < _pinnedReqIds.Count; i++)
                {
                    if (i > 0)
                    {
                        if (twoPerLine && (i % 2) == 1)
                        {
                            _sharedSb.Append("  •  ");
                        }
                        else
                        {
                            _sharedSb.Append('\n');
                        }
                    }
                    string id = _pinnedReqIds[i];
                    int needed = _pinnedReqCounts[i];
                    int owned = _hub.Inventory.CountById(id);
                    IngredientGuideEntry guide = AlchemyGuideFormatter.FindIngredientGuide(id);
                    string label = guide != null && !string.IsNullOrEmpty(guide.DisplayName) ? guide.DisplayName : id;
                    _sharedSb.Append(label).Append(' ').Append(owned).Append('/').Append(needed);
                }
            }
            else
            {
                _sharedSb.Append("Essence: ")
                         .Append(FormatEssenceName(entry.PrimaryEssence))
                         .Append("  •  ")
                         .Append(entry.DeliveryForm);
            }
            SetTextIfChanged(_pinnedRecipeBody, _sharedSb.ToString(), ref _lastPinnedBody);
        }

        private void AddPinnedRequirement(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            for (int i = 0; i < _pinnedReqIds.Count; i++)
            {
                if (string.Equals(_pinnedReqIds[i], id, StringComparison.OrdinalIgnoreCase))
                {
                    _pinnedReqCounts[i]++;
                    return;
                }
            }
            _pinnedReqIds.Add(id);
            _pinnedReqCounts.Add(1);
        }

        private void RefreshHeldItemCard()
        {
            if (_heldItemCard == null) return;
            if (!_heldItemCard.activeSelf) _heldItemCard.SetActive(true);

            int rawIdx = _player != null ? _player.SelectedHotbarIndex : 0;
            _lastObservedHotbarIdx = rawIdx;

            IReadOnlyList<BrewedPotionResult> potions = _hub != null ? _hub.Inventory.BrewedPotions : null;
            int maxBelt = _hub != null ? _hub.Inventory.MaxBeltSlots : PlayerInventoryModel.BaseBeltCapacity;
            int activeCount = potions != null ? Mathf.Min(potions.Count, maxBelt) : 0;
            if (activeCount > 0)
            {
                _lastObservedBladeCoatSec = -1;
                int idx = Mathf.Clamp(rawIdx, 0, activeCount - 1);
                BrewedPotionResult pot = potions[idx];
                Color potCol = Color.HSVToRGB(pot.DominantHue01, 0.85f, 1.0f);

                if (_heldFlaskRoot != null && !_heldFlaskRoot.activeSelf) _heldFlaskRoot.SetActive(true);
                if (_heldWeaponIcon != null && _heldWeaponIcon.gameObject.activeSelf) _heldWeaponIcon.gameObject.SetActive(false);
                if (_heldFlaskLiquid != null) _heldFlaskLiquid.color = potCol;
                if (_heldIconGlow != null)
                {
                    if (!_heldIconGlow.enabled) _heldIconGlow.enabled = true;
                    _heldIconGlow.color = new Color(potCol.r, potCol.g, potCol.b, 0.36f);
                }

                if (_heldEssenceBadge != null)
                {
                    List<EssenceChannelValue> ch = pot.FinalSpectrum != null ? pot.FinalSpectrum.GetSortedChannels() : null;
                    EssenceType domEss = ch != null && ch.Count > 0 ? ch[0].Essence : EssenceType.Aether;
                    if (!_heldEssenceBadge.enabled) _heldEssenceBadge.enabled = true;
                    _heldEssenceBadge.sprite = UiSprites.GetEssenceEmblem(domEss);
                }

                if (_heldBadgeText != null)
                {
                    _sharedSb.Clear();
                    _sharedSb.Append("HOLDING  •  SLOT ").Append(idx + 1);
                    SetTextIfChanged(_heldBadgeText, _sharedSb.ToString(), ref _lastHeldBadge);
                }
                SetTextIfChanged(_heldTitleText, pot.DisplayName, ref _lastHeldTitle);

                FormatDeliveryBadge(pot.DeliveryForm, out string pillLabel, out Color pillColor);
                if (_heldDeliveryPillBg != null) _heldDeliveryPillBg.color = pillColor;
                SetTextIfChanged(_heldDeliveryPillText, pillLabel, ref _lastHeldDelivery);

                if (_heldDescText != null)
                {
                    _sharedSb.Clear();
                    if (pot.Effects != null && pot.Effects.Count > 0)
                    {
                        _sharedSb.Append("Effect: ");
                        int count = Mathf.Min(2, pot.Effects.Count);
                        for (int i = 0; i < count; i++)
                        {
                            if (i > 0) _sharedSb.Append(" + ");
                            _sharedSb.Append(AlchemyGuideFormatter.DescribeEffectPlain(pot.Effects[i]));
                        }
                        _sharedSb.Append('\n');
                    }
                    else
                    {
                        _sharedSb.Append("Effect: Subtle alchemical blend\n");
                    }
                    _sharedSb.Append(AlchemyGuideFormatter.DescribeDeliveryUsage(pot.DeliveryForm))
                             .Append("  •  Purity ")
                             .Append(Mathf.RoundToInt(pot.Coherence))
                             .Append("%  •  ")
                             .Append(FormatHarmonyTag(pot.DominantPhaseRelation));
                    SetTextIfChanged(_heldDescText, _sharedSb.ToString(), ref _lastHeldDesc);
                }
                return;
            }

            if (_heldFlaskRoot != null && _heldFlaskRoot.activeSelf) _heldFlaskRoot.SetActive(false);
            if (_heldWeaponIcon != null && !_heldWeaponIcon.gameObject.activeSelf) _heldWeaponIcon.gameObject.SetActive(true);
            SetTextIfChanged(_heldBadgeText, "EQUIPPED  •  WEAPON", ref _lastHeldBadge);
            SetTextIfChanged(_heldTitleText, "Alchemist Staff-Blade", ref _lastHeldTitle);
            if (_heldDeliveryPillBg != null) _heldDeliveryPillBg.color = AlchemyPalette.EmeraldAction;
            SetTextIfChanged(_heldDeliveryPillText, "[LMB] STRIKE", ref _lastHeldDelivery);

            bool hasCoat = _status != null && _status.HasBladeCoating;
            _lastObservedBladeCoatSec = hasCoat ? Mathf.CeilToInt(Mathf.Max(0.0f, _status.BladeCoatRemaining)) : -1;

            if (_heldIconGlow != null)
            {
                if (hasCoat)
                {
                    Color coatCol = AlchemyPalette.ForEssence(_status.CoatedBladeElement);
                    if (!_heldIconGlow.enabled) _heldIconGlow.enabled = true;
                    _heldIconGlow.color = new Color(coatCol.r, coatCol.g, coatCol.b, 0.36f);
                }
                else
                {
                    if (_heldIconGlow.enabled) _heldIconGlow.enabled = false;
                }
            }

            if (_heldEssenceBadge != null)
            {
                if (_heldEssenceBadge.enabled != hasCoat) _heldEssenceBadge.enabled = hasCoat;
                if (hasCoat)
                {
                    _heldEssenceBadge.sprite = UiSprites.GetEssenceEmblem(_status.CoatedBladeElement);
                }
            }

            if (_heldDescText != null)
            {
                if (hasCoat)
                {
                    _sharedSb.Clear();
                    _sharedSb.Append("Coated: ")
                             .Append(FormatEssenceName(_status.CoatedBladeElement))
                             .Append(" (")
                             .Append(_lastObservedBladeCoatSec)
                             .Append("s left)\nHit with [LMB] Strike  •  Brew potions at Cauldron [E] or press [G] for Recipes.");
                    SetTextIfChanged(_heldDescText, _sharedSb.ToString(), ref _lastHeldDesc);
                }
                else
                {
                    SetTextIfChanged(_heldDescText, "Hit with [LMB] Strike  •  Brew potions at Cauldron [E] or press [G] for Recipes.", ref _lastHeldDesc);
                }
            }
        }

        private static void FormatDeliveryBadge(DeliveryForm form, out string label, out Color badgeColor)
        {
            switch (form)
            {
                case DeliveryForm.Drink:
                    label = "[F] DRINK";
                    badgeColor = AlchemyPalette.EmeraldAction;
                    break;
                case DeliveryForm.ToolCoat:
                    label = "[F] BLADE COAT";
                    badgeColor = AlchemyPalette.GoldDeep;
                    break;
                default:
                    label = "[RMB / R] THROW";
                    badgeColor = AlchemyPalette.CoralAlert;
                    break;
            }
        }

        private static string FormatHarmonyTag(PhaseRelation relation)
        {
            switch (relation)
            {
                case PhaseRelation.InPhase: return "Synergy +45%";
                case PhaseRelation.QuarterPhase: return "Hybrid";
                case PhaseRelation.AntiPhase: return "Clash Paradox";
                default: return relation.ToString();
            }
        }

        private void AddCardinalCompassPip(string text, float yawDeg, Color tint)
        {
            TextMeshProUGUI lbl = UiFactory.CreateTmpText("CPip_" + text, _compassViewport, text, 12.5f, tint, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform rt = lbl.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(44.0f, 20.0f);
            _compassPips.Add(new CompassPip
            {
                Root = rt,
                Label = lbl,
                IsCardinal = true,
                CardinalYawDeg = yawDeg,
                IsQuestTarget = false
            });
        }

        private void AddLandmarkCompassPip(string text, Vector3 worldPos, Color tint, bool isQuestTarget)
        {
            TextMeshProUGUI lbl = UiFactory.CreateTmpText("CPip_" + text, _compassViewport, text, isQuestTarget ? 13.5f : 12.0f, tint, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform rt = lbl.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(60.0f, 20.0f);
            _compassPips.Add(new CompassPip
            {
                Root = rt,
                Label = lbl,
                IsCardinal = false,
                WorldPos = worldPos,
                IsQuestTarget = isQuestTarget
            });
        }

        public void RefreshDayClock()
        {
            if (_dayClockText == null) return;
            if (_dayNight == null) _dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (_dayNight != null)
            {
                SetTextIfChanged(_dayClockText, _dayNight.GetFormattedClockString(), ref _lastDayClockText);
                int nightState = _dayNight.IsNight ? 1 : 0;
                if (nightState != _lastDayNightState)
                {
                    _lastDayNightState = nightState;
                    _dayClockText.color = _dayNight.IsNight ? new Color(0.68f, 0.88f, 1.0f) : AlchemyPalette.GoldAccent;
                }
            }
        }

        public void RefreshQuestCard()
        {
            if (_questCard == null) return;
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            if (_questCtrl == null)
            {
                if (_questCard.activeSelf) _questCard.SetActive(false);
                return;
            }
            if (!_questCard.activeSelf) _questCard.SetActive(true);
            SetTextIfChanged(_questBadgeText, _questCtrl.GetProgressBadge(), ref _lastQuestBadge);
            SetTextIfChanged(_questTitleText, _questCtrl.GetChapterTitle(), ref _lastQuestTitle);
            SetTextIfChanged(_questBodyText, _questCtrl.GetObjectiveText(), ref _lastQuestBody);
        }

        private void RefreshCompassBar(Camera cam)
        {
            if (_compassViewport == null || _compassPips.Count == 0) return;
            if (cam == null) return;
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();

            Vector3 flatFwd = cam.transform.forward;
            flatFwd.y = 0.0f;
            float camYawDeg = flatFwd.sqrMagnitude > 0.001f ? Mathf.Atan2(flatFwd.x, flatFwd.z) * Mathf.Rad2Deg : 0.0f;
            Vector3 refPos = _player != null ? _player.transform.position : cam.transform.position;

            Vector3 goalPos = _questCtrl != null ? _questCtrl.GetRecommendedTargetWorldPos() : new Vector3(0.0f, 0.28f, 3.40f);
            string goalLabel = _questCtrl != null ? _questCtrl.GetRecommendedTargetLabel() : "HOME";

            for (int i = 0; i < _compassPips.Count; i++)
            {
                CompassPip pip = _compassPips[i];
                bool hideDuplicate = !pip.IsCardinal && !pip.IsQuestTarget && (pip.WorldPos - goalPos).sqrMagnitude < 1.0f;
                float targetYaw;
                if (pip.IsCardinal)
                {
                    targetYaw = pip.CardinalYawDeg;
                }
                else
                {
                    Vector3 targetPos = pip.IsQuestTarget ? goalPos : pip.WorldPos;
                    Vector3 dir = targetPos - refPos;
                    dir.y = 0.0f;
                    targetYaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : camYawDeg;
                }

                float delta = Mathf.DeltaAngle(camYawDeg, targetYaw);
                bool visible = !hideDuplicate && Mathf.Abs(delta) <= 82.0f;
                if (pip.Root.gameObject.activeSelf != visible)
                {
                    pip.Root.gameObject.SetActive(visible);
                    if (visible) pip.LastU = -10.0f;
                }
                if (visible)
                {
                    float u = Mathf.Clamp(0.5f + delta / 164.0f, 0.04f, 0.96f);
                    if (Mathf.Abs(u - pip.LastU) > 0.0005f)
                    {
                        pip.LastU = u;
                        float yRow = pip.IsCardinal ? 0.72f : 0.27f;
                        Vector2 anchor = new Vector2(u, yRow);
                        pip.Root.anchorMin = anchor;
                        pip.Root.anchorMax = anchor;
                        pip.Root.anchoredPosition = Vector2.zero;
                    }
                }
            }

            if (_compassReadoutText != null)
            {
                Vector3 d = goalPos - refPos;
                d.y = 0.0f;
                int dist = Mathf.RoundToInt(d.magnitude);
                if (dist != _lastCompassDist || !string.Equals(goalLabel, _lastCompassGoalLabel, StringComparison.Ordinal))
                {
                    _lastCompassDist = dist;
                    _lastCompassGoalLabel = goalLabel;
                    _sharedSb.Clear();
                    _sharedSb.Append(goalLabel).Append(' ').Append(dist).Append('m');
                    SetTextIfChanged(_compassReadoutText, _sharedSb.ToString(), ref _lastCompassReadout);
                }
            }
        }
    }
}
