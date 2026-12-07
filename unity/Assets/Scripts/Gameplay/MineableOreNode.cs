using System.Collections;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlchemyForest.Gameplay
{
    public sealed class MineableOreNode : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private const float BarBgWidth = 1.06f;
        private const float BarBgHeight = 0.16f;
        private const float BarFillMaxWidth = 0.98f;
        private const float BarFillHeight = 0.10f;
        private const float BarHeightOffset = 1.38f;

        private static Material _sharedBgMat;
        private static Material _sharedFillMat;
        private static int _sharedMatRefCount;

        public string OreResourceId = "IronOre";
        public string DisplayLabel = "Iron Vein";
        public int RequiredPickaxeTier = 1;
        public float MaxDurability = 3.0f;
        public float RespawnSeconds = 22.0f;

        private float _durability;
        private bool _depleted;
        private float _respawnTimer;
        private Renderer[] _renderers;
        private Collider _col;
        private Vector3 _basePos;

        private GameObject _barRoot;
        private Transform _fillTransform;
        private MeshRenderer _fillRenderer;
        private MaterialPropertyBlock _fillMpb;
        private bool _hasMatRef;
        private string _cachedPrompt;
        private string _cachedLabel;
        private int _cachedRequiredTier = -1;

        public float DurabilityRatio => MaxDurability > 0.001f ? Mathf.Clamp01(_durability / MaxDurability) : 0.0f;
        public bool IsDepleted => _depleted;
        public string InteractionPrompt
        {
            get
            {
                if (_cachedPrompt == null
                    || _cachedRequiredTier != RequiredPickaxeTier
                    || !string.Equals(_cachedLabel, DisplayLabel, System.StringComparison.Ordinal))
                {
                    _cachedLabel = DisplayLabel;
                    _cachedRequiredTier = RequiredPickaxeTier;
                    _cachedPrompt = "[E] Mine " + DisplayLabel + " (T" + RequiredPickaxeTier + ")";
                }
                return _cachedPrompt;
            }
        }
        public Transform FocusAnchor => null;

        private void Awake()
        {
            _durability = MaxDurability;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _col = GetComponent<Collider>();
            _basePos = transform.localPosition;
        }

        private void Update()
        {
            if (_depleted)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0.0f)
                {
                    _depleted = false;
                    _durability = MaxDurability;
                    SetVisible(true);
                    UpdateProgressBarVisual();
                }
            }
        }

        private void LateUpdate()
        {
            if (_depleted || _durability >= MaxDurability - 0.0001f || _barRoot == null || !_barRoot.activeSelf)
            {
                return;
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                _barRoot.transform.rotation = cam.transform.rotation;
            }
        }

        private void OnDestroy()
        {
            if (_barRoot != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_barRoot);
                }
                else
                {
                    DestroyImmediate(_barRoot);
                }
                _barRoot = null;
            }
            if (_hasMatRef)
            {
                _hasMatRef = false;
                _sharedMatRefCount = Mathf.Max(0, _sharedMatRefCount - 1);
                if (_sharedMatRefCount == 0)
                {
                    DestroySharedMaterial(ref _sharedBgMat);
                    DestroySharedMaterial(ref _sharedFillMat);
                }
            }
        }

        public void Interact(PlayerAlchemistController player)
        {
            if (_depleted || player == null || player.Hub == null)
            {
                return;
            }

            int pickTier = Mathf.Max(1, player.Hub.Inventory.PickaxeTier);
            if (player.Hub.Inventory.HasUpgrade("PickaxeT3"))
            {
                pickTier = Mathf.Max(pickTier, 3);
            }
            else if (player.Hub.Inventory.HasUpgrade("ArcanePickaxe"))
            {
                pickTier = Mathf.Max(pickTier, 2);
            }
            float powerMult = player.Status != null ? player.Status.MiningPowerMultiplier : 1.0f;

            if (pickTier < RequiredPickaxeTier && powerMult < 1.8f)
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.05f);
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.9f, "Need Pickaxe T" + RequiredPickaxeTier, AlchemyPalette.CoralAlert);
                player.Hub.PostToast("Need Tier " + RequiredPickaxeTier + " Pickaxe or Titan Strength!");
                return;
            }

            player.TriggerGatherAnimation();
            float damage = (1.0f + (pickTier - 1) * 0.85f) * powerMult;
            DamageOre(damage, player.Hub);
        }

        public void ApplyExplosivePotion()
        {
            if (_depleted) return;
            GameStateHub hub = FindFirstObjectByType<GameStateHub>();
            DamageOre(MaxDurability, hub);
        }

        private void DamageOre(float damage, GameStateHub hub)
        {
            _durability = Mathf.Max(0.0f, _durability - damage);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.MineClink, 0.10f);
            GameFeelManager.Instance?.EmitBurst(transform.position, AlchemyPalette.GoldAccent, 10, 3.0f);
            if (Camera.main != null)
            {
                ThirdPersonOrbitCamera cam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                cam?.AddShake(0.08f, 0.12f);
            }
            if (Application.isPlaying && isActiveAndEnabled)
            {
                StartCoroutine(ShakeRoutine());
            }

            if (_durability <= 0.0f)
            {
                if (Application.isPlaying)
                {
                    LootPickupOrb.SpawnLootBurst(transform.position, OreResourceId, 1, 3 + RequiredPickaxeTier * 2);
                }
                else if (hub != null)
                {
                    SubstanceProfile ore = hub.CreateSubstanceById(OreResourceId);
                    if (ore != null)
                    {
                        hub.Inventory.AddReagent(ore);
                        hub.PostToast("Mined " + ore.DisplayName + "!");
                        GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.1f, "+ " + ore.DisplayName, AlchemyPalette.GoldAccent);
                        hub.NotifyItemGathered(ore.Id);
                        hub.NotifyInventoryChanged();
                    }
                }
                _depleted = true;
                _respawnTimer = RespawnSeconds;
                SetVisible(false);
                UpdateProgressBarVisual();
            }
            else
            {
                UpdateProgressBarVisual();
                hub?.PostToast("Mining " + DisplayLabel + "...");
            }
        }

        private void EnsureProgressBar()
        {
            if (_barRoot != null)
            {
                return;
            }
            EnsureSharedMaterials();
            if (!_hasMatRef)
            {
                _hasMatRef = true;
                _sharedMatRefCount++;
            }

            _barRoot = new GameObject("OreProgressBarRoot");
            _barRoot.transform.SetParent(transform, false);
            float invScale = 1.0f / Mathf.Max(0.25f, transform.localScale.x);
            _barRoot.transform.localPosition = new Vector3(0.0f, BarHeightOffset * invScale, 0.0f);
            _barRoot.transform.localScale = Vector3.one * invScale;

            GameObject bgQuad = CreateBarQuad("BgQuad", _barRoot.transform, _sharedBgMat, out _);
            bgQuad.transform.localPosition = Vector3.zero;
            bgQuad.transform.localScale = new Vector3(BarBgWidth, BarBgHeight, 1.0f);

            GameObject fillQuad = CreateBarQuad("FillQuad", _barRoot.transform, _sharedFillMat, out _fillRenderer);
            _fillTransform = fillQuad.transform;
            _fillTransform.localPosition = new Vector3(0.0f, 0.0f, -0.005f);
            _fillTransform.localScale = new Vector3(BarFillMaxWidth, BarFillHeight, 1.0f);

            _fillMpb = new MaterialPropertyBlock();
            _barRoot.SetActive(false);
        }

        private void UpdateProgressBarVisual()
        {
            bool shouldShow = !_depleted && _durability < MaxDurability - 0.0001f && _durability > 0.0f;
            if (!shouldShow)
            {
                if (_barRoot != null && _barRoot.activeSelf)
                {
                    _barRoot.SetActive(false);
                }
                return;
            }

            EnsureProgressBar();
            if (!_barRoot.activeSelf)
            {
                _barRoot.SetActive(true);
            }

            float ratio = DurabilityRatio;
            float fillWidth = BarFillMaxWidth * ratio;
            if (_fillTransform != null)
            {
                _fillTransform.localScale = new Vector3(Mathf.Max(0.0001f, fillWidth), BarFillHeight, 1.0f);
                _fillTransform.localPosition = new Vector3(-BarFillMaxWidth * 0.5f + fillWidth * 0.5f, 0.0f, -0.005f);
            }
            if (_fillRenderer != null && _fillMpb != null)
            {
                Color fillCol = Color.Lerp(AlchemyPalette.GoldAccent, AlchemyPalette.EmeraldAction, ratio);
                _fillMpb.SetColor(BaseColorId, fillCol);
                _fillMpb.SetColor(ColorId, fillCol);
                _fillRenderer.SetPropertyBlock(_fillMpb);
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                _barRoot.transform.rotation = cam.transform.rotation;
            }
        }

        private static GameObject CreateBarQuad(string quadName, Transform parent, Material sharedMat, out MeshRenderer meshRenderer)
        {
            GameObject quad = ProceduralRuntimePrimitives.CreateMeshObject(quadName, ProceduralPrimitiveKind.Quad, sharedMat, false, false);
            quad.transform.SetParent(parent, false);
            meshRenderer = quad.GetComponent<MeshRenderer>();
            return quad;
        }

        private static void EnsureSharedMaterials()
        {
            if (_sharedBgMat != null && _sharedFillMat != null)
            {
                return;
            }
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader == null)
            {
                return;
            }
            if (_sharedBgMat == null)
            {
                _sharedBgMat = CreateUnlitBarMaterial("M_OreBarBg", unlitShader, new Color(0.09f, 0.08f, 0.07f, 0.92f));
            }
            if (_sharedFillMat == null)
            {
                _sharedFillMat = CreateUnlitBarMaterial("M_OreBarFill", unlitShader, AlchemyPalette.EmeraldAction);
            }
        }

        private static Material CreateUnlitBarMaterial(string matName, Shader shader, Color color)
        {
            Material mat = new Material(shader);
            mat.name = matName;
            mat.hideFlags = HideFlags.HideAndDontSave;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
            return mat;
        }

        private static void DestroySharedMaterial(ref Material mat)
        {
            if (mat == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(mat);
            }
            else
            {
                DestroyImmediate(mat);
            }
            mat = null;
        }

        private IEnumerator ShakeRoutine()
        {
            for (int i = 0; i < 4; i++)
            {
                transform.localPosition = _basePos + new Vector3(Random.Range(-0.05f, 0.05f), 0.0f, Random.Range(-0.05f, 0.05f));
                yield return new WaitForSeconds(0.03f);
            }
            transform.localPosition = _basePos;
        }

        public void ForceRespawn()
        {
            _depleted = false;
            _durability = MaxDurability;
            _respawnTimer = 0.0f;
            SetVisible(true);
            UpdateProgressBarVisual();
        }

        private void SetVisible(bool state)
        {
            if (_renderers != null)
            {
                foreach (Renderer r in _renderers)
                {
                    if (r != null) r.enabled = state;
                }
            }
            if (_col != null) _col.enabled = state;
        }
    }
}
