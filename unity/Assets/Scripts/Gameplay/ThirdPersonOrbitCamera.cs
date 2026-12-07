using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AlchemyForest.Gameplay
{
    public sealed class ThirdPersonOrbitCamera : MonoBehaviour
    {
        public const string PrefSensitivityKey = "AlchemyForest_MouseSensitivity";
        public const string PrefInvertYKey = "AlchemyForest_InvertY";

        public Transform Target;
        public GameStateHub Hub;
        public EnemyCreatureAI CombatLockTarget;
        public Vector3 TargetOffset = new Vector3(0.0f, 0.98f, 0.0f);
        public float ShoulderOffset = 0.24f;
        public float Distance = 3.9f;
        public float MinDistance = 2.0f;
        public float MaxDistance = 8.0f;
        public float IndoorMaxDistance = 2.95f;
        public float Yaw = 0.0f;
        public float Pitch = 15.0f;
        public float MinPitch = -6.0f;
        public float MaxPitch = 48.0f;
        public float MouseSensitivity = 0.16f;
        public bool InvertY = false;
        public float ZoomRate = 12.0f;
        public LayerMask CollisionMask = ~0;
        public bool IsAimingThrow;

        private Camera _cam;
        private bool _isFocused;
        private Transform _focusAnchor;
        private Vector3 _focusLookTarget;
        private bool _orthographicMode;
        private bool _titleOrbitActive;
        private float _titleYaw;
        private float _shakeTimer;
        private float _shakeAmp;
        private float _targetDistance;
        private float _currentDistance;
        private float _effectiveMaxDistance;
        private float _collisionDistance;
        private float _currentShoulder;
        private float _currentYaw;
        private float _currentPitch;
        private Vector3 _smoothedPivot;
        private bool _pivotInitialized;
        private bool _cursorFreeByAlt;
        private bool _wasPlaying;
        private int _lockWarmupFrames;
        private float _manualOrbitGraceTimer;
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[24];

        private bool _isCutsceneActive;
        private Vector3 _cutsceneCamPos;
        private Vector3 _cutsceneLookTarget;
        private float _cutsceneLerpSpeed = 6.0f;

        public Vector3 CameraForwardFlat
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0.0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
            }
        }

        public Vector3 CameraRightFlat
        {
            get
            {
                Vector3 r = transform.right;
                r.y = 0.0f;
                return r.sqrMagnitude > 0.0001f ? r.normalized : Vector3.right;
            }
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (Hub == null) Hub = FindFirstObjectByType<GameStateHub>();
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSensitivityKey, MouseSensitivity), 0.05f, 0.45f);
            InvertY = PlayerPrefs.GetInt(PrefInvertYKey, InvertY ? 1 : 0) == 1;
            _targetDistance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
            _effectiveMaxDistance = _targetDistance;
            _currentDistance = _targetDistance;
            _collisionDistance = _targetDistance;
            _currentYaw = Yaw;
            _currentPitch = Pitch;
            if (_cam != null)
            {
                _cam.fieldOfView = 52.0f;
            }
        }

        public void SetSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.05f, 0.45f);
            PlayerPrefs.SetFloat(PrefSensitivityKey, MouseSensitivity);
            PlayerPrefs.Save();
        }

        public void SetInvertY(bool invert)
        {
            InvertY = invert;
            PlayerPrefs.SetInt(PrefInvertYKey, InvertY ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetTitleOrbit(bool active)
        {
            _titleOrbitActive = active;
            if (active)
            {
                _titleYaw = 18.0f;
                _cursorFreeByAlt = false;
                UnlockCursor();
            }
        }

        public void AddShake(float amplitude, float duration)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void EnterFocus(Transform anchor, Vector3 lookTarget)
        {
            _isFocused = true;
            _focusAnchor = anchor;
            _focusLookTarget = lookTarget;
            _cursorFreeByAlt = false;
            UnlockCursor();
        }

        public void ExitFocus()
        {
            _isFocused = false;
            _focusAnchor = null;
        }

        public void ResetCursorFreeByAlt()
        {
            _cursorFreeByAlt = false;
        }

        public void SetCutsceneShot(Vector3 camPos, Vector3 lookTarget, float lerpSpeed = 6.0f, bool snap = false)
        {
            _isCutsceneActive = true;
            _cutsceneCamPos = camPos;
            _cutsceneLookTarget = lookTarget;
            _cutsceneLerpSpeed = Mathf.Max(1.0f, lerpSpeed);
            if (_cam != null && _cam.orthographic)
            {
                _cam.orthographic = false;
            }
            if (snap)
            {
                transform.position = camPos;
                Vector3 dir = lookTarget - camPos;
                if (dir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
            }
            UnlockCursor();
        }

        public void ExitCutscene()
        {
            _isCutsceneActive = false;
            if (_cam != null && _orthographicMode)
            {
                _cam.orthographic = true;
            }
        }

        public void ToggleProjectionMode()
        {
            _orthographicMode = !_orthographicMode;
            if (_cam != null)
            {
                _cam.orthographic = _orthographicMode;
                if (_orthographicMode)
                {
                    _cam.orthographicSize = _currentDistance * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                }
            }
        }

        private void LockCursor()
        {
            _cursorFreeByAlt = false;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                _lockWarmupFrames = 2;
            }
            Cursor.visible = false;
        }

        private static void UnlockCursor()
        {
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
            }
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _cursorFreeByAlt = false;
            if (!hasFocus)
            {
                UnlockCursor();
            }
        }

        private bool IsPlayerIndoors()
        {
            if (Target == null) return false;
            Vector3 p = Target.position;
            if (Mathf.Abs(p.x) < 4.95f && p.z > -0.55f && p.z < 8.05f) return true;
            if (Physics.Raycast(p + Vector3.up * 1.15f, Vector3.up, 4.4f, CollisionMask, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0.0f)
            {
                _shakeTimer -= udt;
                shakeOffset = UnityEngine.Random.insideUnitSphere * _shakeAmp;
                if (_shakeTimer <= 0.0f)
                {
                    _shakeAmp = 0.0f;
                }
            }

            if (_titleOrbitActive)
            {
                _wasPlaying = false;
                _cursorFreeByAlt = false;
                UnlockCursor();
                _titleYaw += 4.5f * udt;
                Vector3 center = new Vector3(0.0f, 1.9f, 2.8f);
                Quaternion tRot = Quaternion.Euler(17.0f, _titleYaw, 0.0f);
                Vector3 tPos = center - tRot * Vector3.forward * 11.2f;
                float tt = 1.0f - Mathf.Exp(-4.0f * udt);
                transform.position = Vector3.Lerp(transform.position, tPos, tt);
                transform.rotation = Quaternion.Slerp(transform.rotation, tRot, tt);
                return;
            }

            if (_isCutsceneActive)
            {
                _wasPlaying = false;
                _cursorFreeByAlt = false;
                UnlockCursor();
                float ct = 1.0f - Mathf.Exp(-_cutsceneLerpSpeed * udt);
                Vector3 targetPos = _cutsceneCamPos + shakeOffset;
                Vector3 lookDir = _cutsceneLookTarget - targetPos;
                Quaternion targetRot = lookDir.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(lookDir.normalized, Vector3.up)
                    : transform.rotation;
                transform.position = Vector3.Lerp(transform.position, targetPos, ct);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, ct);
                return;
            }

            if (_isFocused && _focusAnchor != null)
            {
                _wasPlaying = false;
                _cursorFreeByAlt = false;
                UnlockCursor();
                float ft = 1.0f - Mathf.Exp(-9.5f * udt);
                transform.position = Vector3.Lerp(transform.position, _focusAnchor.position, ft) + shakeOffset;
                Vector3 baseFwd = (_focusLookTarget - _focusAnchor.position);
                if (baseFwd.sqrMagnitude < 0.0001f) baseFwd = Vector3.forward;
                baseFwd.Normalize();
                Vector3 baseRight = Vector3.Cross(Vector3.up, baseFwd);
                baseRight = baseRight.sqrMagnitude > 0.0001f ? baseRight.normalized : Vector3.right;
                Vector3 framedTarget = _focusLookTarget + baseRight * 0.62f;
                Vector3 lookVec = framedTarget - transform.position;
                if (lookVec.sqrMagnitude > 0.0001f)
                {
                    Quaternion desiredRot = Quaternion.LookRotation(lookVec.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, ft);
                }
                return;
            }

            if (Target == null)
            {
                return;
            }

            bool isPlaying = Time.timeScale > 0.01f && (Hub == null || Hub.IsPlaying);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;

            if (isPlaying && !_wasPlaying)
            {
                _cursorFreeByAlt = false;
            }
            _wasPlaying = isPlaying;

            if (kb != null && kb.leftAltKey.wasPressedThisFrame && isPlaying)
            {
                _cursorFreeByAlt = !_cursorFreeByAlt;
                if (_cursorFreeByAlt)
                {
                    UnlockCursor();
                }
                else
                {
                    LockCursor();
                }
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !overUi && isPlaying && !_isFocused)
            {
                _cursorFreeByAlt = false;
                LockCursor();
            }
            else if (!isPlaying || _cursorFreeByAlt)
            {
                UnlockCursor();
            }
            else if (Application.isFocused && !overUi && Cursor.lockState == CursorLockMode.None && !_isFocused && isPlaying && !_cursorFreeByAlt)
            {
                LockCursor();
            }

            bool indoors = IsPlayerIndoors();
            float pitchMinBound = indoors ? -4.0f : (IsAimingThrow ? -18.0f : MinPitch);
            float pitchMaxBound = indoors ? 26.0f : (IsAimingThrow ? 56.0f : MaxPitch);

            if (_manualOrbitGraceTimer > 0.0f)
            {
                _manualOrbitGraceTimer -= dt;
            }

            if (isPlaying && mouse != null)
            {
                bool freeMouseOrbit = Cursor.lockState == CursorLockMode.Locked || (mouse.rightButton.isPressed && !overUi);
                if (freeMouseOrbit)
                {
                    if (_lockWarmupFrames > 0)
                    {
                        _lockWarmupFrames--;
                    }
                    else
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        float dx = Mathf.Clamp(delta.x, -45.0f, 45.0f);
                        float dy = Mathf.Clamp(delta.y, -45.0f, 45.0f);
                        if (Mathf.Abs(dx) > 0.25f || Mathf.Abs(dy) > 0.25f)
                        {
                            _manualOrbitGraceTimer = 0.35f;
                        }
                        Yaw += dx * MouseSensitivity;
                        float ySign = InvertY ? 1.0f : -1.0f;
                        Pitch = Mathf.Clamp(Pitch + dy * ySign * (MouseSensitivity * 0.85f), pitchMinBound, pitchMaxBound);
                    }
                }

                if (!overUi)
                {
                    float rawScroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(rawScroll) > 0.01f)
                    {
                        float notches = Mathf.Abs(rawScroll) > 15.0f ? (rawScroll / 120.0f) : rawScroll;
                        _targetDistance = Mathf.Clamp(_targetDistance - notches * 0.65f, MinDistance, MaxDistance);
                    }
                }
            }
            else
            {
                Pitch = Mathf.Clamp(Pitch, pitchMinBound, pitchMaxBound);
            }

            if (isPlaying && kb != null)
            {
                if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed || kb.rightBracketKey.isPressed)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - 4.2f * dt, MinDistance, MaxDistance);
                }
                if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed || kb.leftBracketKey.isPressed)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance + 4.2f * dt, MinDistance, MaxDistance);
                }
                if (kb.oKey.wasPressedThisFrame)
                {
                    ToggleProjectionMode();
                }
            }

            if (isPlaying && _manualOrbitGraceTimer <= 0.0f && CombatLockTarget != null && CombatLockTarget.CurrentState != EnemyAiState.Dissolving && Target != null)
            {
                Vector3 rawToLock = CombatLockTarget.transform.position - Target.position;
                Vector3 toLock = new Vector3(rawToLock.x, 0.0f, rawToLock.z);
                float flatDist = toLock.magnitude;
                if (flatDist > 0.5f)
                {
                    float desiredYaw = Mathf.Atan2(toLock.x, toLock.z) * Mathf.Rad2Deg;
                    float heightDiff = (CombatLockTarget.transform.position.y + 0.65f) - (Target.position.y + TargetOffset.y);
                    float elevationDeg = Mathf.Atan2(-heightDiff, flatDist) * Mathf.Rad2Deg;
                    float desiredPitch = Mathf.Clamp(16.0f + elevationDeg * 0.45f, Mathf.Max(pitchMinBound, 4.0f), Mathf.Min(pitchMaxBound, 34.0f));
                    float lockT = 1.0f - Mathf.Exp(-6.0f * dt);
                    Yaw = Mathf.LerpAngle(Yaw, desiredYaw, lockT);
                    Pitch = Mathf.Lerp(Pitch, desiredPitch, lockT);
                }
            }

            float rotSmooth = 1.0f - Mathf.Exp(-22.0f * udt);
            _currentYaw = Mathf.LerpAngle(_currentYaw, Yaw, rotSmooth);
            _currentPitch = Mathf.Lerp(_currentPitch, Pitch, rotSmooth);

            float lockDistanceBonus = CombatLockTarget != null && !indoors ? 0.65f : 0.0f;
            float baseMaxDist = indoors ? Mathf.Min(_targetDistance, IndoorMaxDistance) : Mathf.Min(_targetDistance + lockDistanceBonus, MaxDistance);
            float cappedTargetDist = (IsAimingThrow && !indoors) ? Mathf.Min(baseMaxDist, 3.35f) : baseMaxDist;
            float capEase = 1.0f - Mathf.Exp(-7.0f * dt);
            _effectiveMaxDistance = Mathf.Lerp(_effectiveMaxDistance, cappedTargetDist, capEase);

            Distance = _targetDistance;
            float zoomT = 1.0f - Mathf.Exp(-ZoomRate * dt);
            _currentDistance = Mathf.Lerp(_currentDistance, _effectiveMaxDistance, zoomT);

            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0.0f);
            float shoulderT = Mathf.InverseLerp(MaxDistance, MinDistance, _currentDistance);
            float baseShoulder = Mathf.Lerp(0.10f, ShoulderOffset, shoulderT);
            float targetShoulder = IsAimingThrow ? Mathf.Max(baseShoulder, 0.68f) : baseShoulder;
            _currentShoulder = Mathf.Lerp(_currentShoulder, targetShoulder, 1.0f - Mathf.Exp(-10.0f * dt));
            Vector3 desiredPivot = Target.position + TargetOffset + (rot * Vector3.right) * _currentShoulder;

            if (!_pivotInitialized)
            {
                _smoothedPivot = desiredPivot;
                _pivotInitialized = true;
            }
            else
            {
                float xzT = 1.0f - Mathf.Exp(-18.0f * dt);
                float yT = 1.0f - Mathf.Exp(-10.5f * dt);
                _smoothedPivot = new Vector3(
                    Mathf.Lerp(_smoothedPivot.x, desiredPivot.x, xzT),
                    Mathf.Lerp(_smoothedPivot.y, desiredPivot.y, yT),
                    Mathf.Lerp(_smoothedPivot.z, desiredPivot.z, xzT)
                );
            }

            Vector3 rayDir = -(rot * Vector3.forward);
            float allowedDist = _currentDistance;
            int hitCount = Physics.SphereCastNonAlloc(_smoothedPivot, 0.22f, rayDir, _hitBuffer, _currentDistance, CollisionMask, QueryTriggerInteraction.Ignore);
            float closestHit = _currentDistance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit h = _hitBuffer[i];
                if (h.collider == null || h.transform.IsChildOf(Target))
                {
                    continue;
                }
                if (h.collider.GetComponentInParent<CottageDoorInteractable>() != null)
                {
                    continue;
                }
                if (h.distance < closestHit)
                {
                    closestHit = h.distance;
                }
            }

            if (closestHit < _currentDistance)
            {
                allowedDist = Mathf.Max(1.35f, closestHit - 0.16f);
            }

            if (allowedDist < _collisionDistance)
            {
                _collisionDistance = Mathf.Lerp(_collisionDistance, allowedDist, 1.0f - Mathf.Exp(-24.0f * dt));
            }
            else
            {
                _collisionDistance = Mathf.Lerp(_collisionDistance, allowedDist, 1.0f - Mathf.Exp(-9.0f * dt));
            }

            Vector3 desiredPos = _smoothedPivot + rayDir * _collisionDistance;
            transform.position = desiredPos + shakeOffset;

            Vector3 toPivot = _smoothedPivot - transform.position;
            if (toPivot.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toPivot.normalized, Vector3.up);
            }
            else
            {
                transform.rotation = rot;
            }

            if (_cam != null)
            {
                if (_orthographicMode)
                {
                    _cam.orthographicSize = _collisionDistance * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                }
                else
                {
                    float desiredFov = IsAimingThrow ? 45.5f : 52.0f;
                    _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, desiredFov, 1.0f - Mathf.Exp(-10.0f * udt));
                }
            }
        }
    }
}
