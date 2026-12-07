using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class CrystallizerHeroFx : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public Light HeroLight;

        private Transform _corePivot;
        private Transform _orbitPivot;
        private Vector3 _baseCoreLocalPos = new Vector3(0.0f, 1.38f, 0.0f);
        private Renderer _coreRenderer;
        private Renderer _orbitRenderer;
        private GameObject _floorMandalaGo;
        private MeshRenderer _floorMandalaRenderer;
        private Material _floorMandalaMat;
        private MaterialPropertyBlock _floorMpb;
        private MaterialPropertyBlock _crystalMpb;
        private ParticleSystem _sparkleSystem;
        private Color _activeTint = new Color(0.32f, 0.96f, 0.92f, 1.0f);

        private void Awake()
        {
            ResolvePivots();
            EnsureHeroLight();
            EnsureFloorMandala();
            EnsureSparkles();
            _crystalMpb = new MaterialPropertyBlock();
            ApplyTintVisuals(Time.time);
        }

        private void OnDestroy()
        {
            if (_floorMandalaMat != null)
            {
                if (Application.isPlaying) Destroy(_floorMandalaMat);
                else DestroyImmediate(_floorMandalaMat);
                _floorMandalaMat = null;
            }
        }

        public void SetPreviewFormTint(DeliveryForm form)
        {
            switch (form)
            {
                case DeliveryForm.Drink:
                    _activeTint = new Color(0.22f, 0.94f, 0.56f, 1.0f);
                    break;
                case DeliveryForm.ThrowSplash:
                    _activeTint = new Color(0.98f, 0.52f, 0.18f, 1.0f);
                    break;
                case DeliveryForm.GasCloud:
                    _activeTint = new Color(0.48f, 0.96f, 0.24f, 1.0f);
                    break;
                case DeliveryForm.StickyPool:
                    _activeTint = new Color(0.98f, 0.78f, 0.20f, 1.0f);
                    break;
                case DeliveryForm.ClusterBomb:
                    _activeTint = new Color(0.98f, 0.26f, 0.36f, 1.0f);
                    break;
                case DeliveryForm.ToolCoat:
                    _activeTint = new Color(0.24f, 0.94f, 0.98f, 1.0f);
                    break;
                default:
                    _activeTint = new Color(0.32f, 0.96f, 0.92f, 1.0f);
                    break;
            }
            if (_sparkleSystem != null)
            {
                ParticleSystem.MainModule main = _sparkleSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(_activeTint, Color.Lerp(_activeTint, Color.white, 0.6f));
            }
            ApplyTintVisuals(Time.time);
        }

        private void Update()
        {
            ResolvePivots();
            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
            float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;

            if (_corePivot != null)
            {
                _corePivot.localPosition = _baseCoreLocalPos + new Vector3(0.0f, Mathf.Sin(t * 2.2f) * 0.045f, 0.0f);
                _corePivot.Rotate(Vector3.up, 38.0f * dt, Space.Self);
            }
            if (_orbitPivot != null)
            {
                _orbitPivot.localPosition = _baseCoreLocalPos + new Vector3(0.0f, Mathf.Cos(t * 1.9f) * 0.030f, 0.0f);
                _orbitPivot.Rotate(Vector3.up, -64.0f * dt, Space.Self);
            }
            ApplyTintVisuals(t);
        }

        private void ResolvePivots()
        {
            if (_corePivot == null)
            {
                Transform t = transform.Find("CrystalCorePivot");
                if (t != null)
                {
                    _corePivot = t;
                    _baseCoreLocalPos = t.localPosition;
                    _coreRenderer = t.GetComponentInChildren<Renderer>(true);
                }
            }
            if (_orbitPivot == null)
            {
                Transform t = transform.Find("OrbitShardsPivot");
                if (t != null)
                {
                    _orbitPivot = t;
                    _orbitRenderer = t.GetComponentInChildren<Renderer>(true);
                }
            }
        }

        private void EnsureHeroLight()
        {
            if (HeroLight != null) return;
            Transform existing = transform.Find("CrystallizerHeroLight");
            if (existing != null)
            {
                HeroLight = existing.GetComponent<Light>();
            }
            if (HeroLight == null)
            {
                GameObject lGo = new GameObject("CrystallizerHeroLight");
                lGo.transform.SetParent(transform, false);
                lGo.transform.localPosition = new Vector3(0.0f, 1.52f, 0.0f);
                HeroLight = lGo.AddComponent<Light>();
                HeroLight.type = LightType.Point;
                HeroLight.range = 6.8f;
                HeroLight.intensity = 2.4f;
                HeroLight.shadows = LightShadows.None;
            }
        }

        private void EnsureFloorMandala()
        {
            if (_floorMandalaGo != null) return;
            Transform existing = transform.Find("CrystallizerFloorMandala");
            if (existing != null)
            {
                _floorMandalaGo = existing.gameObject;
                _floorMandalaRenderer = _floorMandalaGo.GetComponent<MeshRenderer>();
            }
            else
            {
                _floorMandalaGo = ProceduralRuntimePrimitives.CreateMeshObject("CrystallizerFloorMandala", ProceduralPrimitiveKind.Quad);
                _floorMandalaGo.transform.SetParent(transform, false);
                _floorMandalaGo.transform.localPosition = new Vector3(0.0f, 0.04f, 0.0f);
                _floorMandalaGo.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                _floorMandalaGo.transform.localScale = new Vector3(2.9f, 2.9f, 1.0f);
                _floorMandalaRenderer = _floorMandalaGo.GetComponent<MeshRenderer>();
            }

            if (_floorMandalaRenderer != null)
            {
                if (_floorMandalaRenderer.sharedMaterial == null)
                {
                    Shader sh = Shader.Find("AlchemyForest/GroundRingAura");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null)
                    {
                        _floorMandalaMat = new Material(sh);
                        _floorMandalaMat.hideFlags = HideFlags.HideAndDontSave;
                        _floorMandalaRenderer.sharedMaterial = _floorMandalaMat;
                    }
                }
                _floorMandalaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _floorMandalaRenderer.receiveShadows = false;
            }
            _floorMpb = new MaterialPropertyBlock();
        }

        private void EnsureSparkles()
        {
            if (_sparkleSystem != null) return;
            Transform existing = transform.Find("CrystallizerSparkles");
            if (existing != null)
            {
                _sparkleSystem = existing.GetComponent<ParticleSystem>();
                return;
            }

            GameObject go = new GameObject("CrystallizerSparkles");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.0f, 1.05f, 0.0f);
            _sparkleSystem = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _sparkleSystem.main;
            main.startLifetime = 1.6f;
            main.startSpeed = 0.42f;
            main.startSize = 0.14f;
            main.gravityModifier = -0.18f;
            main.maxParticles = 48;
            main.startColor = new ParticleSystem.MinMaxGradient(_activeTint, Color.Lerp(_activeTint, Color.white, 0.6f));

            ParticleSystem.EmissionModule em = _sparkleSystem.emission;
            em.rateOverTime = 16.0f;

            ParticleSystem.ShapeModule shape = _sparkleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.48f;
            shape.rotation = new Vector3(-90.0f, 0.0f, 0.0f);

            ParticleSystem.SizeOverLifetimeModule sol = _sparkleSystem.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, new AnimationCurve(new Keyframe(0.0f, 0.3f), new Keyframe(0.4f, 1.0f), new Keyframe(1.0f, 0.0f)));

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material m = AlchemyVfxHelper.GetParticleMaterial(true);
            if (psr != null)
            {
                if (m != null) psr.sharedMaterial = m;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private void ApplyTintVisuals(float t)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);
            if (HeroLight != null)
            {
                HeroLight.color = Color.Lerp(_activeTint, new Color(1.0f, 0.88f, 0.52f, 1.0f), 0.25f);
                HeroLight.intensity = 2.15f + pulse * 0.75f;
            }
            if (_floorMandalaGo != null)
            {
                float s = 2.85f + pulse * 0.22f;
                _floorMandalaGo.transform.localScale = new Vector3(s, s, 1.0f);
            }
            if (_floorMandalaRenderer != null && _floorMpb != null)
            {
                Color c = new Color(_activeTint.r, _activeTint.g, _activeTint.b, 0.58f + pulse * 0.24f);
                _floorMpb.SetColor(BaseColorId, c);
                _floorMpb.SetColor(ColorId, c);
                _floorMpb.SetFloat(ProgressId, 0.65f + pulse * 0.35f);
                _floorMpb.SetFloat(DashCountId, 8.0f);
                _floorMandalaRenderer.SetPropertyBlock(_floorMpb);
            }
            if (_crystalMpb != null)
            {
                Color emit = _activeTint * (0.45f + pulse * 0.35f);
                _crystalMpb.SetColor(EmissionColorId, emit);
                if (_coreRenderer != null) _coreRenderer.SetPropertyBlock(_crystalMpb);
                if (_orbitRenderer != null) _orbitRenderer.SetPropertyBlock(_crystalMpb);
            }
        }
    }
}
