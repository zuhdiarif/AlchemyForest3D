using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class BezierPotionProjectile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SwirlColorId = Shader.PropertyToID("_SwirlColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly RaycastHit[] GroundHitBuffer = new RaycastHit[16];

        private static Material _sharedSubFlaskMat;

        private Vector3 _p0;
        private Vector3 _p1;
        private Vector3 _p2;
        private Vector3 _p3;
        private Vector3 _prevPos;
        private float _duration;
        private float _elapsed;
        private BrewedPotionResult _potion;
        private bool _launched;
        private bool _isSubCluster;
        private TrailRenderer _trail;
        private readonly RaycastHit[] _flightHitBuffer = new RaycastHit[16];
        private readonly Collider[] _detonateColliderBuffer = new Collider[64];
        private readonly HashSet<EnemyCreatureAI> _hitEnemies = new HashSet<EnemyCreatureAI>();
        private readonly HashSet<GatherableResourceNode> _hitHerbs = new HashSet<GatherableResourceNode>();
        private readonly HashSet<MineableOreNode> _hitOres = new HashSet<MineableOreNode>();

        public void Launch(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float duration, BrewedPotionResult potion, bool isSubCluster = false)
        {
            _p0 = p0;
            _p1 = p1;
            _p2 = p2;
            _p3 = p3;
            _prevPos = p0;
            _duration = Mathf.Max(0.2f, duration);
            _potion = potion;
            _isSubCluster = isSubCluster;
            _elapsed = 0.0f;
            _launched = true;
            transform.position = p0;

            Color tint = Color.HSVToRGB(potion != null ? potion.DominantHue01 : 0.5f, 0.85f, 1.0f);
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is TrailRenderer) continue;
                if (r.gameObject.name.IndexOf("Liquid", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    mpb.Clear();
                    mpb.SetColor(BaseColorId, tint);
                    mpb.SetColor(SwirlColorId, Color.Lerp(tint, Color.white, 0.5f));
                    r.SetPropertyBlock(mpb);
                }
            }

            SetupTrail(tint);
        }

        private void SetupTrail(Color tint)
        {
            _trail = GetComponent<TrailRenderer>();
            if (_trail == null)
            {
                _trail = gameObject.AddComponent<TrailRenderer>();
            }
            _trail.time = _isSubCluster ? 0.16f : 0.26f;
            _trail.minVertexDistance = 0.04f;
            _trail.startWidth = _isSubCluster ? 0.10f : 0.15f;
            _trail.endWidth = 0.0f;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            Material trailMat = GetSharedTrailMaterial();
            if (trailMat != null)
            {
                _trail.sharedMaterial = trailMat;
            }
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.Lerp(tint, Color.white, 0.45f), 0.0f),
                    new GradientColorKey(tint, 0.55f),
                    new GradientColorKey(tint * 0.7f, 1.0f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0.0f),
                    new GradientAlphaKey(0.45f, 0.5f),
                    new GradientAlphaKey(0.0f, 1.0f)
                });
            _trail.colorGradient = grad;
            _trail.Clear();
            _trail.emitting = true;
        }

        private static Material GetSharedTrailMaterial()
        {
            return AlchemyVfxHelper.GetCleanUnlitTrailMaterial();
        }

        private static Material GetSharedSubFlaskMaterial()
        {
            if (_sharedSubFlaskMat != null)
            {
                return _sharedSubFlaskMat;
            }
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            if (unlit == null) return null;
            _sharedSubFlaskMat = new Material(unlit);
            _sharedSubFlaskMat.hideFlags = HideFlags.HideAndDontSave;
            return _sharedSubFlaskMat;
        }

        private static Material GetSharedBurstMaterial()
        {
            return AlchemyVfxHelper.GetParticleMaterial(true);
        }

        private void Update()
        {
            if (!_launched) return;
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            Vector3 nextPos = EvaluateCubic(t);

            Vector3 seg = nextPos - _prevPos;
            float segLen = seg.magnitude;
            if (segLen > 0.001f && _elapsed > 0.03f)
            {
                int hitCount = Physics.RaycastNonAlloc(_prevPos, seg / segLen, _flightHitBuffer, segLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float bestDist = float.MaxValue;
                Vector3 impactPos = nextPos;
                bool hitSolid = false;
                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit h = _flightHitBuffer[i];
                    Collider c = h.collider;
                    if (c == null) continue;
                    if (c.transform.IsChildOf(transform)) continue;
                    if (c.GetComponentInParent<PlayerAlchemistController>() != null) continue;
                    if (c.GetComponentInParent<BezierPotionProjectile>() != null) continue;
                    if (h.distance < bestDist)
                    {
                        bestDist = h.distance;
                        impactPos = h.point + h.normal * 0.05f;
                        hitSolid = true;
                    }
                }
                if (hitSolid)
                {
                    transform.position = impactPos;
                    Detonate(impactPos);
                    return;
                }
            }

            _prevPos = nextPos;
            transform.position = nextPos;
            transform.Rotate(Vector3.up * 360.0f * Time.deltaTime + Vector3.right * 220.0f * Time.deltaTime);

            if (t >= 1.0f)
            {
                Detonate(_p3);
            }
        }

        private Vector3 EvaluateCubic(float t)
        {
            float u = 1.0f - t;
            float tt = t * t;
            float uu = u * u;
            return (uu * u) * _p0 + (3.0f * uu * t) * _p1 + (3.0f * u * tt) * _p2 + (tt * t) * _p3;
        }

        private void Detonate(Vector3 impactPoint)
        {
            _launched = false;
            if (_trail != null)
            {
                _trail.emitting = false;
            }
            float radius = 3.8f;
            if (_isSubCluster)
            {
                radius = 2.2f;
            }
            else if (_potion != null && (_potion.DeliveryForm == DeliveryForm.GasCloud || _potion.DeliveryForm == DeliveryForm.ClusterBomb))
            {
                radius = 5.4f;
            }

            AlchemySfxType impactSfx = ResolveImpactSfx(_potion);
            AlchemyAudioManager.Instance?.PlaySfxAt(impactSfx, impactPoint, 0.08f, _isSubCluster ? 0.72f : 1.0f);
            if (Camera.main != null)
            {
                ThirdPersonOrbitCamera cam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                cam?.AddShake(0.09f, 0.14f);
            }
            SpawnImpactBurst(impactPoint, radius);
            Color ringTint = Color.HSVToRGB(_potion != null ? _potion.DominantHue01 : 0.5f, 0.88f, 1.0f);
            GameFeelManager.Instance?.SpawnGroundRingRipple(impactPoint, ringTint, radius * 2.0f, 0.28f);
            if (!_isSubCluster)
            {
                AlchemicalGroundZone.TryTriggerCrossReaction(impactPoint, radius, _potion);
            }

            int hitCount = Physics.OverlapSphereNonAlloc(impactPoint, radius, _detonateColliderBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            _hitEnemies.Clear();
            _hitHerbs.Clear();
            _hitOres.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _detonateColliderBuffer[i];
                _detonateColliderBuffer[i] = null;
                if (hit == null) continue;
                EnemyCreatureAI enemy = hit.GetComponentInParent<EnemyCreatureAI>();
                if (enemy != null && _potion != null && enemy.CurrentState != EnemyAiState.Dissolving && enemy.CurrentHealth > 0.0f && _hitEnemies.Add(enemy))
                {
                    enemy.ApplyPotionEffects(_potion);
                }

                GatherableResourceNode herb = hit.GetComponentInParent<GatherableResourceNode>();
                if (herb != null && _potion != null && HasMutagenEffect(_potion) && _hitHerbs.Add(herb))
                {
                    herb.ApplyMutagen();
                }

                MineableOreNode ore = hit.GetComponentInParent<MineableOreNode>();
                if (ore != null && _potion != null && HasBlastEffect(_potion) && _hitOres.Add(ore))
                {
                    ore.ApplyExplosivePotion();
                }
            }

            if (_potion != null)
            {
                if (_potion.DeliveryForm == DeliveryForm.GasCloud || _potion.DeliveryForm == DeliveryForm.StickyPool)
                {
                    AlchemicalGroundZone.SpawnZone(impactPoint, radius * 0.72f, 6.5f, _potion);
                }
                else if (_potion.DeliveryForm == DeliveryForm.ClusterBomb && !_isSubCluster)
                {
                    SpawnSubClusters(impactPoint);
                }
            }

            Destroy(gameObject);
        }

        private void SpawnSubClusters(Vector3 center)
        {
            Material sharedMat = GetSharedSubFlaskMaterial();
            Color col = Color.HSVToRGB(_potion != null ? _potion.DominantHue01 : 0.08f, 0.90f, 1.0f);
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, col);
            mpb.SetColor(ColorId, col);

            for (int i = 0; i < 3; i++)
            {
                float ang = (i * 120.0f + UnityEngine.Random.Range(-18.0f, 18.0f)) * Mathf.Deg2Rad;
                Vector3 rawTarget = center + new Vector3(Mathf.Cos(ang) * 3.0f, 0.0f, Mathf.Sin(ang) * 3.0f);
                Vector3 subTarget = new Vector3(rawTarget.x, SampleGroundY(rawTarget, center.y), rawTarget.z);
                GameObject subGo = ProceduralRuntimePrimitives.CreateMeshObject("ClusterSubFlask", ProceduralPrimitiveKind.Sphere);
                subGo.transform.localScale = Vector3.one * 0.22f;
                MeshRenderer mr = subGo.GetComponent<MeshRenderer>();
                if (mr != null && sharedMat != null)
                {
                    mr.sharedMaterial = sharedMat;
                    mr.SetPropertyBlock(mpb);
                }
                BezierPotionProjectile sub = subGo.AddComponent<BezierPotionProjectile>();

                Vector3 s0 = center + Vector3.up * 0.35f;
                Vector3 s1 = Vector3.Lerp(s0, subTarget, 0.35f) + Vector3.up * 1.45f;
                Vector3 s2 = Vector3.Lerp(s0, subTarget, 0.70f) + Vector3.up * 1.10f;
                sub.Launch(s0, s1, s2, subTarget, 0.38f, _potion, true);
            }
        }

        private static float SampleGroundY(Vector3 targetPos, float fallbackY)
        {
            Vector3 origin = new Vector3(targetPos.x, fallbackY + 3.0f, targetPos.z);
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
                if (GroundHitBuffer[i].normal.y < 0.45f) continue;
                if (GroundHitBuffer[i].point.y > fallbackY + 1.5f) continue;
                if (GroundHitBuffer[i].point.y > bestY)
                {
                    bestY = GroundHitBuffer[i].point.y;
                    found = true;
                }
            }
            return found ? bestY : fallbackY;
        }

        private void SpawnImpactBurst(Vector3 pos, float radius)
        {
            GameObject go = new GameObject("PotionImpactVfx");
            go.transform.position = pos + Vector3.up * 0.25f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material burstMat = GetSharedBurstMaterial();
            if (psr != null)
            {
                if (burstMat != null)
                {
                    psr.sharedMaterial = burstMat;
                }
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            Color col = Color.HSVToRGB(_potion != null ? _potion.DominantHue01 : 0.5f, 0.88f, 1.0f);
            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = 0.75f;
            main.startSpeed = radius * 1.15f;
            main.startSize = 0.22f;
            main.startColor = new ParticleSystem.MinMaxGradient(col, Color.white);
            main.gravityModifier = 0.35f;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0.0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0.0f, 34) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.35f;

            ps.Play();
            Destroy(go, 1.8f);
        }

        private static bool HasMutagenEffect(BrewedPotionResult potion)
        {
            if (potion == null)
            {
                return false;
            }
            if (potion.Effects != null)
            {
                foreach (PotionEffectEntry e in potion.Effects)
                {
                    if (e == null) continue;
                    if (string.Equals(e.EffectId, "MutagenSplash", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.EffectId, "PolymorphFrog", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return potion.FinalSpectrum != null && potion.FinalSpectrum.Get(EssenceType.Flux) >= 12.0f;
        }

        private static AlchemySfxType ResolveImpactSfx(BrewedPotionResult potion)
        {
            if (potion == null)
            {
                return AlchemySfxType.PotionSplash;
            }
            bool hasBlast = false;
            bool hasFreeze = false;
            bool hasToxic = false;
            if (potion.Effects != null)
            {
                for (int i = 0; i < potion.Effects.Count; i++)
                {
                    PotionEffectEntry e = potion.Effects[i];
                    if (e == null) continue;
                    if (string.Equals(e.EffectId, "PyroBlast", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(e.EffectId, "ThermalShatter", StringComparison.OrdinalIgnoreCase))
                    {
                        hasBlast = true;
                    }
                    else if (string.Equals(e.EffectId, "CryoFreeze", StringComparison.OrdinalIgnoreCase))
                    {
                        hasFreeze = true;
                    }
                    else if (string.Equals(e.EffectId, "ToxicCloud", StringComparison.OrdinalIgnoreCase))
                    {
                        hasToxic = true;
                    }
                }
            }
            if (hasBlast)
            {
                return AlchemySfxType.PyroBlast;
            }
            if (hasFreeze)
            {
                return AlchemySfxType.CryoFreeze;
            }
            if (hasToxic || (potion.FinalSpectrum != null && potion.FinalSpectrum.Get(EssenceType.Venom) >= 15.0f))
            {
                return AlchemySfxType.ToxicHiss;
            }
            return AlchemySfxType.PotionSplash;
        }

        private static bool HasBlastEffect(BrewedPotionResult potion)
        {
            if (potion == null || potion.Effects == null)
            {
                return false;
            }
            foreach (PotionEffectEntry e in potion.Effects)
            {
                if (e == null) continue;
                if (string.Equals(e.EffectId, "PyroBlast", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(e.EffectId, "ThermalShatter", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(e.EffectId, "ToxicCloud", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
