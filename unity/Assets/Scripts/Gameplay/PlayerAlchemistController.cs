using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AlchemyForest.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerAlchemistController : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsKnockedOutHash = Animator.StringToHash("IsKnockedOut");
        private static readonly int GatherHash = Animator.StringToHash("Gather");
        private static readonly int BrewHash = Animator.StringToHash("Brew");
        private static readonly int DrinkHash = Animator.StringToHash("Drink");
        private static readonly int ThrowHash = Animator.StringToHash("Throw");
        private static readonly int DashHash = Animator.StringToHash("Dash");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int CoatBladeHash = Animator.StringToHash("CoatBlade");
        private static readonly int MineStrikeHash = Animator.StringToHash("MineStrike");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        private static readonly Key[] HotbarDigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8
        };

        public GameStateHub Hub;
        public ThirdPersonOrbitCamera OrbitCamera;
        public PlayerStatusController Status;
        public Animator CharacterAnimator;
        public CharacterMotionJuice MotionJuice;
        public LineRenderer AimArcRenderer;
        public AlchemistWeaponController Weapon;
        public float MoveSpeed = 5.4f;
        public float SprintMultiplier = 1.45f;
        public float JumpHeight = 1.45f;
        public float CoyoteTime = 0.14f;
        public float JumpBufferTime = 0.14f;
        public float DashBufferTime = 0.12f;
        public float InteractionRadius = 3.6f;
        public float DashSpeed = 13.5f;
        public float DashDuration = 0.22f;
        public float DashCooldown = 0.62f;
        public float DashStrikeWindow = 0.42f;
        public const float MinThrowRange = 1.8f;
        public const float MaxThrowRange = 24.0f;

        private CharacterController _cc;
        private Vector3 _velocity;
        private Vector3 _lastMoveDir = Vector3.forward;
        private float _currentPlanarSpeed;
        private float _speedSmoothVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _dashBufferTimer;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _dashStrikeWindowTimer;
        private Vector3 _dashDir;
        private bool _wasGrounded = true;
        private int _selectedHotbarIndex;
        private bool _isAiming;
        private bool _aimCancelledThisHold;
        private Vector3 _aimTargetPoint;
        private Vector3 _effectiveAimImpactPoint;
        private IInteractable _nearestInteractable;
        private GameObject _aimAoeRingGo;
        private MeshRenderer _aimAoeRingRenderer;
        private Material _aimAoeRingMat;
        private bool _aimRingUsesAuraShader;
        private MaterialPropertyBlock _aimRingMpb;
        private readonly GameObject[] _clusterPreviewRings = new GameObject[3];
        private readonly MeshRenderer[] _clusterPreviewRenderers = new MeshRenderer[3];
        private readonly RaycastHit[] _aimHitBuffer = new RaycastHit[24];
        private readonly Collider[] _interactColliderBuffer = new Collider[64];
        private readonly Collider[] _blastPreviewBuffer = new Collider[32];
        private readonly HashSet<EnemyCreatureAI> _aimedEnemySet = new HashSet<EnemyCreatureAI>();
        private readonly HashSet<int> _validAnimParams = new HashSet<int>();
        private RuntimeAnimatorController _cachedAnimController;
        private bool _suppressNextGatherAnim;
        private bool _gatherInvokedDuringInteract;

        public int SelectedHotbarIndex => _selectedHotbarIndex;
        public IInteractable NearestInteractable => _nearestInteractable;
        public bool IsDashing => _dashTimer > 0.0f;
        public bool IsDashReady => _dashCooldownTimer <= 0.0f;
        public bool IsAimingThrow => _isAiming;
        public int AimedEnemyCount { get; private set; }
        public float DashReadyProgress01 => DashCooldown > 0.001f ? Mathf.Clamp01(1.0f - (_dashCooldownTimer / DashCooldown)) : 1.0f;
        public float DashStrikeWindow01 => DashStrikeWindow > 0.001f ? Mathf.Clamp01(_dashStrikeWindowTimer / DashStrikeWindow) : 0.0f;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                _cc.skinWidth = 0.015f;
            }
            if (Hub == null) Hub = FindFirstObjectByType<GameStateHub>();
            if (OrbitCamera == null && Camera.main != null) OrbitCamera = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (Status == null) Status = GetComponent<PlayerStatusController>();
            if (MotionJuice == null) MotionJuice = GetComponent<CharacterMotionJuice>();
            if (AimArcRenderer != null)
            {
                AimArcRenderer.positionCount = 24;
                AimArcRenderer.enabled = false;
            }
        }

        private void OnEnable()
        {
            AlchemyAudioManager.Instance?.RegisterPlayer(transform);
            if (Hub != null)
            {
                Hub.OnCloseAllPanels += HandleClosePanels;
                Hub.OnBrewVisualRequested += HandleBrewAnim;
            }
        }

        private void OnDisable()
        {
            AlchemyAudioManager.Instance?.UnregisterPlayer(transform);
            SetAiming(false);
            if (Hub != null)
            {
                Hub.OnCloseAllPanels -= HandleClosePanels;
                Hub.OnBrewVisualRequested -= HandleBrewAnim;
            }
        }

        private void HandleClosePanels()
        {
            if ((Hub == null || !Hub.PreserveFocusOnClose) && OrbitCamera != null)
            {
                OrbitCamera.ExitFocus();
            }
        }

        private void HandleBrewAnim(BrewedPotionResult result)
        {
            TriggerAnimator(BrewHash);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool grounded = _cc != null && _cc.isGrounded;
            bool knockedOut = Status != null && Status.IsKnockedOut;
            SetAnimBool(IsGroundedHash, grounded);
            SetAnimBool(IsKnockedOutHash, knockedOut);

            if (kb == null)
            {
                return;
            }

            if (Hub != null && Hub.ShellState == GameShellState.Title)
            {
                _dashBufferTimer = 0.0f;
                SetAiming(false);
                SetBlendSpeed(0.0f);
                MotionJuice?.TickMotion(0.0f, true);
                return;
            }

            if (Hub != null && Hub.IsCutsceneActive)
            {
                _dashBufferTimer = 0.0f;
                SetAiming(false);
                SetBlendSpeed(0.0f);
                MotionJuice?.TickMotion(0.0f, grounded);
                return;
            }

            if (Hub != null && (Hub.IsNonClosableShellModalOpen || knockedOut))
            {
                _dashBufferTimer = 0.0f;
                _jumpBufferTimer = 0.0f;
                SetAiming(false);
                SetBlendSpeed(0.0f);
                MotionJuice?.TickMotion(0.0f, grounded);
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame && Hub != null)
            {
                SetAiming(false);
                if (Hub.IsModalOpen("Grimoire"))
                {
                    Hub.RequestToggleGrimoire();
                }
                else if (Hub.IsModalUiOpen)
                {
                    Hub.RequestCloseAllPanels();
                }
                else
                {
                    Hub.RequestTogglePause();
                }
                return;
            }

            if (Hub != null && Hub.ShellState == GameShellState.Paused)
            {
                _dashBufferTimer = 0.0f;
                SetAiming(false);
                return;
            }

            if (kb.gKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
            {
                SetAiming(false);
                Hub?.RequestToggleGrimoire();
                return;
            }

            if (kb.iKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
            {
                SetAiming(false);
                Hub?.RequestToggleInventory();
                return;
            }

            if (Hub != null && Hub.IsModalUiOpen)
            {
                _dashBufferTimer = 0.0f;
                SetAiming(false);
                SetBlendSpeed(0.0f);
                MotionJuice?.TickMotion(0.0f, grounded);
                return;
            }

            if (_dashCooldownTimer > 0.0f) _dashCooldownTimer -= Time.deltaTime;
            if (_dashStrikeWindowTimer > 0.0f) _dashStrikeWindowTimer -= Time.deltaTime;

            if (kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
            {
                _dashBufferTimer = DashBufferTime;
            }
            else if (_dashBufferTimer > 0.0f)
            {
                _dashBufferTimer -= Time.deltaTime;
            }

            if (_dashBufferTimer > 0.0f && _dashCooldownTimer <= 0.0f && _dashTimer <= 0.0f && (Status == null || !Status.IsPolymorphedFrog))
            {
                _dashBufferTimer = 0.0f;
                StartArcaneDash(kb);
            }

            if (kb.vKey.wasPressedThisFrame || (mouse != null && mouse.middleButton.wasPressedThisFrame))
            {
                Weapon?.ToggleLockOn();
            }

            HandleMovement(kb);
            HandleHotbarSelection(kb);
            UpdateNearestInteractable();
            HandleInteraction(kb);

            if (kb.fKey.wasPressedThisFrame)
            {
                DrinkSelectedPotion();
            }

            bool consumedLmbByThrow = HandleAimAndThrow(mouse, kb);
            if (!consumedLmbByThrow && !_isAiming && mouse != null && mouse.leftButton.wasPressedThisFrame && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                bool dashStrike = _dashStrikeWindowTimer > 0.0f;
                if (Weapon != null && Weapon.TryPerformAttack(dashStrike))
                {
                    _dashStrikeWindowTimer = 0.0f;
                }
            }
        }

        private void OnDestroy()
        {
            if (_aimAoeRingMat != null)
            {
                Destroy(_aimAoeRingMat);
                _aimAoeRingMat = null;
            }
            if (_aimAoeRingGo != null)
            {
                Destroy(_aimAoeRingGo);
                _aimAoeRingGo = null;
            }
            for (int i = 0; i < _clusterPreviewRings.Length; i++)
            {
                if (_clusterPreviewRings[i] != null)
                {
                    Destroy(_clusterPreviewRings[i]);
                    _clusterPreviewRings[i] = null;
                }
            }
        }

        private void StartArcaneDash(Keyboard kb)
        {
            if (Status != null && Status.IsPolymorphedFrog) return;

            float h = 0.0f;
            float v = 0.0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1.0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1.0f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1.0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1.0f;

            Vector3 fwd = OrbitCamera != null ? OrbitCamera.CameraForwardFlat : transform.forward;
            Vector3 right = OrbitCamera != null ? OrbitCamera.CameraRightFlat : transform.right;
            Vector3 chosen = fwd * v + right * h;
            _dashDir = chosen.sqrMagnitude > 0.04f ? chosen.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dashDir, Vector3.up);

            Weapon?.CancelSwingForDash();
            _aimCancelledThisHold = true;
            SetAiming(false);

            _dashTimer = DashDuration;
            _dashCooldownTimer = DashCooldown;
            _dashStrikeWindowTimer = DashStrikeWindow;
            Status?.GrantInvulnerability(0.28f);
            MotionJuice?.TriggerJumpStretch();
            TriggerAnimator(DashHash);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.DashWhoosh, 0.08f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.55f, AlchemyPalette.ArcaneTeal, 14, 3.2f);
        }

        private Vector3 ClampMoveDeltaToWorldBoundary(Vector3 moveDelta)
        {
            const float maxRadius = 43.0f;
            Vector3 pos = transform.position;
            Vector2 nextPlanar = new Vector2(pos.x + moveDelta.x, pos.z + moveDelta.z);
            float distSq = nextPlanar.sqrMagnitude;
            if (distSq > maxRadius * maxRadius)
            {
                Vector2 clamped = nextPlanar.normalized * maxRadius;
                moveDelta.x = clamped.x - pos.x;
                moveDelta.z = clamped.y - pos.z;
            }
            return moveDelta;
        }

        private void HandleMovement(Keyboard kb)
        {
            if (_dashTimer > 0.0f)
            {
                _dashTimer -= Time.deltaTime;
                _velocity.y = _cc.isGrounded ? -2.2f : (_velocity.y - 18.0f * Time.deltaTime);
                Vector3 dashDelta = ClampMoveDeltaToWorldBoundary((_dashDir * DashSpeed + Vector3.up * _velocity.y) * Time.deltaTime);
                _cc.Move(dashDelta);
                MotionJuice?.TickMotion(1.0f, _cc.isGrounded);
                return;
            }

            float h = 0.0f;
            float v = 0.0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1.0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1.0f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1.0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1.0f;

            Vector3 fwd = OrbitCamera != null ? OrbitCamera.CameraForwardFlat : Vector3.forward;
            Vector3 right = OrbitCamera != null ? OrbitCamera.CameraRightFlat : Vector3.right;
            Vector3 inputDir = fwd * v + right * h;
            if (inputDir.sqrMagnitude > 1.0f)
            {
                inputDir.Normalize();
            }

            float statusMove = Status != null ? Status.MoveSpeedMultiplier : 1.0f;
            float aimMove = _isAiming ? 0.78f : 1.0f;
            float topSpeed = MoveSpeed * SprintMultiplier * statusMove;
            bool hasInput = inputDir.sqrMagnitude > 0.001f;
            if (hasInput)
            {
                _lastMoveDir = inputDir.normalized;
            }
            float targetSpeed = inputDir.magnitude * MoveSpeed * statusMove * aimMove * (!_isAiming && kb.leftShiftKey.isPressed ? SprintMultiplier : 1.0f);
            _currentPlanarSpeed = Mathf.SmoothDamp(_currentPlanarSpeed, targetSpeed, ref _speedSmoothVel, hasInput ? 0.08f : 0.11f);

            Vector3 moveHoriz = _currentPlanarSpeed > 0.01f ? _lastMoveDir * _currentPlanarSpeed : Vector3.zero;
            if (hasInput && !_isAiming)
            {
                Quaternion targetRot = Quaternion.LookRotation(_lastMoveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 13.0f);
            }

            bool groundedNow = _cc.isGrounded;
            if (!_wasGrounded && groundedNow && _velocity.y < -3.0f)
            {
                if (MotionJuice != null)
                {
                    MotionJuice.TriggerLandSquash();
                }
                else
                {
                    AlchemyAudioManager.Instance?.PlayFootstepForPosition(transform.position);
                }
            }
            _wasGrounded = groundedNow;

            if (groundedNow)
            {
                _coyoteTimer = CoyoteTime;
                if (_velocity.y < 0.0f)
                {
                    _velocity.y = -2.2f;
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                _jumpBufferTimer = JumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }

            float gravMult = Status != null ? Status.GravityMultiplier : 1.0f;
            if (_coyoteTimer > 0.0f && _jumpBufferTimer > 0.0f)
            {
                float jumpMult = Status != null ? Status.JumpMultiplier : 1.0f;
                _velocity.y = Mathf.Sqrt(JumpHeight * jumpMult * 2.0f * 18.0f * gravMult);
                _coyoteTimer = 0.0f;
                _jumpBufferTimer = 0.0f;
                MotionJuice?.TriggerJumpStretch();
                TriggerAnimator(JumpHash);
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PlayerJump, 0.08f);
            }

            _velocity.y -= 18.0f * gravMult * Time.deltaTime;
            Vector3 moveDelta = ClampMoveDeltaToWorldBoundary((moveHoriz + _velocity) * Time.deltaTime);
            _cc.Move(moveDelta);

            float normalizedSpeed = topSpeed > 0.01f ? Mathf.Clamp01(_currentPlanarSpeed / topSpeed) : 0.0f;
            if (normalizedSpeed < 0.03f)
            {
                normalizedSpeed = 0.0f;
            }
            SetBlendSpeed(normalizedSpeed);
            MotionJuice?.TickMotion(normalizedSpeed, groundedNow);
        }

        private int GetMaxBeltSlots()
        {
            return Hub != null ? Hub.Inventory.MaxBeltSlots : PlayerInventoryModel.BaseBeltCapacity;
        }

        private void HandleHotbarSelection(Keyboard kb)
        {
            int maxSlots = Mathf.Min(HotbarDigitKeys.Length, GetMaxBeltSlots());
            for (int i = 0; i < maxSlots; i++)
            {
                if (kb[HotbarDigitKeys[i]].wasPressedThisFrame)
                {
                    _selectedHotbarIndex = i;
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.05f);
                    Hub?.NotifyInventoryChanged();
                }
            }
        }

        private void HandleInteraction(Keyboard kb)
        {
            if (!kb.eKey.wasPressedThisFrame || _nearestInteractable == null)
            {
                return;
            }
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.05f);
            if (_nearestInteractable is MineableOreNode)
            {
                _suppressNextGatherAnim = true;
                _gatherInvokedDuringInteract = false;
                _nearestInteractable.Interact(this);
                _suppressNextGatherAnim = false;
                if (_gatherInvokedDuringInteract)
                {
                    TriggerAnimator(MineStrikeHash);
                }
                return;
            }
            if (_nearestInteractable is GatherableResourceNode)
            {
                _suppressNextGatherAnim = true;
                _gatherInvokedDuringInteract = false;
                _nearestInteractable.Interact(this);
                _suppressNextGatherAnim = false;
                if (_gatherInvokedDuringInteract)
                {
                    TriggerAnimator(GatherHash);
                }
                return;
            }
            _nearestInteractable.Interact(this);
        }

        private void UpdateNearestInteractable()
        {
            _nearestInteractable = null;
            float bestScore = float.MaxValue;
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, InteractionRadius, _interactColliderBuffer, ~0, QueryTriggerInteraction.Collide);
            Vector3 forward = transform.forward;
            forward.y = 0.0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                forward.Normalize();
            }
            else
            {
                forward = Vector3.forward;
            }

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _interactColliderBuffer[i];
                _interactColliderBuffer[i] = null;
                if (col == null)
                {
                    continue;
                }
                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null)
                {
                    continue;
                }
                MonoBehaviour mb = interactable as MonoBehaviour;
                if (mb == null || !mb.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Vector3 delta = mb.transform.position - transform.position;
                float distSq = delta.sqrMagnitude;
                delta.y = 0.0f;
                float dotForward = delta.sqrMagnitude > 0.0001f ? Vector3.Dot(forward, delta.normalized) : 1.0f;
                float score = distSq * (1.25f - 0.5f * Mathf.Clamp01(dotForward));
                if (score < bestScore)
                {
                    bestScore = score;
                    _nearestInteractable = interactable;
                }
            }
        }

        private bool HandleAimAndThrow(Mouse mouse, Keyboard kb)
        {
            if (IsDashing || Hub == null || Hub.Inventory.BrewedPotions.Count == 0)
            {
                _aimCancelledThisHold = false;
                SetAiming(false);
                return false;
            }

            int activeCount = Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots());
            if (activeCount <= 0)
            {
                _aimCancelledThisHold = false;
                SetAiming(false);
                return false;
            }

            if (_selectedHotbarIndex >= activeCount)
            {
                int clamped = Math.Max(0, activeCount - 1);
                if (clamped != _selectedHotbarIndex)
                {
                    _selectedHotbarIndex = clamped;
                    Hub.NotifyInventoryChanged();
                }
            }

            BrewedPotionResult selected = Hub.Inventory.BrewedPotions[_selectedHotbarIndex];
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool lockedRmbPress = !overUi && mouse != null && Cursor.lockState == CursorLockMode.Locked && mouse.rightButton.wasPressedThisFrame;
            bool keyRPress = kb != null && kb.rKey.wasPressedThisFrame;

            if (selected != null && (selected.DeliveryForm == DeliveryForm.Drink || selected.DeliveryForm == DeliveryForm.ToolCoat))
            {
                _aimCancelledThisHold = false;
                SetAiming(false);
                if (lockedRmbPress || keyRPress)
                {
                    Hub.PostToast("Self potion! Press [F] to Drink / Coat.");
                    AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.05f);
                }
                return false;
            }

            bool lockedRmbHold = !overUi && mouse != null && Cursor.lockState == CursorLockMode.Locked && mouse.rightButton.isPressed;
            bool keyRHold = kb != null && kb.rKey.isPressed;
            bool holdThrow = lockedRmbHold || keyRHold;

            bool lockedRmbRel = mouse != null && Cursor.lockState == CursorLockMode.Locked && mouse.rightButton.wasReleasedThisFrame;
            bool keyRRel = kb != null && kb.rKey.wasReleasedThisFrame;
            bool releaseThrow = lockedRmbRel || keyRRel;

            if (!holdThrow && !releaseThrow)
            {
                _aimCancelledThisHold = false;
            }

            if (_isAiming && kb != null && kb.qKey.wasPressedThisFrame)
            {
                _aimCancelledThisHold = true;
                SetAiming(false);
                Hub.PostToast("Throw cancelled.");
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.04f);
                return false;
            }

            if (holdThrow && !_aimCancelledThisHold)
            {
                _aimTargetPoint = ComputeAimTargetPoint(mouse);
                Vector3 flatAim = _aimTargetPoint - transform.position;
                flatAim.y = 0.0f;
                if (flatAim.sqrMagnitude > 0.01f)
                {
                    Quaternion aimRot = Quaternion.LookRotation(flatAim.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, aimRot, Time.deltaTime * 20.0f);
                }
                RenderBezierPreview();
                SetAiming(true);

                if (keyRHold && !lockedRmbHold && !overUi && mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    _aimCancelledThisHold = true;
                    SetAiming(false);
                    ThrowSelectedPotion(_effectiveAimImpactPoint);
                    return true;
                }
            }
            else if (releaseThrow && _isAiming && !_aimCancelledThisHold)
            {
                Vector3 impactPt = _effectiveAimImpactPoint;
                SetAiming(false);
                ThrowSelectedPotion(impactPt);
            }
            else
            {
                if (_isAiming) SetAiming(false);
                if (releaseThrow) _aimCancelledThisHold = false;
            }
            return false;
        }

        private Vector3 ClampToThrowRange(Vector3 candidate, float fallbackY)
        {
            Vector3 flat = candidate - transform.position;
            flat.y = 0.0f;
            float dist = flat.magnitude;
            if (dist < MinThrowRange)
            {
                Vector3 dir = dist > 0.01f ? flat / dist : transform.forward;
                dir.y = 0.0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                Vector3 pt = transform.position + dir.normalized * MinThrowRange;
                pt.y = SampleAimSurfaceY(pt, fallbackY);
                return pt;
            }
            if (dist > MaxThrowRange)
            {
                Vector3 edge = transform.position + (flat / dist) * MaxThrowRange;
                edge.y = SampleAimSurfaceY(edge, fallbackY);
                return edge;
            }
            return candidate;
        }

        private Vector3 ComputeAimTargetPoint(Mouse mouse)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return ClampToThrowRange(transform.position + transform.forward * 8.0f, transform.position.y);
            }
            Vector2 aimScreenPos = (mouse == null || Cursor.lockState == CursorLockMode.Locked)
                ? new Vector2(Screen.width * 0.5f, Screen.height * 0.50f)
                : mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(aimScreenPos);

            int hitCount = Physics.RaycastNonAlloc(ray, _aimHitBuffer, 54.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool foundHit = false;
            Vector3 bestPoint = Vector3.zero;
            EnemyCreatureAI directHitEnemy = null;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _aimHitBuffer[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    bestPoint = hit.point;
                    foundHit = true;
                    directHitEnemy = hit.collider.GetComponentInParent<EnemyCreatureAI>();
                }
            }

            if (directHitEnemy != null && directHitEnemy.CurrentState != EnemyAiState.Dissolving)
            {
                Vector3 ep = directHitEnemy.transform.position;
                ep.y = SampleAimSurfaceY(ep, ep.y);
                return ClampToThrowRange(ep, transform.position.y);
            }

            if (Weapon != null && Weapon.LockedTarget != null && Weapon.LockedTarget.CurrentState != EnemyAiState.Dissolving)
            {
                Vector3 lockPos = Weapon.LockedTarget.transform.position + Vector3.up * 0.7f;
                Vector3 toLock = lockPos - ray.origin;
                float along = Vector3.Dot(toLock, ray.direction);
                if (along > 0.0f && Vector3.Distance(transform.position, Weapon.LockedTarget.transform.position) <= MaxThrowRange)
                {
                    float perpDist = Vector3.Distance(ray.origin + ray.direction * along, lockPos);
                    if (perpDist <= 2.6f)
                    {
                        Vector3 gp = Weapon.LockedTarget.transform.position;
                        gp.y = SampleAimSurfaceY(gp, gp.y);
                        return ClampToThrowRange(gp, transform.position.y);
                    }
                }
            }

            if (foundHit)
            {
                return ClampToThrowRange(bestPoint, transform.position.y);
            }
            Plane ground = new Plane(Vector3.up, new Vector3(0.0f, transform.position.y, 0.0f));
            if (ground.Raycast(ray, out float enter) && enter > 0.5f)
            {
                Vector3 pt = ray.GetPoint(enter);
                pt.y = SampleAimSurfaceY(pt, transform.position.y);
                return ClampToThrowRange(pt, transform.position.y);
            }
            Vector3 fallback = transform.position + cam.transform.forward.normalized * MaxThrowRange;
            fallback.y = SampleAimSurfaceY(fallback, transform.position.y);
            return ClampToThrowRange(fallback, transform.position.y);
        }

        private float SampleAimSurfaceY(Vector3 xzPos, float fallbackY)
        {
            Vector3 origin = new Vector3(xzPos.x, fallbackY + 8.0f, xzPos.z);
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _aimHitBuffer, 20.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit h = _aimHitBuffer[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<EnemyCreatureAI>() != null) continue;
                if (h.collider.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                if (h.normal.y < 0.45f) continue;
                if (h.point.y > fallbackY + 6.0f) continue;
                if (h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            return found ? bestY : fallbackY;
        }

        private void RenderBezierPreview()
        {
            ComputeBezierControlPoints(_aimTargetPoint, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
            int count = AimArcRenderer != null ? AimArcRenderer.positionCount : 24;
            if (count <= 1) count = 24;
            if (AimArcRenderer != null && AimArcRenderer.positionCount > 0)
            {
                AimArcRenderer.SetPosition(0, p0);
            }
            Vector3 prevPt = p0;
            bool clipped = false;
            Vector3 clipPt = p3;

            for (int i = 1; i < count; i++)
            {
                if (clipped)
                {
                    if (AimArcRenderer != null) AimArcRenderer.SetPosition(i, clipPt);
                    continue;
                }
                float t = i / (float)(count - 1);
                float u = 1.0f - t;
                Vector3 pt = (u * u * u) * p0 + (3.0f * u * u * t) * p1 + (3.0f * u * t * t) * p2 + (t * t * t) * p3;
                Vector3 seg = pt - prevPt;
                float segLen = seg.magnitude;
                if (segLen > 0.001f)
                {
                    int hitCount = Physics.RaycastNonAlloc(prevPt, seg / segLen, _aimHitBuffer, segLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    float bestDist = float.MaxValue;
                    bool hitAny = false;
                    Vector3 bestHitPt = pt;
                    for (int hIdx = 0; hIdx < hitCount; hIdx++)
                    {
                        RaycastHit hit = _aimHitBuffer[hIdx];
                        if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                        if (hit.collider.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                        if (hit.distance < bestDist)
                        {
                            bestDist = hit.distance;
                            bestHitPt = hit.point;
                            hitAny = true;
                        }
                    }
                    if (hitAny && (i < count - 1 || bestDist < segLen * 0.96f))
                    {
                        clipped = true;
                        clipPt = bestHitPt;
                        if (AimArcRenderer != null) AimArcRenderer.SetPosition(i, clipPt);
                        continue;
                    }
                }
                if (AimArcRenderer != null) AimArcRenderer.SetPosition(i, pt);
                prevPt = pt;
            }
            _effectiveAimImpactPoint = clipped ? clipPt : p3;
        }

        private void ComputeBezierControlPoints(Vector3 target, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3)
        {
            p0 = transform.position + Vector3.up * 0.98f + transform.forward * 0.45f;
            p3 = target;
            Vector3 mid1 = Vector3.Lerp(p0, p3, 0.33f);
            Vector3 mid2 = Vector3.Lerp(p0, p3, 0.66f);
            float dist = Vector3.Distance(p0, p3);
            float elevGain = Mathf.Max(0.0f, p3.y - p0.y);
            float arcHeight = Mathf.Clamp(dist * 0.24f + elevGain * 0.45f, 1.10f, 4.60f);
            p1 = mid1 + Vector3.up * arcHeight;
            p2 = mid2 + Vector3.up * (arcHeight * 0.85f);
        }

        private void SetAiming(bool aiming)
        {
            _isAiming = aiming;
            if (OrbitCamera != null)
            {
                OrbitCamera.IsAimingThrow = aiming;
            }
            SetAnimBool(IsAimingHash, aiming);
            if (AimArcRenderer != null)
            {
                AimArcRenderer.enabled = aiming;
            }
            if (aiming)
            {
                EnsureAimAoeRing();
                float rad = 3.8f;
                Color tint = AlchemyPalette.ArcaneTeal;
                bool isCluster = false;
                if (Hub != null && Hub.Inventory.BrewedPotions.Count > 0)
                {
                    int activeMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
                    int idx = Mathf.Clamp(_selectedHotbarIndex, 0, activeMax);
                    BrewedPotionResult p = Hub.Inventory.BrewedPotions[idx];
                    if (p != null)
                    {
                        tint = Color.HSVToRGB(p.DominantHue01, 0.85f, 1.0f);
                        if (p.DeliveryForm == DeliveryForm.GasCloud || p.DeliveryForm == DeliveryForm.ClusterBomb)
                        {
                            rad = 5.4f;
                        }
                        isCluster = p.DeliveryForm == DeliveryForm.ClusterBomb;
                    }
                }

                Vector3 impactPos = _effectiveAimImpactPoint;
                _aimedEnemySet.Clear();
                int blastCount = Physics.OverlapSphereNonAlloc(impactPos, rad, _blastPreviewBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                for (int b = 0; b < blastCount; b++)
                {
                    Collider col = _blastPreviewBuffer[b];
                    _blastPreviewBuffer[b] = null;
                    if (col == null) continue;
                    EnemyCreatureAI e = col.GetComponentInParent<EnemyCreatureAI>();
                    if (e != null && e.Species != CreatureSpecies.PassiveFrog && e.CurrentState != EnemyAiState.Dissolving && e.CurrentHealth > 0.0f)
                    {
                        _aimedEnemySet.Add(e);
                    }
                }
                AimedEnemyCount = _aimedEnemySet.Count;
                Color activeTint = AimedEnemyCount > 0 ? Color.Lerp(tint, AlchemyPalette.GoldAccent, 0.45f) : tint;
                float ringAlpha = AimedEnemyCount > 0 ? (_aimRingUsesAuraShader ? 0.94f : 0.48f) : (_aimRingUsesAuraShader ? 0.78f : 0.32f);

                if (AimArcRenderer != null)
                {
                    AimArcRenderer.startColor = Color.Lerp(activeTint, Color.white, 0.35f);
                    AimArcRenderer.endColor = activeTint;
                }
                float pulse = 1.0f + Mathf.Sin(Time.time * (AimedEnemyCount > 0 ? 11.0f : 6.5f)) * 0.045f;
                if (_aimAoeRingGo != null)
                {
                    _aimAoeRingGo.SetActive(true);
                    _aimAoeRingGo.transform.position = impactPos + Vector3.up * 0.05f;
                    _aimAoeRingGo.transform.rotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                    float dia = rad * 2.0f * pulse;
                    _aimAoeRingGo.transform.localScale = new Vector3(dia, dia, 1.0f);
                    ApplyRingVisual(_aimAoeRingRenderer, activeTint, ringAlpha);
                }
                for (int i = 0; i < _clusterPreviewRings.Length; i++)
                {
                    GameObject subGo = _clusterPreviewRings[i];
                    if (subGo == null) continue;
                    if (!isCluster)
                    {
                        subGo.SetActive(false);
                        continue;
                    }
                    float ang = i * 120.0f * Mathf.Deg2Rad;
                    Vector3 rawSub = impactPos + new Vector3(Mathf.Cos(ang) * 3.0f, 0.0f, Mathf.Sin(ang) * 3.0f);
                    float subY = SampleAimSurfaceY(rawSub, impactPos.y);
                    subGo.SetActive(true);
                    subGo.transform.position = new Vector3(rawSub.x, subY + 0.05f, rawSub.z);
                    subGo.transform.rotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                    float subDia = 4.4f * pulse;
                    subGo.transform.localScale = new Vector3(subDia, subDia, 1.0f);
                    ApplyRingVisual(_clusterPreviewRenderers[i], activeTint, _aimRingUsesAuraShader ? 0.45f : 0.20f);
                }
            }
            else
            {
                AimedEnemyCount = 0;
                if (_aimAoeRingGo != null)
                {
                    _aimAoeRingGo.SetActive(false);
                }
                for (int i = 0; i < _clusterPreviewRings.Length; i++)
                {
                    if (_clusterPreviewRings[i] != null)
                    {
                        _clusterPreviewRings[i].SetActive(false);
                    }
                }
            }
        }

        private void ApplyRingVisual(MeshRenderer mr, Color tint, float alpha)
        {
            if (mr == null || _aimRingMpb == null)
            {
                return;
            }
            Color c = new Color(tint.r, tint.g, tint.b, alpha);
            _aimRingMpb.SetColor(BaseColorId, c);
            _aimRingMpb.SetColor(ColorId, c);
            _aimRingMpb.SetFloat(DashCountId, 12.0f);
            mr.SetPropertyBlock(_aimRingMpb);
        }

        private void EnsureAimAoeRing()
        {
            if (_aimAoeRingGo != null) return;
            Shader sh = Shader.Find("AlchemyForest/GroundRingAura");
            _aimRingUsesAuraShader = sh != null;
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _aimAoeRingMat = sh != null ? new Material(sh) : null;
            _aimRingMpb = new MaterialPropertyBlock();

            _aimAoeRingGo = CreateRingQuad("AimAoeTargetRing", _aimAoeRingMat, out _aimAoeRingRenderer);
            for (int i = 0; i < _clusterPreviewRings.Length; i++)
            {
                _clusterPreviewRings[i] = CreateRingQuad("ClusterSubRing_" + i, _aimAoeRingMat, out _clusterPreviewRenderers[i]);
            }
        }

        private static GameObject CreateRingQuad(string ringName, Material sharedMat, out MeshRenderer renderer)
        {
            GameObject go = ProceduralRuntimePrimitives.CreateMeshObject(ringName, ProceduralPrimitiveKind.Quad, sharedMat, false, false);
            go.transform.rotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            renderer = go.GetComponent<MeshRenderer>();
            go.SetActive(false);
            return go;
        }

        public void SelectHotbarIndex(int index)
        {
            int maxSlots = GetMaxBeltSlots();
            _selectedHotbarIndex = Mathf.Clamp(index, 0, Math.Max(0, maxSlots - 1));
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.05f);
            Hub?.NotifyInventoryChanged();
        }

        public void DrinkSelectedPotion()
        {
            if (Hub == null || Hub.Inventory.BrewedPotions.Count == 0)
            {
                Hub?.PostToast("No brewed potions in your belt.");
                return;
            }
            int activeMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
            int idx = Mathf.Clamp(_selectedHotbarIndex, 0, activeMax);
            BrewedPotionResult selected = Hub.Inventory.BrewedPotions[idx];
            if (selected == null)
            {
                return;
            }

            if (selected.DeliveryForm == DeliveryForm.ToolCoat)
            {
                BrewedPotionResult coated = Hub.Inventory.ConsumePotionAt(idx);
                if (coated == null)
                {
                    return;
                }
                int afterMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
                _selectedHotbarIndex = Mathf.Clamp(_selectedHotbarIndex, 0, afterMax);
                Status?.ApplyToolCoat(coated);
                TriggerAnimator(CoatBladeHash);
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CrystalChime, 0.06f);
                Color cTint = Color.HSVToRGB(coated.DominantHue01, 0.85f, 1.0f);
                GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.9f, cTint, 16, 2.8f);
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.5f, "Blade Coated!", cTint);
                Hub.PostToast("Coated Staff-Blade: " + coated.DisplayName);
                Hub.NotifyPotionDrunk(coated);
                Hub.NotifyInventoryChanged();
                return;
            }

            if (selected.DeliveryForm != DeliveryForm.Drink)
            {
                Color warnTint = Color.HSVToRGB(selected.DominantHue01, 0.85f, 1.0f);
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.ActionDenied, 0.05f);
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.5f, "Hold RMB / R to Throw!", warnTint);
                Hub.PostToast("Throwable potion! Hold [RMB] or [R] to throw.");
                return;
            }

            BrewedPotionResult potion = Hub.Inventory.ConsumePotionAt(idx);
            if (potion == null)
            {
                return;
            }
            int nextMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
            _selectedHotbarIndex = Mathf.Clamp(_selectedHotbarIndex, 0, nextMax);
            Status?.ApplyPotionToPlayer(potion);
            TriggerAnimator(DrinkHash);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PotionDrink, 0.06f);
            Color tint = Color.HSVToRGB(potion.DominantHue01, 0.85f, 1.0f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.7f, tint, 14, 2.4f);
            GameFeelManager.Instance?.PopScale(transform, 1.14f, 0.16f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.4f, potion.DisplayName, tint);
            Hub.PostToast("Drank: " + potion.DisplayName);
            Hub.NotifyPotionDrunk(potion);
            Hub.NotifyInventoryChanged();
        }

        private void ThrowSelectedPotion(Vector3 targetPoint)
        {
            if (Hub == null || Hub.Inventory.BrewedPotions.Count == 0)
            {
                return;
            }
            int activeMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
            int idx = Mathf.Clamp(_selectedHotbarIndex, 0, activeMax);
            BrewedPotionResult candidate = Hub.Inventory.BrewedPotions[idx];
            if (candidate == null || candidate.DeliveryForm == DeliveryForm.Drink || candidate.DeliveryForm == DeliveryForm.ToolCoat)
            {
                return;
            }
            BrewedPotionResult potion = Hub.Inventory.ConsumePotionAt(idx);
            if (potion == null)
            {
                return;
            }
            int nextMax = Math.Max(0, Math.Min(Hub.Inventory.BrewedPotions.Count, GetMaxBeltSlots()) - 1);
            _selectedHotbarIndex = Mathf.Clamp(_selectedHotbarIndex, 0, nextMax);

            Vector3 flatLook = targetPoint - transform.position;
            flatLook.y = 0.0f;
            if (flatLook.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(flatLook.normalized, Vector3.up);
            }
            TriggerAnimator(ThrowHash);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.PotionThrow, 0.08f);

            GameObject projGo;
            if (Hub.ThrownPotionTemplate != null)
            {
                projGo = Instantiate(Hub.ThrownPotionTemplate);
                projGo.SetActive(true);
            }
            else
            {
                projGo = ProceduralRuntimePrimitives.CreateMeshObject("ThrownPotionFallback", ProceduralPrimitiveKind.Sphere);
                projGo.transform.localScale = Vector3.one * 0.28f;
            }

            BezierPotionProjectile proj = projGo.GetComponent<BezierPotionProjectile>();
            if (proj == null)
            {
                proj = projGo.AddComponent<BezierPotionProjectile>();
            }
            ComputeBezierControlPoints(targetPoint, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
            float dist = Vector3.Distance(p0, p3);
            float flightDuration = Mathf.Clamp(0.28f + dist * 0.022f, 0.30f, 0.72f);
            proj.Launch(p0, p1, p2, p3, flightDuration, potion);
            Hub.PostToast("Threw: " + potion.DisplayName);
            Hub.NotifyInventoryChanged();
        }

        public void FocusOn(Transform anchor, Vector3 lookTarget)
        {
            if (OrbitCamera != null && anchor != null)
            {
                OrbitCamera.EnterFocus(anchor, lookTarget);
            }
        }

        public void TriggerGatherAnimation()
        {
            if (_suppressNextGatherAnim)
            {
                _gatherInvokedDuringInteract = true;
                return;
            }
            TriggerAnimator(GatherHash);
        }

        private void SetBlendSpeed(float speedNormalized)
        {
            if (CharacterAnimator != null && CharacterAnimator.isActiveAndEnabled)
            {
                CharacterAnimator.SetFloat(SpeedHash, speedNormalized, 0.08f, Time.deltaTime);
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
            _validAnimParams.Clear();
            if (ctrl == null)
            {
                return;
            }
            AnimatorControllerParameter[] parameters = CharacterAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                _validAnimParams.Add(parameters[i].nameHash);
            }
        }

        private void SetAnimBool(int hash, bool val)
        {
            if (CharacterAnimator != null && CharacterAnimator.isActiveAndEnabled)
            {
                RefreshAnimatorParamCache();
                if (_validAnimParams.Contains(hash))
                {
                    CharacterAnimator.SetBool(hash, val);
                }
            }
        }

        private void TriggerAnimator(int hash)
        {
            if (CharacterAnimator != null && CharacterAnimator.isActiveAndEnabled)
            {
                RefreshAnimatorParamCache();
                if (_validAnimParams.Contains(hash))
                {
                    CharacterAnimator.SetTrigger(hash);
                }
            }
        }
    }
}
