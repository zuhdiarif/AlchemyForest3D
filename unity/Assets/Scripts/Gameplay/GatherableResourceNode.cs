using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class GatherableResourceNode : MonoBehaviour, IInteractable
    {
        public string ResourceId = "Emberleaf";
        public string DisplayLabel = "Emberleaf";
        public bool IsLiquidSource;
        public bool IsMutated;
        public float RespawnSeconds = 18.0f;

        private bool _available = true;
        private float _respawnTimer;
        private Renderer[] _renderers;
        private Collider _col;
        private MaterialPropertyBlock _mpb;
        private string _cachedPrompt;
        private string _cachedLabel;
        private bool _cachedIsLiquid;
        private bool _cachedIsMutated;

        public string InteractionPrompt
        {
            get
            {
                if (_cachedPrompt == null
                    || _cachedIsLiquid != IsLiquidSource
                    || _cachedIsMutated != IsMutated
                    || !string.Equals(_cachedLabel, DisplayLabel, System.StringComparison.Ordinal))
                {
                    _cachedLabel = DisplayLabel;
                    _cachedIsLiquid = IsLiquidSource;
                    _cachedIsMutated = IsMutated;
                    _cachedPrompt = IsLiquidSource
                        ? "[E] Draw " + DisplayLabel
                        : (IsMutated ? "[E] Harvest Mutated " + DisplayLabel : "[E] Gather " + DisplayLabel);
                }
                return _cachedPrompt;
            }
        }

        public Transform FocusAnchor => null;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _col = GetComponent<Collider>();
            _mpb = new MaterialPropertyBlock();
            if (IsMutated)
            {
                ApplyMutagenVisual(true);
            }
        }

        private void Update()
        {
            if (!_available && !IsLiquidSource)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0.0f)
                {
                    SetNodeAvailable(true);
                }
            }
        }

        public void Interact(PlayerAlchemistController player)
        {
            if (!_available || player == null || player.Hub == null)
            {
                return;
            }
            SubstanceProfile sub = player.Hub.CreateSubstanceById(ResourceId);
            if (sub == null)
            {
                return;
            }

            if (IsMutated)
            {
                sub.DisplayName = "Mutated " + sub.DisplayName;
                sub.ActiveSpectrum.Add(EssenceType.Flux, 16.0f);
                sub.ActiveSpectrum.Add(EssenceType.Aether, 12.0f);
                sub.Tags.Add("Mutated");
                sub.PhaseAngle = SubstanceProfile.NormalizeAngle(sub.PhaseAngle + 45.0f);
            }

            player.Hub.Inventory.AddReagent(sub);
            player.TriggerGatherAnimation();
            AlchemyAudioManager.Instance?.PlaySfx(IsLiquidSource ? AlchemySfxType.WaterSplash : AlchemySfxType.GatherChime, 0.09f);
            Color fxCol = IsMutated ? AlchemyPalette.ForEssence(EssenceType.Flux) : AlchemyPalette.EmeraldAction;
            GameFeelManager.Instance?.EmitBurst(transform.position, fxCol, 12, 2.5f);
            player.MotionJuice?.TriggerGatherPop();
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.8f, "+ " + sub.DisplayName, AlchemyPalette.GoldAccent);

            player.Hub.PostToast("Gathered " + sub.DisplayName);
            player.Hub.NotifyItemGathered(sub.Id);
            player.Hub.NotifyInventoryChanged();

            if (!IsLiquidSource)
            {
                IsMutated = false;
                ApplyMutagenVisual(false);
                SetNodeAvailable(false);
                _respawnTimer = RespawnSeconds;
            }
        }

        public void ApplyMutagen()
        {
            if (IsLiquidSource || !_available || IsMutated)
            {
                return;
            }
            IsMutated = true;
            ApplyMutagenVisual(true);
            GameFeelManager.Instance?.PopScale(transform, 1.25f, 0.22f);
            GameFeelManager.Instance?.EmitBurst(transform.position, AlchemyPalette.ForEssence(EssenceType.Flux), 16, 3.0f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.9f, "MUTATED!", AlchemyPalette.ForEssence(EssenceType.Flux));
            GameStateHub hub = FindFirstObjectByType<GameStateHub>();
            hub?.PostToast(DisplayLabel + " mutated with Flux energy!");
        }

        private void ApplyMutagenVisual(bool active)
        {
            if (_renderers == null || _mpb == null) return;
            foreach (Renderer r in _renderers)
            {
                _mpb.SetFloat("_MutationAmount", active ? 0.95f : 0.18f);
                r.SetPropertyBlock(_mpb);
            }
        }

        public void ForceRespawn(bool nocturnalMutate = false)
        {
            if (IsLiquidSource) return;
            _respawnTimer = 0.0f;
            SetNodeAvailable(true);
            if (nocturnalMutate && !IsMutated)
            {
                IsMutated = true;
                ApplyMutagenVisual(true);
            }
        }

        private void SetNodeAvailable(bool state)
        {
            _available = state;
            if (_renderers != null)
            {
                foreach (Renderer r in _renderers) r.enabled = state;
            }
            if (_col != null) _col.enabled = state;
        }
    }
}
