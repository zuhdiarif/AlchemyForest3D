using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;

namespace AlchemyForest.UI
{
    public sealed class EnemyWorldHudController : MonoBehaviour
    {
        private sealed class EnemyBarView
        {
            public EnemyCreatureAI Enemy;
            public GameObject Root;
            public RectTransform Rt;
            public UnityEngine.UI.Image BorderImg;
            public UnityEngine.UI.Image HpFill;
            public TextMeshProUGUI NameText;
            public GameObject StatusBadge;
            public UnityEngine.UI.Image StatusBgImg;
            public TextMeshProUGUI StatusText;
            public Vector2 LastAnchor = new Vector2(-999.0f, -999.0f);
            public float LastHpRatio = -1.0f;
            public int LastLockedState = -1;
            public int LastNameKey = -1;
            public int LastStatusState;
        }

        private static readonly Dictionary<int, string> CachedEnemyLabels = new Dictionary<int, string>();

        private GameStateHub _hub;
        private AlchemistWeaponController _weapon;
        private Transform _playerTf;
        private Camera _mainCam;
        private Canvas _canvas;
        private RectTransform _layerRt;
        private GameObject _layerRoot;
        private readonly List<EnemyBarView> _views = new List<EnemyBarView>();

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            _weapon = FindFirstObjectByType<AlchemistWeaponController>();
            PlayerAlchemistController p = FindFirstObjectByType<PlayerAlchemistController>();
            if (p != null) _playerTf = p.transform;
            _mainCam = Camera.main;

            BuildLayerAndBars();
        }

