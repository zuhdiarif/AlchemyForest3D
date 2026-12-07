using System.Collections;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using AlchemyForest.Procedural;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public sealed class BrewCutsceneController : MonoBehaviour
    {
        public GameStateHub Hub;
        public ThirdPersonOrbitCamera OrbitCamera;
        public PlayerAlchemistController Player;
        public AlchemistWeaponController Weapon;
        public CharacterMotionJuice MotionJuice;

        private Canvas _canvas;
        private RectTransform _topBarRt;
        private RectTransform _bottomBarRt;
        private UnityEngine.UI.Image _flashImg;
        private GameObject _revealCardRoot;
        private UnityEngine.UI.Image _flaskLiquidImg;
        private UnityEngine.UI.Image _flaskGlowImg;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private TextMeshProUGUI _effectsText;
        private GameObject _waxSealBadge;

        private Coroutine _activeRoutine;
        private GameObject _showcaseFlask3D;
        private Material _flaskGlassMat;
        private Material _flaskLiquidMat;
        private Light _flaskPointLight;
        private bool _previewFrozen;
        private Vector3 _previewCamPos;
        private Vector3 _previewLookTarget;

        public bool IsCutscenePlaying => _activeRoutine != null || _previewFrozen;
        public Canvas CutsceneCanvas => _canvas;

        public Vector3 GetPreviewCameraPos() => _previewCamPos;
        public Vector3 GetPreviewCameraLookTarget() => _previewLookTarget;

        private void Awake()
        {
            if (Hub == null) Hub = FindFirstObjectByType<GameStateHub>();
            if (OrbitCamera == null) OrbitCamera = FindFirstObjectByType<ThirdPersonOrbitCamera>();
            if (Player == null) Player = FindFirstObjectByType<PlayerAlchemistController>();
            if (Weapon == null) Weapon = FindFirstObjectByType<AlchemistWeaponController>();
            if (MotionJuice == null && Player != null) MotionJuice = Player.MotionJuice;

            BuildOverlayUi();
            HideAllUi();
        }

        private void OnEnable()
        {
            if (Hub == null) Hub = FindFirstObjectByType<GameStateHub>();
            if (Hub != null)
            {
                Hub.OnBrewCutsceneRequested += HandleBrewCutsceneRequested;
            }
        }

        private void OnDisable()
        {
            if (Hub != null)
            {
                Hub.OnBrewCutsceneRequested -= HandleBrewCutsceneRequested;
            }
            EndCutsceneImmediate();
        }

        private void OnDestroy()
        {
            CleanupShowcaseFlask();
            if (_flaskGlassMat != null) Destroy(_flaskGlassMat);
            if (_flaskLiquidMat != null) Destroy(_flaskLiquidMat);
        }

        private void HandleBrewCutsceneRequested(BrewedPotionResult result, bool isNewDiscovery)
        {
            if (result == null)
            {
                return;
            }
            if (Hub != null && Hub.ShellState != GameShellState.Playing)
            {
                return;
            }
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                CleanupShowcaseFlask();
            }
            _previewFrozen = false;
            _activeRoutine = StartCoroutine(CutsceneRoutine(result, isNewDiscovery));
        }

        public void ShowCutsceneForPreview(BrewedPotionResult result, bool isNewDiscovery)
        {
            if (result == null)
            {
                return;
            }
            EndCutsceneImmediate();
            _previewFrozen = true;
            if (Hub != null)
            {
                Hub.IsCutsceneActive = true;
                Hub.RequestCloseAllPanels();
            }

            Vector3 cauldronPos = ResolveCauldronPosition();
            Color potionColor = Color.HSVToRGB(result.DominantHue01, 0.85f, 0.96f);

            SpawnShowcaseFlask(cauldronPos + Vector3.up * 1.08f, potionColor);
            if (Weapon != null)
            {
                Weapon.SetCelebrationPose(true, 0.55f);
            }

            PopulateRevealCard(result, isNewDiscovery, potionColor);
            if (_canvas != null) _canvas.gameObject.SetActive(true);
            SetLetterboxProgress(1.0f);
            if (_flashImg != null) _flashImg.color = new Color(1.0f, 0.95f, 0.72f, 0.0f);
            if (_revealCardRoot != null)
            {
                _revealCardRoot.SetActive(true);
                _revealCardRoot.transform.localScale = Vector3.one;
            }

            Vector3 rawPlayerPos = Player != null ? Player.transform.position : cauldronPos + new Vector3(-0.98f, 0.0f, -0.78f);
            Vector3 clampedPlayerPos = Vector3.Distance(rawPlayerPos, cauldronPos) > 2.4f
                ? cauldronPos + new Vector3(-0.98f, 0.0f, -0.78f)
                : rawPlayerPos;
            Vector3 midTarget = Vector3.Lerp(cauldronPos + Vector3.up * 1.02f, clampedPlayerPos + Vector3.up * 0.85f, 0.35f);
            Vector3 desiredCam = ResolveSafeCameraPoint(midTarget, new Vector3(1.18f, 0.56f, -2.05f));
            _previewCamPos = desiredCam;
            _previewLookTarget = midTarget;
            OrbitCamera?.SetCutsceneShot(desiredCam, midTarget, 18.0f, true);
        }

        public void SkipCutscene()
        {
            EndCutsceneImmediate();
        }

        public void EndCutsceneImmediate()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            _previewFrozen = false;
            if (MotionJuice != null && MotionJuice.VisualRoot != null)
            {
                MotionJuice.VisualRoot.localPosition = Vector3.zero;
            }
            CleanupShowcaseFlask();
            Weapon?.SetCelebrationPose(false, 0.0f);
            OrbitCamera?.ExitCutscene();
            SetLetterboxProgress(0.0f);
            if (_flashImg != null)
            {
                _flashImg.color = new Color(1.0f, 0.96f, 0.8f, 0.0f);
            }
            if (Hub != null)
            {
                Hub.IsCutsceneActive = false;
            }
            HideAllUi();
        }

        private IEnumerator CutsceneRoutine(BrewedPotionResult result, bool isNewDiscovery)
        {
            if (Hub != null)
            {
                Hub.IsCutsceneActive = true;
                Hub.RequestCloseAllPanels();
            }

            Vector3 cauldronPos = ResolveCauldronPosition();
            Vector3 playerPos = Player != null ? Player.transform.position : cauldronPos + new Vector3(-1.1f, 0.0f, -1.1f);
            Color potionColor = Color.HSVToRGB(result.DominantHue01, 0.85f, 0.96f);

            if (Player != null)
            {
                Vector3 toCauldron = cauldronPos - playerPos;
                toCauldron.y = 0.0f;
                if (toCauldron.sqrMagnitude > 0.01f)
                {
                    Player.transform.rotation = Quaternion.LookRotation(toCauldron.normalized, Vector3.up);
                }
            }

            PopulateRevealCard(result, isNewDiscovery, potionColor);
            if (_canvas != null) _canvas.gameObject.SetActive(true);
            if (_flashImg != null) _flashImg.color = new Color(potionColor.r, potionColor.g, potionColor.b, 0.0f);

            if (!isNewDiscovery)
            {
                float fastDuration = 1.05f;
                float fastElapsed = 0.0f;
                bool canSkipFast = false;

                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.BrewCutsceneReveal, 0.02f);
                OrbitCamera?.AddShake(0.06f, 0.10f);
                GameFeelManager.Instance?.EmitBurst(cauldronPos + Vector3.up * 0.78f, potionColor, 16, 3.0f);
                SpawnShowcaseFlask(cauldronPos + Vector3.up * 0.94f, potionColor);
                if (_revealCardRoot != null)
                {
                    _revealCardRoot.SetActive(true);
                    _revealCardRoot.transform.localScale = Vector3.one;
                }
                MotionJuice?.TriggerJumpStretch();

                Vector3 clampedFastPlayer = Vector3.Distance(playerPos, cauldronPos) > 2.4f
                    ? cauldronPos + new Vector3(-0.98f, 0.0f, -0.78f)
                    : playerPos;
                Vector3 fastFocus = Vector3.Lerp(cauldronPos + Vector3.up * 1.00f, clampedFastPlayer + Vector3.up * 0.85f, 0.30f);

                while (fastElapsed < fastDuration)
                {
                    if (canSkipFast && CheckSkipInput())
                    {
                        SkipCutscene();
                        yield break;
                    }

                    float dt = Time.unscaledDeltaTime;
                    fastElapsed += dt;
                    float u = Mathf.Clamp01(fastElapsed / fastDuration);

                    if (fastElapsed < 0.14f)
                    {
                        SetLetterboxProgress(Mathf.SmoothStep(0.0f, 0.65f, fastElapsed / 0.14f));
                    }
                    else if (fastElapsed > 0.88f)
                    {
                        SetLetterboxProgress(Mathf.SmoothStep(0.65f, 0.0f, (fastElapsed - 0.88f) / 0.17f));
                    }
                    else
                    {
                        SetLetterboxProgress(0.65f);
                    }

                    float flashAlpha = fastElapsed < 0.18f ? Mathf.Sin((fastElapsed / 0.18f) * Mathf.PI) * 0.28f : 0.0f;
                    if (_flashImg != null)
                    {
                        _flashImg.color = new Color(
                            Mathf.Lerp(potionColor.r, 1.0f, 0.55f),
                            Mathf.Lerp(potionColor.g, 0.96f, 0.55f),
                            Mathf.Lerp(potionColor.b, 0.78f, 0.55f),
                            flashAlpha);
                    }

                    if (_showcaseFlask3D != null)
                    {
                        float riseEase = 1.0f - Mathf.Pow(1.0f - Mathf.Clamp01(fastElapsed / 0.28f), 3.0f);
                        float fadeScale = fastElapsed > 0.85f ? Mathf.Lerp(1.02f, 0.18f, (fastElapsed - 0.85f) / 0.20f) : Mathf.Lerp(0.65f, 1.02f, riseEase);
                        _showcaseFlask3D.transform.position = cauldronPos + Vector3.up * (Mathf.Lerp(0.76f, 1.06f, riseEase) + Mathf.Sin(u * Mathf.PI * 2.0f) * 0.03f);
                        _showcaseFlask3D.transform.Rotate(Vector3.up, 220.0f * dt, Space.World);
                        _showcaseFlask3D.transform.localScale = Vector3.one * fadeScale;
                    }

                    Weapon?.SetCelebrationPose(true, u);
                    Vector3 fastOffset = new Vector3(Mathf.Lerp(0.95f, 1.24f, u), 0.56f, -2.00f);
                    OrbitCamera?.SetCutsceneShot(ResolveSafeCameraPoint(fastFocus, fastOffset), fastFocus, 12.0f);

                    canSkipFast = true;
                    yield return null;
                }

                _activeRoutine = null;
                EndCutsceneImmediate();
                yield break;
            }

            if (_revealCardRoot != null) _revealCardRoot.SetActive(false);

            float totalDuration = 4.25f;
            float elapsed = 0.0f;
            bool spawnedFlask = false;
            bool climaxPlayed = false;
            bool cardShown = false;

            while (elapsed < totalDuration)
            {
                if (cardShown && CheckSkipInput())
                {
                    SkipCutscene();
                    yield break;
                }

                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                if (elapsed < 0.38f)
                {
                    SetLetterboxProgress(Mathf.SmoothStep(0.0f, 1.0f, elapsed / 0.38f));
                }
                else if (elapsed > 3.85f)
                {
                    SetLetterboxProgress(Mathf.SmoothStep(1.0f, 0.0f, (elapsed - 3.85f) / 0.40f));
                }
                else
                {
                    SetLetterboxProgress(1.0f);
                }

                if (elapsed < 1.15f)
                {
                    float u = elapsed / 1.15f;
                    float angle = Mathf.Lerp(-32.0f, 12.0f, u) * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(angle) * 1.90f, Mathf.Lerp(0.68f, 0.50f, u), -Mathf.Cos(angle) * 1.90f);
                    Vector3 target = cauldronPos + Vector3.up * 0.72f;
                    OrbitCamera?.SetCutsceneShot(ResolveSafeCameraPoint(target, offset), target, 7.5f);
                }
                else if (elapsed < 2.20f)
                {
                    float u = (elapsed - 1.15f) / 1.05f;
                    if (!climaxPlayed)
                    {
                        climaxPlayed = true;
                        AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.BrewCutsceneReveal, 0.02f);
                        OrbitCamera?.AddShake(0.11f, 0.18f);
                        GameFeelManager.Instance?.EmitBurst(cauldronPos + Vector3.up * 0.75f, potionColor, 26, 3.8f);
                    }
                    if (!spawnedFlask)
                    {
                        spawnedFlask = true;
                        SpawnShowcaseFlask(cauldronPos + Vector3.up * 0.62f, potionColor);
                    }

                    float flashAlpha = u < 0.35f ? Mathf.Sin((u / 0.35f) * Mathf.PI) * 0.48f : 0.0f;
                    if (_flashImg != null)
                    {
                        _flashImg.color = new Color(
                            Mathf.Lerp(potionColor.r, 1.0f, 0.55f),
                            Mathf.Lerp(potionColor.g, 0.96f, 0.55f),
                            Mathf.Lerp(potionColor.b, 0.78f, 0.55f),
                            flashAlpha);
                    }

                    float easeRise = 1.0f - Mathf.Pow(1.0f - u, 3.0f);
                    if (_showcaseFlask3D != null)
                    {
                        float hoverY = Mathf.Lerp(0.62f, 1.08f, easeRise) + Mathf.Sin(u * Mathf.PI * 2.0f) * 0.04f;
                        _showcaseFlask3D.transform.position = cauldronPos + Vector3.up * hoverY;
                        _showcaseFlask3D.transform.Rotate(Vector3.up, 190.0f * dt, Space.World);
                        _showcaseFlask3D.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.05f, easeRise);
                    }

                    Vector3 target = cauldronPos + Vector3.up * Mathf.Lerp(0.75f, 1.02f, easeRise);
                    Vector3 offset = new Vector3(0.95f, 0.54f, -1.95f);
                    OrbitCamera?.SetCutsceneShot(ResolveSafeCameraPoint(target, offset), target, 6.5f);
                }
                else
                {
                    float u = Mathf.Clamp01((elapsed - 2.20f) / (totalDuration - 2.20f));
                    if (!cardShown)
                    {
                        cardShown = true;
                        if (_revealCardRoot != null)
                        {
                            _revealCardRoot.SetActive(true);
                            _revealCardRoot.transform.localScale = Vector3.one;
                        }
                        MotionJuice?.TriggerJumpStretch();
                    }
                    if (_flashImg != null)
                    {
                        _flashImg.color = new Color(1.0f, 0.96f, 0.8f, 0.0f);
                    }

                    if (_showcaseFlask3D != null)
                    {
                        float fadeScale = elapsed > 3.75f ? Mathf.Lerp(1.05f, 0.15f, (elapsed - 3.75f) / 0.50f) : 1.02f;
                        _showcaseFlask3D.transform.position = cauldronPos + Vector3.up * (1.08f + Mathf.Sin(u * Mathf.PI * 3.0f) * 0.05f);
                        _showcaseFlask3D.transform.Rotate(Vector3.up, 120.0f * dt, Space.World);
                        _showcaseFlask3D.transform.localScale = Vector3.one * fadeScale;
                    }

                    Weapon?.SetCelebrationPose(true, u);
                    if (MotionJuice != null && MotionJuice.VisualRoot != null)
                    {
                        float hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2.5f)) * 0.14f;
                        MotionJuice.VisualRoot.localPosition = new Vector3(0.0f, hop, 0.0f);
                    }

                    Vector3 clampedHeroPlayer = Vector3.Distance(playerPos, cauldronPos) > 2.4f
                        ? cauldronPos + new Vector3(-0.98f, 0.0f, -0.78f)
                        : playerPos;
                    Vector3 heroFocus = Vector3.Lerp(cauldronPos + Vector3.up * 1.02f, clampedHeroPlayer + Vector3.up * 0.85f, 0.35f);
                    Vector3 heroCamOffset = new Vector3(Mathf.Lerp(1.05f, 1.32f, u), 0.56f, -2.05f);
                    OrbitCamera?.SetCutsceneShot(ResolveSafeCameraPoint(heroFocus, heroCamOffset), heroFocus, 6.0f);
                }

                yield return null;
            }

            _activeRoutine = null;
            EndCutsceneImmediate();
        }

        private bool CheckSkipInput()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                return true;
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }
            return false;
        }

        private Vector3 ResolveCauldronPosition()
        {
            if (Hub != null && Hub.CauldronTransform != null)
            {
                return Hub.CauldronTransform.position;
            }
            CauldronInteractable cauldron = FindFirstObjectByType<CauldronInteractable>();
            if (cauldron != null)
            {
                return cauldron.transform.position;
            }
            return Player != null ? Player.transform.position + Player.transform.forward * 1.6f : new Vector3(0.0f, 0.0f, 4.0f);
        }

        private static Vector3 ResolveSafeCameraPoint(Vector3 lookTarget, Vector3 offset)
        {
            Vector3 desired = lookTarget + offset;
            Vector3 dir = desired - lookTarget;
            float dist = dir.magnitude;
            if (dist > 0.25f)
            {
                if (Physics.Raycast(lookTarget, dir.normalized, out RaycastHit hit, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance > 0.75f)
                    {
                        desired = lookTarget + dir.normalized * (hit.distance - 0.25f);
                    }
                }
            }
            desired.y = Mathf.Max(desired.y, lookTarget.y - 0.15f);
            return desired;
        }

        private void SpawnShowcaseFlask(Vector3 pos, Color potionColor)
        {
            CleanupShowcaseFlask();
            _showcaseFlask3D = new GameObject("CutsceneShowcaseFlask");
            _showcaseFlask3D.transform.position = pos;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");

            if (_flaskLiquidMat == null)
            {
                _flaskLiquidMat = new Material(lit);
            }
            _flaskLiquidMat.color = potionColor;
            if (_flaskLiquidMat.HasProperty("_EmissionColor"))
            {
                _flaskLiquidMat.EnableKeyword("_EMISSION");
                _flaskLiquidMat.SetColor("_EmissionColor", potionColor * 1.45f);
            }

            if (_flaskGlassMat == null)
            {
                _flaskGlassMat = new Material(lit);
            }
            _flaskGlassMat.color = new Color(0.88f, 0.96f, 1.0f, 0.85f);
            if (_flaskGlassMat.HasProperty("_Smoothness"))
            {
                _flaskGlassMat.SetFloat("_Smoothness", 0.92f);
            }

            GameObject orb = ProceduralRuntimePrimitives.CreateMeshObject("FlaskBody", ProceduralPrimitiveKind.ShowcaseFlaskBody, _flaskLiquidMat, false, false);
            orb.transform.SetParent(_showcaseFlask3D.transform, false);
            orb.transform.localScale = Vector3.one * 1.15f;

            GameObject neck = ProceduralRuntimePrimitives.CreateMeshObject("FlaskNeck", ProceduralPrimitiveKind.ShowcaseFlaskNeck, _flaskGlassMat, false, false);
            neck.transform.SetParent(_showcaseFlask3D.transform, false);
            neck.transform.localPosition = new Vector3(0.0f, 0.16f, 0.0f);
            neck.transform.localScale = Vector3.one * 1.15f;

            GameObject cork = ProceduralRuntimePrimitives.CreateMeshObject("FlaskCork", ProceduralPrimitiveKind.ShowcaseFlaskCork, _flaskGlassMat, false, false);
            cork.transform.SetParent(_showcaseFlask3D.transform, false);
            cork.transform.localPosition = new Vector3(0.0f, 0.27f, 0.0f);
            cork.transform.localScale = Vector3.one * 1.15f;

            GameObject lightGo = new GameObject("FlaskGlowLight");
            lightGo.transform.SetParent(_showcaseFlask3D.transform, false);
            _flaskPointLight = lightGo.AddComponent<Light>();
            _flaskPointLight.type = LightType.Point;
            _flaskPointLight.color = potionColor;
            _flaskPointLight.intensity = 3.5f;
            _flaskPointLight.range = 4.2f;
        }

        private void CleanupShowcaseFlask()
        {
            if (_showcaseFlask3D != null)
            {
                DestroyImmediateSafe(_showcaseFlask3D);
                _showcaseFlask3D = null;
            }
            _flaskPointLight = null;
        }

        private static void DestroyImmediateSafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void BuildOverlayUi()
        {
            Transform existing = transform.Find("BrewCutsceneCanvas");
            if (existing != null)
            {
                DestroyImmediateSafe(existing.gameObject);
            }
            GameObject canvasGo = new GameObject("BrewCutsceneCanvas");
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 65;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject flashGo = new GameObject("TransmuteFlash");
            flashGo.transform.SetParent(canvasGo.transform, false);
            RectTransform fRt = flashGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            _flashImg = flashGo.AddComponent<UnityEngine.UI.Image>();
            _flashImg.color = new Color(1.0f, 0.96f, 0.8f, 0.0f);
            _flashImg.raycastTarget = false;

            GameObject topBar = UiFactory.CreatePanel("TopLetterbox", canvasGo.transform, new Color(0.055f, 0.042f, 0.032f, 0.96f), new Vector2(0.0f, 0.91f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
            _topBarRt = topBar.GetComponent<RectTransform>();

            GameObject bottomBar = UiFactory.CreatePanel("BottomLetterbox", canvasGo.transform, new Color(0.055f, 0.042f, 0.032f, 0.96f), new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.09f), Vector2.zero, Vector2.zero, false, UiSprites.ProgressFill, false);
            _bottomBarRt = bottomBar.GetComponent<RectTransform>();

            _revealCardRoot = UiFactory.CreateCedarFramedPanel("BrewRevealCard", canvasGo.transform, new Vector2(0.20f, 0.11f), new Vector2(0.80f, 0.34f), false);
            UiFactory.CreateSparkleField(_revealCardRoot.transform, 10, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.90f));

            UiFactory.CreateRibbonHeader("RevealBanner", _revealCardRoot.transform, "TRANSMUTATION COMPLETE!", AlchemyPalette.GoldDeep, AlchemyPalette.Parchment, new Vector2(0.26f, 0.84f), new Vector2(0.74f, 1.04f), 20);

            GameObject flaskRoot = UiFactory.CreateLayeredPotionFlask("RevealFlask", _revealCardRoot.transform, AlchemyPalette.ArcaneTeal, true);
            RectTransform flRt = flaskRoot.GetComponent<RectTransform>();
            flRt.anchorMin = new Vector2(0.035f, 0.14f);
            flRt.anchorMax = new Vector2(0.175f, 0.84f);
            flRt.offsetMin = Vector2.zero;
            flRt.offsetMax = Vector2.zero;
            Transform glowTf = flaskRoot.transform.Find("Glow");
            Transform liqTf = flaskRoot.transform.Find("Liquid");
            if (glowTf != null) _flaskGlowImg = glowTf.GetComponent<UnityEngine.UI.Image>();
            if (liqTf != null) _flaskLiquidImg = liqTf.GetComponent<UnityEngine.UI.Image>();

            _titleText = UiFactory.CreateTmpText("PotionTitle", _revealCardRoot.transform, "Forest Healing Tonic", 28.0f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Display, false);
            RectTransform tRt = _titleText.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.19f, 0.62f);
            tRt.anchorMax = new Vector2(0.78f, 0.84f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            _subtitleText = UiFactory.CreateTmpText("PotionMeta", _revealCardRoot.transform, "In-Phase Harmony  |  Drinkable Self-Buff", 17.0f, AlchemyPalette.EmeraldAction, TextAlignmentOptions.TopLeft, AlchemyFontStyle.BodyBold, false);
            RectTransform sRt = _subtitleText.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.19f, 0.48f);
            sRt.anchorMax = new Vector2(0.78f, 0.63f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            _effectsText = UiFactory.CreateTmpText("PotionEffects", _revealCardRoot.transform, "Effect: Restores Player HP over time.", 17.5f, AlchemyPalette.InkDark, TextAlignmentOptions.TopLeft, AlchemyFontStyle.Body, true);
            RectTransform eRt = _effectsText.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.19f, 0.10f);
            eRt.anchorMax = new Vector2(0.96f, 0.47f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;

            _waxSealBadge = UiFactory.CreateStatusPill("NewDiscoverySeal", _revealCardRoot.transform, "NEW DISCOVERY!", AlchemyPalette.CoralAlert, AlchemyPalette.Parchment, new Vector2(0.77f, 0.56f), new Vector2(0.965f, 0.80f), 15.5f);

            TextMeshProUGUI skipTxt = UiFactory.CreateTmpText("SkipPrompt", _revealCardRoot.transform, "[Space / Click] Continue", 14.0f, AlchemyPalette.InkMuted, TextAlignmentOptions.BottomRight, AlchemyFontStyle.BodyBold, false);
            RectTransform skRt = skipTxt.GetComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.68f, 0.04f);
            skRt.anchorMax = new Vector2(0.97f, 0.18f);
            skRt.offsetMin = Vector2.zero;
            skRt.offsetMax = Vector2.zero;
        }

        private void PopulateRevealCard(BrewedPotionResult result, bool isNewDiscovery, Color potionColor)
        {
            if (_flaskLiquidImg != null) _flaskLiquidImg.color = potionColor;
            if (_flaskGlowImg != null) _flaskGlowImg.color = new Color(potionColor.r, potionColor.g, potionColor.b, 0.65f);
            if (_titleText != null) _titleText.text = result.DisplayName;
            if (_subtitleText != null)
            {
                _subtitleText.text = AlchemyGuideFormatter.DescribeDeliveryUsage(result.DeliveryForm);
            }
            if (_effectsText != null)
            {
                _effectsText.text = AlchemyGuideFormatter.DescribeEffectsAndHarmony(result);
            }
            if (_waxSealBadge != null)
            {
                _waxSealBadge.SetActive(isNewDiscovery);
            }
        }

        private void SetLetterboxProgress(float p)
        {
            p = Mathf.Clamp01(p);
            if (_topBarRt != null)
            {
                _topBarRt.anchorMin = new Vector2(0.0f, Mathf.Lerp(1.0f, 0.91f, p));
                _topBarRt.anchorMax = Vector2.one;
            }
            if (_bottomBarRt != null)
            {
                _bottomBarRt.anchorMin = Vector2.zero;
                _bottomBarRt.anchorMax = new Vector2(1.0f, Mathf.Lerp(0.0f, 0.09f, p));
            }
        }

        private void HideAllUi()
        {
            if (_revealCardRoot != null) _revealCardRoot.SetActive(false);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }
    }
}
