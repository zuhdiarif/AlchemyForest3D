using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class ActiveBuffState
    {
        public string EffectId;
        public string DisplayName;
        public float Potency;
        public float RemainingSeconds;
    }

    public sealed class PlayerStatusController : MonoBehaviour
    {
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int IsKnockedOutHash = Animator.StringToHash("IsKnockedOut");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public float MaxHealth = 100.0f;
        public float Health = 100.0f;
        public Transform NormalVisualRoot;
        public GameObject FrogVisualChild;
        public Animator CharacterAnimator;
        public ThirdPersonOrbitCamera OrbitCamera;
        public CharacterMotionJuice MotionJuice;

        public float MoveSpeedMultiplier { get; private set; } = 1.0f;
        public float JumpMultiplier { get; private set; } = 1.0f;
        public float MiningPowerMultiplier { get; private set; } = 1.0f;
        public float AttackDamageMultiplier { get; private set; } = 1.0f;
        public float ArmorPenetration { get; private set; } = 0.0f;
        public float ArmorMultiplier { get; private set; } = 1.0f;
        public float GravityMultiplier { get; private set; } = 1.0f;
        public bool IsPolymorphedFrog { get; private set; }
        public bool IsInvulnerable => _iframeTimer > 0.0f;
        public bool IsKnockedOut { get; private set; }
        public bool HasBladeCoating => _bladeCoatTimer > 0.0f;
        public EssenceType CoatedBladeElement { get; private set; }
        public float BladeCoatRemaining => _bladeCoatTimer;
        public float BladeCoatPotency { get; private set; }

        public readonly List<ActiveBuffState> ActiveBuffs = new List<ActiveBuffState>();
        public event Action OnStatusChanged;
        public event Action OnPlayerKnockedOut;

        private float _regenAccumulator;
        private float _iframeTimer;
        private float _bladeCoatTimer;
        private float _hitFlashTimer;
        private bool _hitFlashActive;
        private Animator _frogAnimator;
        private Vector3 _lastPlanarPos;
        private Renderer[] _normalRenderers;
        private Renderer[] _frogRenderers;
        private MaterialPropertyBlock _hitFlashMpb;
        private GameStateHub _hub;
        private RuntimeAnimatorController _cachedAnimController;
        private bool _hasHurtParam;
        private bool _hasKnockedOutParam;

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            _lastPlanarPos = transform.position;
            _hitFlashMpb = new MaterialPropertyBlock();
            ResolveDependencies();
            if (FrogVisualChild != null)
            {
                _frogAnimator = FrogVisualChild.GetComponent<Animator>();
                FrogVisualChild.SetActive(false);
            }
            RecalculateStats();
        }

        private void Start()
        {
            if (_hub == null)
            {
                _hub = FindFirstObjectByType<GameStateHub>();
            }
        }

        private void ResolveDependencies()
        {
            if (MotionJuice == null)
            {
                MotionJuice = GetComponent<CharacterMotionJuice>();
            }
            if (CharacterAnimator == null)
            {
                PlayerAlchemistController player = GetComponent<PlayerAlchemistController>();
                if (player != null && player.CharacterAnimator != null)
                {
                    CharacterAnimator = player.CharacterAnimator;
                }
                else if (NormalVisualRoot != null)
                {
                    CharacterAnimator = NormalVisualRoot.GetComponent<Animator>();
                }
            }
            if (OrbitCamera == null && Camera.main != null)
            {
                OrbitCamera = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            }
            if (_normalRenderers == null && NormalVisualRoot != null)
            {
                _normalRenderers = NormalVisualRoot.GetComponentsInChildren<Renderer>(true);
            }
            if (_frogRenderers == null && FrogVisualChild != null)
            {
                _frogRenderers = FrogVisualChild.GetComponentsInChildren<Renderer>(true);
            }
        }

        private void Update()
        {
            if (_hub != null && !_hub.IsPlaying)
            {
                _lastPlanarPos = transform.position;
                return;
            }
            UpdateHitFlash(Time.deltaTime);

            if (IsKnockedOut)
            {
                _lastPlanarPos = transform.position;
                UpdateFrogAnimator(0.0f);
                return;
            }

            Vector3 currentPos = transform.position;
            Vector3 delta = currentPos - _lastPlanarPos;
            delta.y = 0.0f;
            _lastPlanarPos = currentPos;
            float horizSpeed = Time.deltaTime > 0.0001f ? delta.magnitude / Time.deltaTime : 0.0f;
            UpdateFrogAnimator(horizSpeed);

            bool dirty = false;
            if (_iframeTimer > 0.0f)
            {
                _iframeTimer -= Time.deltaTime;
            }
            if (_bladeCoatTimer > 0.0f)
            {
                _bladeCoatTimer -= Time.deltaTime;
                if (_bladeCoatTimer <= 0.0f)
                {
                    _bladeCoatTimer = 0.0f;
                    BladeCoatPotency = 0.0f;
                    dirty = true;
                }
            }
            for (int i = ActiveBuffs.Count - 1; i >= 0; i--)
            {
                ActiveBuffState buff = ActiveBuffs[i];
                buff.RemainingSeconds -= Time.deltaTime;
                if (string.Equals(buff.EffectId, "Regeneration", StringComparison.OrdinalIgnoreCase))
                {
                    _regenAccumulator += Time.deltaTime * Math.Max(2.0f, buff.Potency * 0.5f);
                    if (_regenAccumulator >= 1.0f)
                    {
                        float heal = Mathf.Floor(_regenAccumulator);
                        _regenAccumulator -= heal;
                        Health = Mathf.Min(MaxHealth, Health + heal);
                        dirty = true;
                    }
                }
                if (buff.RemainingSeconds <= 0.0f)
                {
                    ActiveBuffs.RemoveAt(i);
                    dirty = true;
                }
            }
            if (dirty)
            {
                RecalculateStats();
                OnStatusChanged?.Invoke();
            }
        }

        public void GrantInvulnerability(float duration)
        {
            _iframeTimer = Mathf.Max(_iframeTimer, duration);
        }

        public void Heal(float amount)
        {
            if (IsKnockedOut || amount <= 0.0f)
            {
                return;
            }
            float prev = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            if (Health > prev)
            {
                OnStatusChanged?.Invoke();
            }
        }

        public void SetHealth(float value)
        {
            float maxHp = MaxHealth > 0.0f ? MaxHealth : 100.0f;
            Health = Mathf.Clamp(value, 1.0f, maxHp);
            IsKnockedOut = false;
            SetAnimatorBool(IsKnockedOutHash, false);
            OnStatusChanged?.Invoke();
        }

        public void RecoverFromKnockoutAtBed()
        {
            IsKnockedOut = false;
            Health = MaxHealth;
            _iframeTimer = 1.2f;
            _hitFlashTimer = 0.0f;
            ClearHitFlash();
            _regenAccumulator = 0.0f;
            _bladeCoatTimer = 0.0f;
            BladeCoatPotency = 0.0f;
            ActiveBuffs.Clear();
            SetAnimatorBool(IsKnockedOutHash, false);
            RecalculateStats();
            if (FrogVisualChild != null)
            {
                FrogVisualChild.SetActive(false);
            }
            if (NormalVisualRoot != null)
            {
                NormalVisualRoot.gameObject.SetActive(true);
            }
            _lastPlanarPos = transform.position;
            UpdateFrogAnimator(0.0f);
            OnStatusChanged?.Invoke();
        }

        public void ApplyToolCoat(BrewedPotionResult potion)
        {
            if (potion == null)
            {
                return;
            }
            List<EssenceChannelValue> channels = potion.FinalSpectrum != null
                ? potion.FinalSpectrum.GetSortedChannels()
                : new List<EssenceChannelValue>();
            float baseAmount = channels.Count > 0 ? channels[0].Amount : 22.0f;
            float coh01 = Mathf.Clamp01(potion.Coherence / 100.0f);
            float cohMult = 0.75f + coh01 * 0.55f;
            float phasePotencyMult = potion.DominantPhaseRelation == PhaseRelation.InPhase
                ? 1.30f
                : (potion.DominantPhaseRelation == PhaseRelation.AntiPhase ? 1.10f : 1.0f);
            float phaseDurMult = potion.DominantPhaseRelation == PhaseRelation.InPhase ? 1.20f : 1.0f;
            float cohDurMult = 0.80f + coh01 * 0.45f;

            CoatedBladeElement = channels.Count > 0 ? channels[0].Essence : EssenceType.Ignis;
            BladeCoatPotency = Mathf.Clamp(baseAmount * cohMult * phasePotencyMult, 12.0f, 65.0f);
            _bladeCoatTimer = Mathf.Clamp(18.0f * cohDurMult * phaseDurMult, 14.0f, 30.0f);
            OnStatusChanged?.Invoke();
        }

        public void TakeDamage(float rawDamage)
        {
            if (IsKnockedOut)
            {
                return;
            }
            if (IsInvulnerable)
            {
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.55f, "DODGE!", AlchemyPalette.ArcaneTeal);
                return;
            }
            ApplyDamageCore(rawDamage, true);
        }

        private void ApplyInternalPotionDamage(float rawDamage)
        {
            if (IsKnockedOut)
            {
                return;
            }
            ApplyDamageCore(rawDamage, false);
        }

        private void ApplyDamageCore(float rawDamage, bool mitigateWithArmor)
        {
            float mitigated = mitigateWithArmor ? rawDamage / Mathf.Max(1.0f, ArmorMultiplier) : rawDamage;
            Health = Mathf.Max(0.0f, Health - mitigated);

            if (mitigated > 0.0f)
            {
                if (mitigateWithArmor)
                {
                    GrantInvulnerability(0.35f);
                }
                _hitFlashTimer = 0.35f;
                ResolveDependencies();
                OrbitCamera?.AddShake(0.11f, 0.14f);
                if (Health > 0.0f)
                {
                    TriggerHurtAnim();
                }
                int dmgVal = Mathf.Max(1, Mathf.RoundToInt(mitigated));
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.35f, "-" + dmgVal + " HP", AlchemyPalette.CoralAlert);
                if (Application.isPlaying)
                {
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.75f, AlchemyPalette.CoralAlert, 8, 2.4f);
                }
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PlayerHurt, 0.08f);
            }

            if (Health <= 0.0f)
            {
                if (OnPlayerKnockedOut != null)
                {
                    IsKnockedOut = true;
                    SetAnimatorBool(IsKnockedOutHash, true);
                    OnPlayerKnockedOut.Invoke();
                }
                else
                {
                    RecoverFromKnockoutAtBed();
                }
            }
            OnStatusChanged?.Invoke();
        }

        private void UpdateHitFlash(float dt)
        {
            if (_hitFlashTimer > 0.0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0.0f)
                {
                    _hitFlashTimer = 0.0f;
                    ClearHitFlash();
                    return;
                }
                float pulse = Mathf.Abs(Mathf.Sin((0.35f - _hitFlashTimer) * 28.0f));
                Color flashCol = new Color(0.95f, 0.24f, 0.18f, 1.0f) * (0.35f + pulse * 0.95f);
                ApplyHitFlash(flashCol);
            }
            else if (_hitFlashActive)
            {
                ClearHitFlash();
            }
        }

        private void ApplyHitFlash(Color emission)
        {
            ResolveDependencies();
            if (_hitFlashMpb == null)
            {
                _hitFlashMpb = new MaterialPropertyBlock();
            }
            _hitFlashActive = true;
            _hitFlashMpb.SetColor(EmissionColorId, emission);
            SetRendererFlashBlock(_normalRenderers, _hitFlashMpb);
            SetRendererFlashBlock(_frogRenderers, _hitFlashMpb);
        }

        private void ClearHitFlash()
        {
            if (!_hitFlashActive)
            {
                return;
            }
            _hitFlashActive = false;
            SetRendererFlashBlock(_normalRenderers, null);
            SetRendererFlashBlock(_frogRenderers, null);
        }

        private static void SetRendererFlashBlock(Renderer[] renderers, MaterialPropertyBlock block)
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(block);
                }
            }
        }

        private void RefreshAnimatorParamCache()
        {
            if (CharacterAnimator == null)
            {
                return;
            }
            RuntimeAnimatorController ctrl = CharacterAnimator.runtimeAnimatorController;
            if (ctrl == _cachedAnimController)
            {
                return;
            }
            _cachedAnimController = ctrl;
            _hasHurtParam = false;
            _hasKnockedOutParam = false;
            if (ctrl == null)
            {
                return;
            }
            AnimatorControllerParameter[] parameters = CharacterAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int h = parameters[i].nameHash;
                if (h == HurtHash && parameters[i].type == AnimatorControllerParameterType.Trigger)
                {
                    _hasHurtParam = true;
                }
                else if (h == IsKnockedOutHash && parameters[i].type == AnimatorControllerParameterType.Bool)
                {
                    _hasKnockedOutParam = true;
                }
            }
        }

        private void TriggerHurtAnim()
        {
            ResolveDependencies();
            if (CharacterAnimator == null || !CharacterAnimator.isActiveAndEnabled)
            {
                return;
            }
            RefreshAnimatorParamCache();
            if (_hasHurtParam)
            {
                CharacterAnimator.SetTrigger(HurtHash);
            }
        }

        private void SetAnimatorBool(int hash, bool val)
        {
            ResolveDependencies();
            if (CharacterAnimator == null || !CharacterAnimator.isActiveAndEnabled)
            {
                return;
            }
            RefreshAnimatorParamCache();
            if (hash == IsKnockedOutHash && _hasKnockedOutParam)
            {
                CharacterAnimator.SetBool(hash, val);
            }
        }

        public void ApplyPotionToPlayer(BrewedPotionResult potion)
        {
            if (potion == null || IsKnockedOut || potion.Effects == null)
            {
                return;
            }

            bool wasFrog = IsPolymorphedFrog;
            foreach (PotionEffectEntry eff in potion.Effects)
            {
                if (IsKnockedOut)
                {
                    break;
                }
                if (eff == null)
                {
                    continue;
                }
                if (string.Equals(eff.EffectId, "ChaosBackfire", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyInternalPotionDamage(Mathf.Clamp(eff.Potency * 1.4f, 6.0f, 22.0f));
                    if (IsKnockedOut) break;
                    continue;
                }
                if (string.Equals(eff.EffectId, "LifeDrain", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyInternalPotionDamage(10.0f);
                    if (IsKnockedOut) break;
                    continue;
                }

                if (!TryMapPlayerBuff(eff, out string buffLabel, out float buffDuration))
                {
                    continue;
                }

                ActiveBuffState existing = ActiveBuffs.Find(b => string.Equals(b.EffectId, eff.EffectId, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.DisplayName = buffLabel;
                    existing.RemainingSeconds = Mathf.Max(existing.RemainingSeconds, buffDuration);
                    existing.Potency = Mathf.Max(existing.Potency, eff.Potency);
                }
                else
                {
                    ActiveBuffs.Add(new ActiveBuffState
                    {
                        EffectId = eff.EffectId,
                        DisplayName = buffLabel,
                        Potency = eff.Potency,
                        RemainingSeconds = buffDuration
                    });
                }
            }

            RecalculateStats();
            if (!wasFrog && IsPolymorphedFrog)
            {
                _lastPlanarPos = transform.position;
                UpdateFrogAnimator(0.0f);
            }
            OnStatusChanged?.Invoke();
        }

        private static bool TryMapPlayerBuff(PotionEffectEntry eff, out string displayName, out float duration)
        {
            displayName = eff.DisplayName;
            duration = eff.DurationSeconds;
            if (string.Equals(eff.EffectId, "Regeneration", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "Swiftness", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "TitanStrength", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "StoneSkin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "MoltenArmor", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "FeralSurge", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "AntiGravity", StringComparison.OrdinalIgnoreCase)
                || string.Equals(eff.EffectId, "PolymorphFrog", StringComparison.OrdinalIgnoreCase))
            {
                return duration > 0.0f;
            }
            if (string.Equals(eff.EffectId, "ThermalShatter", StringComparison.OrdinalIgnoreCase))
            {
                displayName = "Thermal Surge";
                duration = Mathf.Max(16.0f, duration > 0.0f ? duration : 16.0f);
                return true;
            }
            if (string.Equals(eff.EffectId, "PyroBlast", StringComparison.OrdinalIgnoreCase))
            {
                displayName = "Ember Surge";
                duration = Mathf.Max(16.0f, duration > 0.0f ? duration : 16.0f);
                return true;
            }
            if (string.Equals(eff.EffectId, "CryoFreeze", StringComparison.OrdinalIgnoreCase))
            {
                displayName = "Frost Ward";
                duration = Mathf.Max(14.0f, duration > 0.0f ? duration : 14.0f);
                return true;
            }
            return false;
        }

        private void UpdateFrogAnimator(float horizSpeed)
        {
            if (!IsPolymorphedFrog || FrogVisualChild == null || !FrogVisualChild.activeInHierarchy)
            {
                return;
            }
            if (_frogAnimator == null)
            {
                _frogAnimator = FrogVisualChild.GetComponent<Animator>();
            }
            if (_frogAnimator != null && _frogAnimator.isActiveAndEnabled)
            {
                _frogAnimator.SetBool(IsMovingHash, horizSpeed > 0.25f);
            }
        }

        private void RecalculateStats()
        {
            float moveMult = 1.0f;
            float jumpMult = 1.0f;
            float mineMult = 1.0f;
            float atkMult = 1.0f;
            float armorPen = 0.0f;
            float armorMult = 1.0f;
            float gravMult = 1.0f;
            bool isFrog = false;

            foreach (ActiveBuffState buff in ActiveBuffs)
            {
                if (string.Equals(buff.EffectId, "Swiftness", StringComparison.OrdinalIgnoreCase))
                {
                    moveMult = Mathf.Max(moveMult, 1.55f);
                    jumpMult = Mathf.Max(jumpMult, 1.25f);
                }
                else if (string.Equals(buff.EffectId, "TitanStrength", StringComparison.OrdinalIgnoreCase))
                {
                    mineMult = Mathf.Max(mineMult, 2.65f);
                    atkMult = Mathf.Max(atkMult, 3.25f);
                    armorPen = Mathf.Max(armorPen, 0.45f);
                    armorMult = Mathf.Max(armorMult, 1.45f);
                }
                else if (string.Equals(buff.EffectId, "StoneSkin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(buff.EffectId, "MoltenArmor", StringComparison.OrdinalIgnoreCase))
                {
                    armorMult = Mathf.Max(armorMult, 2.35f);
                }
                else if (string.Equals(buff.EffectId, "FeralSurge", StringComparison.OrdinalIgnoreCase))
                {
                    moveMult = Mathf.Max(moveMult, 1.35f);
                    mineMult = Mathf.Max(mineMult, 1.85f);
                    jumpMult = Mathf.Max(jumpMult, 1.25f);
                    atkMult = Mathf.Max(atkMult, 2.25f);
                    armorPen = Mathf.Max(armorPen, 0.25f);
                }
                else if (string.Equals(buff.EffectId, "AntiGravity", StringComparison.OrdinalIgnoreCase))
                {
                    gravMult = Mathf.Min(gravMult, 0.35f);
                    jumpMult = Mathf.Max(jumpMult, 1.45f);
                }
                else if (string.Equals(buff.EffectId, "PolymorphFrog", StringComparison.OrdinalIgnoreCase))
                {
                    isFrog = true;
                    jumpMult = Mathf.Max(jumpMult, 1.75f);
                }
                else if (string.Equals(buff.EffectId, "ThermalShatter", StringComparison.OrdinalIgnoreCase))
                {
                    atkMult = Mathf.Max(atkMult, 2.20f);
                    armorPen = Mathf.Max(armorPen, 0.35f);
                }
                else if (string.Equals(buff.EffectId, "PyroBlast", StringComparison.OrdinalIgnoreCase))
                {
                    atkMult = Mathf.Max(atkMult, 1.85f);
                    armorPen = Mathf.Max(armorPen, 0.20f);
                }
                else if (string.Equals(buff.EffectId, "CryoFreeze", StringComparison.OrdinalIgnoreCase))
                {
                    armorMult = Mathf.Max(armorMult, 1.55f);
                }
            }

            MoveSpeedMultiplier = moveMult;
            JumpMultiplier = jumpMult;
            MiningPowerMultiplier = mineMult;
            AttackDamageMultiplier = atkMult;
            ArmorPenetration = armorPen;
            ArmorMultiplier = armorMult;
            GravityMultiplier = gravMult;
            IsPolymorphedFrog = isFrog;

            if (NormalVisualRoot != null && FrogVisualChild != null)
            {
                NormalVisualRoot.gameObject.SetActive(!isFrog);
                FrogVisualChild.SetActive(isFrog);
            }
            if (MotionJuice == null)
            {
                MotionJuice = GetComponent<CharacterMotionJuice>();
            }
            if (MotionJuice != null)
            {
                MotionJuice.SetOverrideVisualRoot(isFrog && FrogVisualChild != null ? FrogVisualChild.transform : null);
            }
        }
    }
}