        private void BuildLayerAndBars()
        {
            if (_layerRoot != null) return;
            _canvas = UiFactory.EnsureMainCanvas(transform);
            _layerRoot = new GameObject("EnemyWorldHudLayer");
            _layerRoot.transform.SetParent(_canvas.transform, false);
            _layerRoot.transform.SetAsFirstSibling();
            _layerRt = _layerRoot.AddComponent<RectTransform>();
            _layerRt.anchorMin = Vector2.zero;
            _layerRt.anchorMax = Vector2.one;
            _layerRt.offsetMin = Vector2.zero;
            _layerRt.offsetMax = Vector2.zero;
            UiFactory.AddSubCanvas(_layerRoot, false);

            EnemyCreatureAI[] enemies = FindObjectsByType<EnemyCreatureAI>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null || enemies[i].Species == CreatureSpecies.PassiveFrog) continue;
                _views.Add(CreateBarView(enemies[i]));
            }
        }

        private EnemyBarView CreateBarView(EnemyCreatureAI enemy)
        {
            GameObject card = UiFactory.CreatePanel(
                "EnemyHud_" + enemy.name,
                _layerRoot.transform,
                AlchemyPalette.CedarDark,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-95.0f, -26.0f),
                new Vector2(95.0f, 26.0f),
                true,
                UiSprites.CedarFrame,
                true,
                false
            );
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(196.0f, 48.0f);

            UnityEngine.UI.Image borderImg = card.GetComponent<UnityEngine.UI.Image>();

            bool armored = IsEnemyArmored(enemy);
            string label = GetEnemyLabel(enemy.Species, armored, false);
            TextMeshProUGUI nameTxt = UiFactory.CreateTmpText("Name", card.transform, label, 13.5f, AlchemyPalette.Parchment, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 10.5f;
            nameTxt.fontSizeMax = 13.5f;
            RectTransform nRt = nameTxt.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.04f, 0.50f);
            nRt.anchorMax = new Vector2(0.96f, 0.94f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image hpFill = UiFactory.CreateProgressBar("HpFill", card.transform, new Color(0.12f, 0.08f, 0.06f, 1.0f), AlchemyPalette.CoralAlert, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.46f));

            GameObject badge = UiFactory.CreateStatusPill("StatusPill", card.transform, "!", AlchemyPalette.CoralAlert, Color.white, new Vector2(0.12f, 1.02f), new Vector2(0.88f, 1.48f), 13.0f);
            UnityEngine.UI.Image statusBg = badge.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI sTxt = badge.GetComponentInChildren<TextMeshProUGUI>();
            badge.SetActive(false);
            DisableRaycastsRecursive(card);
            card.SetActive(false);

            return new EnemyBarView
            {
                Enemy = enemy,
                Root = card,
                Rt = rt,
                BorderImg = borderImg,
                HpFill = hpFill,
                NameText = nameTxt,
                StatusBadge = badge,
                StatusBgImg = statusBg,
                StatusText = sTxt,
                LastLockedState = 0,
                LastNameKey = MakeNameKey(enemy.Species, armored, false),
                LastStatusState = 0
            };
        }

        private void LateUpdate()
        {
            UpdateBars(false);
        }

        public void ForceRefreshForCamera(Camera cam, bool previewVisible)
        {
            BuildLayerAndBars();
            UpdateBars(previewVisible, cam);
        }

        private void UpdateBars(bool previewOverride, Camera customCam = null)
        {
            if (_layerRoot == null) return;
            bool hudOn = previewOverride || (_hub != null && _hub.IsPlaying);
            if (_layerRoot.activeSelf != hudOn)
            {
                _layerRoot.SetActive(hudOn);
            }
            if (!hudOn) return;

            Camera cam = customCam;
            if (cam == null)
            {
                if (_mainCam == null)
                {
                    _mainCam = Camera.main;
                }
                cam = _mainCam;
            }
            if (cam == null) return;

            for (int i = 0; i < _views.Count; i++)
            {
                EnemyBarView v = _views[i];
                if (v.Enemy == null || !v.Enemy.gameObject.activeInHierarchy || v.Enemy.CurrentState == EnemyAiState.Dissolving)
                {
                    if (v.Root.activeSelf) v.Root.SetActive(false);
                    continue;
                }

                float maxDist = previewOverride ? 26.0f : 17.5f;
                float dist = _playerTf != null ? Vector3.Distance(_playerTf.position, v.Enemy.transform.position) : 8.0f;
                if (dist > maxDist)
                {
                    if (v.Root.activeSelf) v.Root.SetActive(false);
                    continue;
                }

                float hOffset = v.Enemy.Species == CreatureSpecies.StoneGolem ? 2.45f : (v.Enemy.Species == CreatureSpecies.ShadowWolf ? 1.80f : 1.50f);
                Vector3 wp = v.Enemy.transform.position + Vector3.up * hOffset;
                Vector3 vp = cam.WorldToViewportPoint(wp);
                if (vp.z <= 0.1f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f)
                {
                    if (v.Root.activeSelf) v.Root.SetActive(false);
                    continue;
                }

                if (!v.Root.activeSelf) v.Root.SetActive(true);
                Vector2 anchor = new Vector2(vp.x, vp.y);
                if ((anchor - v.LastAnchor).sqrMagnitude > 0.0000001f)
                {
                    v.LastAnchor = anchor;
                    v.Rt.anchorMin = anchor;
                    v.Rt.anchorMax = anchor;
                    v.Rt.anchoredPosition = Vector2.zero;
                }

                if (v.HpFill != null)
                {
                    float shownHp = (!Application.isPlaying && v.Enemy.CurrentHealth <= 0.0f) ? v.Enemy.MaxHealth : v.Enemy.CurrentHealth;
                    float ratio = v.Enemy.MaxHealth > 0.0f ? Mathf.Clamp01(shownHp / v.Enemy.MaxHealth) : 1.0f;
                    if (Mathf.Abs(ratio - v.LastHpRatio) > 0.0005f || (ratio <= 0.0f && v.LastHpRatio != 0.0f) || (ratio >= 1.0f && v.LastHpRatio != 1.0f))
                    {
                        v.LastHpRatio = ratio;
                        v.HpFill.fillAmount = ratio;
                    }
                }

                bool isLocked = _weapon != null && _weapon.LockedTarget == v.Enemy;
                int lockState = isLocked ? 1 : 0;
                if (v.BorderImg != null && lockState != v.LastLockedState)
                {
                    v.LastLockedState = lockState;
                    v.BorderImg.color = isLocked ? AlchemyPalette.GoldAccent : AlchemyPalette.CedarDark;
                }

                if (v.NameText != null)
                {
                    bool armored = IsEnemyArmored(v.Enemy);
                    int nameKey = MakeNameKey(v.Enemy.Species, armored, isLocked);
                    if (nameKey != v.LastNameKey)
                    {
                        v.LastNameKey = nameKey;
                        v.NameText.text = GetEnemyLabel(v.Enemy.Species, armored, isLocked);
                    }
                }

                if (v.StatusBadge != null && v.StatusText != null)
                {
                    int statusState = 0;
                    if (v.Enemy.IsWindupTelegraphing) statusState = 1;
                    else if (v.Enemy.IsBlinded) statusState = 5;
                    else if (v.Enemy.CurrentState == EnemyAiState.Frozen) statusState = 2;
                    else if (v.Enemy.CurrentState == EnemyAiState.Polymorphed) statusState = 3;
                    else if (v.Enemy.DotRemaining > 0.1f) statusState = 4;

                    if (statusState != v.LastStatusState)
                    {
                        v.LastStatusState = statusState;
                        if (statusState == 0)
                        {
                            if (v.StatusBadge.activeSelf) v.StatusBadge.SetActive(false);
                        }
                        else
                        {
                            if (!v.StatusBadge.activeSelf) v.StatusBadge.SetActive(true);
                            switch (statusState)
                            {
                                case 1:
                                    if (v.StatusBgImg != null) v.StatusBgImg.color = AlchemyPalette.CoralAlert;
                                    v.StatusText.text = "! ATTACKING !";
                                    break;
                                case 2:
                                    if (v.StatusBgImg != null) v.StatusBgImg.color = AlchemyPalette.ForEssence(EssenceType.Cryo);
                                    v.StatusText.text = "FROZEN";
                                    break;
                                case 3:
                                    if (v.StatusBgImg != null) v.StatusBgImg.color = AlchemyPalette.EmeraldAction;
                                    v.StatusText.text = "FROG MORPH";
                                    break;
                                case 4:
                                    if (v.StatusBgImg != null) v.StatusBgImg.color = AlchemyPalette.ForEssence(EssenceType.Venom);
                                    v.StatusText.text = "POISONED";
                                    break;
                                case 5:
                                    if (v.StatusBgImg != null) v.StatusBgImg.color = new Color(0.52f, 0.44f, 0.34f, 0.96f);
                                    v.StatusText.text = "BLINDED";
                                    break;
                            }
                        }
                    }
                }
            }
        }

        private static bool IsEnemyArmored(EnemyCreatureAI enemy)
        {
            if (enemy == null) return false;
            return enemy.ArmorFactor >= 1.25f || (!Application.isPlaying && (enemy.Species == CreatureSpecies.StoneGolem || enemy.Species == CreatureSpecies.MireBeetle));
        }

        private static int MakeNameKey(CreatureSpecies species, bool armored, bool isLocked)
        {
            return ((int)species << 2) | (armored ? 2 : 0) | (isLocked ? 1 : 0);
        }

        private static string GetEnemyLabel(CreatureSpecies species, bool armored, bool isLocked)
        {
            int key = MakeNameKey(species, armored, isLocked);
            if (CachedEnemyLabels.TryGetValue(key, out string cached))
            {
                return cached;
            }
            string label = FormatSpeciesName(species);
            if (armored && isLocked)
            {
                label += " [ARMOR] [LOCK]";
            }
            else if (armored)
            {
                label += " [ARMOR]";
            }
            else if (isLocked)
            {
                label += " [LOCK]";
            }
            CachedEnemyLabels[key] = label;
            return label;
        }

        private static string FormatSpeciesName(CreatureSpecies species)
        {
            switch (species)
            {
                case CreatureSpecies.SporeSlime: return "Spore Slime";
                case CreatureSpecies.ShadowWolf: return "Shadow Wolf";
                case CreatureSpecies.StoneGolem: return "Stone Golem";
                case CreatureSpecies.MireBeetle: return "Mire Beetle";
                default: return species.ToString();
            }
        }

        private static void DisableRaycastsRecursive(GameObject root)
        {
            UiFactory.SetRaycastTarget(root, false, true);
        }
    }
}
