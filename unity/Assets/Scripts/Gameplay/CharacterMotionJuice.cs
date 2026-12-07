using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class CharacterMotionJuice : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Transform VisualRoot;
        public float StepFrequency = 2.4f;
        public float ForwardLeanDeg = 6.5f;
        public float TurnBankDeg = 8.0f;
        public float ExternalYawDeg;
        public float ExternalPitchDeg;

        private Transform _defaultVisualRoot;
        private Transform _overrideVisualRoot;
        private Vector3 _defaultBaseLocalScale = Vector3.one;
        private Vector3 _defaultBaseLocalPos;
        private Quaternion _defaultBaseLocalRot = Quaternion.identity;
        private Vector3 _overrideBaseLocalScale = Vector3.one;
        private Vector3 _overrideBaseLocalPos;
        private Quaternion _overrideBaseLocalRot = Quaternion.identity;
        private bool _hasDefaultCache;
        private Vector3 _baseLocalScale = Vector3.one;
        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private float _stepPhase;
        private float _lastYaw;
        private float _smoothedPitch;
        private float _smoothedRoll;
        private float _smoothedGroundSnapY;
        private float _squashTimer;
        private Vector3 _targetSquashScale = Vector3.one;
        private bool _leftFootNext;
        private GameObject _contactShadowGo;
        private MeshRenderer _contactShadowRenderer;
        private MaterialPropertyBlock _shadowMpb;
        private readonly RaycastHit[] _groundHits = new RaycastHit[12];

        private void Awake()
        {
            CacheDefaultVisualRoot();
            if (_overrideVisualRoot == null && _hasDefaultCache)
            {
                _baseLocalScale = _defaultBaseLocalScale;
                _baseLocalPos = _defaultBaseLocalPos;
                _baseLocalRot = _defaultBaseLocalRot;
            }
            _lastYaw = transform.eulerAngles.y;
            EnsureContactShadow();
        }

        private void OnDestroy()
        {
            if (_contactShadowGo != null)
            {
                if (Application.isPlaying) Destroy(_contactShadowGo);
                else DestroyImmediate(_contactShadowGo);
                _contactShadowGo = null;
            }
        }

        private void EnsureContactShadow()
        {
            if (_contactShadowGo == null)
            {
                Transform existing = transform.Find("AlchemistContactShadow");
                if (existing != null)
                {
                    _contactShadowGo = existing.gameObject;
                    _contactShadowRenderer = _contactShadowGo.GetComponent<MeshRenderer>();
                    if (_contactShadowRenderer != null && _contactShadowRenderer.sharedMaterial == null)
                    {
                        _contactShadowRenderer.sharedMaterial = AlchemyVfxHelper.GetContactShadowMaterial();
                    }
                }
                else
                {
                    _contactShadowGo = ProceduralRuntimePrimitives.CreateMeshObject("AlchemistContactShadow", ProceduralPrimitiveKind.Quad, AlchemyVfxHelper.GetContactShadowMaterial(), false, false);
                    _contactShadowGo.transform.rotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                    _contactShadowGo.transform.localScale = new Vector3(0.92f, 0.92f, 1.0f);
                    _contactShadowRenderer = _contactShadowGo.GetComponent<MeshRenderer>();
                }
            }
            if (_contactShadowGo != null && Application.isPlaying && _contactShadowGo.transform.parent != null)
            {
                _contactShadowGo.transform.SetParent(null, true);
            }
            if (_contactShadowRenderer != null)
            {
                _contactShadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _contactShadowRenderer.receiveShadows = false;
            }
            if (_shadowMpb == null)
            {
                _shadowMpb = new MaterialPropertyBlock();
            }
            UpdateContactShadowTransform(true);
        }

        private bool SampleGroundSurface(out float groundY, out Vector3 groundNormal)
        {
            Vector3 origin = transform.position + Vector3.up * 0.45f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, 6.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;
            groundNormal = Vector3.up;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<EnemyCreatureAI>() != null) continue;
                if (h.collider.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                if (h.normal.y < 0.45f) continue;
                if (h.point.y > transform.position.y + 0.45f) continue;
                if (h.point.y > bestY)
                {
                    bestY = h.point.y;
                    groundNormal = h.normal;
                    found = true;
                }
            }
            groundY = found ? bestY : transform.position.y;
            return found;
        }

        private void UpdateContactShadowTransform(bool isGrounded)
        {
            if (_contactShadowGo == null) return;
            bool activeVis = _overrideVisualRoot == null || _overrideVisualRoot.gameObject.activeInHierarchy;
            if (!activeVis)
            {
                if (_contactShadowGo.activeSelf) _contactShadowGo.SetActive(false);
                return;
            }
            if (!_contactShadowGo.activeSelf) _contactShadowGo.SetActive(true);

            SampleGroundSurface(out float gy, out Vector3 gn);
            float heightAboveGround = Mathf.Max(0.0f, transform.position.y - gy);
            float shrink = Mathf.Clamp(1.0f - heightAboveGround * 0.22f, 0.46f, 1.0f);
            float size = (_overrideVisualRoot != null ? 0.65f : 0.92f) * shrink;
            _contactShadowGo.transform.position = new Vector3(transform.position.x, gy + 0.018f, transform.position.z);
            _contactShadowGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, gn) * Quaternion.Euler(90.0f, 0.0f, 0.0f);
            _contactShadowGo.transform.localScale = new Vector3(size, size, 1.0f);

            if (_contactShadowRenderer != null && _shadowMpb != null)
            {
                float alpha = isGrounded ? 0.50f : Mathf.Lerp(0.46f, 0.14f, Mathf.Clamp01(heightAboveGround * 0.6f));
                Color c = new Color(0.04f, 0.05f, 0.06f, alpha);
                _shadowMpb.SetColor(ColorId, c);
                _shadowMpb.SetColor(BaseColorId, c);
                _contactShadowRenderer.SetPropertyBlock(_shadowMpb);
            }
        }

        private void CacheDefaultVisualRoot()
        {
            if (_hasDefaultCache || VisualRoot == null)
            {
                return;
            }
            _defaultVisualRoot = VisualRoot;
            _defaultBaseLocalScale = VisualRoot.localScale;
            _defaultBaseLocalPos = VisualRoot.localPosition;
            _defaultBaseLocalRot = VisualRoot.localRotation;
            _hasDefaultCache = true;
            if (_overrideVisualRoot == null)
            {
                _baseLocalScale = _defaultBaseLocalScale;
                _baseLocalPos = _defaultBaseLocalPos;
                _baseLocalRot = _defaultBaseLocalRot;
            }
        }

        public void SetOverrideVisualRoot(Transform overrideRoot)
        {
            CacheDefaultVisualRoot();
            if (_overrideVisualRoot == overrideRoot)
            {
                return;
            }

            Transform outgoing = _overrideVisualRoot != null ? _overrideVisualRoot : (_defaultVisualRoot != null ? _defaultVisualRoot : VisualRoot);
            if (outgoing != null)
            {
                if (_overrideVisualRoot != null)
                {
                    outgoing.localPosition = _overrideBaseLocalPos;
                    outgoing.localRotation = _overrideBaseLocalRot;
                    outgoing.localScale = _overrideBaseLocalScale;
                }
                else if (_hasDefaultCache)
                {
                    outgoing.localPosition = _defaultBaseLocalPos;
                    outgoing.localRotation = _defaultBaseLocalRot;
                    outgoing.localScale = _defaultBaseLocalScale;
                }
            }

            _overrideVisualRoot = overrideRoot;
            if (_overrideVisualRoot != null)
            {
                _overrideBaseLocalScale = _overrideVisualRoot.localScale;
                _overrideBaseLocalPos = _overrideVisualRoot.localPosition;
                _overrideBaseLocalRot = _overrideVisualRoot.localRotation;
                _baseLocalScale = _overrideBaseLocalScale;
                _baseLocalPos = _overrideBaseLocalPos;
                _baseLocalRot = _overrideBaseLocalRot;
                ExternalYawDeg = 0.0f;
                ExternalPitchDeg = 0.0f;
            }
            else if (_hasDefaultCache)
            {
                _baseLocalScale = _defaultBaseLocalScale;
                _baseLocalPos = _defaultBaseLocalPos;
                _baseLocalRot = _defaultBaseLocalRot;
            }

            _squashTimer = 0.0f;
            _targetSquashScale = _baseLocalScale;
        }

        public void TriggerJumpStretch()
        {
            _targetSquashScale = new Vector3(_baseLocalScale.x * 0.90f, _baseLocalScale.y * 1.14f, _baseLocalScale.z * 0.90f);
            _squashTimer = 0.14f;
        }

        public void TriggerLandSquash()
        {
            _targetSquashScale = new Vector3(_baseLocalScale.x * 1.14f, _baseLocalScale.y * 0.84f, _baseLocalScale.z * 1.14f);
            _squashTimer = 0.13f;
            SampleGroundSurface(out float gy, out _);
            Vector3 landPos = new Vector3(transform.position.x, gy + 0.02f, transform.position.z);
            GameFeelManager.Instance?.EmitFootstepDust(landPos, transform.forward, true, true);
            AlchemyAudioManager.Instance?.PlayFootstepForPosition(landPos);
        }

        public void TriggerGatherPop()
        {
            CacheDefaultVisualRoot();
            _targetSquashScale = new Vector3(_baseLocalScale.x * 1.12f, _baseLocalScale.y * 1.15f, _baseLocalScale.z * 1.12f);
            _squashTimer = 0.14f;
        }

        public void TickMotion(float normalizedSpeed, bool isGrounded)
        {
            CacheDefaultVisualRoot();
            Transform activeRoot = _overrideVisualRoot != null ? _overrideVisualRoot : VisualRoot;
            if (activeRoot == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float speedN = Mathf.Clamp01(normalizedSpeed);

            float currentYaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(_lastYaw, currentYaw) / Mathf.Max(0.001f, dt);
            _lastYaw = currentYaw;

            float desiredPitch = speedN * ForwardLeanDeg;
            float desiredRoll = Mathf.Clamp(-yawDelta * 0.045f, -TurnBankDeg, TurnBankDeg) * speedN;
            _smoothedPitch = Mathf.Lerp(_smoothedPitch, desiredPitch, dt * 10.0f);
            _smoothedRoll = Mathf.Lerp(_smoothedRoll, desiredRoll, dt * 10.0f);

            float bobOffset = 0.0f;
            SampleGroundSurface(out float groundY, out _);
            bool isSprint = speedN > 0.72f;
            if (isGrounded && speedN > 0.05f)
            {
                float prevSin = Mathf.Sin(_stepPhase);
                _stepPhase += dt * StepFrequency * Mathf.PI * 2.0f * Mathf.Max(0.45f, speedN);
                float nextSin = Mathf.Sin(_stepPhase);
                bobOffset = -Mathf.Abs(nextSin) * 0.012f * speedN;

                if ((prevSin > 0.0f && nextSin <= 0.0f) || (prevSin < 0.0f && nextSin >= 0.0f))
                {
                    _leftFootNext = !_leftFootNext;
                    float footSide = _leftFootNext ? -0.105f : 0.105f;
                    Vector3 footPos = new Vector3(transform.position.x, groundY + 0.015f, transform.position.z) + transform.right * footSide;
                    GameFeelManager.Instance?.EmitFootstepDust(footPos, transform.forward, isSprint, false);
                    AlchemyAudioManager.Instance?.PlayFootstepForPosition(footPos);
                }
            }

            float targetSnapY = (isGrounded && _overrideVisualRoot == null)
                ? Mathf.Clamp((groundY - transform.position.y) - 0.003f, -0.14f, 0.02f)
                : 0.0f;
            _smoothedGroundSnapY = Mathf.Lerp(_smoothedGroundSnapY, targetSnapY, Mathf.Min(1.0f, dt * 18.0f));

            activeRoot.localPosition = _baseLocalPos + new Vector3(0.0f, _smoothedGroundSnapY + bobOffset, 0.0f);
            activeRoot.localRotation = _baseLocalRot * Quaternion.Euler(_smoothedPitch + ExternalPitchDeg, ExternalYawDeg, _smoothedRoll);

            UpdateContactShadowTransform(isGrounded);

            if (_squashTimer > 0.0f)
            {
                _squashTimer -= dt;
                activeRoot.localScale = Vector3.Lerp(activeRoot.localScale, _targetSquashScale, dt * 20.0f);
            }
            else
            {
                activeRoot.localScale = Vector3.Lerp(activeRoot.localScale, _baseLocalScale, dt * 12.0f);
            }
        }
    }
}
