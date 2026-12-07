using System.Collections;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlchemyForest.Gameplay
{
    public sealed class CauldronBrewVfxController : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int SwirlColorId = Shader.PropertyToID("_SwirlColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int WobbleAmplitudeId = Shader.PropertyToID("_WobbleAmplitude");
        private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int PrimaryHueId = Shader.PropertyToID("_PrimaryHue");
        private static readonly int SecondaryHueId = Shader.PropertyToID("_SecondaryHue");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int PetalSymmetryId = Shader.PropertyToID("_PetalSymmetry");
        private static readonly int RingModeId = Shader.PropertyToID("_RingMode");
        private static readonly int SpinSpeedId = Shader.PropertyToID("_SpinSpeed");

        private static AnimationCurve _shrinkCurve;
        private static Gradient _fadeOutGradient;

        public Renderer LiquidRenderer;
        public Renderer BrewCircleRenderer;
        public Light CauldronLight;
        public Transform CenterPoint;

        public bool IsBrewActive => _activeRoutine != null;

        private GameStateHub _hub;
        private MaterialPropertyBlock _liquidBlock;
        private MaterialPropertyBlock _circleBlock;
        private MaterialPropertyBlock _orbBlock;
        private Material _runtimeParticleMat;
        private Material _runtimeOrbMat;
        private ParticleSystem _idleSteamPs;
        private Coroutine _activeRoutine;
        private float _baseCauldronLightIntensity = 3.2f;
        private readonly List<GameObject> _activeOrbs = new List<GameObject>();

        private void Awake()
        {
            _liquidBlock = new MaterialPropertyBlock();
            _circleBlock = new MaterialPropertyBlock();
            _orbBlock = new MaterialPropertyBlock();
            if (CauldronLight == null)
            {
                Transform clTf = transform.Find("Cauldron_Glow");
                if (clTf != null)
                {
                    CauldronLight = clTf.GetComponent<Light>();
                }
            }
            if (CauldronLight != null)
            {
                _baseCauldronLightIntensity = Mathf.Max(0.2f, CauldronLight.intensity);
            }
            if (BrewCircleRenderer != null)
            {
                _circleBlock.SetFloat(ProgressId, 0.0f);
                _circleBlock.SetFloat(IntensityId, 0.0f);
                BrewCircleRenderer.SetPropertyBlock(_circleBlock);
            }
            EnsureIdleSteamSystem();
        }

        private void OnEnable()
        {
            if (_hub == null)
            {
                _hub = FindFirstObjectByType<GameStateHub>();
            }
            if (_hub != null)
            {
                _hub.OnBrewVisualRequested -= HandleBrewVisual;
                _hub.OnLiveCauldronPreview -= HandleLivePreview;
                _hub.OnBrewVisualRequested += HandleBrewVisual;
                _hub.OnLiveCauldronPreview += HandleLivePreview;
            }
            if (_idleSteamPs != null && !_idleSteamPs.isPlaying)
            {
                _idleSteamPs.Play();
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnBrewVisualRequested -= HandleBrewVisual;
                _hub.OnLiveCauldronPreview -= HandleLivePreview;
            }
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
                CleanupActiveOrbs();
                ResetBrewCircleImmediate();
                if (CauldronLight != null)
                {
                    CauldronLight.intensity = _baseCauldronLightIntensity;
                }
                SetIdleSteamActive(false, Color.clear, Color.clear);
            }
        }

        private void OnDestroy()
        {
            CleanupActiveOrbs();
            if (_runtimeParticleMat != null)
            {
                DestroySafe(_runtimeParticleMat);
                _runtimeParticleMat = null;
            }
            if (_runtimeOrbMat != null)
            {
                DestroySafe(_runtimeOrbMat);
                _runtimeOrbMat = null;
            }
        }

        private void HandleLivePreview(Color primary, Color secondary, float wobbleAmp)
        {
            if (_activeRoutine != null)
            {
                return;
            }
            UpdateLiquidAppearance(primary, secondary, wobbleAmp, 1.55f);
            if (CauldronLight != null)
            {
                CauldronLight.color = primary;
            }
            if (_idleSteamPs != null)
            {
                Color c1 = new Color(primary.r, primary.g, primary.b, 0.30f);
                Color c2 = new Color(secondary.r, secondary.g, secondary.b, 0.22f);
                ParticleSystem.MainModule main = _idleSteamPs.main;
                main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
                ParticleSystem.EmissionModule em = _idleSteamPs.emission;
                em.rateOverTime = Mathf.Clamp(7.0f + wobbleAmp * 120.0f, 7.0f, 12.0f);
            }
        }

        private void HandleBrewVisual(BrewedPotionResult result)
        {
            PlayBrewSequence(result);
        }

        public void PlayBrewSequence(BrewedPotionResult result)
        {
            if (result == null) return;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            CleanupActiveOrbs();
            _activeRoutine = StartCoroutine(BrewSequenceRoutine(result));
        }

        private void CleanupActiveOrbs()
        {
            for (int i = 0; i < _activeOrbs.Count; i++)
            {
                if (_activeOrbs[i] != null)
                {
                    DestroySafe(_activeOrbs[i]);
                }
            }
            _activeOrbs.Clear();
        }

        private void ResetBrewCircleImmediate()
        {
            if (BrewCircleRenderer == null) return;
            if (_circleBlock == null) _circleBlock = new MaterialPropertyBlock();
            _circleBlock.SetFloat(ProgressId, 0.0f);
            _circleBlock.SetFloat(IntensityId, 0.0f);
            BrewCircleRenderer.SetPropertyBlock(_circleBlock);
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private Material GetParticleMaterial()
        {
            Material shared = AlchemyVfxHelper.GetParticleMaterial(true);
            if (shared != null)
            {
                return shared;
            }
            if (_runtimeParticleMat == null)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s != null)
                {
                    _runtimeParticleMat = new Material(s);
                    _runtimeParticleMat.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            return _runtimeParticleMat;
        }

        private Material GetOrbMaterial()
        {
            if (_runtimeOrbMat != null)
            {
                return _runtimeOrbMat;
            }
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null)
            {
                _runtimeOrbMat = new Material(s);
                _runtimeOrbMat.name = "M_CauldronBrewOrb";
                _runtimeOrbMat.hideFlags = HideFlags.HideAndDontSave;
                return _runtimeOrbMat;
            }
            Material trailFallback = AlchemyVfxHelper.GetCleanUnlitTrailMaterial();
            if (trailFallback != null)
            {
                return trailFallback;
            }
            return GetParticleMaterial();
        }

        private void EnsureIdleSteamSystem()
        {
            if (_idleSteamPs != null)
            {
                return;
            }
            GameObject steamGo = new GameObject("CauldronIdleSteam");
            steamGo.transform.SetParent(transform, false);
            steamGo.transform.localPosition = CenterPoint != null ? CenterPoint.localPosition : new Vector3(0.0f, 0.82f, 0.0f);

            _idleSteamPs = steamGo.AddComponent<ParticleSystem>();
            _idleSteamPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _idleSteamPs.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.5f);
            main.startSpeed = 0.34f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
            main.gravityModifier = -0.10f;
            main.maxParticles = 48;

            ParticleSystem.EmissionModule em = _idleSteamPs.emission;
            em.rateOverTime = 7.0f;

            ParticleSystem.ShapeModule shape = _idleSteamPs.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.34f;
            shape.rotation = new Vector3(-90.0f, 0.0f, 0.0f);

            ParticleSystem.SizeOverLifetimeModule sol = _idleSteamPs.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, new AnimationCurve(new Keyframe(0.0f, 0.60f), new Keyframe(1.0f, 1.45f)));

            ParticleSystem.ColorOverLifetimeModule colLife = _idleSteamPs.colorOverLifetime;
            colLife.enabled = true;
            Gradient fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.20f), new GradientAlphaKey(0.65f, 0.65f), new GradientAlphaKey(0.0f, 1.0f) });
            colLife.color = new ParticleSystem.MinMaxGradient(fadeGrad);

            ParticleSystemRenderer psr = steamGo.GetComponent<ParticleSystemRenderer>();
            Material steamMat = AlchemyVfxHelper.GetParticleMaterial(false);
            if (psr != null && steamMat != null)
            {
                psr.sharedMaterial = steamMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            SetIdleSteamActive(false, Color.clear, Color.clear);
            _idleSteamPs.Play();
        }

        private void SetIdleSteamActive(bool brewing, Color primary, Color secondary)
        {
            if (_idleSteamPs == null)
            {
                return;
            }
            ParticleSystem.MainModule main = _idleSteamPs.main;
            ParticleSystem.EmissionModule em = _idleSteamPs.emission;
            if (brewing)
            {
                main.startSpeed = 0.68f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(primary.r, primary.g, primary.b, 0.36f),
                    new Color(secondary.r, secondary.g, secondary.b, 0.28f));
                em.rateOverTime = 16.0f;
            }
            else
            {
                main.startSpeed = 0.34f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.46f, 0.88f, 0.82f, 0.30f),
                    new Color(0.68f, 0.92f, 0.84f, 0.22f));
                em.rateOverTime = 7.0f;
            }
        }

        private IEnumerator BrewSequenceRoutine(BrewedPotionResult result)
        {
            AlchemyVfxProfile vfx = result.VfxProfile ?? new AlchemyVfxProfile
            {
                PrimaryHue01 = result.DominantHue01,
                SecondaryHue01 = (result.DominantHue01 + 0.35f) % 1.0f,
                BurstEnergy = 1.0f,
                RingStyle = ArcaneRingStyle.HarmonicMandala,
                Motif = ElementalMotif.AetherOrbs,
                PetalSymmetry = 8
            };

            Color primaryCol = Color.HSVToRGB(vfx.PrimaryHue01, 0.85f, 1.0f);
            Color secondaryCol = Color.HSVToRGB(vfx.SecondaryHue01, 0.85f, 1.0f);
            Vector3 center = CenterPoint != null ? CenterPoint.position : transform.position + new Vector3(0.0f, 0.78f, 0.0f);

            SetIdleSteamActive(true, primaryCol, secondaryCol);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CauldronBubble, 0.08f);

            CleanupActiveOrbs();
            if (_orbBlock == null) _orbBlock = new MaterialPropertyBlock();
            List<Vector3> p0List = new List<Vector3>();
            List<Vector3> p1List = new List<Vector3>();
            List<Vector3> p2List = new List<Vector3>();

            Material sharedOrbMat = GetOrbMaterial();
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(ang) * 1.45f, 0.55f, Mathf.Sin(ang) * 1.45f);
                Vector3 p1 = center + new Vector3(Mathf.Cos(ang + 1.1f) * 1.1f, 1.25f, Mathf.Sin(ang + 1.1f) * 1.1f);
                Vector3 p2 = center + new Vector3(Mathf.Cos(ang + 2.2f) * 0.4f, 0.95f, Mathf.Sin(ang + 2.2f) * 0.4f);
                GameObject orb = ProceduralRuntimePrimitives.CreateMeshObject("BrewOrb_" + i, ProceduralPrimitiveKind.Sphere);
                orb.transform.localScale = Vector3.one * 0.14f;
                orb.transform.position = p0;
                Renderer orbRen = orb.GetComponent<Renderer>();
                if (orbRen != null)
                {
                    if (sharedOrbMat != null)
                    {
                        orbRen.sharedMaterial = sharedOrbMat;
                    }
                    orbRen.shadowCastingMode = ShadowCastingMode.Off;
                    orbRen.receiveShadows = false;
                    Color orbCol = i % 2 == 0 ? primaryCol : secondaryCol;
                    _orbBlock.Clear();
                    _orbBlock.SetColor(BaseColorId, orbCol);
                    _orbBlock.SetColor(ColorId, orbCol);
                    _orbBlock.SetColor(EmissionColorId, orbCol * 1.4f);
                    orbRen.SetPropertyBlock(_orbBlock);
                }
                _activeOrbs.Add(orb);
                p0List.Add(p0);
                p1List.Add(p1);
                p2List.Add(p2);
            }

            float stage1 = 0.95f;
            float t = 0.0f;
            while (t < stage1)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stage1);
                for (int i = 0; i < _activeOrbs.Count; i++)
                {
                    if (_activeOrbs[i] != null)
                    {
                        _activeOrbs[i].transform.position = EvaluateCubicBezier(p0List[i], p1List[i], p2List[i], center, u);
                        _activeOrbs[i].transform.localScale = Vector3.one * Mathf.Lerp(0.14f, 0.04f, u);
                    }
                }
                UpdateBrewCircle(vfx, u, Mathf.Lerp(0.2f, 1.85f, u), u);
                yield return null;
            }

            CleanupActiveOrbs();

            UpdateLiquidAppearance(primaryCol, secondaryCol, 0.042f, 2.2f);
            SpawnMotifParticles(center, primaryCol, secondaryCol, vfx);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.CauldronBubble, 0.10f);

            float burstEnergy = Mathf.Max(0.5f, vfx.BurstEnergy);
            float peakIntensity = 6.5f * burstEnergy;
            float stage2 = 0.85f;
            t = 0.0f;
            while (t < stage2)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stage2);
                if (CauldronLight != null)
                {
                    CauldronLight.color = Color.Lerp(CauldronLight.color, primaryCol, 0.25f);
                    CauldronLight.intensity = Mathf.Lerp(_baseCauldronLightIntensity, peakIntensity, u);
                }
                UpdateBrewCircle(vfx, 1.0f, 1.9f + Mathf.Sin(u * Mathf.PI) * 0.9f, 1.0f);
                yield return null;
            }

            SpawnClimaxBurst(center, primaryCol, secondaryCol, vfx);
            AlchemyAudioManager.Instance?.PlaySfx(vfx.RingStyle == ArcaneRingStyle.ChaosFracture ? AlchemySfxType.PotionSplash : AlchemySfxType.DiscoveryFanfare, 0.04f);
            if (Camera.main != null)
            {
                ThirdPersonOrbitCamera cam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                cam?.AddShake(0.12f, 0.18f);
            }

            float stage3 = 1.15f;
            t = 0.0f;
            while (t < stage3)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / stage3);
                float fade = 1.0f - u;
                UpdateBrewCircle(vfx, fade, fade * 2.2f, 1.0f);
                if (CauldronLight != null) CauldronLight.intensity = Mathf.Lerp(peakIntensity, _baseCauldronLightIntensity, u);
                UpdateLiquidAppearance(primaryCol, secondaryCol, Mathf.Lerp(0.042f, 0.025f, u), Mathf.Lerp(2.2f, 1.45f, u));
                yield return null;
            }

            UpdateBrewCircle(vfx, 0.0f, 0.0f, 0.0f);
            SetIdleSteamActive(false, Color.clear, Color.clear);
            _activeRoutine = null;
        }

        private void UpdateBrewCircle(AlchemyVfxProfile vfx, float progress, float intensity, float alphaScale)
        {
            if (BrewCircleRenderer == null || vfx == null) return;
            if (_circleBlock == null) _circleBlock = new MaterialPropertyBlock();
            _circleBlock.SetFloat(PrimaryHueId, vfx.PrimaryHue01);
            _circleBlock.SetFloat(SecondaryHueId, vfx.SecondaryHue01);
            _circleBlock.SetFloat(ProgressId, progress);
            _circleBlock.SetFloat(IntensityId, intensity * alphaScale);
            _circleBlock.SetFloat(PetalSymmetryId, vfx.PetalSymmetry);
            _circleBlock.SetFloat(RingModeId, (float)(int)vfx.RingStyle);
            _circleBlock.SetFloat(SpinSpeedId, vfx.RingStyle == ArcaneRingStyle.ParadoxVortex ? -3.2f : 1.8f);
            BrewCircleRenderer.SetPropertyBlock(_circleBlock);
        }

        private void UpdateLiquidAppearance(Color primary, Color secondary, float wobbleAmp, float glow)
        {
            if (LiquidRenderer == null) return;
            if (_liquidBlock == null) _liquidBlock = new MaterialPropertyBlock();
            _liquidBlock.SetColor(BaseColorId, primary);
            _liquidBlock.SetColor(DeepColorId, primary * 0.28f);
            _liquidBlock.SetColor(SwirlColorId, secondary);
            _liquidBlock.SetColor(RimColorId, Color.Lerp(primary, Color.white, 0.55f));
            _liquidBlock.SetFloat(WobbleAmplitudeId, wobbleAmp);
            _liquidBlock.SetFloat(GlowIntensityId, glow);
            LiquidRenderer.SetPropertyBlock(_liquidBlock);
        }

        private static void ConfigureFadeAndShrink(ParticleSystem ps)
        {
            if (_shrinkCurve == null)
            {
                _shrinkCurve = new AnimationCurve(new Keyframe(0.0f, 1.0f), new Keyframe(1.0f, 0.1f));
            }
            if (_fadeOutGradient == null)
            {
                _fadeOutGradient = new Gradient();
                _fadeOutGradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                    new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.12f), new GradientAlphaKey(0.8f, 0.65f), new GradientAlphaKey(0.0f, 1.0f) });
            }
            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, _shrinkCurve);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_fadeOutGradient);
        }

        private void SpawnMotifParticles(Vector3 pos, Color primary, Color secondary, AlchemyVfxProfile vfx)
        {
            GameObject go = new GameObject("BrewMotifVfx");
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material particleMat = GetParticleMaterial();
            if (particleMat != null) psr.sharedMaterial = particleMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            ParticleSystem.MainModule main = ps.main;
            main.duration = 1.6f;
            main.loop = false;
            main.startLifetime = 1.1f;
            main.startSpeed = vfx.RingStyle == ArcaneRingStyle.ParadoxVortex ? -1.8f : 2.6f;
            main.startSize = vfx.Motif == ElementalMotif.TerraRunes ? 0.24f : 0.17f;
            main.startColor = new ParticleSystem.MinMaxGradient(primary, secondary);
            main.gravityModifier = vfx.Motif == ElementalMotif.EmberSparks || vfx.Motif == ElementalMotif.AetherOrbs ? -0.35f : 0.2f;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 28.0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = vfx.RingStyle == ArcaneRingStyle.ParadoxVortex ? 1.1f : 0.42f;
            shape.rotation = new Vector3(-90.0f, 0.0f, 0.0f);

            ConfigureFadeAndShrink(ps);
            ps.Play();
            Destroy(go, 2.8f);
        }

        private void SpawnClimaxBurst(Vector3 pos, Color primary, Color secondary, AlchemyVfxProfile vfx)
        {
            GameObject go = new GameObject("BrewClimaxBurst");
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material particleMat = GetParticleMaterial();
            if (particleMat != null) psr.sharedMaterial = particleMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = vfx.RingStyle == ArcaneRingStyle.ChaosFracture ? 0.9f : 1.3f;
            main.startSpeed = vfx.RingStyle == ArcaneRingStyle.ChaosFracture ? 5.2f : 3.6f;
            main.startSize = 0.22f;
            main.startColor = vfx.RingStyle == ArcaneRingStyle.ChaosFracture
                ? new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.16f, 0.28f), primary)
                : new ParticleSystem.MinMaxGradient(primary, Color.white);
            main.gravityModifier = vfx.RingStyle == ArcaneRingStyle.ChaosFracture ? 0.55f : -0.15f;

            short burstCount = (short)Mathf.Clamp(Mathf.RoundToInt(36 * Mathf.Max(0.5f, vfx.BurstEnergy)), 8, 96);
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0.0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0.0f, burstCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;

            ConfigureFadeAndShrink(ps);
            ps.Play();
            Destroy(go, 2.2f);
        }

        private static Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1.0f - t;
            float tt = t * t;
            float uu = u * u;
            return (uu * u) * p0 + (3.0f * uu * t) * p1 + (3.0f * u * tt) * p2 + (tt * t) * p3;
        }
    }
}
