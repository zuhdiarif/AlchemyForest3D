using System.Collections;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class AlchemistWeaponController : MonoBehaviour
    {
        private static readonly int AttackStepHash = Animator.StringToHash("AttackStep");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FlipId = Shader.PropertyToID("_Flip");
        private const float AttackBufferDuration = 0.15f;

        public Transform WeaponSocket;
        public Transform BladeTipPoint;
        public CharacterMotionJuice MotionJuice;
        public ThirdPersonOrbitCamera OrbitCamera;
        public CharacterController CharacterController;
        public PlayerStatusController Status;
        public Animator CharacterAnimator;
        public GameStateHub Hub;

        public float SwingCooldown = 0.28f;
        public float ComboWindow = 0.78f;
        public float HitRange = 2.35f;

        private TrailRenderer _bladeTrail;
        private Material _slashArcMat;
        private MaterialPropertyBlock _slashArcMpb;
        private ParticleSystem _coatParticles;
        private Vector3 _baseSocketPos;
        private Quaternion _baseSocketRot;
        private bool _hasBaseSocketPose;
        private int _comboStep;
        private float _lastSwingEndTime;
        private float _nextSwingAllowedTime;
        private bool _isSwinging;
        private bool _isCurrentDashStrike;
        private bool _isCelebrating;
        private float _celebratePhase;
        private float _attackBufferedTimer;
        private bool _bufferedDashStrike;
        private float _clangRecoilTimer;
        private bool _wasCoated;
        private EssenceType _lastCoatedElement;
        private Coroutine _swingRoutine;
        private EnemyCreatureAI _lockedTarget;
        private GameObject _lockReticleGo;
        private Material _lockReticleMat;
        private float _lastArmorHintTime = -10.0f;
        private RuntimeAnimatorController _cachedAnimController;
        private bool _hasAttackStepParam;
        private bool _hasAttackParam;
        private readonly HashSet<EnemyCreatureAI> _hitThisSwing = new HashSet<EnemyCreatureAI>();
        private readonly Collider[] _hitColliderBuffer = new Collider[64];
        private readonly List<GameObject> _activeSlashArcs = new List<GameObject>();

        public bool IsSwinging => _isSwinging;
        public bool IsDashStriking => _isSwinging && _isCurrentDashStrike;
        public EnemyCreatureAI LockedTarget => _lockedTarget;

        private void Start()
        {
            ResolveHub();
            ResolveAnimator();
            CacheSocketPose();
            EnsureBladeTrail();
            EnsureSlashArcMaterial();
            UpdateCoatedBladeParticles();
        }

        private void OnDisable()
        {
            CancelSwingForDash();
            CleanupActiveSlashArcs();
        }

        private void ResolveHub()
        {
            if (Hub != null)
            {
                return;
            }
            PlayerAlchemistController player = GetComponent<PlayerAlchemistController>();
            if (player != null && player.Hub != null)
            {
                Hub = player.Hub;
                return;
            }
            Hub = FindFirstObjectByType<GameStateHub>();
        }

        private bool HasRunedBlade()
        {
            ResolveHub();
            return Hub != null && Hub.Inventory.HasUpgrade("RunedBlade");
        }

        private void CleanupActiveSlashArcs()
        {
            for (int i = _activeSlashArcs.Count - 1; i >= 0; i--)
            {
                GameObject arc = _activeSlashArcs[i];
                if (arc != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(arc);
                    }
                    else
                    {
                        DestroyImmediate(arc);
                    }
                }
            }
            _activeSlashArcs.Clear();
        }

        private void ResolveAnimator()
        {
            if (CharacterAnimator != null)
            {
                return;
            }
            PlayerAlchemistController player = GetComponent<PlayerAlchemistController>();
            if (player != null && player.CharacterAnimator != null)
            {
                CharacterAnimator = player.CharacterAnimator;
                return;
            }
            if (MotionJuice != null && MotionJuice.VisualRoot != null)
            {
                CharacterAnimator = MotionJuice.VisualRoot.GetComponent<Animator>();
            }
            if (CharacterAnimator == null)
            {
                CharacterAnimator = GetComponentInChildren<Animator>();
            }
        }

        private void OnDestroy()
        {
            CleanupActiveSlashArcs();
            if (_slashArcMat != null)
            {
                Destroy(_slashArcMat);
                _slashArcMat = null;
            }
            if (_lockReticleMat != null)
            {
                Destroy(_lockReticleMat);
                _lockReticleMat = null;
            }
            if (_lockReticleGo != null)
            {
                Destroy(_lockReticleGo);
                _lockReticleGo = null;
            }
        }

        private void Update()
        {
            if (_attackBufferedTimer > 0.0f)
            {
                _attackBufferedTimer -= Time.deltaTime;
                if (!_isSwinging && Time.time >= _nextSwingAllowedTime && !_isCelebrating && (Status == null || (!Status.IsPolymorphedFrog && !Status.IsKnockedOut)))
                {
                    bool queuedDash = _bufferedDashStrike;
                    _attackBufferedTimer = 0.0f;
                    _bufferedDashStrike = false;
                    TryPerformAttack(queuedDash);
                }
            }
            UpdateCoatedBladeParticles();
        }

        public void ToggleLockOn()
        {
            if (_lockedTarget != null && _lockedTarget.CurrentState != EnemyAiState.Dissolving && _lockedTarget.gameObject.activeInHierarchy)
            {
                SetLockedTarget(null);
                return;
            }
            EnemyCreatureAI best = FindBestLockTarget(16.0f);
            SetLockedTarget(best);
        }

        public void SetLockedTarget(EnemyCreatureAI target)
        {
            _lockedTarget = target;
            if (OrbitCamera != null)
            {
                OrbitCamera.CombatLockTarget = target;
            }
            if (target != null)
            {
                EnsureLockReticle();
                _lockReticleGo.SetActive(true);
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.04f);
            }
            else if (_lockReticleGo != null)
            {
                _lockReticleGo.SetActive(false);
            }
        }

        private EnemyCreatureAI FindBestLockTarget(float maxRange)
        {
            List<EnemyCreatureAI> enemies = EnemyCreatureAI.ActiveEnemies;
            if (enemies == null || enemies.Count == 0)
            {
                return null;
            }
            EnemyCreatureAI best = null;
            float bestScore = float.MaxValue;
            Vector3 camFwd = OrbitCamera != null ? OrbitCamera.CameraForwardFlat : transform.forward;
            camFwd.y = 0.0f;
            if (camFwd.sqrMagnitude > 0.0001f)
            {
                camFwd.Normalize();
            }
            else
            {
                camFwd = Vector3.forward;
            }
            Vector3 origin = transform.position;
            float maxRangeSq = maxRange * maxRange;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyCreatureAI e = enemies[i];
                if (e == null || e.Species == CreatureSpecies.PassiveFrog || e.CurrentState == EnemyAiState.Dissolving || e.CurrentHealth <= 0.0f || !e.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Vector3 toE = e.transform.position - origin;
                toE.y = 0.0f;
                float distSq = toE.sqrMagnitude;
                if (distSq > maxRangeSq || distSq < 0.0025f)
                {
                    continue;
                }
                float dist = Mathf.Sqrt(distSq);
                float anglePenalty = (1.0f - Vector3.Dot(camFwd, toE / dist)) * 4.5f;
                float score = dist + anglePenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }
            return best;
        }

        private void EnsureLockReticle()
        {
            if (_lockReticleGo != null) return;
            _lockReticleGo = ProceduralRuntimePrimitives.CreateMeshObject("CombatLockReticle", ProceduralPrimitiveKind.Cylinder);
            _lockReticleGo.transform.localScale = new Vector3(1.55f, 0.02f, 1.55f);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                _lockReticleMat = new Material(sh);
                _lockReticleMat.color = new Color(0.98f, 0.78f, 0.24f, 0.72f);
            }
            MeshRenderer mr = _lockReticleGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (_lockReticleMat != null)
                {
                    mr.sharedMaterial = _lockReticleMat;
                }
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _lockReticleGo.SetActive(false);
        }

        public void CancelSwingForDash()
        {
            if (_swingRoutine != null)
            {
                StopCoroutine(_swingRoutine);
                _swingRoutine = null;
            }
            _isSwinging = false;
            _isCurrentDashStrike = false;
            _attackBufferedTimer = 0.0f;
            _bufferedDashStrike = false;
            _clangRecoilTimer = 0.0f;
            if (_bladeTrail != null) _bladeTrail.emitting = false;
            if (WeaponSocket != null && _hasBaseSocketPose)
            {
                WeaponSocket.localPosition = _baseSocketPos;
                WeaponSocket.localRotation = _baseSocketRot;
            }
            if (MotionJuice != null)
            {
                MotionJuice.ExternalYawDeg = 0.0f;
                MotionJuice.ExternalPitchDeg = 0.0f;
            }
        }

        public void CacheSocketPose()
        {
            if (WeaponSocket != null && !_hasBaseSocketPose)
            {
                _baseSocketPos = WeaponSocket.localPosition;
                _baseSocketRot = WeaponSocket.localRotation;
                _hasBaseSocketPose = true;
            }
        }

        public void SetCelebrationPose(bool active, float phase01)
        {
            CacheSocketPose();
            _isCelebrating = active;
            _celebratePhase = Mathf.Clamp01(phase01);
            if (active)
            {
                ApplyCelebrationPose();
            }
            else if (WeaponSocket != null && _hasBaseSocketPose && !_isSwinging)
            {
                WeaponSocket.localPosition = _baseSocketPos;
                WeaponSocket.localRotation = _baseSocketRot;
            }
        }

        private void ApplyCelebrationPose()
        {
            if (WeaponSocket != null && _hasBaseSocketPose && !_isSwinging)
            {
                float wave = Mathf.Sin(_celebratePhase * Mathf.PI * 3.0f) * 8.0f;
                WeaponSocket.localPosition = _baseSocketPos + new Vector3(0.0f, 0.06f, 0.02f);
                WeaponSocket.localRotation = _baseSocketRot * Quaternion.Euler(-28.0f + wave, 0.0f, -10.0f);
            }
        }

        private void LateUpdate()
        {
            if (_isCelebrating)
            {
                ApplyCelebrationPose();
            }
            if (_lockedTarget != null)
            {
                if (_lockedTarget.CurrentState == EnemyAiState.Dissolving || !_lockedTarget.gameObject.activeInHierarchy || Vector3.Distance(transform.position, _lockedTarget.transform.position) > 20.0f)
                {
                    SetLockedTarget(null);
                }
                else if (_lockReticleGo != null)
                {
                    _lockReticleGo.transform.position = _lockedTarget.transform.position + Vector3.up * 0.08f;
                    float pulse = 1.0f + Mathf.Sin(Time.time * 6.0f) * 0.08f;
                    _lockReticleGo.transform.localScale = new Vector3(1.55f * pulse, 0.02f, 1.55f * pulse);
                }
            }
        }

        public bool TryPerformAttack(bool isDashStrike = false)
        {
            if (_isCelebrating || (Status != null && (Status.IsPolymorphedFrog || Status.IsKnockedOut)))
            {
                return false;
            }
            if (_isSwinging || Time.time < _nextSwingAllowedTime)
            {
                _attackBufferedTimer = AttackBufferDuration;
                _bufferedDashStrike = _bufferedDashStrike || isDashStrike;
                return false;
            }

            _attackBufferedTimer = 0.0f;
            _bufferedDashStrike = false;

            if (Time.time - _lastSwingEndTime > ComboWindow)
            {
                _comboStep = 0;
            }

            AlignTowardSwingTarget();

            int step = isDashStrike ? 2 : _comboStep;
            _comboStep = isDashStrike ? 0 : (_comboStep + 1) % 3;
            _swingRoutine = StartCoroutine(PerformSwingRoutine(step, isDashStrike));
            return true;
        }

        private void AlignTowardSwingTarget()
        {
            EnemyCreatureAI aimEnemy = _lockedTarget;
            if (aimEnemy == null)
            {
                aimEnemy = FindBestLockTarget(3.4f);
            }
            if (aimEnemy != null && aimEnemy.CurrentState != EnemyAiState.Dissolving)
            {
                Vector3 toT = aimEnemy.transform.position - transform.position;
                toT.y = 0.0f;
                if (toT.sqrMagnitude > 0.04f)
                {
                    transform.rotation = Quaternion.LookRotation(toT.normalized, Vector3.up);
                }
            }
        }

        private IEnumerator PerformSwingRoutine(int step, bool isDashStrike)
        {
            CacheSocketPose();
            EnsureBladeTrail();
            EnsureSlashArcMaterial();

            _isSwinging = true;
            _isCurrentDashStrike = isDashStrike;
            _clangRecoilTimer = 0.0f;
            _hitThisSwing.Clear();
            bool isFinisher = step == 2 || isDashStrike;
            bool hasRunedBlade = HasRunedBlade();
            float duration = isDashStrike ? 0.26f : (isFinisher ? 0.32f : 0.24f);
            float baseDmg = step == 0 ? 6.5f : (step == 1 ? 8.5f : 13.5f);
            if (isDashStrike) baseDmg *= 1.35f;
            if (hasRunedBlade) baseDmg *= 1.35f;
            float rawDamage = baseDmg * (Status != null ? Mathf.Max(1.0f, Status.AttackDamageMultiplier) : 1.0f);

            UpdateBladeTrailColor();
            TriggerAttackAnimation(step);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.StaffSwing, 0.08f);

            Quaternion coilOffsetRot;
            Quaternion endOffsetRot;
            float coilYaw;
            float endYaw;
            float peakPitch;
            if (isDashStrike)
            {
                coilOffsetRot = Quaternion.Euler(-24.0f, -18.0f, -68.0f);
                endOffsetRot = Quaternion.Euler(72.0f, 6.0f, 10.0f);
                coilYaw = -18.0f;
                endYaw = 26.0f;
                peakPitch = 13.0f;
            }
            else if (step == 0)
            {
                coilOffsetRot = Quaternion.Euler(-48.0f, -68.0f, -38.0f);
                endOffsetRot = Quaternion.Euler(36.0f, 74.0f, 24.0f);
                coilYaw = -22.0f;
                endYaw = 28.0f;
                peakPitch = 6.0f;
            }
            else if (step == 1)
            {
                coilOffsetRot = Quaternion.Euler(36.0f, 72.0f, 28.0f);
                endOffsetRot = Quaternion.Euler(-42.0f, -72.0f, -28.0f);
                coilYaw = 26.0f;
                endYaw = -24.0f;
                peakPitch = 6.0f;
            }
            else
            {
                coilOffsetRot = Quaternion.Euler(-108.0f, -22.0f, 0.0f);
                endOffsetRot = Quaternion.Euler(78.0f, 28.0f, 15.0f);
                coilYaw = -16.0f;
                endYaw = 34.0f;
                peakPitch = 11.0f;
            }

            const float coilEnd = 0.20f;
            const float slashEnd = 0.62f;
            float maxFwd = isDashStrike ? 0.24f : (isFinisher ? 0.15f : 0.09f);
            bool vfxStarted = false;
            float elapsed = 0.0f;

            while (elapsed < duration)
            {
                if (Status != null && (Status.IsKnockedOut || Status.IsPolymorphedFrog))
                {
                    break;
                }
                float dt = Time.deltaTime;
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / duration);

                Quaternion sockOffsetRot;
                Vector3 sockOffsetPos;
                float yaw;
                float pitch;

                if (u < coilEnd)
                {
                    float p = u / coilEnd;
                    float coilEase = Mathf.Sin(p * Mathf.PI * 0.5f);
                    sockOffsetRot = Quaternion.Slerp(Quaternion.identity, coilOffsetRot, coilEase);
                    sockOffsetPos = new Vector3(0.0f, 0.04f * coilEase, -0.06f * coilEase);
                    yaw = Mathf.Lerp(0.0f, coilYaw, coilEase);
                    pitch = -4.0f * coilEase;
                }
                else if (u < slashEnd)
                {
                    float p = (u - coilEnd) / (slashEnd - coilEnd);
                    float slashEase = 1.0f - Mathf.Pow(1.0f - p, 3.0f);
                    sockOffsetRot = Quaternion.Slerp(coilOffsetRot, endOffsetRot, slashEase);
                    sockOffsetPos = new Vector3(0.0f, Mathf.Sin(p * Mathf.PI) * 0.05f, Mathf.Lerp(-0.06f, maxFwd, slashEase));
                    yaw = Mathf.Lerp(coilYaw, endYaw, slashEase);
                    pitch = Mathf.Sin(p * Mathf.PI) * peakPitch;
                }
                else
                {
                    float p = (u - slashEnd) / (1.0f - slashEnd);
                    float recoverEase = 1.0f - Mathf.Pow(1.0f - p, 2.0f);
                    sockOffsetRot = Quaternion.Slerp(endOffsetRot, Quaternion.identity, recoverEase);
                    sockOffsetPos = new Vector3(0.0f, 0.0f, Mathf.Lerp(maxFwd, 0.0f, recoverEase));
                    yaw = Mathf.Lerp(endYaw, 0.0f, recoverEase);
                    pitch = 0.0f;
                }

                if (!vfxStarted && u >= coilEnd * 0.85f)
                {
                    vfxStarted = true;
                    if (_bladeTrail != null)
                    {
                        _bladeTrail.Clear();
                        _bladeTrail.emitting = true;
                    }
                    SpawnSlashArc(step, isDashStrike);
                }

                if (WeaponSocket != null && _hasBaseSocketPose)
                {
                    float recoilBack = _clangRecoilTimer > 0.0f ? -0.08f : 0.0f;
                    WeaponSocket.localRotation = _baseSocketRot * sockOffsetRot;
                    WeaponSocket.localPosition = _baseSocketPos + sockOffsetPos + new Vector3(0.0f, 0.0f, recoilBack);
                }

                if (MotionJuice != null)
                {
                    MotionJuice.ExternalYawDeg = yaw;
                    MotionJuice.ExternalPitchDeg = pitch;
                }

                if (_clangRecoilTimer > 0.0f)
                {
                    _clangRecoilTimer -= dt;
                    if (CharacterController != null)
                    {
                        CharacterController.Move(-transform.forward * (2.6f * dt));
                    }
                }
                else if (CharacterController != null && u >= coilEnd * 0.7f && u < slashEnd)
                {
                    float lungeSpeed = isDashStrike ? 5.6f : (isFinisher ? 3.2f : 1.9f);
                    CharacterController.Move(transform.forward * (lungeSpeed * dt));
                }

                if (u >= coilEnd && u <= slashEnd + 0.06f)
                {
                    EvaluateHits(rawDamage, step, isFinisher, hasRunedBlade);
                }

                yield return null;
            }

            if (_bladeTrail != null)
            {
                _bladeTrail.emitting = false;
            }

            if (WeaponSocket != null && _hasBaseSocketPose)
            {
                WeaponSocket.localPosition = _baseSocketPos;
                WeaponSocket.localRotation = _baseSocketRot;
            }

            if (MotionJuice != null)
            {
                MotionJuice.ExternalYawDeg = 0.0f;
                MotionJuice.ExternalPitchDeg = 0.0f;
            }

            _lastSwingEndTime = Time.time;
            _nextSwingAllowedTime = Time.time + (isFinisher ? SwingCooldown * 1.15f : SwingCooldown * 0.45f);
            _isSwinging = false;
            _isCurrentDashStrike = false;
            _clangRecoilTimer = 0.0f;
            _swingRoutine = null;
        }

        private void TriggerAttackAnimation(int step)
        {
            ResolveAnimator();
            if (CharacterAnimator == null || !CharacterAnimator.isActiveAndEnabled)
            {
                return;
            }
            RefreshAnimatorParamCache();
            if (_hasAttackStepParam)
            {
                CharacterAnimator.SetInteger(AttackStepHash, step);
            }
            if (_hasAttackParam)
            {
                CharacterAnimator.SetTrigger(AttackHash);
            }
        }

        private void RefreshAnimatorParamCache()
        {
            RuntimeAnimatorController ctrl = CharacterAnimator.runtimeAnimatorController;
            if (ctrl == _cachedAnimController)
            {
                return;
            }
            _cachedAnimController = ctrl;
            _hasAttackStepParam = false;
            _hasAttackParam = false;
            if (ctrl == null)
            {
                return;
            }
            AnimatorControllerParameter[] parameters = CharacterAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int h = parameters[i].nameHash;
                if (h == AttackStepHash && parameters[i].type == AnimatorControllerParameterType.Int)
                {
                    _hasAttackStepParam = true;
                }
                else if (h == AttackHash && parameters[i].type == AnimatorControllerParameterType.Trigger)
                {
                    _hasAttackParam = true;
                }
            }
        }

        private void UpdateBladeTrailColor()
        {
            if (_bladeTrail == null) return;
            bool coated = Status != null && Status.HasBladeCoating;
            bool runed = HasRunedBlade();
            Color primary = coated
                ? AlchemyPalette.ForEssence(Status.CoatedBladeElement)
                : (runed ? Color.Lerp(new Color(0.38f, 0.94f, 0.88f, 0.90f), AlchemyPalette.GoldAccent, 0.55f) : new Color(0.38f, 0.94f, 0.88f, 0.85f));
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(coated ? Color.Lerp(primary, Color.white, 0.35f) : new Color(0.95f, 0.96f, 0.68f), 0.0f),
                    new GradientColorKey(primary, 0.55f),
                    new GradientColorKey(primary * 0.65f, 1.0f)
                },
                new[]
                {
                    new GradientAlphaKey(0.92f, 0.0f),
                    new GradientAlphaKey(0.55f, 0.55f),
                    new GradientAlphaKey(0.0f, 1.0f)
                });
            _bladeTrail.colorGradient = grad;
        }

        private void EvaluateHits(float rawDamage, int step, bool isFinisher, bool hasRunedBlade)
        {
            Vector3 forward = transform.forward;
            Vector3 origin = transform.position + Vector3.up * 0.85f + forward * 0.85f;
            int hitCount = Physics.OverlapSphereNonAlloc(origin, HitRange, _hitColliderBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            bool hitAny = false;
            bool hitHeavyArmor = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitColliderBuffer[i];
                _hitColliderBuffer[i] = null;
                if (col == null)
                {
                    continue;
                }
                EnemyCreatureAI enemy = col.GetComponentInParent<EnemyCreatureAI>();
                if (enemy == null || enemy.CurrentState == EnemyAiState.Dissolving || enemy.CurrentHealth <= 0.0f || _hitThisSwing.Contains(enemy))
                {
                    continue;
                }
                Vector3 toEnemy = enemy.transform.position - transform.position;
                toEnemy.y = 0.0f;
                if (toEnemy.sqrMagnitude > 0.25f)
                {
                    float dot = Vector3.Dot(forward, toEnemy.normalized);
                    if (dot < -0.25f)
                    {
                        continue;
                    }
                }
                _hitThisSwing.Add(enemy);
                hitAny = true;

                bool isPotionEmpowered = Status != null && (Status.AttackDamageMultiplier >= 1.45f || Status.HasBladeCoating);
                float armorPen = Status != null ? Status.ArmorPenetration : 0.0f;
                if (enemy.ArmorFactor >= 1.50f && enemy.CurrentState != EnemyAiState.Polymorphed && !isPotionEmpowered)
                {
                    hitHeavyArmor = true;
                    Vector3 contact = Vector3.Lerp(origin, enemy.transform.position + Vector3.up * 0.75f, 0.55f);
                    GameFeelManager.Instance?.EmitBurst(contact, new Color(1.0f, 0.86f, 0.42f, 1.0f), isFinisher ? 14 : 9, 4.4f);
                    if (Time.time - _lastArmorHintTime >= 4.5f)
                    {
                        _lastArmorHintTime = Time.time;
                        GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.65f, "Weak Hit! Brew Strength / Coat / Flask!", new Color(1.0f, 0.86f, 0.42f, 1.0f));
                    }
                }

                bool heavyStagger = isFinisher || (hasRunedBlade && (enemy.ArmorFactor < 1.8f ? step >= 1 : enemy.IsWindupTelegraphing)) || (isPotionEmpowered && step >= 1);
                enemy.TakeMeleeDamage(rawDamage, forward, heavyStagger, armorPen);
                if (isPotionEmpowered)
                {
                    GameFeelManager.Instance?.EmitBurst(enemy.transform.position + Vector3.up * 0.82f, AlchemyPalette.GoldAccent, 8, 3.8f);
                }
                if (hasRunedBlade)
                {
                    GameFeelManager.Instance?.EmitBurst(enemy.transform.position + Vector3.up * 0.78f, AlchemyPalette.GoldAccent, isFinisher ? 10 : 6, 3.4f);
                }
                if (Status != null && Status.HasBladeCoating)
                {
                    enemy.ApplyElementalStrike(Status.CoatedBladeElement, Status.BladeCoatPotency);
                    if (Status.CoatedBladeElement == EssenceType.Vitalis)
                    {
                        float beforeHp = Status.Health;
                        float healAmt = Mathf.Clamp(2.0f + Status.BladeCoatPotency * 0.12f, 2.0f, 8.0f);
                        Status.Heal(healAmt);
                        if (Status.Health > beforeHp)
                        {
                            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.45f, "+" + Mathf.RoundToInt(Status.Health - beforeHp) + " HP", AlchemyPalette.ForEssence(EssenceType.Vitalis));
                        }
                    }
                }
            }

            if (hitHeavyArmor)
            {
                _clangRecoilTimer = hasRunedBlade ? 0.06f : 0.11f;
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ArmorClang, 0.08f);
            }

            if (hitAny)
            {
                float hitStopDur = isFinisher ? (hasRunedBlade ? 0.082f : 0.065f) : (hasRunedBlade ? 0.056f : 0.042f);
                float shakeAmp = isFinisher ? (hasRunedBlade ? 0.18f : 0.14f) : (hitHeavyArmor ? 0.11f : (hasRunedBlade ? 0.10f : 0.07f));
                float shakeDur = isFinisher ? (hasRunedBlade ? 0.17f : 0.14f) : (hasRunedBlade ? 0.12f : 0.09f);
                GameFeelManager.Instance?.TriggerHitStop(hitStopDur);
                OrbitCamera?.AddShake(shakeAmp, shakeDur);
            }
        }

        private void EnsureBladeTrail()
        {
            if (BladeTipPoint == null && WeaponSocket != null)
            {
                GameObject tipGo = new GameObject("BladeTip");
                tipGo.transform.SetParent(WeaponSocket, false);
                tipGo.transform.localPosition = new Vector3(0.0f, 0.72f, 0.0f);
                BladeTipPoint = tipGo.transform;
            }
            if (BladeTipPoint == null)
            {
                return;
            }
            _bladeTrail = BladeTipPoint.GetComponent<TrailRenderer>();
            if (_bladeTrail == null)
            {
                _bladeTrail = BladeTipPoint.gameObject.AddComponent<TrailRenderer>();
            }
            _bladeTrail.time = 0.16f;
            _bladeTrail.minVertexDistance = 0.04f;
            _bladeTrail.startWidth = 0.16f;
            _bladeTrail.endWidth = 0.0f;
            _bladeTrail.emitting = false;
            _bladeTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _bladeTrail.receiveShadows = false;
            Material trailMat = AlchemyVfxHelper.GetCleanUnlitTrailMaterial();
            if (trailMat != null)
            {
                _bladeTrail.sharedMaterial = trailMat;
            }
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.95f, 0.96f, 0.68f), 0.0f),
                    new GradientColorKey(new Color(0.28f, 0.88f, 0.92f), 0.55f),
                    new GradientColorKey(new Color(0.18f, 0.65f, 0.82f), 1.0f)
                },
                new[]
                {
                    new GradientAlphaKey(0.92f, 0.0f),
                    new GradientAlphaKey(0.55f, 0.55f),
                    new GradientAlphaKey(0.0f, 1.0f)
                });
            _bladeTrail.colorGradient = grad;
        }

        private void EnsureCoatParticles()
        {
            if (_coatParticles != null)
            {
                return;
            }
            EnsureBladeTrail();
            if (BladeTipPoint == null)
            {
                return;
            }
            GameObject coatGo = new GameObject("BladeCoatParticles");
            coatGo.transform.SetParent(BladeTipPoint, false);
            coatGo.transform.localPosition = new Vector3(0.0f, -0.14f, 0.0f);
            _coatParticles = coatGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _coatParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.36f;
            main.startSpeed = 0.42f;
            main.startSize = 0.085f;
            main.gravityModifier = -0.18f;
            main.maxParticles = 64;

            ParticleSystem.EmissionModule em = _coatParticles.emission;
            em.rateOverTime = 20.0f;

            ParticleSystem.ShapeModule shape = _coatParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.14f;

            ParticleSystem.SizeOverLifetimeModule sol = _coatParticles.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, new AnimationCurve(new Keyframe(0.0f, 1.0f), new Keyframe(1.0f, 0.0f)));

            ParticleSystemRenderer psr = coatGo.GetComponent<ParticleSystemRenderer>();
            Material coatMat = AlchemyVfxHelper.GetParticleMaterial(true);
            if (psr != null)
            {
                if (coatMat != null)
                {
                    psr.sharedMaterial = coatMat;
                }
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private void UpdateCoatedBladeParticles()
        {
            bool coated = Status != null && Status.HasBladeCoating && !Status.IsPolymorphedFrog && !Status.IsKnockedOut;
            if (!coated)
            {
                if (_wasCoated)
                {
                    _wasCoated = false;
                    if (_coatParticles != null && _coatParticles.isPlaying)
                    {
                        _coatParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
                return;
            }

            EssenceType elem = Status.CoatedBladeElement;
            if (!_wasCoated || _lastCoatedElement != elem)
            {
                EnsureCoatParticles();
                if (_coatParticles != null)
                {
                    Color col = AlchemyPalette.ForEssence(elem);
                    ParticleSystem.MainModule main = _coatParticles.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(col, Color.Lerp(col, Color.white, 0.5f));
                    if (!_coatParticles.isPlaying)
                    {
                        _coatParticles.Play();
                    }
                }
                _wasCoated = true;
                _lastCoatedElement = elem;
            }
        }

        private void EnsureSlashArcMaterial()
        {
            if (_slashArcMat == null)
            {
                Shader sh = Shader.Find("AlchemyForest/SlashArcVfx");
                if (sh == null)
                {
                    sh = Shader.Find("Sprites/Default");
                }
                if (sh != null)
                {
                    _slashArcMat = new Material(sh);
                }
            }
            if (_slashArcMpb == null)
            {
                _slashArcMpb = new MaterialPropertyBlock();
            }
        }

        private void SpawnSlashArc(int step, bool isDashStrike)
        {
            EnsureSlashArcMaterial();
            GameObject arcObj = ProceduralRuntimePrimitives.CreateMeshObject("ArcaneSlashArc", ProceduralPrimitiveKind.Quad);
            arcObj.transform.position = transform.position + Vector3.up * 0.92f + transform.forward * (isDashStrike ? 1.12f : 0.92f);
            float roll = isDashStrike ? 0.0f : (step == 0 ? 18.0f : (step == 1 ? -18.0f : 86.0f));
            arcObj.transform.rotation = transform.rotation * Quaternion.Euler(82.0f, 0.0f, roll);
            arcObj.transform.localScale = isDashStrike
                ? new Vector3(1.55f, 1.95f, 1.0f)
                : (step == 2 ? new Vector3(1.85f, 1.55f, 1.0f) : new Vector3(1.55f, 1.25f, 1.0f));

            MeshRenderer mr = arcObj.GetComponent<MeshRenderer>();
            if (_slashArcMat != null && mr != null)
            {
                mr.sharedMaterial = _slashArcMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            bool coated = Status != null && Status.HasBladeCoating;
            bool runed = HasRunedBlade();
            Color tint = coated
                ? AlchemyPalette.ForEssence(Status.CoatedBladeElement)
                : (isDashStrike || step == 2 || runed ? AlchemyPalette.GoldAccent : new Color(0.38f, 0.94f, 0.88f, 1.0f));
            float flip = step == 1 ? 1.0f : 0.0f;
            _activeSlashArcs.Add(arcObj);
            StartCoroutine(AnimateSlashArc(arcObj, mr, tint, flip));
        }

        private IEnumerator AnimateSlashArc(GameObject arcObj, MeshRenderer mr, Color tint, float flip)
        {
            float elapsed = 0.0f;
            const float lifetime = 0.16f;
            Vector3 baseScale = arcObj != null ? arcObj.transform.localScale : Vector3.one;
            while (elapsed < lifetime && arcObj != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / lifetime);
                arcObj.transform.localScale = new Vector3(
                    baseScale.x * (0.85f + u * 0.45f),
                    baseScale.y * (1.0f - u * 0.25f),
                    1.0f);
                if (mr != null && _slashArcMpb != null)
                {
                    Color c = new Color(tint.r, tint.g, tint.b, 1.0f - u * 0.85f);
                    _slashArcMpb.SetFloat(ProgressId, u);
                    _slashArcMpb.SetColor(BaseColorId, c);
                    _slashArcMpb.SetColor(ColorId, c);
                    _slashArcMpb.SetFloat(FlipId, flip);
                    mr.SetPropertyBlock(_slashArcMpb);
                }
                yield return null;
            }
            _activeSlashArcs.Remove(arcObj);
            if (arcObj != null)
            {
                Destroy(arcObj);
            }
        }
    }
}
