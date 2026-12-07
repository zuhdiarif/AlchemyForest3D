using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public enum CreatureSpecies
    {
        SporeSlime = 0,
        ShadowWolf = 1,
        StoneGolem = 2,
        PassiveFrog = 3,
        MireBeetle = 4
    }

    public enum EnemyAiState
    {
        Patrol = 0,
        Chase = 1,
        Attack = 2,
        Frozen = 3,
        Polymorphed = 4,
        Dissolving = 5,
        AttackWindup = 6,
        AttackRecovery = 7
    }

    public sealed class EnemyCreatureAI : MonoBehaviour
    {
        public static readonly List<EnemyCreatureAI> ActiveEnemies = new List<EnemyCreatureAI>();

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");
        private static readonly int FrostAmountId = Shader.PropertyToID("_FrostAmount");
        private static readonly Vector3 HutSanctuaryCenter = new Vector3(0.0f, 0.0f, 2.2f);
        private const float HutSanctuaryRadius = 9.5f;

        private static Material _sharedTelegraphMat;
        private static bool _sharedTelegraphIsAura;

        public CreatureSpecies Species;
        public string DropResourceId = "SporeGel";
        public float MaxHealth = 45.0f;
        public float MoveSpeed = 2.4f;
        public float AggroRadius = 7.5f;
        public float AttackRadius = 1.9f;
        public float AttackDamage = 10.0f;
        public Animator CreatureAnimator;
        public Transform NormalVisualRoot;
        public GameObject FrogVisualChild;

        public float CurrentHealth => _health;
        public float ArmorFactor => _armor;
        public EnemyAiState CurrentState => _state;
        public bool IsBlinded => _state == EnemyAiState.Frozen && _frozenBySmoke;
        public bool IsWindupTelegraphing => _state == EnemyAiState.AttackWindup;
        public float WindupProgress01 => _state == EnemyAiState.AttackWindup && _windupDuration > 0.01f
            ? Mathf.Clamp01(1.0f - (_stateTimer / _windupDuration))
            : 0.0f;
        public float DotRemaining => _dotTimer;

        private float _health;
        private float _armor = 1.0f;
        private EnemyAiState _state = EnemyAiState.Patrol;
        private Vector3 _homePos;
        private Vector3 _patrolTarget;
        private Vector3 _strikeTargetPos;
        private float _stateTimer;
        private float _windupDuration;
        private float _attackCooldown;
        private float _slowTimer;
        private float _slowFactor = 1.0f;
        private bool _slowIsCryo;
        private float _dotTimer;
        private float _dotDps;
        private float _dotTickTimer;
        private float _dotDamageBuffer;
        private float _levitateTimer;
        private float _levitateOffset;
        private float _targetLevitateOffset;
        private bool _frozenBySmoke;
        private bool _visualHiddenForDeath;
        private float _dissolveProgress;
        private float _respawnTimer;
        private float _lungeTimer;
        private float _lungeElapsed;
        private Vector3 _lungeDir;
        private bool _strikeDamagePending;
        private Transform _playerTransform;
        private PlayerStatusController _playerStatus;
        private GameStateHub _hub;
        private Renderer[] _normalRenderers;
        private Collider _col;
        private MaterialPropertyBlock _mpb;
        private GameObject _telegraphRingGo;
        private MeshRenderer _telegraphRenderer;
        private MaterialPropertyBlock _telegraphMpb;
        private readonly RaycastHit[] _groundHitBuffer = new RaycastHit[16];
        private readonly RaycastHit[] _castHitBuffer = new RaycastHit[8];

        private void Awake()
        {
            _homePos = transform.position;
            _patrolTarget = _homePos;
            _health = MaxHealth;
            _armor = GetBaseArmorForSpecies();
            _col = GetComponent<Collider>();
            _mpb = new MaterialPropertyBlock();
            SetAnimatorSpeed(1.0f);

            _normalRenderers = NormalVisualRoot != null
                ? NormalVisualRoot.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);

            if (FrogVisualChild != null)
            {
                FrogVisualChild.SetActive(false);
            }
            BuildTelegraphRing();
        }

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this))
            {
                ActiveEnemies.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveEnemies.Remove(this);
        }

        private static Material GetSharedTelegraphMaterial()
        {
            if (_sharedTelegraphMat != null)
            {
                return _sharedTelegraphMat;
            }
            Shader sh = Shader.Find("AlchemyForest/GroundRingAura");
            _sharedTelegraphIsAura = sh != null;
            if (sh == null)
            {
                sh = Shader.Find("Sprites/Default");
            }
            if (sh == null)
            {
                return null;
            }
            _sharedTelegraphMat = new Material(sh);
            _sharedTelegraphMat.hideFlags = HideFlags.HideAndDontSave;
            return _sharedTelegraphMat;
        }

        private void BuildTelegraphRing()
        {
            if (Species == CreatureSpecies.PassiveFrog || _telegraphRingGo != null)
            {
                return;
            }
            _telegraphRingGo = ProceduralRuntimePrimitives.CreateMeshObject("AttackTelegraphRing", ProceduralPrimitiveKind.Quad);
            _telegraphRingGo.transform.SetParent(transform, false);
            _telegraphRingGo.transform.localPosition = new Vector3(0.0f, 0.05f, 0.0f);
            _telegraphRingGo.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            float diameter = AttackRadius * 2.0f;
            _telegraphRingGo.transform.localScale = new Vector3(diameter, diameter, 1.0f);

            _telegraphMpb = new MaterialPropertyBlock();
            _telegraphRenderer = _telegraphRingGo.GetComponent<MeshRenderer>();
            Material mat = GetSharedTelegraphMaterial();
            if (_telegraphRenderer != null && mat != null)
            {
                _telegraphRenderer.sharedMaterial = mat;
                _telegraphRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _telegraphRenderer.receiveShadows = false;
                UpdateTelegraphVisual(0.0f);
            }
            _telegraphRingGo.SetActive(false);
        }

        private void UpdateTelegraphVisual(float progress)
        {
            if (_telegraphRenderer == null || _telegraphMpb == null)
            {
                return;
            }
            Color c = Color.Lerp(new Color(0.95f, 0.55f, 0.14f, _sharedTelegraphIsAura ? 0.55f : 0.30f), new Color(1.0f, 0.16f, 0.14f, _sharedTelegraphIsAura ? 0.90f : 0.55f), progress);
            _telegraphMpb.SetColor(BaseColorId, c);
            _telegraphMpb.SetColor(ColorId, c);
            _telegraphMpb.SetFloat(ProgressId, progress);
            _telegraphMpb.SetFloat(DashCountId, 0.0f);
            _telegraphRenderer.SetPropertyBlock(_telegraphMpb);
        }

        private void Start()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
            PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
            if (player != null)
            {
                _playerTransform = player.transform;
                _playerStatus = player.Status;
            }
        }

        private void Update()
        {
            if (_hub != null && !_hub.IsPlaying)
            {
                SetMovingAnim(false);
                return;
            }

            if (_state == EnemyAiState.Dissolving)
            {
                SetAnimatorSpeed(0.0f);
                _dissolveProgress += Time.deltaTime * 0.9f;
                if (!_visualHiddenForDeath)
                {
                    SetDissolveShader(_dissolveProgress, 0.0f);
                }
                if (_dissolveProgress >= 1.2f)
                {
                    _respawnTimer += Time.deltaTime;
                    if (!_visualHiddenForDeath)
                    {
                        _visualHiddenForDeath = true;
                        SetVisualEnabled(false);
                    }
                    if (_respawnTimer >= 18.0f)
                    {
                        Respawn();
                    }
                }
                return;
            }

            UpdateLevitation(Time.deltaTime);

            if (_dotTimer > 0.0f)
            {
                float dt = Time.deltaTime;
                float tickDt = Mathf.Min(dt, _dotTimer);
                _dotTimer -= dt;
                _dotDamageBuffer += _dotDps * tickDt;
                _dotTickTimer -= dt;
                if (_dotTickTimer <= 0.0f || _dotTimer <= 0.0f)
                {
                    _dotTickTimer += 0.5f;
                    if (_dotTickTimer <= 0.0f) _dotTickTimer = 0.5f;
                    if (_dotDamageBuffer > 0.0f)
                    {
                        ApplyDotDamage(_dotDamageBuffer);
                        _dotDamageBuffer = 0.0f;
                        if (_state == EnemyAiState.Dissolving)
                        {
                            return;
                        }
                    }
                }
                if (_dotTimer <= 0.0f)
                {
                    _dotTimer = 0.0f;
                    _dotDps = 0.0f;
                    _dotTickTimer = 0.0f;
                    _dotDamageBuffer = 0.0f;
                }
            }

            if (_attackCooldown > 0.0f)
            {
                _attackCooldown -= Time.deltaTime;
            }
            if (_slowTimer > 0.0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0.0f)
                {
                    bool wasCryo = _slowIsCryo;
                    _slowTimer = 0.0f;
                    _slowFactor = 1.0f;
                    _slowIsCryo = false;
                    if (wasCryo && (_state != EnemyAiState.Frozen || _frozenBySmoke) && _state != EnemyAiState.Dissolving)
                    {
                        SetDissolveShader(0.0f, 0.0f);
                    }
                }
            }

            if (_state == EnemyAiState.Frozen || _state == EnemyAiState.Polymorphed)
            {
                if (_state == EnemyAiState.Frozen)
                {
                    SetAnimatorSpeed(0.0f);
                }
                if (_telegraphRingGo != null && _telegraphRingGo.activeSelf) _telegraphRingGo.SetActive(false);
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0.0f)
                {
                    ExitControlState();
                }
                return;
            }

            SetAnimatorSpeed(1.0f);

            if (Species == CreatureSpecies.PassiveFrog)
            {
                UpdatePatrol(1.3f * _slowFactor, 2.5f);
                return;
            }

            if (_state == EnemyAiState.AttackWindup)
            {
                _stateTimer -= Time.deltaTime;
                float prog = WindupProgress01;
                if (prog < 0.55f && _playerTransform != null)
                {
                    _strikeTargetPos = _playerTransform.position;
                    FaceTarget(_strikeTargetPos);
                }
                if (_telegraphRingGo != null)
                {
                    if (!_telegraphRingGo.activeSelf) _telegraphRingGo.SetActive(true);
                    float dia = AttackRadius * 2.0f * Mathf.Lerp(0.45f, 1.08f, prog);
                    _telegraphRingGo.transform.localScale = new Vector3(dia, dia, 1.0f);
                    UpdateTelegraphVisual(prog);
                }
                if (_stateTimer <= 0.0f)
                {
                    ExecuteTelegraphedStrike();
                }
                SetMovingAnim(false);
                return;
            }

            if (_state == EnemyAiState.AttackRecovery)
            {
                float dt = Time.deltaTime;
                _stateTimer -= dt;
                if (_telegraphRingGo != null && _telegraphRingGo.activeSelf) _telegraphRingGo.SetActive(false);
                UpdateAttackLunge(dt);
                SetMovingAnim(false);
                if (_stateTimer <= 0.0f)
                {
                    _state = EnemyAiState.Chase;
                }
                return;
            }

            if (_telegraphRingGo != null && _telegraphRingGo.activeSelf)
            {
                _telegraphRingGo.SetActive(false);
            }

            bool playerInSanctuary = _playerTransform != null
                && Vector3.Distance(new Vector3(_playerTransform.position.x, 0.0f, _playerTransform.position.z), HutSanctuaryCenter) < HutSanctuaryRadius;

            float distToPlayer = _playerTransform != null && !playerInSanctuary
                ? Vector3.Distance(transform.position, _playerTransform.position)
                : 999.0f;

            if (distToPlayer <= AttackRadius)
            {
                FaceTarget(_playerTransform.position);
                if (_attackCooldown <= 0.0f)
                {
                    BeginAttackWindup();
                }
                else
                {
                    _state = EnemyAiState.Attack;
                }
                SetMovingAnim(false);
            }
            else if (distToPlayer <= AggroRadius)
            {
                _state = EnemyAiState.Chase;
                MoveToward(_playerTransform.position, MoveSpeed * 1.2f * _slowFactor);
                SetMovingAnim(true);
            }
            else
            {
                _state = EnemyAiState.Patrol;
                UpdatePatrol(MoveSpeed * 0.7f * _slowFactor, 3.6f);
            }
        }

        private void BeginAttackWindup()
        {
            _state = EnemyAiState.AttackWindup;
            _windupDuration = Species == CreatureSpecies.StoneGolem ? 0.66f : (Species == CreatureSpecies.ShadowWolf ? 0.46f : 0.44f);
            _stateTimer = _windupDuration;
            _strikeTargetPos = _playerTransform != null ? _playerTransform.position : transform.position + transform.forward;
            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.EnemyTelegraph, transform.position, 0.08f);
            GameFeelManager.Instance?.PopScale(transform, 1.12f, 0.16f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.45f, "!", AlchemyPalette.CoralAlert);
        }

        private void ExecuteTelegraphedStrike()
        {
            if (_telegraphRingGo != null) _telegraphRingGo.SetActive(false);
            _state = EnemyAiState.AttackRecovery;
            _stateTimer = 0.48f;
            _attackCooldown = Species == CreatureSpecies.ShadowWolf ? 1.05f : (Species == CreatureSpecies.StoneGolem ? 1.55f : 1.35f);
            TriggerAnim(AttackHash);

            Vector3 lungeDir = _strikeTargetPos - transform.position;
            lungeDir.y = 0.0f;
            _lungeDir = lungeDir.sqrMagnitude > 0.01f ? lungeDir.normalized : transform.forward;
            _lungeTimer = 0.14f;
            _lungeElapsed = 0.0f;
            _strikeDamagePending = true;
        }

        private void UpdateAttackLunge(float dt)
        {
            if (_lungeTimer <= 0.0f)
            {
                if (_strikeDamagePending)
                {
                    _strikeDamagePending = false;
                    ApplyTelegraphedStrikeDamage();
                }
                return;
            }

            float prevU = Mathf.Clamp01(_lungeElapsed / 0.14f);
            _lungeElapsed = Mathf.Min(0.14f, _lungeElapsed + dt);
            float nextU = Mathf.Clamp01(_lungeElapsed / 0.14f);
            _lungeTimer -= dt;

            float prevEase = 1.0f - (1.0f - prevU) * (1.0f - prevU);
            float nextEase = 1.0f - (1.0f - nextU) * (1.0f - nextU);
            float stepDist = 0.45f * (nextEase - prevEase);

            if (stepDist > 0.0001f && !HasBlockingObstacle(_lungeDir, stepDist))
            {
                Vector3 nextPos = transform.position + _lungeDir * stepDist;
                if (Species == CreatureSpecies.PassiveFrog
                    || Vector3.Distance(new Vector3(nextPos.x, 0.0f, nextPos.z), HutSanctuaryCenter) >= HutSanctuaryRadius)
                {
                    transform.position = nextPos;
                }
            }

            if (_strikeDamagePending && nextU >= 0.55f)
            {
                _strikeDamagePending = false;
                ApplyTelegraphedStrikeDamage();
            }
        }

        private bool HasBlockingObstacle(Vector3 dir, float dist)
        {
            Vector3 castOrigin = transform.position + Vector3.up * 0.45f;
            int hitCount = Physics.SphereCastNonAlloc(castOrigin, 0.35f, dir, _castHitBuffer, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider c = _castHitBuffer[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        private void ApplyTelegraphedStrikeDamage()
        {
            if (_playerTransform == null)
            {
                return;
            }
            float d = Vector3.Distance(transform.position, _playerTransform.position);
            if (d <= AttackRadius * 1.18f)
            {
                bool wasInvuln = _playerStatus != null && _playerStatus.IsInvulnerable;
                _playerStatus?.TakeDamage(AttackDamage);
                if (!wasInvuln && Species == CreatureSpecies.MireBeetle)
                {
                    GameFeelManager.Instance?.SpawnFloatingText(_playerTransform.position + Vector3.up * 1.65f, "ACID!", AlchemyPalette.ForEssence(EssenceType.Venom));
                }
            }
        }

        private void UpdatePatrol(float speed, float radius)
        {
            if (Vector3.Distance(transform.position, _patrolTarget) < 0.6f || _stateTimer <= 0.0f)
            {
                Vector2 rnd = UnityEngine.Random.insideUnitCircle * radius;
                Vector3 candidate = _homePos + new Vector3(rnd.x, 0.0f, rnd.y);
                if (Vector3.Distance(new Vector3(candidate.x, 0.0f, candidate.z), HutSanctuaryCenter) < HutSanctuaryRadius)
                {
                    candidate = _homePos;
                }
                _patrolTarget = candidate;
                _stateTimer = UnityEngine.Random.Range(2.5f, 4.5f);
            }
            _stateTimer -= Time.deltaTime;
            MoveToward(_patrolTarget, speed);
            SetMovingAnim(true);
        }

        private void MoveToward(Vector3 target, float speed)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0.0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                return;
            }
            dir.Normalize();
            float step = speed * Time.deltaTime;
            Vector3 castOrigin = transform.position + Vector3.up * 0.55f;
            if (Physics.SphereCast(castOrigin, 0.42f, dir, out RaycastHit hit, step + 0.35f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.transform.IsChildOf(transform) && (_playerTransform == null || !hit.transform.IsChildOf(_playerTransform)))
                {
                    Vector3 slide = Vector3.ProjectOnPlane(dir, hit.normal);
                    slide.y = 0.0f;
                    if (slide.sqrMagnitude < 0.02f)
                    {
                        return;
                    }
                    dir = slide.normalized;
                    if (Physics.SphereCast(castOrigin, 0.42f, dir, out RaycastHit hit2, step + 0.30f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit2.collider != null && !hit2.transform.IsChildOf(transform) && (_playerTransform == null || !hit2.transform.IsChildOf(_playerTransform)))
                        {
                            return;
                        }
                    }
                }
            }
            Vector3 nextPos = transform.position + dir * step;
            if (Species != CreatureSpecies.PassiveFrog
                && Vector3.Distance(new Vector3(nextPos.x, 0.0f, nextPos.z), HutSanctuaryCenter) < HutSanctuaryRadius)
            {
                return;
            }
            transform.position = nextPos;
            FaceTarget(target);
        }

        private void FaceTarget(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0.0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Time.deltaTime * 8.0f);
            }
        }

        public void ApplyTemporarySlow(float duration, float factor)
        {
            _slowTimer = Mathf.Max(_slowTimer, duration);
            _slowFactor = Mathf.Min(_slowFactor, Mathf.Clamp(factor, 0.2f, 1.0f));
        }

        public void ApplyElementalStrike(EssenceType element, float potency)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            switch (element)
            {
                case EssenceType.Ignis:
                    float ignisMult = Species == CreatureSpecies.MireBeetle ? 1.25f : 1.0f;
                    ApplyRawDamage((8.0f + potency * 0.35f) * ignisMult);
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Ignis), 10, 2.8f);
                    break;
                case EssenceType.Cryo:
                    ApplyRawDamage(5.0f + potency * 0.24f);
                    if (_state != EnemyAiState.Dissolving && _health > 0.0f)
                    {
                        ApplyTemporarySlow(2.6f, 0.40f);
                        _slowIsCryo = true;
                        SetDissolveShader(0.0f, (_state == EnemyAiState.Frozen && !_frozenBySmoke) ? 1.0f : 0.75f);
                    }
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Cryo), 10, 2.5f);
                    break;
                case EssenceType.Venom:
                    _armor = Mathf.Max(1.0f, _armor * 0.75f);
                    if (_dotTimer <= 0.0f)
                    {
                        _dotTickTimer = 0.5f;
                    }
                    _dotTimer = Mathf.Max(_dotTimer, 4.0f);
                    _dotDps = Mathf.Max(_dotDps, 5.5f + potency * 0.08f);
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Venom), 8, 2.2f);
                    break;
                case EssenceType.Terra:
                    _armor = Mathf.Max(1.0f, _armor - (0.35f + potency * 0.01f));
                    ApplyRawDamage(8.5f + potency * 0.30f);
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Terra), 11, 2.7f);
                    break;
                case EssenceType.Vitalis:
                    ApplyRawDamage(6.5f + potency * 0.24f);
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Vitalis), 10, 2.6f);
                    break;
                case EssenceType.Aether:
                    ApplyRawDamage(7.5f + potency * 0.34f);
                    if (_state != EnemyAiState.Dissolving && _health > 0.0f)
                    {
                        ApplyTemporarySlow(1.1f, 0.70f);
                    }
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Aether), 11, 3.0f);
                    break;
                case EssenceType.Feral:
                    ApplyRawDamage(9.0f + potency * 0.36f);
                    GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Feral), 12, 3.0f);
                    break;
                case EssenceType.Flux:
                    if (potency >= 26.0f && Species != CreatureSpecies.StoneGolem)
                    {
                        EnterPolymorphFrog(4.5f);
                    }
                    else
                    {
                        ApplyRawDamage(6.5f + potency * 0.26f);
                        GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.6f, AlchemyPalette.ForEssence(EssenceType.Flux), 9, 2.5f);
                    }
                    break;
                default:
                    ApplyRawDamage(6.0f + potency * 0.25f);
                    break;
            }
        }

        public void ApplyPotionEffects(BrewedPotionResult potion)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f || potion == null || potion.Effects == null)
            {
                return;
            }

            foreach (PotionEffectEntry eff in potion.Effects)
            {
                if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
                {
                    return;
                }
                if (eff == null)
                {
                    continue;
                }
                if (string.Equals(eff.EffectId, "PolymorphFrog", StringComparison.OrdinalIgnoreCase))
                {
                    EnterPolymorphFrog(Mathf.Max(6.0f, eff.DurationSeconds * 0.6f));
                }
                else if (string.Equals(eff.EffectId, "CryoFreeze", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyCryoFreeze(eff.DurationSeconds);
                }
                else if (string.Equals(eff.EffectId, "PyroBlast", StringComparison.OrdinalIgnoreCase))
                {
                    float fireMult = Species == CreatureSpecies.MireBeetle ? 1.45f : 1.0f;
                    if (Species == CreatureSpecies.MireBeetle) _armor = 1.0f;
                    ApplyRawDamage((22.0f + eff.Potency) * fireMult);
                    if (_state == EnemyAiState.Dissolving || _health <= 0.0f) return;
                }
                else if (string.Equals(eff.EffectId, "ThermalShatter", StringComparison.OrdinalIgnoreCase))
                {
                    _armor = 1.0f;
                    ApplyRawDamage(38.0f + eff.Potency);
                    if (_state == EnemyAiState.Dissolving || _health <= 0.0f) return;
                }
                else if (string.Equals(eff.EffectId, "ToxicCloud", StringComparison.OrdinalIgnoreCase))
                {
                    _armor = Mathf.Max(1.0f, _armor * 0.5f);
                    if (_dotTimer <= 0.0f)
                    {
                        _dotTickTimer = 0.5f;
                    }
                    _dotTimer = Mathf.Max(_dotTimer, 6.0f);
                    _dotDps = Mathf.Max(_dotDps, 6.5f + eff.Potency * 0.25f);
                }
                else if (string.Equals(eff.EffectId, "LifeDrain", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyRawDamage(18.0f + eff.Potency);
                    if (_state == EnemyAiState.Dissolving || _health <= 0.0f) return;
                }
                else if (string.Equals(eff.EffectId, "SmokeBlind", StringComparison.OrdinalIgnoreCase))
                {
                    if (_state != EnemyAiState.Frozen || _frozenBySmoke)
                    {
                        bool alreadyBlinded = _state == EnemyAiState.Frozen && _frozenBySmoke;
                        RestoreNormalVisual();
                        _frozenBySmoke = true;
                        _lungeTimer = 0.0f;
                        _strikeDamagePending = false;
                        _state = EnemyAiState.Frozen;
                        _stateTimer = alreadyBlinded ? Mathf.Max(_stateTimer, 4.0f) : 4.0f;
                        SetAnimatorSpeed(0.0f);
                        SetMovingAnim(false);
                        if (_slowTimer <= 0.0f || !_slowIsCryo)
                        {
                            SetDissolveShader(0.0f, 0.0f);
                        }
                        GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.2f, "BLINDED!", AlchemyPalette.Parchment);
                    }
                }
                else if (string.Equals(eff.EffectId, "AntiGravity", StringComparison.OrdinalIgnoreCase))
                {
                    _levitateTimer = Mathf.Max(_levitateTimer, 2.5f);
                    _targetLevitateOffset = Mathf.Min(1.8f, Mathf.Max(1.4f, _targetLevitateOffset + 0.4f));
                    ApplyRawDamage(12.0f);
                    if (_state == EnemyAiState.Dissolving || _health <= 0.0f) return;
                }
                else if (string.Equals(eff.EffectId, "ChaosBackfire", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyRawDamage(15.0f);
                    if (_state == EnemyAiState.Dissolving || _health <= 0.0f) return;
                }
            }
        }

        public void TakeMeleeDamage(float rawDamage, Vector3 knockbackDir, bool isFinisher)
        {
            TakeMeleeDamage(rawDamage, knockbackDir, isFinisher, 0.0f);
        }

        public void TakeMeleeDamage(float rawDamage, Vector3 knockbackDir, bool isFinisher, float armorPenetration)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            bool wasWindup = _state == EnemyAiState.AttackWindup;
            ApplyRawDamage(rawDamage, armorPenetration);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.StaffHit, 0.09f);
            Color hitColor = isFinisher ? AlchemyPalette.GoldAccent : new Color(0.45f, 0.92f, 1.0f, 1.0f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.65f, hitColor, isFinisher ? 16 : 9, 2.8f);

            if (_armor >= 1.8f && armorPenetration < 0.20f && isFinisher && _state != EnemyAiState.Polymorphed && _state != EnemyAiState.Dissolving)
            {
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.55f, "Heavy Armor! Brew Strength or Flask!", new Color(1.0f, 0.88f, 0.55f, 1.0f));
            }

            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }

            if (isFinisher && wasWindup)
            {
                if (_telegraphRingGo != null) _telegraphRingGo.SetActive(false);
                _state = EnemyAiState.AttackRecovery;
                _stateTimer = 0.36f;
                _attackCooldown = Mathf.Max(_attackCooldown, 0.85f);
                _lungeTimer = 0.0f;
                _strikeDamagePending = false;
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.48f, "INTERRUPTED!", AlchemyPalette.GoldAccent);
            }

            Vector3 flatDir = new Vector3(knockbackDir.x, 0.0f, knockbackDir.z);
            if (flatDir.sqrMagnitude > 0.001f)
            {
                flatDir.Normalize();
                float pushDist = isFinisher ? 1.15f : 0.55f;
                if (!HasBlockingObstacle(flatDir, pushDist))
                {
                    transform.position += flatDir * pushDist;
                }
            }
        }

        private void ApplyRawDamage(float raw, float armorPenetration = 0.0f)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            float effArmor = Mathf.Max(1.0f, _armor * (1.0f - Mathf.Clamp(armorPenetration, 0.0f, 0.65f)));
            float effective = _state == EnemyAiState.Polymorphed ? raw * 1.5f : raw / effArmor;
            int dmg = Mathf.RoundToInt(Mathf.Max(1.0f, effective));
            _health -= dmg;
            GameFeelManager.Instance?.PopScale(transform, 1.15f, 0.14f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.1f, "-" + dmg, AlchemyPalette.GoldAccent);
            if (_health <= 0.0f)
            {
                BeginDissolveDeath();
            }
            else if (_state != EnemyAiState.Dissolving)
            {
                TriggerAnim(HitHash);
            }
        }

        private void ApplyDotDamage(float raw)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            float effective = _state == EnemyAiState.Polymorphed ? raw * 1.5f : raw / _armor;
            int dmg = Mathf.RoundToInt(Mathf.Max(1.0f, effective));
            _health -= dmg;
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.15f, "-" + dmg, AlchemyPalette.ForEssence(EssenceType.Venom));
            if (_health <= 0.0f)
            {
                BeginDissolveDeath();
            }
        }

        private void ApplyCryoFreeze(float effectDurationSeconds)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            bool alreadyCryoFrozen = _state == EnemyAiState.Frozen && !_frozenBySmoke;
            float freezeDuration = Mathf.Max(4.5f, effectDurationSeconds * 0.45f);
            RestoreNormalVisual();
            _frozenBySmoke = false;
            _lungeTimer = 0.0f;
            _strikeDamagePending = false;
            _state = EnemyAiState.Frozen;
            _stateTimer = alreadyCryoFrozen ? Mathf.Max(_stateTimer, freezeDuration) : freezeDuration;
            SetAnimatorSpeed(0.0f);
            SetDissolveShader(0.0f, 1.0f);
            SetMovingAnim(false);
            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.CryoFreeze, transform.position, 0.08f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.2f, "FROZEN!", AlchemyPalette.ForEssence(EssenceType.Cryo));
        }

        private void EnterPolymorphFrog(float duration)
        {
            if (_state == EnemyAiState.Dissolving || _health <= 0.0f)
            {
                return;
            }
            bool alreadyPolymorphed = _state == EnemyAiState.Polymorphed;
            _frozenBySmoke = false;
            _lungeTimer = 0.0f;
            _strikeDamagePending = false;
            _state = EnemyAiState.Polymorphed;
            _stateTimer = alreadyPolymorphed ? Mathf.Max(_stateTimer, duration) : duration;
            SetAnimatorSpeed(1.0f);
            SetDissolveShader(0.0f, 0.0f);
            if (NormalVisualRoot != null && FrogVisualChild != null)
            {
                NormalVisualRoot.gameObject.SetActive(false);
                FrogVisualChild.SetActive(true);
            }
            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.FrogRibbit, transform.position, 0.10f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.4f, AlchemyPalette.ForEssence(EssenceType.Flux), 16, 3.0f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.1f, "RIBBIT!", AlchemyPalette.EmeraldAction);
        }

        private void ExitControlState()
        {
            if (_state == EnemyAiState.Dissolving)
            {
                return;
            }
            if (_health <= 0.0f)
            {
                BeginDissolveDeath();
                return;
            }
            _state = EnemyAiState.Patrol;
            _frozenBySmoke = false;
            SetAnimatorSpeed(1.0f);
            RestoreNormalVisual();
            if (_col != null)
            {
                _col.enabled = true;
            }
            SetDissolveShader(0.0f, (_slowTimer > 0.0f && _slowIsCryo) ? 0.75f : 0.0f);
        }

        private void BeginDissolveDeath()
        {
            if (_state == EnemyAiState.Dissolving)
            {
                return;
            }
            _state = EnemyAiState.Dissolving;
            _frozenBySmoke = false;
            _slowTimer = 0.0f;
            _slowFactor = 1.0f;
            _slowIsCryo = false;
            _lungeTimer = 0.0f;
            _strikeDamagePending = false;
            SetAnimatorSpeed(0.0f);
            _dotTimer = 0.0f;
            _dotDps = 0.0f;
            _dotTickTimer = 0.0f;
            _dotDamageBuffer = 0.0f;
            _levitateTimer = 0.0f;
            _targetLevitateOffset = 0.0f;
            _dissolveProgress = 0.0f;
            _respawnTimer = 0.0f;
            _visualHiddenForDeath = false;
            if (_telegraphRingGo != null) _telegraphRingGo.SetActive(false);
            if (_col != null) _col.enabled = false;
            RestoreNormalVisual();

            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.EnemyDissolve, transform.position, 0.08f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.5f, AlchemyPalette.ArcaneTeal, 18, 3.2f);
            _hub?.NotifyEnemyDefeated(Species, DropResourceId);

            int goldDrop = Species == CreatureSpecies.StoneGolem ? 18 : (Species == CreatureSpecies.ShadowWolf ? 10 : 6);
            if (Application.isPlaying)
            {
                LootPickupOrb.SpawnLootBurst(transform.position, DropResourceId, 1, goldDrop);
            }
            else if (_hub != null && !string.IsNullOrEmpty(DropResourceId))
            {
                SubstanceProfile loot = _hub.CreateSubstanceById(DropResourceId);
                if (loot != null)
                {
                    _hub.Inventory.AddReagent(loot);
                    _hub.NotifyInventoryChanged();
                }
            }
        }

        private void Respawn()
        {
            transform.position = _homePos;
            _health = MaxHealth;
            _armor = GetBaseArmorForSpecies();
            _stateTimer = 0.0f;
            _attackCooldown = 0.0f;
            _lungeTimer = 0.0f;
            _strikeDamagePending = false;
            _slowTimer = 0.0f;
            _slowFactor = 1.0f;
            _slowIsCryo = false;
            _dotTimer = 0.0f;
            _dotDps = 0.0f;
            _dotTickTimer = 0.0f;
            _dotDamageBuffer = 0.0f;
            _levitateTimer = 0.0f;
            _levitateOffset = 0.0f;
            _targetLevitateOffset = 0.0f;
            _frozenBySmoke = false;
            _visualHiddenForDeath = false;
            _state = EnemyAiState.Patrol;
            _dissolveProgress = 0.0f;
            _respawnTimer = 0.0f;
            SetAnimatorSpeed(1.0f);
            if (_telegraphRingGo != null) _telegraphRingGo.SetActive(false);
            RestoreNormalVisual();
            SetDissolveShader(0.0f, 0.0f);
            SetVisualEnabled(true);
            if (_col != null) _col.enabled = true;
        }

        private float GetBaseArmorForSpecies()
        {
            if (Species == CreatureSpecies.StoneGolem) return 2.5f;
            if (Species == CreatureSpecies.MireBeetle) return 2.0f;
            if (Species == CreatureSpecies.ShadowWolf) return 1.75f;
            if (Species == CreatureSpecies.SporeSlime) return 1.65f;
            return 1.0f;
        }

        private void RestoreNormalVisual()
        {
            if (FrogVisualChild != null)
            {
                FrogVisualChild.SetActive(false);
            }
            if (NormalVisualRoot != null)
            {
                NormalVisualRoot.gameObject.SetActive(true);
            }
        }

        private void UpdateLevitation(float dt)
        {
            if (_levitateTimer <= 0.0f && _levitateOffset <= 0.0001f)
            {
                return;
            }
            if (_levitateTimer > 0.0f)
            {
                _levitateTimer -= dt;
                _levitateOffset = Mathf.MoveTowards(_levitateOffset, _targetLevitateOffset, dt * 5.5f);
            }
            else
            {
                _targetLevitateOffset = 0.0f;
                _levitateOffset = Mathf.MoveTowards(_levitateOffset, 0.0f, dt * 3.2f);
                if (_levitateOffset <= 0.0001f)
                {
                    _levitateOffset = 0.0f;
                }
            }
            float groundY = SampleGroundY(transform.position);
            Vector3 p = transform.position;
            p.y = groundY + _levitateOffset;
            transform.position = p;
        }

        private float SampleGroundY(Vector3 pos)
        {
            float baseRef = Mathf.Max(_homePos.y, pos.y - _levitateOffset);
            Vector3 origin = new Vector3(pos.x, baseRef + 1.8f, pos.z);
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHitBuffer, 6.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider c = _groundHitBuffer[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (_playerTransform != null && c.transform.IsChildOf(_playerTransform)) continue;
                if (c.GetComponentInParent<EnemyCreatureAI>() != null) continue;
                if (_groundHitBuffer[i].normal.y < 0.45f) continue;
                if (_groundHitBuffer[i].point.y > baseRef + 1.4f) continue;
                if (_groundHitBuffer[i].point.y > bestY)
                {
                    bestY = _groundHitBuffer[i].point.y;
                    found = true;
                }
            }
            return found ? bestY : _homePos.y;
        }

        private void SetDissolveShader(float dissolveAmount, float frostAmount)
        {
            if (_normalRenderers == null || _mpb == null) return;
            foreach (Renderer r in _normalRenderers)
            {
                if (r == null) continue;
                _mpb.SetFloat(DissolveAmountId, dissolveAmount);
                _mpb.SetFloat(FrostAmountId, frostAmount);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void SetVisualEnabled(bool state)
        {
            if (_normalRenderers == null) return;
            foreach (Renderer r in _normalRenderers)
            {
                if (r != null) r.enabled = state;
            }
        }

        private void SetAnimatorSpeed(float speed)
        {
            if (CreatureAnimator != null)
            {
                CreatureAnimator.speed = speed;
            }
        }

        private void SetMovingAnim(bool moving)
        {
            if (CreatureAnimator != null && CreatureAnimator.isActiveAndEnabled)
            {
                CreatureAnimator.SetBool(IsMovingHash, moving);
            }
        }

        private void TriggerAnim(int hash)
        {
            if (CreatureAnimator != null && CreatureAnimator.isActiveAndEnabled)
            {
                CreatureAnimator.SetTrigger(hash);
            }
        }
    }
}
