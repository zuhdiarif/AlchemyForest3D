using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public sealed class GameShellUi : MonoBehaviour
    {
        private GameStateHub _hub;
        private ThirdPersonOrbitCamera _orbitCam;
        private PlayerStatusController _status;
        private AlchemyQuestController _questCtrl;
        private AlchemySaveSystem _saveSystem;

        private GameObject _titlePanel;
        private TextMeshProUGUI _pressPromptText;
        private GameObject _titleNewJourneyBtn;
        private RectTransform _titleNewJourneyBtnRt;
        private RectTransform _titleCreditsBtnRt;
        private GameObject _newJourneyConfirmModal;
        private TextMeshProUGUI _newJourneyConfirmBody;
        private GameObject _creditsPanel;
        private GameObject _pausePanel;
        private UnityEngine.UI.Slider _musicVolumeSlider;
        private TextMeshProUGUI _musicVolumeLabel;
        private UnityEngine.UI.Slider _sfxVolumeSlider;
        private TextMeshProUGUI _sfxVolumeLabel;
        private UnityEngine.UI.Slider _sensitivitySlider;
        private TextMeshProUGUI _sensitivityLabel;
        private UnityEngine.UI.Button _invertYButton;
        private TextMeshProUGUI _invertYLabel;
        private TextMeshProUGUI _saveFeedbackText;
        private float _saveFeedbackTimer;
        private GameObject _rescuePanel;
        private GameObject _victoryPanel;
        private TextMeshProUGUI _victoryStatsText;
        private UnityEngine.UI.Image _fadeOverlay;
        private bool _transitioning;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            _orbitCam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            _status = FindFirstObjectByType<PlayerStatusController>();
            _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            _saveSystem = FindFirstObjectByType<AlchemySaveSystem>();
            BuildShellUi();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnTogglePause += TogglePause;
                _hub.OnShellStateChanged += HandleShellStateChanged;
            }
            if (_status != null)
            {
                _status.OnPlayerKnockedOut += ShowRescueOverlay;
            }
            if (_questCtrl != null)
            {
                _questCtrl.OnVictoryUnlocked += ShowVictoryOverlay;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnTogglePause -= TogglePause;
                _hub.OnShellStateChanged -= HandleShellStateChanged;
            }
            if (_status != null)
            {
                _status.OnPlayerKnockedOut -= ShowRescueOverlay;
            }
            if (_questCtrl != null)
            {
                _questCtrl.OnVictoryUnlocked -= ShowVictoryOverlay;
            }
        }

        private void Start()
        {
            if (_hub != null)
            {
                _hub.SetShellState(GameShellState.Title);
            }
        }

        private void Update()
        {
            if (_saveFeedbackTimer > 0.0f)
            {
                _saveFeedbackTimer -= Time.unscaledDeltaTime;
                if (_saveFeedbackTimer <= 0.0f && _saveFeedbackText != null)
                {
                    _saveFeedbackText.text = string.Empty;
                }
            }

            if (_hub != null && _hub.ShellState == GameShellState.Title && !_transitioning)
            {
                Keyboard kb = Keyboard.current;
                if (_creditsPanel != null && _creditsPanel.activeSelf)
                {
                    if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    {
                        CloseCreditsOverlay();
                    }
                    return;
                }

                if (_newJourneyConfirmModal != null && _newJourneyConfirmModal.activeSelf)
                {
                    if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    {
                        _newJourneyConfirmModal.SetActive(false);
                    }
                    return;
                }

                if (_pressPromptText != null)
                {
                    Color c = _pressPromptText.color;
                    c.a = 0.62f + 0.38f * Mathf.Sin(Time.unscaledTime * 3.4f);
                    _pressPromptText.color = c;
                }

                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    StartPlayFromTitle();
                }
            }
        }

        private void BuildShellUi()
        {
            Canvas canvas = UiFactory.EnsureMainCanvas(transform);

            _titlePanel = new GameObject("TitleOverlay");
            _titlePanel.transform.SetParent(canvas.transform, false);
            RectTransform tRt = _titlePanel.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image scrim = _titlePanel.AddComponent<UnityEngine.UI.Image>();
            scrim.color = new Color(0.05f, 0.08f, 0.06f, 0.32f);

            UiFactory.CreateSparkleField(_titlePanel.transform, 14, new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.85f));

            UnityEngine.UI.Image crestHalo = UiFactory.CreateIcon("CrestHalo", _titlePanel.transform, UiSprites.GlowHalo, new Color(1.0f, 0.86f, 0.42f, 0.70f), new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.77f), new Vector2(-108.0f, -108.0f), new Vector2(108.0f, 108.0f));
            crestHalo.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 14.0f;

            UnityEngine.UI.Image crestRing = UiFactory.CreateIcon("CrestRing", _titlePanel.transform, UiSprites.PortraitRing, Color.white, new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.77f), new Vector2(-68.0f, -68.0f), new Vector2(68.0f, 68.0f));
            UiFactory.CreateIcon("CrestCauldron", crestRing.transform, UiSprites.CauldronIcon, Color.white, Vector2.zero, Vector2.one, new Vector2(12.0f, 12.0f), new Vector2(-12.0f, -12.0f));

            TextMeshProUGUI titleShadow = UiFactory.CreateTmpText(
                "TitleShadow",
                _titlePanel.transform,
                "ALCHEMY FOREST",
                88.0f,
                AlchemyPalette.CedarDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.Display
            );
            RectTransform tsRt = titleShadow.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.14f, 0.50f);
            tsRt.anchorMax = new Vector2(0.86f, 0.68f);
            tsRt.offsetMin = new Vector2(4.0f, -5.0f);
            tsRt.offsetMax = new Vector2(4.0f, -5.0f);

            TextMeshProUGUI titleText = UiFactory.CreateTmpText(
                "TitleMain",
                _titlePanel.transform,
                "ALCHEMY FOREST",
                88.0f,
                AlchemyPalette.GoldAccent,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.Display
            );
            RectTransform ttRt = titleText.GetComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0.14f, 0.50f);
            ttRt.anchorMax = new Vector2(0.86f, 0.68f);
            ttRt.offsetMin = Vector2.zero;
            ttRt.offsetMax = Vector2.zero;

            GameObject subRibbon = UiFactory.CreateRibbonHeader(
                "SubtitleRibbon",
                _titlePanel.transform,
                "HARMONIC PHASE APOTHECARY",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.Parchment,
                new Vector2(0.30f, 0.42f),
                new Vector2(0.70f, 0.50f),
                26
            );
            UiFactory.CreateIcon("SealL", subRibbon.transform, UiSprites.WaxSeal, Color.white, new Vector2(0.03f, 0.5f), new Vector2(0.03f, 0.5f), new Vector2(-26.0f, -26.0f), new Vector2(26.0f, 26.0f));
            UiFactory.CreateIcon("SealR", subRibbon.transform, UiSprites.WaxSeal, Color.white, new Vector2(0.97f, 0.5f), new Vector2(0.97f, 0.5f), new Vector2(-26.0f, -26.0f), new Vector2(26.0f, 26.0f));

            UnityEngine.UI.Button startBtn = UiFactory.CreateButton(
                "EnterWorkshopBtn",
                _titlePanel.transform,
                "ENTER WORKSHOP",
                AlchemyPalette.EmeraldAction,
                Color.white,
                StartPlayFromTitle,
                74.0f,
                26.0f,
                UiSprites.Potion3DIcon
            );
            RectTransform sbRt = startBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.35f, 0.22f);
            sbRt.anchorMax = new Vector2(0.65f, 0.32f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            _pressPromptText = startBtn.GetComponentInChildren<TextMeshProUGUI>();

            UnityEngine.UI.Button newBtnTitle = UiFactory.CreateButton(
                "TitleNewJourneyBtn",
                _titlePanel.transform,
                "New Journey",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.Parchment,
                RequestFreshJourneyFromTitle,
                50.0f,
                19.0f,
                UiSprites.CauldronIcon
            );
            _titleNewJourneyBtn = newBtnTitle.gameObject;
            _titleNewJourneyBtnRt = newBtnTitle.GetComponent<RectTransform>();
            _titleNewJourneyBtnRt.anchorMin = new Vector2(0.29f, 0.14f);
            _titleNewJourneyBtnRt.anchorMax = new Vector2(0.49f, 0.20f);
            _titleNewJourneyBtnRt.offsetMin = Vector2.zero;
            _titleNewJourneyBtnRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button creditsTitleBtn = UiFactory.CreateButton(
                "TitleCreditsBtn",
                _titlePanel.transform,
                "Credits",
                AlchemyPalette.ArcaneTeal,
                Color.white,
                OpenCreditsOverlay,
                50.0f,
                19.0f,
                UiSprites.BookIcon
            );
            _titleCreditsBtnRt = creditsTitleBtn.GetComponent<RectTransform>();
            _titleCreditsBtnRt.anchorMin = new Vector2(0.51f, 0.14f);
            _titleCreditsBtnRt.anchorMax = new Vector2(0.71f, 0.20f);
            _titleCreditsBtnRt.offsetMin = Vector2.zero;
            _titleCreditsBtnRt.offsetMax = Vector2.zero;

            TextMeshProUGUI pressHint = UiFactory.CreateTmpText(
                "KeyHint",
                _titlePanel.transform,
                "Press Enter or Click to Begin Brewing",
                20.0f,
                AlchemyPalette.Parchment,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            RectTransform khRt = pressHint.GetComponent<RectTransform>();
            khRt.anchorMin = new Vector2(0.30f, 0.08f);
            khRt.anchorMax = new Vector2(0.70f, 0.13f);
            khRt.offsetMin = Vector2.zero;
            khRt.offsetMax = Vector2.zero;

            BuildNewJourneyConfirmModal(_titlePanel.transform);
            RefreshTitleSaveButtons();

            _pausePanel = UiFactory.CreatePanel(
                "PauseScrim",
                canvas.transform,
                AlchemyPalette.TwilightScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false
            );
            GameObject pauseCard = UiFactory.CreateCedarFramedPanel(
                "PauseCard",
                _pausePanel.transform,
                new Vector2(0.27f, 0.05f),
                new Vector2(0.73f, 0.95f)
            );
            Transform inner = pauseCard.transform.Find("InnerParchment");

            UiFactory.CreateRibbonHeader("PauseRibbon", inner, "WORKSHOP PAUSED", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.10f, 0.900f), new Vector2(0.90f, 0.978f), 28);

            float initialMusic = AlchemyAudioManager.Instance != null
                ? Mathf.Clamp01(AlchemyAudioManager.Instance.MusicVolume)
                : Mathf.Clamp01(PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, 0.35f));
            _musicVolumeSlider = BuildSliderRow(
                inner,
                string.Format("Music Volume: {0}%", Mathf.RoundToInt(initialMusic * 100.0f)),
                initialMusic,
                0.0f,
                1.0f,
                new Vector2(0.08f, 0.800f),
                new Vector2(0.92f, 0.884f),
                val =>
                {
                    AlchemyAudioManager.Instance?.SetMusicVolume(val);
                    if (_musicVolumeLabel != null)
                    {
                        _musicVolumeLabel.text = string.Format("Music Volume: {0}%", Mathf.RoundToInt(Mathf.Clamp01(val) * 100.0f));
                    }
                },
                out _musicVolumeLabel
            );

            float initialSfx = AlchemyAudioManager.Instance != null
                ? Mathf.Clamp01(AlchemyAudioManager.Instance.SfxVolume)
                : Mathf.Clamp01(PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, 0.80f));
            _sfxVolumeSlider = BuildSliderRow(
                inner,
                string.Format("SFX Volume: {0}%", Mathf.RoundToInt(initialSfx * 100.0f)),
                initialSfx,
                0.0f,
                1.0f,
                new Vector2(0.08f, 0.702f),
                new Vector2(0.92f, 0.786f),
                val =>
                {
                    AlchemyAudioManager.Instance?.SetSfxVolume(val);
                    if (_sfxVolumeLabel != null)
                    {
                        _sfxVolumeLabel.text = string.Format("SFX Volume: {0}%", Mathf.RoundToInt(Mathf.Clamp01(val) * 100.0f));
                    }
                },
                out _sfxVolumeLabel
            );

            float initialSens = _orbitCam != null ? Mathf.Clamp(_orbitCam.MouseSensitivity, 0.05f, 0.45f) : 0.16f;
            _sensitivitySlider = BuildSliderRow(
                inner,
                string.Format("Mouse Sensitivity: {0:0.00}", initialSens),
                initialSens,
                0.05f,
                0.45f,
                new Vector2(0.08f, 0.604f),
                new Vector2(0.92f, 0.688f),
                val =>
                {
                    if (_orbitCam == null && Camera.main != null) _orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                    _orbitCam?.SetSensitivity(val);
                    if (_sensitivityLabel != null)
                    {
                        _sensitivityLabel.text = string.Format("Mouse Sensitivity: {0:0.00}", val);
                    }
                },
                out _sensitivityLabel
            );

            _invertYButton = UiFactory.CreateButton(
                "InvertLookYBtn",
                inner,
                "Invert Look Y: OFF",
                AlchemyPalette.CedarDark,
                Color.white,
                ToggleInvertLookY,
                54.0f,
                18.5f
            );
            _invertYLabel = _invertYButton.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform iyRt = _invertYButton.GetComponent<RectTransform>();
            iyRt.anchorMin = new Vector2(0.08f, 0.506f);
            iyRt.anchorMax = new Vector2(0.485f, 0.584f);
            iyRt.offsetMin = Vector2.zero;
            iyRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button saveBtn = UiFactory.CreateButton(
                "SaveGameBtn",
                inner,
                "Save Game Now",
                AlchemyPalette.ArcaneTeal,
                Color.white,
                SaveGameManually,
                54.0f,
                18.5f,
                UiSprites.WaxSeal
            );
            RectTransform sgRt = saveBtn.GetComponent<RectTransform>();
            sgRt.anchorMin = new Vector2(0.515f, 0.506f);
            sgRt.anchorMax = new Vector2(0.92f, 0.584f);
            sgRt.offsetMin = Vector2.zero;
            sgRt.offsetMax = Vector2.zero;

            _saveFeedbackText = UiFactory.CreateTmpText(
                "SaveFeedbackText",
                inner,
                string.Empty,
                18.0f,
                AlchemyPalette.EmeraldAction,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold,
                false
            );
            RectTransform sfRt = _saveFeedbackText.GetComponent<RectTransform>();
            sfRt.anchorMin = new Vector2(0.10f, 0.456f);
            sfRt.anchorMax = new Vector2(0.90f, 0.498f);
            sfRt.offsetMin = Vector2.zero;
            sfRt.offsetMax = Vector2.zero;

            GameObject guideBox = UiFactory.CreatePanel("ControlsBox", inner, AlchemyPalette.ParchmentDark, new Vector2(0.07f, 0.282f), new Vector2(0.93f, 0.448f), Vector2.zero, Vector2.zero, false);
            TextMeshProUGUI guideTxt = UiFactory.CreateTmpText(
                "PauseControls",
                guideBox.transform,
                "WASD Move  •  Shift Sprint  •  Space Jump  •  [Ctrl/C] Arcane Dash\nMouse Look  •  Alt Cursor  •  Scroll/+/- Zoom  •  [MMB/V] Lock-On\n[LMB] Pedang Tongkat Combo  •  [F] Drink/Coat  •  [Hold RMB / R] Throw\n[E] Interact  •  [I/B] Bag  •  [G/Tab] Recipes  •  [O] Persp/Ortho",
                17.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            guideTxt.enableAutoSizing = true;
            guideTxt.fontSizeMin = 13.5f;
            guideTxt.fontSizeMax = 17.0f;
            RectTransform gRt = guideTxt.GetComponent<RectTransform>();
            gRt.anchorMin = Vector2.zero;
            gRt.anchorMax = Vector2.one;
            gRt.offsetMin = new Vector2(12.0f, 6.0f);
            gRt.offsetMax = new Vector2(-12.0f, -6.0f);

            UnityEngine.UI.Button resumeBtn = UiFactory.CreateButton("ResumeBtn", inner, "Resume Playing [Esc]", AlchemyPalette.EmeraldAction, Color.white, () =>
            {
                _hub?.SetShellState(GameShellState.Playing);
            }, 60.0f, 22.0f, UiSprites.Potion3DIcon);
            RectTransform rRt = resumeBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.12f, 0.168f);
            rRt.anchorMax = new Vector2(0.88f, 0.262f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button returnBtn = UiFactory.CreateButton("ReturnHutBtn", inner, "Title Screen", AlchemyPalette.CedarFrame, AlchemyPalette.Parchment, () =>
            {
                PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
                if (player != null)
                {
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    player.transform.position = new Vector3(0.0f, 0.05f, -3.5f);
                    player.transform.rotation = Quaternion.identity;
                    if (cc != null) cc.enabled = true;
                    Physics.SyncTransforms();
                }
                _hub?.SetShellState(GameShellState.Title);
            }, 56.0f, 18.0f, UiSprites.CauldronIcon);
            RectTransform retRt = returnBtn.GetComponent<RectTransform>();
            retRt.anchorMin = new Vector2(0.08f, 0.054f);
            retRt.anchorMax = new Vector2(0.42f, 0.144f);
            retRt.offsetMin = Vector2.zero;
            retRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button pauseCreditsBtn = UiFactory.CreateButton("PauseCreditsBtn", inner, "Credits", AlchemyPalette.ArcaneTeal, Color.white, OpenCreditsOverlay, 56.0f, 18.0f, UiSprites.BookIcon);
            RectTransform pcRt = pauseCreditsBtn.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0.44f, 0.054f);
            pcRt.anchorMax = new Vector2(0.70f, 0.144f);
            pcRt.offsetMin = Vector2.zero;
            pcRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button quitBtn = UiFactory.CreateButton("QuitGameBtn", inner, "Quit", AlchemyPalette.CoralAlert, Color.white, QuitApplication, 56.0f, 18.0f);
            RectTransform qRt = quitBtn.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0.72f, 0.054f);
            qRt.anchorMax = new Vector2(0.92f, 0.144f);
            qRt.offsetMin = Vector2.zero;
            qRt.offsetMax = Vector2.zero;

            SyncPauseSettingsFromCamera();
            _pausePanel.SetActive(false);

            BuildRescueOverlay(canvas.transform);
            BuildVictoryOverlay(canvas.transform);
            BuildCreditsOverlay(canvas.transform);

            GameObject fadeGo = new GameObject("FadeOverlay");
            fadeGo.transform.SetParent(canvas.transform, false);
            RectTransform fRt = fadeGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            _fadeOverlay = fadeGo.AddComponent<UnityEngine.UI.Image>();
            _fadeOverlay.color = new Color(AlchemyPalette.CedarDark.r, AlchemyPalette.CedarDark.g, AlchemyPalette.CedarDark.b, 0.0f);
            _fadeOverlay.raycastTarget = false;
            fadeGo.transform.SetAsLastSibling();
        }

        private void BuildNewJourneyConfirmModal(Transform parent)
        {
            _newJourneyConfirmModal = UiFactory.CreatePanel(
                "NewJourneyConfirmModal",
                parent,
                new Color(0.04f, 0.05f, 0.04f, 0.72f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false
            );

            GameObject card = UiFactory.CreateCedarFramedPanel(
                "NewJourneyConfirmCard",
                _newJourneyConfirmModal.transform,
                new Vector2(0.28f, 0.30f),
                new Vector2(0.72f, 0.70f)
            );
            Transform inner = card.transform.Find("InnerParchment");

            UiFactory.CreateRibbonHeader(
                "ConfirmRibbon",
                inner,
                "START NEW JOURNEY?",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.GoldAccent,
                new Vector2(0.10f, 0.74f),
                new Vector2(0.90f, 0.92f),
                26
            );

            _newJourneyConfirmBody = UiFactory.CreateTmpText(
                "ConfirmBody",
                inner,
                "Erase saved Day 1 progress and start a new journey?",
                22.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            RectTransform bRt = _newJourneyConfirmBody.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.08f, 0.38f);
            bRt.anchorMax = new Vector2(0.92f, 0.68f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button confirmBtn = UiFactory.CreateButton(
                "ConfirmNewJourneyBtn",
                inner,
                "Confirm New Journey",
                AlchemyPalette.CoralAlert,
                Color.white,
                ConfirmFreshJourneyFromTitle,
                56.0f,
                20.0f
            );
            RectTransform cfRt = confirmBtn.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.06f, 0.12f);
            cfRt.anchorMax = new Vector2(0.54f, 0.31f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button cancelBtn = UiFactory.CreateButton(
                "CancelNewJourneyBtn",
                inner,
                "Cancel",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.Parchment,
                () =>
                {
                    if (_newJourneyConfirmModal != null)
                    {
                        _newJourneyConfirmModal.SetActive(false);
                    }
                },
                56.0f,
                20.0f
            );
            RectTransform cnRt = cancelBtn.GetComponent<RectTransform>();
            cnRt.anchorMin = new Vector2(0.58f, 0.12f);
            cnRt.anchorMax = new Vector2(0.94f, 0.31f);
            cnRt.offsetMin = Vector2.zero;
            cnRt.offsetMax = Vector2.zero;

            _newJourneyConfirmModal.SetActive(false);
        }

        private static UnityEngine.UI.Slider BuildSliderRow(
            Transform parent,
            string label,
            float initialVal,
            float minVal,
            float maxVal,
            Vector2 anchorMin,
            Vector2 anchorMax,
            System.Action<float> onChanged,
            out TextMeshProUGUI labelOut
        )
        {
            GameObject row = new GameObject("Row_" + label);
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI lbl = UiFactory.CreateTmpText("Lbl", row.transform, label, 19.5f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.0f, 0.56f);
            lRt.anchorMax = new Vector2(1.0f, 1.0f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            labelOut = lbl;

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.0f, 0.08f);
            sRt.anchorMax = new Vector2(1.0f, 0.48f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image bg = sliderGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = UiSprites.GlossButton;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = AlchemyPalette.ParchmentDark;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(8.0f, 5.0f);
            faRt.offsetMax = new Vector2(-8.0f, -5.0f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform flRt = fill.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero;
            flRt.anchorMax = Vector2.one;
            flRt.offsetMin = Vector2.zero;
            flRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image fillImg = fill.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = UiSprites.ProgressFill;
            fillImg.color = AlchemyPalette.ArcaneTeal;

            UnityEngine.UI.Slider slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = flRt;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = Mathf.Clamp(initialVal, minVal, maxVal);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return slider;
        }

        private void StartPlayFromTitle()
        {
            if (_transitioning) return;
            _transitioning = true;
            if (AlchemySaveSystem.HasSaveFile())
            {
                if (_saveSystem == null) _saveSystem = FindFirstObjectByType<AlchemySaveSystem>();
                _saveSystem?.LoadFromDisk();
            }
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.DiscoveryFanfare, 0.03f);
            StartCoroutine(TransitionRoutine(GameShellState.Playing));
        }

        private void RequestFreshJourneyFromTitle()
        {
            if (_transitioning) return;
            if (AlchemySaveSystem.HasSaveFile())
            {
                AlchemySaveSystem.TryPeekSaveSummary(out int savedDay, out _);
                if (_newJourneyConfirmBody != null)
                {
                    _newJourneyConfirmBody.text = string.Format("Erase saved Day {0} progress and start a new journey?", savedDay);
                }
                if (_newJourneyConfirmModal != null)
                {
                    _newJourneyConfirmModal.SetActive(true);
                    return;
                }
            }
            ConfirmFreshJourneyFromTitle();
        }

        private void ConfirmFreshJourneyFromTitle()
        {
            if (_transitioning) return;
            if (_newJourneyConfirmModal != null)
            {
                _newJourneyConfirmModal.SetActive(false);
            }
            AlchemySaveSystem.DeleteSave();
            RestartJourney();
        }

        private void SaveGameManually()
        {
            if (_saveSystem == null) _saveSystem = FindFirstObjectByType<AlchemySaveSystem>();
            bool saved = _saveSystem != null && _saveSystem.SaveCurrentState();
            if (saved)
            {
                if (_saveFeedbackText != null)
                {
                    _saveFeedbackText.text = "Progress Saved!";
                    _saveFeedbackText.color = AlchemyPalette.EmeraldAction;
                }
                _saveFeedbackTimer = 2.4f;
                _hub?.PostToast("Progress Saved!");
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CrystalChime, 0.05f);
            }
            else
            {
                if (_saveFeedbackText != null)
                {
                    _saveFeedbackText.text = "Could not save progress.";
                    _saveFeedbackText.color = AlchemyPalette.CoralAlert;
                }
                _saveFeedbackTimer = 2.4f;
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.04f);
            }
        }

        private void SyncPauseSettingsFromCamera()
        {
            float musicVol = AlchemyAudioManager.Instance != null
                ? Mathf.Clamp01(AlchemyAudioManager.Instance.MusicVolume)
                : Mathf.Clamp01(PlayerPrefs.GetFloat(AlchemyAudioManager.PrefMusicVolumeKey, 0.35f));
            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.SetValueWithoutNotify(musicVol);
            }
            if (_musicVolumeLabel != null)
            {
                _musicVolumeLabel.text = string.Format("Music Volume: {0}%", Mathf.RoundToInt(musicVol * 100.0f));
            }

            float sfxVol = AlchemyAudioManager.Instance != null
                ? Mathf.Clamp01(AlchemyAudioManager.Instance.SfxVolume)
                : Mathf.Clamp01(PlayerPrefs.GetFloat(AlchemyAudioManager.PrefSfxVolumeKey, 0.80f));
            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.SetValueWithoutNotify(sfxVol);
            }
            if (_sfxVolumeLabel != null)
            {
                _sfxVolumeLabel.text = string.Format("SFX Volume: {0}%", Mathf.RoundToInt(sfxVol * 100.0f));
            }

            if (_orbitCam == null && Camera.main != null)
            {
                _orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            }
            float sens = _orbitCam != null ? Mathf.Clamp(_orbitCam.MouseSensitivity, 0.05f, 0.45f) : 0.16f;
            if (_sensitivitySlider != null)
            {
                _sensitivitySlider.SetValueWithoutNotify(sens);
            }
            if (_sensitivityLabel != null)
            {
                _sensitivityLabel.text = string.Format("Mouse Sensitivity: {0:0.00}", sens);
            }
            RefreshInvertYVisual(_orbitCam != null && _orbitCam.InvertY);
        }

        private void ToggleInvertLookY()
        {
            if (_orbitCam == null && Camera.main != null)
            {
                _orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            }
            bool next = _orbitCam == null || !_orbitCam.InvertY;
            _orbitCam?.SetInvertY(next);
            RefreshInvertYVisual(next);
        }

        private void RefreshInvertYVisual(bool inverted)
        {
            if (_invertYLabel != null)
            {
                _invertYLabel.text = inverted ? "Invert Look Y: ON" : "Invert Look Y: OFF";
            }
            if (_invertYButton != null)
            {
                UnityEngine.UI.Image img = _invertYButton.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    img.color = inverted ? AlchemyPalette.EmeraldAction : AlchemyPalette.CedarDark;
                }
            }
        }

        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshTitleSaveButtons()
        {
            bool hasSave = AlchemySaveSystem.TryPeekSaveSummary(out int savedDay, out int savedGold);
            if (_pressPromptText != null)
            {
                _pressPromptText.text = hasSave
                    ? string.Format("CONTINUE (DAY {0} • {1}g)", savedDay, savedGold)
                    : "ENTER WORKSHOP";
            }
            if (_titleNewJourneyBtn != null)
            {
                _titleNewJourneyBtn.SetActive(hasSave);
            }
            if (_titleNewJourneyBtnRt != null)
            {
                _titleNewJourneyBtnRt.anchorMin = new Vector2(0.29f, 0.14f);
                _titleNewJourneyBtnRt.anchorMax = new Vector2(0.49f, 0.20f);
                _titleNewJourneyBtnRt.offsetMin = Vector2.zero;
                _titleNewJourneyBtnRt.offsetMax = Vector2.zero;
            }
            if (_titleCreditsBtnRt != null)
            {
                _titleCreditsBtnRt.anchorMin = hasSave ? new Vector2(0.51f, 0.14f) : new Vector2(0.41f, 0.14f);
                _titleCreditsBtnRt.anchorMax = hasSave ? new Vector2(0.71f, 0.20f) : new Vector2(0.59f, 0.20f);
                _titleCreditsBtnRt.offsetMin = Vector2.zero;
                _titleCreditsBtnRt.offsetMax = Vector2.zero;
            }
        }

        private System.Collections.IEnumerator TransitionRoutine(GameShellState next)
        {
            if (_fadeOverlay != null)
            {
                yield return Ease.Tween(0.22f, u =>
                {
                    Color c = _fadeOverlay.color;
                    c.a = u * 0.65f;
                    _fadeOverlay.color = c;
                }, Ease.OutCubic, true);
            }

            _hub?.SetShellState(next);

            if (_fadeOverlay != null)
            {
                yield return Ease.Tween(0.28f, u =>
                {
                    Color c = _fadeOverlay.color;
                    c.a = (1.0f - u) * 0.65f;
                    _fadeOverlay.color = c;
                }, Ease.OutCubic, true);
            }
            _transitioning = false;
        }

        private void TogglePause()
        {
            if (_creditsPanel != null && _creditsPanel.activeSelf)
            {
                CloseCreditsOverlay();
                return;
            }
            if (_hub == null || _hub.ShellState == GameShellState.Title)
            {
                return;
            }
            if ((_rescuePanel != null && _rescuePanel.activeSelf) || (_victoryPanel != null && _victoryPanel.activeSelf))
            {
                return;
            }
            _hub.SetShellState(_hub.ShellState == GameShellState.Paused ? GameShellState.Playing : GameShellState.Paused);
        }

        private void HandleShellStateChanged(GameShellState state)
        {
            if (_titlePanel != null) _titlePanel.SetActive(state == GameShellState.Title);
            if (_newJourneyConfirmModal != null) _newJourneyConfirmModal.SetActive(false);
            if (_creditsPanel != null) _creditsPanel.SetActive(false);
            if (state == GameShellState.Title)
            {
                _hub?.RequestCloseAllPanels();
                RefreshTitleSaveButtons();
            }
            if (_pausePanel != null) _pausePanel.SetActive(state == GameShellState.Paused);
            if (state == GameShellState.Paused)
            {
                SyncPauseSettingsFromCamera();
                _saveFeedbackTimer = 0.0f;
                if (_saveFeedbackText != null) _saveFeedbackText.text = string.Empty;
            }
            if (state == GameShellState.Playing || state == GameShellState.Paused)
            {
                _orbitCam?.ResetCursorFreeByAlt();
            }
            if (_orbitCam != null) _orbitCam.SetTitleOrbit(state == GameShellState.Title);
        }

        private void BuildRescueOverlay(Transform canvasTf)
        {
            _rescuePanel = UiFactory.CreatePanel("RescueScrim", canvasTf, AlchemyPalette.TwilightScrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
            GameObject card = UiFactory.CreateCedarFramedPanel("RescueCard", _rescuePanel.transform, new Vector2(0.28f, 0.24f), new Vector2(0.72f, 0.76f));
            Transform inner = card.transform.Find("InnerParchment");

            UiFactory.CreateRibbonHeader("RescueRibbon", inner, "CARRIED TO COTTAGE", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.10f, 0.78f), new Vector2(0.90f, 0.93f), 26);
            UiFactory.CreateIcon("RescueHeart", inner, UiSprites.HeartIcon, Color.white, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(-42.0f, -42.0f), new Vector2(42.0f, 42.0f));

            TextMeshProUGUI body = UiFactory.CreateTmpText(
                "RescueBody",
                inner,
                "Forest spirits guided you back home safely before dark.\nAll your Herbs, Potions, Discoveries, and Gold remain intact!",
                21.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            RectTransform bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.08f, 0.38f);
            bRt.anchorMax = new Vector2(0.92f, 0.56f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button wakeBtn = UiFactory.CreateButton("WakeBedBtn", inner, "Wake Up at Cottage Bed (100% HP)", AlchemyPalette.EmeraldAction, Color.white, WakeUpAtCottageBed, 62.0f, 22.0f, UiSprites.Potion3DIcon);
            RectTransform wRt = wakeBtn.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.14f, 0.20f);
            wRt.anchorMax = new Vector2(0.86f, 0.34f);
            wRt.offsetMin = Vector2.zero;
            wRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button resetBtn = UiFactory.CreateButton("RestartRescueBtn", inner, "Restart Fresh Journey", AlchemyPalette.CedarFrame, AlchemyPalette.Parchment, RestartJourney, 54.0f, 19.0f, UiSprites.CauldronIcon);
            RectTransform rsRt = resetBtn.GetComponent<RectTransform>();
            rsRt.anchorMin = new Vector2(0.22f, 0.05f);
            rsRt.anchorMax = new Vector2(0.78f, 0.16f);
            rsRt.offsetMin = Vector2.zero;
            rsRt.offsetMax = Vector2.zero;

            _rescuePanel.SetActive(false);
        }

        private void BuildVictoryOverlay(Transform canvasTf)
        {
            _victoryPanel = UiFactory.CreatePanel("VictoryScrim", canvasTf, AlchemyPalette.TwilightScrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
            GameObject card = UiFactory.CreateCedarFramedPanel("VictoryCard", _victoryPanel.transform, new Vector2(0.24f, 0.18f), new Vector2(0.76f, 0.82f));
            Transform inner = card.transform.Find("InnerParchment");

            UiFactory.CreateSparkleField(inner, 14, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
            UiFactory.CreateRibbonHeader("VictoryRibbon", inner, "GRAND MASTER ALCHEMIST!", AlchemyPalette.CedarFrame, AlchemyPalette.GoldAccent, new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.94f), 28);

            UnityEngine.UI.Image halo = UiFactory.CreateIcon("VicHalo", inner, UiSprites.GlowHalo, AlchemyPalette.GoldAccent, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(-68.0f, -68.0f), new Vector2(68.0f, 68.0f));
            halo.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 20.0f;
            UiFactory.CreateIcon("VicSeal", inner, UiSprites.WaxSeal, Color.white, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(-46.0f, -46.0f), new Vector2(46.0f, 46.0f));

            _victoryStatsText = UiFactory.CreateTmpText(
                "VictoryStats",
                inner,
                "All 4 Alchemist Chapters Complete!\nDiscoveries: 1  •  Contracts: 1  •  Gold: 230g",
                22.0f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            RectTransform vsRt = _victoryStatsText.GetComponent<RectTransform>();
            vsRt.anchorMin = new Vector2(0.08f, 0.36f);
            vsRt.anchorMax = new Vector2(0.92f, 0.54f);
            vsRt.offsetMin = Vector2.zero;
            vsRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button freeBtn = UiFactory.CreateButton("ContinueEndlessBtn", inner, "Continue Endless Freeplay", AlchemyPalette.EmeraldAction, Color.white, ContinueEndlessFromVictory, 64.0f, 23.0f, UiSprites.Potion3DIcon);
            RectTransform fRt = freeBtn.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.14f, 0.19f);
            fRt.anchorMax = new Vector2(0.86f, 0.33f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button newBtn = UiFactory.CreateButton("NewJourneyBtn", inner, "Begin New Journey", AlchemyPalette.CedarFrame, AlchemyPalette.Parchment, RestartJourney, 54.0f, 19.0f, UiSprites.CauldronIcon);
            RectTransform nRt = newBtn.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.24f, 0.05f);
            nRt.anchorMax = new Vector2(0.76f, 0.16f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            _victoryPanel.SetActive(false);
        }

        private void BuildCreditsOverlay(Transform canvasTf)
        {
            _creditsPanel = UiFactory.CreatePanel(
                "CreditsScrim",
                canvasTf,
                AlchemyPalette.TwilightScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                false,
                UiSprites.ProgressFill,
                false
            );

            GameObject card = UiFactory.CreateCedarFramedPanel(
                "CreditsCard",
                _creditsPanel.transform,
                new Vector2(0.22f, 0.11f),
                new Vector2(0.78f, 0.89f)
            );
            Transform inner = card.transform.Find("InnerParchment");
            UiFactory.CreateSparkleField(inner, 10, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.90f));

            UiFactory.CreateRibbonHeader(
                "CreditsRibbon",
                inner,
                "CREDITS \u2014 TIM PEMBUAT",
                AlchemyPalette.CedarFrame,
                AlchemyPalette.GoldAccent,
                new Vector2(0.08f, 0.835f),
                new Vector2(0.92f, 0.955f),
                26
            );

            TextMeshProUGUI subLbl = UiFactory.CreateTmpText(
                "CreditsSubtitle",
                inner,
                "Proyek Akhir Komputer Grafis\nTeknik Informatika \u2022 FILKOM Universitas Brawijaya \u2022 2026",
                17.5f,
                AlchemyPalette.InkMuted,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            subLbl.enableAutoSizing = true;
            subLbl.fontSizeMin = 13.5f;
            subLbl.fontSizeMax = 17.5f;
            RectTransform subRt = subLbl.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.06f, 0.725f);
            subRt.anchorMax = new Vector2(0.94f, 0.820f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;

            string[] memberNames =
            {
                "Zuhdi Arif Azizi",
                "Jason Manuel",
                "Joshua Nathanael Purba"
            };
            string[] memberNims =
            {
                "245150207111095",
                "245150201111050",
                "245150201111001"
            };

            float rowTop = 0.705f;
            float rowHeight = 0.125f;
            float rowGap = 0.022f;
            for (int i = 0; i < memberNames.Length; i++)
            {
                float maxY = rowTop - i * (rowHeight + rowGap);
                float minY = maxY - rowHeight;
                GameObject rowPanel = UiFactory.CreatePanel(
                    "CreditsMember_" + (i + 1),
                    inner,
                    AlchemyPalette.ParchmentDark,
                    new Vector2(0.07f, minY),
                    new Vector2(0.93f, maxY),
                    Vector2.zero,
                    Vector2.zero,
                    false
                );
                UiFactory.SetRaycastTarget(rowPanel, false, true);

                UiFactory.CreateIcon(
                    "MemberSeal_" + (i + 1),
                    rowPanel.transform,
                    UiSprites.WaxSeal,
                    Color.white,
                    new Vector2(0.045f, 0.5f),
                    new Vector2(0.045f, 0.5f),
                    new Vector2(-20.0f, -20.0f),
                    new Vector2(20.0f, 20.0f)
                );

                TextMeshProUGUI nameTxt = UiFactory.CreateTmpText(
                    "MemberName_" + (i + 1),
                    rowPanel.transform,
                    memberNames[i],
                    21.5f,
                    AlchemyPalette.InkDark,
                    TextAlignmentOptions.MidlineLeft,
                    AlchemyFontStyle.BodyBold,
                    false
                );
                nameTxt.enableAutoSizing = true;
                nameTxt.fontSizeMin = 15.5f;
                nameTxt.fontSizeMax = 21.5f;
                RectTransform nmRt = nameTxt.GetComponent<RectTransform>();
                nmRt.anchorMin = new Vector2(0.095f, 0.12f);
                nmRt.anchorMax = new Vector2(0.595f, 0.88f);
                nmRt.offsetMin = Vector2.zero;
                nmRt.offsetMax = Vector2.zero;

                UiFactory.CreateStatusPill(
                    "MemberNim_" + (i + 1),
                    rowPanel.transform,
                    "NIM " + memberNims[i],
                    AlchemyPalette.ArcaneTeal,
                    Color.white,
                    new Vector2(0.610f, 0.18f),
                    new Vector2(0.972f, 0.82f),
                    17.5f
                );
            }

            TextMeshProUGUI lecTxt = UiFactory.CreateTmpText(
                "CreditsLecturer",
                inner,
                "Dosen Pengampu: Agi Putra Kharisma, S.T., M.T.",
                17.5f,
                AlchemyPalette.InkDark,
                TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            lecTxt.enableAutoSizing = true;
            lecTxt.fontSizeMin = 13.5f;
            lecTxt.fontSizeMax = 17.5f;
            RectTransform lRt = lecTxt.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.08f, 0.185f);
            lRt.anchorMax = new Vector2(0.92f, 0.265f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Button closeBtn = UiFactory.CreateButton(
                "CloseCreditsBtn",
                inner,
                "Close Credits [Esc]",
                AlchemyPalette.EmeraldAction,
                Color.white,
                CloseCreditsOverlay,
                56.0f,
                20.0f
            );
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.25f, 0.048f);
            cRt.anchorMax = new Vector2(0.75f, 0.162f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            _creditsPanel.SetActive(false);
        }

        private void OpenCreditsOverlay()
        {
            if (_creditsPanel == null) return;
            _creditsPanel.SetActive(true);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CrystalChime, 0.05f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void CloseCreditsOverlay()
        {
            if (_creditsPanel == null) return;
            _creditsPanel.SetActive(false);
        }

        public void ShowCreditsPreview(bool show)
        {
            if (_creditsPanel == null) return;
            _creditsPanel.SetActive(show);
        }

        private void ShowRescueOverlay()
        {
            if (_rescuePanel == null) return;
            _hub?.RequestCloseAllPanels();
            _hub?.SetModalOpen("Rescue", true);
            _rescuePanel.SetActive(true);
            _orbitCam?.ResetCursorFreeByAlt();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void WakeUpAtCottageBed()
        {
            PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
            if (player != null)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(1.65f, 0.08f, 5.80f);
                player.transform.rotation = Quaternion.Euler(0.0f, 180.0f, 0.0f);
                if (cc != null) cc.enabled = true;
                Physics.SyncTransforms();
            }
            if (_status != null) _status.RecoverFromKnockoutAtBed();
            if (_rescuePanel != null) _rescuePanel.SetActive(false);
            _hub?.SetModalOpen("Rescue", false);
            _orbitCam?.ResetCursorFreeByAlt();
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.RestChime, 0.03f);
            _hub?.PostToast("Rested peacefully at the Cottage Bed — 100% HP!");
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ShowVictoryOverlay()
        {
            if (_victoryPanel == null) return;
            _hub?.RequestCloseAllPanels();
            if (_hub != null)
            {
                _hub.SetModalOpen("Victory", true);
                if (_victoryStatsText != null)
                {
                    _victoryStatsText.text = string.Format(
                        "All 4 Alchemist Chapters Complete!\nDiscoveries: {0}  •  Contracts: {1}  •  Gold: {2}g",
                        _hub.Inventory.Journal.Entries.Count,
                        _hub.Inventory.ContractsCompleted,
                        _hub.Inventory.Gold
                    );
                }
            }
            _victoryPanel.SetActive(true);
            _orbitCam?.ResetCursorFreeByAlt();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ShowPausePreview(bool show)
        {
            if (_pausePanel == null) return;
            if (show)
            {
                SyncPauseSettingsFromCamera();
            }
            _pausePanel.SetActive(show);
        }

        public void ShowVictoryPreview(bool show)
        {
            if (_victoryPanel == null) return;
            if (show && _hub != null && _victoryStatsText != null)
            {
                _victoryStatsText.text = string.Format(
                    "All 4 Alchemist Chapters Complete!\nDiscoveries: {0}  •  Contracts: {1}  •  Gold: {2}g",
                    _hub.Inventory.Journal.Entries.Count,
                    _hub.Inventory.ContractsCompleted,
                    _hub.Inventory.Gold
                );
            }
            _victoryPanel.SetActive(show);
        }

        private void ContinueEndlessFromVictory()
        {
            _questCtrl?.ContinueEndlessMode();
            if (_victoryPanel != null) _victoryPanel.SetActive(false);
            _hub?.SetModalOpen("Victory", false);
            _orbitCam?.ResetCursorFreeByAlt();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void RestartJourney()
        {
            Time.timeScale = 1.0f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
