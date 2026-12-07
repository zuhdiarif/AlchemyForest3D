using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class DayNightCycleController : MonoBehaviour
    {
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        private static readonly int SunHaloIntensityId = Shader.PropertyToID("_SunHaloIntensity");
        private static readonly int NightFactorId = Shader.PropertyToID("_NightFactor");
        private static readonly int MoonDirectionId = Shader.PropertyToID("_MoonDirection");
        private static readonly int MoonColorId = Shader.PropertyToID("_MoonColor");
        private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
        private static readonly int StarIntensityId = Shader.PropertyToID("_StarIntensity");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private struct TrackedLight
        {
            public Light Light;
            public float BaseIntensity;
            public float Phase;
        }

        private struct WindowSlot
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public bool UsesEmission;
        }

        public float DayDurationSeconds = 240.0f;

        public int DayNumber { get; private set; } = 1;
        public float TimeOfDay01 { get; private set; } = 0.36f;
        public bool IsNight => TimeOfDay01 >= 0.76f || TimeOfDay01 < 0.22f;

        public event Action OnClockChanged;

        private GameStateHub _hub;
        private Light _sunLight;
        private TrackedLight _hearthLight;
        private TrackedLight _porchLight;
        private TrackedLight _warmFillLight;
        private TrackedLight _cauldronLight;
        private TrackedLight _lanternHutLight;
        private TrackedLight _lanternMerchantLight;
        private TrackedLight _caveLanternEntry;
        private TrackedLight _caveLanternMid;
        private TrackedLight _caveCrystalHeart;
        private TrackedLight _mireSporeGlow;
        private TrackedLight _denTwilightGlow;
        private CauldronBrewVfxController _cauldronVfx;
        private ParticleSystem _fireflies;
        private readonly List<WindowSlot> _windowSlots = new List<WindowSlot>();
        private MaterialPropertyBlock _windowMpb;
        private MaterialPropertyBlock _windowUnlitMpb;
        private bool _lightsResolved;
        private bool _duskTriggeredThisCycle;
        private float _lastBroadcastMinute = -1.0f;
        private Material _originalSkyboxMat;
        private Material _runtimeSkyboxMat;

        private void Awake()
        {
            _hub = GetComponent<GameStateHub>();
            if (_hub == null) _hub = FindFirstObjectByType<GameStateHub>();
            if (Application.isPlaying && RenderSettings.skybox != null && _runtimeSkyboxMat == null)
            {
                _originalSkyboxMat = RenderSettings.skybox;
                _runtimeSkyboxMat = new Material(_originalSkyboxMat);
                _runtimeSkyboxMat.hideFlags = HideFlags.DontSave;
                RenderSettings.skybox = _runtimeSkyboxMat;
            }
            EnsureSceneLights();
            EvaluateDayNightVisuals();
        }

        private void Start()
        {
            EnsureSceneLights();
            EvaluateDayNightVisuals();
            OnClockChanged?.Invoke();
        }

        private void Update()
        {
            if (_hub != null && !_hub.IsPlaying)
            {
                return;
            }
            if (DayDurationSeconds <= 1.0f) return;

            TimeOfDay01 += Time.deltaTime / DayDurationSeconds;
            if (TimeOfDay01 >= 1.0f)
            {
                TimeOfDay01 = Mathf.Repeat(TimeOfDay01, 1.0f);
                DayNumber++;
                _duskTriggeredThisCycle = false;
                RefreshNocturnalForest(true);
                _hub?.AdvanceDailyContract(DayNumber);
                _hub?.PostToast("A new dawn rises (Day " + DayNumber + ")!");
                OnClockChanged?.Invoke();
            }

            if (TimeOfDay01 < 0.50f)
            {
                _duskTriggeredThisCycle = false;
            }
            else if (!_duskTriggeredThisCycle && TimeOfDay01 >= 0.76f)
            {
                _duskTriggeredThisCycle = true;
                RefreshNocturnalForest(false);
            }

            EvaluateDayNightVisuals();

            float totalMinutes = Mathf.Floor(TimeOfDay01 * 24.0f * 4.0f);
            if (!Mathf.Approximately(totalMinutes, _lastBroadcastMinute))
            {
                _lastBroadcastMinute = totalMinutes;
                OnClockChanged?.Invoke();
            }
        }

        public void SetTimeState(int dayNumber, float timeOfDay01)
        {
            DayNumber = Mathf.Max(1, dayNumber);
            TimeOfDay01 = Mathf.Repeat(timeOfDay01, 1.0f);
            _duskTriggeredThisCycle = TimeOfDay01 >= 0.76f;
            if (!IsNight && _fireflies != null)
            {
                _fireflies.Clear(true);
            }
            EvaluateDayNightVisuals();
            OnClockChanged?.Invoke();
        }

        public void AdvanceToDawn()
        {
            DayNumber++;
            TimeOfDay01 = 0.26f;
            _duskTriggeredThisCycle = false;
            RefreshNocturnalForest(false);
            _hub?.AdvanceDailyContract(DayNumber);
            EvaluateDayNightVisuals();
            OnClockChanged?.Invoke();
        }

        public void PreviewTimeOfDay(int dayNumber, float timeOfDay01)
        {
            EnsureSceneLights(true);
            SetTimeState(dayNumber, timeOfDay01);
            if (_fireflies != null && IsNight)
            {
                _fireflies.Clear(true);
                _fireflies.Emit(24);
            }
        }

        public string GetPhaseLabel()
        {
            if (TimeOfDay01 >= 0.22f && TimeOfDay01 < 0.34f) return "Dawn";
            if (TimeOfDay01 >= 0.34f && TimeOfDay01 < 0.68f) return "Day";
            if (TimeOfDay01 >= 0.68f && TimeOfDay01 < 0.80f) return "Dusk";
            return "Night";
        }

        public string GetFormattedClockString()
        {
            float hoursF = Mathf.Repeat(TimeOfDay01 * 24.0f, 24.0f);
            int hour = Mathf.FloorToInt(hoursF);
            int minute = Mathf.FloorToInt((hoursF - hour) * 60.0f);
            return string.Format("Day {0}  •  {1:00}:{2:00} ({3})", DayNumber, hour, minute, GetPhaseLabel());
        }

        public void EvaluateDayNightVisuals()
        {
            if (!_lightsResolved)
            {
                EnsureSceneLights();
            }

            float angleRad = (TimeOfDay01 - 0.25f) * Mathf.PI * 2.0f;
            float sunElev = Mathf.Sin(angleRad);
            float sunHorizX = Mathf.Cos(angleRad);
            Vector3 sunDir = new Vector3(sunHorizX * 0.86f, sunElev * 0.82f, 0.42f).normalized;
            Vector3 moonDir = new Vector3(-sunHorizX * 0.82f, -sunElev * 0.78f, 0.44f).normalized;

            float dayWeight = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01((sunElev + 0.14f) / 0.56f));
            float duskPeak = Mathf.Exp(-Mathf.Pow((TimeOfDay01 - 0.73f) / 0.08f, 2.0f))
                + Mathf.Exp(-Mathf.Pow((TimeOfDay01 - 0.26f) / 0.08f, 2.0f));
            float duskWeight = Mathf.Clamp01(duskPeak) * (1.0f - dayWeight * 0.45f);
            float nightWeight = Mathf.Clamp01(1.0f - dayWeight);

            if (_sunLight != null)
            {
                Vector3 clampedSun = new Vector3(sunDir.x, Mathf.Max(0.24f, sunDir.y), sunDir.z).normalized;
                Vector3 clampedMoon = new Vector3(moonDir.x, Mathf.Max(0.28f, moonDir.y), moonDir.z).normalized;
                Vector3 keyDir = Vector3.Slerp(clampedSun, clampedMoon, nightWeight);
                _sunLight.transform.rotation = Quaternion.LookRotation(-keyDir, Vector3.up);

                Color nightKey = new Color(0.46f, 0.60f, 0.90f, 1.0f);
                Color duskKey = new Color(1.0f, 0.66f, 0.36f, 1.0f);
                Color baseKey = Color.Lerp(nightKey, AlchemyPalette.SunWarmKey, dayWeight);
                _sunLight.color = Color.Lerp(baseKey, duskKey, duskWeight * 0.72f);
                float twilightDip = 1.0f - duskWeight * 0.28f;
                _sunLight.intensity = Mathf.Lerp(0.42f, 1.48f, dayWeight) * twilightDip;
            }

            Color daySkyTop = AlchemyPalette.SkyZenith;
            Color nightSkyTop = new Color(0.05f, 0.09f, 0.22f, 1.0f);
            Color duskSkyTop = new Color(0.22f, 0.30f, 0.56f, 1.0f);
            Color skyTop = Color.Lerp(Color.Lerp(nightSkyTop, daySkyTop, dayWeight), duskSkyTop, duskWeight * 0.65f);

            Color dayHorizon = AlchemyPalette.SkyHorizon;
            Color nightHorizon = new Color(0.11f, 0.19f, 0.34f, 1.0f);
            Color duskHorizon = new Color(0.96f, 0.62f, 0.40f, 1.0f);
            Color skyHorizon = Color.Lerp(Color.Lerp(nightHorizon, dayHorizon, dayWeight), duskHorizon, duskWeight * 0.85f);

            Color dayGround = new Color(0.24f, 0.38f, 0.22f, 1.0f);
            Color nightGround = new Color(0.06f, 0.10f, 0.16f, 1.0f);
            Color skyGround = Color.Lerp(nightGround, dayGround, dayWeight);

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.20f, 0.28f, 0.44f), new Color(0.54f, 0.76f, 0.72f), dayWeight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.15f, 0.21f, 0.30f), new Color(0.36f, 0.52f, 0.36f), dayWeight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.08f, 0.12f, 0.15f), new Color(0.16f, 0.25f, 0.14f), dayWeight);

            Color dayFog = new Color(0.76f, 0.90f, 0.86f, 1.0f);
            Color nightFog = new Color(0.10f, 0.15f, 0.27f, 1.0f);
            Color duskFog = new Color(0.84f, 0.62f, 0.52f, 1.0f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(nightFog, dayFog, dayWeight), duskFog, duskWeight * 0.60f);
            RenderSettings.fogDensity = Mathf.Lerp(0.0085f, 0.0145f, nightWeight);

            Material sky = RenderSettings.skybox;
            if (sky != null)
            {
                if (sky.HasProperty(TopColorId)) sky.SetColor(TopColorId, skyTop);
                if (sky.HasProperty(HorizonColorId)) sky.SetColor(HorizonColorId, skyHorizon);
                if (sky.HasProperty(GroundColorId)) sky.SetColor(GroundColorId, skyGround);
                if (sky.HasProperty(SunColorId))
                {
                    Color sunDiscCol = Color.Lerp(new Color(0.78f, 0.88f, 1.0f), new Color(1.0f, 0.95f, 0.82f), dayWeight);
                    sky.SetColor(SunColorId, Color.Lerp(sunDiscCol, duskHorizon, duskWeight * 0.5f));
                }
                if (sky.HasProperty(SunDirectionId))
                {
                    sky.SetVector(SunDirectionId, new Vector4(sunDir.x, sunDir.y, sunDir.z, 0.0f));
                }
                if (sky.HasProperty(SunHaloIntensityId))
                {
                    sky.SetFloat(SunHaloIntensityId, Mathf.Lerp(0.14f, 0.42f, dayWeight) + duskWeight * 0.32f);
                }
                if (sky.HasProperty(NightFactorId))
                {
                    sky.SetFloat(NightFactorId, nightWeight);
                }
                if (sky.HasProperty(MoonDirectionId))
                {
                    sky.SetVector(MoonDirectionId, new Vector4(moonDir.x, moonDir.y, moonDir.z, 0.0f));
                }
                if (sky.HasProperty(MoonColorId))
                {
                    sky.SetColor(MoonColorId, Color.Lerp(new Color(0.78f, 0.86f, 0.98f, 1.0f), new Color(0.90f, 0.95f, 1.0f, 1.0f), nightWeight));
                }
                if (sky.HasProperty(CloudColorId))
                {
                    Color dayCloud = new Color(1.0f, 0.97f, 0.91f, 0.56f);
                    Color nightCloud = new Color(0.32f, 0.40f, 0.58f, 0.40f);
                    Color duskCloud = new Color(0.98f, 0.68f, 0.48f, 0.64f);
                    Color cloudCol = Color.Lerp(Color.Lerp(nightCloud, dayCloud, dayWeight), duskCloud, duskWeight * 0.72f);
                    sky.SetColor(CloudColorId, cloudCol);
                }
                if (sky.HasProperty(StarIntensityId))
                {
                    float starVis = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01((nightWeight - 0.25f) / 0.65f)) * 1.15f;
                    sky.SetFloat(StarIntensityId, starVis);
                }
            }

            UpdateTrackedLights(nightWeight, duskWeight);
            UpdateWindowGlow(nightWeight, duskWeight);

            if (_fireflies != null)
            {
                ParticleSystem.EmissionModule em = _fireflies.emission;
                em.rateOverTime = nightWeight > 0.20f ? nightWeight * 24.0f : 0.0f;
            }
        }

        private void UpdateTrackedLights(float nightWeight, float duskWeight)
        {
            float t = Application.isPlaying ? Time.time : 0.0f;
            float eveningWeight = Mathf.Clamp01(nightWeight + duskWeight * 0.65f);

            ApplyFlameFlicker(_hearthLight, t, Mathf.Lerp(1.0f, 1.52f, nightWeight));
            ApplyFlameFlicker(_porchLight, t, Mathf.Lerp(0.85f, 1.95f, eveningWeight));
            ApplyFlameFlicker(_lanternHutLight, t, Mathf.Lerp(0.35f, 1.65f, eveningWeight));
            ApplyFlameFlicker(_lanternMerchantLight, t, Mathf.Lerp(0.35f, 1.65f, eveningWeight));
            ApplyFlameFlicker(_caveLanternEntry, t, Mathf.Lerp(0.95f, 1.18f, nightWeight));
            ApplyFlameFlicker(_caveLanternMid, t, Mathf.Lerp(0.95f, 1.18f, nightWeight));

            if (_warmFillLight.Light != null)
            {
                _warmFillLight.Light.intensity = _warmFillLight.BaseIntensity * Mathf.Lerp(0.92f, 1.28f, nightWeight);
            }

            if (_cauldronVfx == null || !_cauldronVfx.IsBrewActive)
            {
                ApplyBreathingPulse(_cauldronLight, t, 1.0f);
            }
            ApplyBreathingPulse(_caveCrystalHeart, t, Mathf.Lerp(0.95f, 1.25f, nightWeight));
            ApplyBreathingPulse(_mireSporeGlow, t, Mathf.Lerp(0.80f, 1.55f, nightWeight));
            ApplyBreathingPulse(_denTwilightGlow, t, Mathf.Lerp(0.80f, 1.55f, nightWeight));
        }

        private static void ApplyFlameFlicker(TrackedLight tracked, float time, float intensityScale)
        {
            if (tracked.Light == null) return;
            float p = tracked.Phase;
            float n = Mathf.PerlinNoise(time * 2.4f + p, p * 0.73f);
            float s1 = Mathf.Sin(time * 7.4f + p * 1.9f);
            float s2 = Mathf.Sin(time * 13.1f + p * 3.3f);
            float flicker = 1.0f + (n - 0.5f) * 0.16f + s1 * 0.045f + s2 * 0.025f;
            tracked.Light.intensity = tracked.BaseIntensity * intensityScale * flicker;
        }

        private static void ApplyBreathingPulse(TrackedLight tracked, float time, float intensityScale)
        {
            if (tracked.Light == null) return;
            float p = tracked.Phase;
            float pulse = 1.0f + Mathf.Sin(time * 1.45f + p) * 0.10f + Mathf.Sin(time * 0.65f + p * 2.1f) * 0.05f;
            tracked.Light.intensity = tracked.BaseIntensity * intensityScale * pulse;
        }

        private void UpdateWindowGlow(float nightWeight, float duskWeight)
        {
            if (_windowSlots.Count == 0 || _windowMpb == null) return;
            float glowWeight = Mathf.Clamp01(nightWeight + duskWeight * 0.72f);
            Color dayEmit = new Color(0.26f, 0.20f, 0.12f, 1.0f);
            Color nightEmit = new Color(1.45f, 0.92f, 0.38f, 1.0f);
            Color emitCol = Color.Lerp(dayEmit, nightEmit, glowWeight);

            _windowMpb.SetColor(EmissionColorId, emitCol);
            if (_windowUnlitMpb != null)
            {
                _windowUnlitMpb.SetColor(BaseColorId, Color.Lerp(new Color(0.75f, 0.64f, 0.44f, 1.0f), new Color(1.0f, 0.84f, 0.46f, 1.0f), glowWeight));
            }
            for (int i = 0; i < _windowSlots.Count; i++)
            {
                WindowSlot slot = _windowSlots[i];
                if (slot.Renderer != null)
                {
                    MaterialPropertyBlock mpb = slot.UsesEmission ? _windowMpb : _windowUnlitMpb;
                    if (mpb != null)
                    {
                        slot.Renderer.SetPropertyBlock(mpb, slot.MaterialIndex);
                    }
                }
            }
        }

        private void RefreshNocturnalForest(bool midnightTick)
        {
            GatherableResourceNode[] nodes = FindObjectsByType<GatherableResourceNode>(FindObjectsSortMode.None);
            for (int i = 0; i < nodes.Length; i++)
            {
                GatherableResourceNode n = nodes[i];
                if (n == null || n.IsLiquidSource) continue;
                bool mutateMooncap = (n.ResourceId == "Mooncap" || n.ResourceId == "Moondew") && (midnightTick || i % 2 == 0);
                n.ForceRespawn(mutateMooncap);
            }

            MineableOreNode[] ores = FindObjectsByType<MineableOreNode>(FindObjectsSortMode.None);
            for (int i = 0; i < ores.Length; i++)
            {
                if (ores[i] != null) ores[i].ForceRespawn();
            }
        }

        private void EnsureSceneLights(bool forceRefresh = false)
        {
            if (_lightsResolved && !forceRefresh)
            {
                return;
            }
            _lightsResolved = true;

            if (_sunLight == null)
            {
                GameObject sunGo = GameObject.Find("Sunlight_Key");
                if (sunGo != null) _sunLight = sunGo.GetComponent<Light>();
            }

            CaptureLight("Hut_HearthGlow", 0.3f, ref _hearthLight);
            CaptureLight("Hut_PorchGlow", 1.7f, ref _porchLight);
            CaptureLight("Hut_WarmFill", 2.4f, ref _warmFillLight);
            CaptureLight("Cauldron_Glow", 3.1f, ref _cauldronLight);
            CaptureLight("LanternPost_Hut_Light", 4.2f, ref _lanternHutLight);
            if (_lanternHutLight.Light == null) CaptureChildLight("Prop_LanternPost_Hut", 4.2f, ref _lanternHutLight);
            CaptureLight("LanternPost_Merchant_Light", 5.6f, ref _lanternMerchantLight);
            if (_lanternMerchantLight.Light == null) CaptureChildLight("Prop_LanternPost_Merchant", 5.6f, ref _lanternMerchantLight);
            CaptureLight("Cave_Lantern_Entry", 6.8f, ref _caveLanternEntry);
            CaptureLight("Cave_Lantern_Mid", 7.9f, ref _caveLanternMid);
            CaptureLight("Cave_Crystal_Heart", 9.1f, ref _caveCrystalHeart);
            CaptureLight("Mire_SporeGlow", 10.4f, ref _mireSporeGlow);
            CaptureLight("Den_TwilightGlow", 11.7f, ref _denTwilightGlow);

            if (_cauldronVfx == null)
            {
                _cauldronVfx = FindFirstObjectByType<CauldronBrewVfxController>();
            }

            if (_fireflies == null)
            {
                GameObject ff = GameObject.Find("NightFireflies");
                if (ff != null) _fireflies = ff.GetComponent<ParticleSystem>();
            }
            if (_fireflies != null && (Application.isPlaying || forceRefresh))
            {
                ParticleSystemRenderer ffRen = _fireflies.GetComponent<ParticleSystemRenderer>();
                if (ffRen != null)
                {
                    Material cur = ffRen.sharedMaterial;
                    if (cur == null || (cur.shader != null && cur.shader.name == "Sprites/Default"))
                    {
                        Material softMat = AlchemyVfxHelper.GetParticleMaterial(true);
                        if (softMat != null)
                        {
                            ffRen.sharedMaterial = softMat;
                            ffRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            ffRen.receiveShadows = false;
                        }
                    }
                }
            }

            if (_windowMpb == null)
            {
                _windowMpb = new MaterialPropertyBlock();
            }
            if (_windowUnlitMpb == null)
            {
                _windowUnlitMpb = new MaterialPropertyBlock();
            }
            _windowSlots.Clear();
            CollectWindowSlots("Env_AlchemistHut", "M_WindowGlow");
            CollectWindowSlots("Prop_HutDoor", "M_WindowGlow");
            if (_windowSlots.Count == 0)
            {
                CollectWindowSlots("Env_AlchemistHut", "M_LanternGlow");
                CollectWindowSlots("Prop_HutDoor", "M_LanternGlow");
            }
        }

        private void OnDestroy()
        {
            _windowSlots.Clear();
            if (_runtimeSkyboxMat != null)
            {
                if (RenderSettings.skybox == _runtimeSkyboxMat)
                {
                    RenderSettings.skybox = _originalSkyboxMat;
                }
                Destroy(_runtimeSkyboxMat);
                _runtimeSkyboxMat = null;
            }
            _originalSkyboxMat = null;
        }

        private void CollectWindowSlots(string rootObjectName, string materialToken)
        {
            GameObject root = GameObject.Find(rootObjectName);
            if (root == null) return;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int rIdx = 0; rIdx < renderers.Length; rIdx++)
            {
                Renderer ren = renderers[rIdx];
                if (ren == null) continue;
                Material[] mats = ren.sharedMaterials;
                for (int mIdx = 0; mIdx < mats.Length; mIdx++)
                {
                    Material m = mats[mIdx];
                    if (m != null && m.name.IndexOf(materialToken, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _windowSlots.Add(new WindowSlot
                        {
                            Renderer = ren,
                            MaterialIndex = mIdx,
                            UsesEmission = m.HasProperty(EmissionColorId)
                        });
                    }
                }
            }
        }

        private static void CaptureChildLight(string parentObjectName, float phaseOffset, ref TrackedLight target)
        {
            if (target.Light != null) return;
            GameObject go = GameObject.Find(parentObjectName);
            if (go == null) return;
            Light l = go.GetComponentInChildren<Light>(true);
            if (l == null) return;
            target.Light = l;
            target.BaseIntensity = Mathf.Max(0.05f, l.intensity);
            target.Phase = phaseOffset;
        }

        private static void CaptureLight(string objectName, float phaseOffset, ref TrackedLight target)
        {
            if (target.Light != null) return;
            GameObject go = GameObject.Find(objectName);
            if (go == null) return;
            Light l = go.GetComponent<Light>();
            if (l == null) return;
            target.Light = l;
            target.BaseIntensity = Mathf.Max(0.05f, l.intensity);
            target.Phase = phaseOffset;
        }
    }
}
