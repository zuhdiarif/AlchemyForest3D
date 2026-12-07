using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class AlchemicalGroundZone : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        private static readonly RaycastHit[] GroundHitBuffer = new RaycastHit[16];

        public static readonly List<AlchemicalGroundZone> ActiveZones = new List<AlchemicalGroundZone>();

        private static Material _sharedRingMat;
        private static bool _sharedRingIsAura;
        private static Gradient _moteFadeGradient;

        private float _radius = 3.4f;
        private float _remainingDuration = 6.5f;
        private float _tickTimer;
        private BrewedPotionResult _potion;
        private EssenceType _dominantElement = EssenceType.Venom;
        private GameStateHub _hub;
        private Transform _ringTf;
        private MeshRenderer _ringRenderer;
        private MaterialPropertyBlock _ringMpb;
        private Color _zoneColor;
        private bool _consumedByReaction;
        private readonly Collider[] _pulseColliderBuffer = new Collider[64];
        private readonly HashSet<EnemyCreatureAI> _pulsedEnemies = new HashSet<EnemyCreatureAI>();

        private void Awake()
        {
            _hub = FindFirstObjectByType<GameStateHub>();
        }

        private void OnEnable()
        {
            if (!ActiveZones.Contains(this))
            {
                ActiveZones.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveZones.Remove(this);
        }

        public static bool TryTriggerCrossReaction(Vector3 impactPos, float impactRadius, BrewedPotionResult incomingPotion)
        {
            if (incomingPotion == null || incomingPotion.FinalSpectrum == null || ActiveZones.Count == 0)
            {
                return false;
            }
            List<EssenceChannelValue> inCh = incomingPotion.FinalSpectrum.GetSortedChannels();
            if (inCh.Count == 0) return false;
            EssenceType inElem = inCh[0].Essence;

            bool triggeredAny = false;
            for (int i = ActiveZones.Count - 1; i >= 0; i--)
            {
                AlchemicalGroundZone zone = ActiveZones[i];
                if (zone == null || zone._consumedByReaction || zone._potion == null) continue;
                float hitReach = zone._radius + impactRadius;
                Vector3 delta = zone.transform.position - impactPos;
                delta.y = 0.0f;
                if (delta.sqrMagnitude > hitReach * hitReach) continue;

                bool isIgnisIntoVenom = inElem == EssenceType.Ignis
                    && (zone._dominantElement == EssenceType.Venom || zone._potion.DeliveryForm == DeliveryForm.GasCloud);
                bool isThermalCross = (inElem == EssenceType.Ignis && zone._dominantElement == EssenceType.Cryo)
                    || (inElem == EssenceType.Cryo && zone._dominantElement == EssenceType.Ignis);

                if (isIgnisIntoVenom)
                {
                    zone.TriggerChainReaction(true);
                    triggeredAny = true;
                }
                else if (isThermalCross)
                {
                    zone.TriggerChainReaction(false);
                    triggeredAny = true;
                }
            }
            return triggeredAny;
        }

        private void TriggerChainReaction(bool ignitionBlast)
        {
            _consumedByReaction = true;
            float blastRadius = _radius * 1.45f;
            Color fxCol = ignitionBlast
                ? new Color(1.0f, 0.48f, 0.14f, 1.0f)
                : new Color(0.55f, 0.92f, 1.0f, 1.0f);

            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.PyroBlast, transform.position, 0.08f, 1.15f);
            GameFeelManager.Instance?.EmitBurst(transform.position + Vector3.up * 0.4f, fxCol, 28, 5.2f);
            GameFeelManager.Instance?.SpawnGroundRingRipple(transform.position, fxCol, blastRadius * 2.2f, 0.36f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.55f, ignitionBlast ? "IGNITION CHAIN!" : "STEAM SHOCK!", fxCol);

            if (Camera.main != null)
            {
                ThirdPersonOrbitCamera cam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                cam?.AddShake(0.16f, 0.22f);
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, blastRadius, _pulseColliderBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            _pulsedEnemies.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider col = _pulseColliderBuffer[i];
                _pulseColliderBuffer[i] = null;
                if (col == null) continue;
                EnemyCreatureAI enemy = col.GetComponentInParent<EnemyCreatureAI>();
                if (enemy == null || enemy.CurrentState == EnemyAiState.Dissolving || enemy.CurrentHealth <= 0.0f || !_pulsedEnemies.Add(enemy))
                {
                    continue;
                }
                if (ignitionBlast)
                {
                    enemy.ApplyElementalStrike(EssenceType.Venom, 24.0f);
                    enemy.ApplyElementalStrike(EssenceType.Ignis, 55.0f);
                }
                else
                {
                    enemy.ApplyElementalStrike(EssenceType.Cryo, 36.0f);
                    enemy.ApplyElementalStrike(EssenceType.Terra, 32.0f);
                }
            }
            Destroy(gameObject);
        }

        public static void SpawnZone(Vector3 worldPos, float radius, float duration, BrewedPotionResult potion)
        {
            if (!Application.isPlaying || potion == null)
            {
                return;
            }
            GameObject go = new GameObject("AlchemicalGroundZone_" + potion.DeliveryForm);
            float groundY = SampleGroundY(worldPos);
            go.transform.position = new Vector3(worldPos.x, groundY + 0.05f, worldPos.z);

            AlchemicalGroundZone zone = go.AddComponent<AlchemicalGroundZone>();
            zone._radius = Mathf.Max(1.8f, radius);
            zone._remainingDuration = Mathf.Max(2.5f, duration);
            zone._potion = potion;
            List<EssenceChannelValue> ch = potion.FinalSpectrum != null
                ? potion.FinalSpectrum.GetSortedChannels()
                : null;
            zone._dominantElement = ch != null && ch.Count > 0 ? ch[0].Essence : EssenceType.Venom;
            zone.BuildVisuals();
            AlchemySfxType spawnSfx = potion.DeliveryForm == DeliveryForm.GasCloud
                ? AlchemySfxType.ToxicHiss
                : AlchemySfxType.WaterSplash;
            AlchemyAudioManager.Instance?.PlaySfxAt(spawnSfx, go.transform.position, 0.08f, 0.85f);
        }

        private static float SampleGroundY(Vector3 worldPos)
        {
            Vector3 origin = new Vector3(worldPos.x, worldPos.y + 3.0f, worldPos.z);
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, GroundHitBuffer, 8.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider c = GroundHitBuffer[i].collider;
                if (c == null) continue;
                if (c.GetComponentInParent<EnemyCreatureAI>() != null) continue;
                if (c.GetComponentInParent<PlayerAlchemistController>() != null) continue;
                if (c.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                if (c.GetComponentInParent<AlchemicalGroundZone>() != null) continue;
                if (GroundHitBuffer[i].normal.y < 0.45f) continue;
                if (GroundHitBuffer[i].point.y > worldPos.y + 1.5f) continue;
                if (GroundHitBuffer[i].point.y > bestY)
                {
                    bestY = GroundHitBuffer[i].point.y;
                    found = true;
                }
            }
            return found ? bestY : 0.0f;
        }

        private static Material GetSharedRingMaterial()
        {
            if (_sharedRingMat != null)
            {
                return _sharedRingMat;
            }
            Shader sh = Shader.Find("AlchemyForest/GroundRingAura");
            _sharedRingIsAura = sh != null;
            if (sh == null)
            {
                sh = Shader.Find("Sprites/Default");
            }
            if (sh == null)
            {
                return null;
            }
            _sharedRingMat = new Material(sh);
            _sharedRingMat.hideFlags = HideFlags.HideAndDontSave;
            return _sharedRingMat;
        }

        private static Material GetSharedMoteMaterial()
        {
            return AlchemyVfxHelper.GetParticleMaterial(true);
        }

        private void BuildVisuals()
        {
            _zoneColor = Color.HSVToRGB(_potion != null ? _potion.DominantHue01 : 0.45f, 0.88f, 1.0f);
            _ringMpb = new MaterialPropertyBlock();

            GameObject disc = ProceduralRuntimePrimitives.CreateMeshObject("ZoneDisc", ProceduralPrimitiveKind.Quad);
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = Vector3.zero;
            disc.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            float diameter = _radius * 2.0f;
            disc.transform.localScale = new Vector3(diameter, diameter, 1.0f);
            _ringTf = disc.transform;

            _ringRenderer = disc.GetComponent<MeshRenderer>();
            Material ringMat = GetSharedRingMaterial();
            if (_ringRenderer != null && ringMat != null)
            {
                _ringRenderer.sharedMaterial = ringMat;
                _ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _ringRenderer.receiveShadows = false;
                ApplyRingProperties(1.0f);
            }

            GameObject psGo = new GameObject("ZoneMotes");
            psGo.transform.SetParent(transform, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.85f;
            main.startSize = 0.24f;
            main.startColor = new Color(_zoneColor.r, _zoneColor.g, _zoneColor.b, 0.72f);
            main.gravityModifier = -0.15f;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 24.0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _radius * 0.82f;
            shape.rotation = new Vector3(-90.0f, 0.0f, 0.0f);
            ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            if (_moteFadeGradient == null)
            {
                _moteFadeGradient = new Gradient();
                _moteFadeGradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                    new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.18f), new GradientAlphaKey(0.75f, 0.68f), new GradientAlphaKey(0.0f, 1.0f) });
            }
            colLife.color = new ParticleSystem.MinMaxGradient(_moteFadeGradient);
            ParticleSystemRenderer psr = psGo.GetComponent<ParticleSystemRenderer>();
            Material moteMat = GetSharedMoteMaterial();
            if (psr != null)
            {
                if (moteMat != null)
                {
                    psr.sharedMaterial = moteMat;
                }
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private void ApplyRingProperties(float fadeOut)
        {
            if (_ringRenderer == null || _ringMpb == null)
            {
                return;
            }
            float baseAlpha = _sharedRingIsAura ? 0.68f : 0.28f;
            Color c = new Color(_zoneColor.r, _zoneColor.g, _zoneColor.b, baseAlpha * fadeOut);
            _ringMpb.SetColor(BaseColorId, c);
            _ringMpb.SetColor(ColorId, c);
            _ringMpb.SetFloat(ProgressId, fadeOut);
            _ringMpb.SetFloat(DashCountId, 0.0f);
            _ringRenderer.SetPropertyBlock(_ringMpb);
        }

        private void Update()
        {
            if (_hub != null && !_hub.IsPlaying)
            {
                return;
            }
            float dt = Time.deltaTime;
            _remainingDuration -= dt;
            float fadeOut = Mathf.Clamp01(_remainingDuration / 0.8f);

            if (_ringTf != null)
            {
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.5f) * 0.04f;
                float scale = _radius * 2.0f * pulse * Mathf.Lerp(0.85f, 1.0f, fadeOut);
                _ringTf.localScale = new Vector3(scale, scale, 1.0f);
                ApplyRingProperties(fadeOut);
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0.0f)
            {
                _tickTimer = 0.65f;
                ApplyZonePulse();
            }

            if (_remainingDuration <= 0.0f)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyZonePulse()
        {
            if (_potion == null) return;
            int count = Physics.OverlapSphereNonAlloc(transform.position, _radius, _pulseColliderBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            _pulsedEnemies.Clear();

            for (int i = 0; i < count; i++)
            {
                Collider col = _pulseColliderBuffer[i];
                _pulseColliderBuffer[i] = null;
                if (col == null) continue;
                EnemyCreatureAI enemy = col.GetComponentInParent<EnemyCreatureAI>();
                if (enemy == null || enemy.CurrentState == EnemyAiState.Dissolving || enemy.CurrentHealth <= 0.0f || !_pulsedEnemies.Add(enemy))
                {
                    continue;
                }
                if (_potion.DeliveryForm == DeliveryForm.StickyPool)
                {
                    enemy.ApplyTemporarySlow(1.2f, 0.45f);
                }
                enemy.ApplyElementalStrike(_dominantElement, 8.0f);
            }
        }
    }
}
