using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public enum AlchemySfxType
    {
        UiClick = 0,
        GatherChime = 1,
        MineClink = 2,
        Footstep = 3,
        WaterSplash = 4,
        MortarThud = 5,
        BellowsWhoosh = 6,
        CrystalChime = 7,
        CauldronBubble = 8,
        DiscoveryFanfare = 9,
        PotionDrink = 10,
        PotionThrow = 11,
        PotionSplash = 12,
        FrogRibbit = 13,
        StaffSwing = 14,
        StaffHit = 15,
        BrewCutsceneReveal = 16,
        DashWhoosh = 17,
        EnemyTelegraph = 18,
        LootMagnet = 19,
        QuestComplete = 20,
        RestChime = 21,
        PageFlip = 22,
        CryoFreeze = 23,
        PyroBlast = 24,
        ToxicHiss = 25,
        PlayerHurt = 26,
        PlayerJump = 27,
        EnemyDissolve = 28,
        UiHover = 29,
        ActionDenied = 30,
        CoinClink = 31,
        DoorCreak = 32,
        ChargePulse = 33,
        FootstepWood = 34,
        FootstepStone = 35,
        FootstepMud = 36,
        ArmorClang = 37
    }

    public sealed class AlchemyAudioManager : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private const int Pool2DSize = 6;
        private const int Pool3DSize = 4;
        private const float AmbientBaseGain = 0.45f;
        private const float CombatBaseGain = 0.34f;
        private const float CrossfadeRate = 1.4f;
        private const float PrefSaveDelay = 0.35f;

        public const string PrefMusicVolumeKey = "AlchemyForest_MusicVolume";
        public const string PrefSfxVolumeKey = "AlchemyForest_SfxVolume";

        private static readonly string[] BiomeStemNames =
        {
            "Woodland",
            "Cottage",
            "Creek",
            "Cavern",
            "NightMire"
        };

        public float MusicVolume = 0.35f;
        public float SfxVolume = 0.80f;

        private readonly Dictionary<AlchemySfxType, AudioClip> _clips = new Dictionary<AlchemySfxType, AudioClip>(40);
        private AudioSource[] _sfxPool2D;
        private AudioSource[] _sfxPool3D;
        private long[] _pool2DUseSeq;
        private long[] _pool3DUseSeq;
        private long _voiceSeq;

        private AudioSource[] _biomeSources;
        private AudioClip[] _biomeClips;
        private float[] _biomeWeights;
        private AudioSource _combatSource;
        private AudioClip _combatClip;
        private float _combatWeight;

        private GameStateHub _hub;
        private DayNightCycleController _dayNight;
        private Transform _playerTransform;
        private bool _prefsDirty;
        private float _prefSaveTimer;

        public static AlchemyAudioManager Instance { get; private set; }

        public int Pool2DVoiceCount => _sfxPool2D != null ? _sfxPool2D.Length : 0;
        public int Pool3DVoiceCount => _sfxPool3D != null ? _sfxPool3D.Length : 0;
        public string ActiveBiomeAmbience { get; private set; } = "Woodland";
        public float CurrentDuckMultiplier { get; private set; } = 1.0f;
        public bool IsCombatTensionActive { get; private set; }

        private void Awake()
        {
            Instance = this;
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolumeKey, MusicVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolumeKey, SfxVolume));

            InitializeVoicePools();
            InitializeAmbientStems();
            BuildAllClips();
            AssignAndStartInitialAmbience();
        }

        private void Start()
        {
            _hub = GetComponent<GameStateHub>();
            if (_hub == null)
            {
                _hub = FindFirstObjectByType<GameStateHub>();
            }
            _dayNight = GetComponent<DayNightCycleController>();
            if (_dayNight == null)
            {
                _dayNight = FindFirstObjectByType<DayNightCycleController>();
            }
            if (_playerTransform == null)
            {
                PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
                if (player != null)
                {
                    _playerTransform = player.transform;
                }
            }
            SyncInitialBiomeState();
        }

        private void OnDisable()
        {
            FlushPrefsIfDirty();
        }

        private void OnDestroy()
        {
            FlushPrefsIfDirty();
            if (Instance == this)
            {
                Instance = null;
            }
            CleanupVoicePool(_sfxPool2D, false);
            CleanupVoicePool(_sfxPool3D, true);
            _sfxPool2D = null;
            _sfxPool3D = null;
            CleanupAmbientStems();
            CleanupClipMap();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float step = dt * CrossfadeRate;

            if (_prefsDirty)
            {
                _prefSaveTimer -= dt;
                if (_prefSaveTimer <= 0.0f)
                {
                    FlushPrefsIfDirty();
                }
            }

            GameShellState shellState = _hub != null ? _hub.ShellState : GameShellState.Playing;
            bool isModalOpen = _hub != null && _hub.IsModalUiOpen;
            float targetDuck = ResolveDuckMultiplier(shellState, isModalOpen);
            CurrentDuckMultiplier = Mathf.MoveTowards(CurrentDuckMultiplier, targetDuck, step);

            bool isNight = _dayNight != null && _dayNight.IsNight;
            string targetBiome = _playerTransform != null
                ? ResolveBiomeAmbienceName(_playerTransform.position, isNight)
                : (isNight ? "NightMire" : "Woodland");
            ActiveBiomeAmbience = targetBiome;

            float ambientGain = MusicVolume * AmbientBaseGain * CurrentDuckMultiplier;
            if (_biomeSources != null && _biomeWeights != null)
            {
                for (int i = 0; i < _biomeSources.Length; i++)
                {
                    float targetW = string.Equals(BiomeStemNames[i], targetBiome, StringComparison.Ordinal) ? 1.0f : 0.0f;
                    _biomeWeights[i] = Mathf.MoveTowards(_biomeWeights[i], targetW, step);
                    UpdateStemSource(_biomeSources[i], _biomeWeights[i] * ambientGain);
                }
            }

            IsCombatTensionActive = ComputeCombatTensionActive(shellState);
            float targetCombatW = IsCombatTensionActive ? 1.0f : 0.0f;
            _combatWeight = Mathf.MoveTowards(_combatWeight, targetCombatW, step);
            UpdateStemSource(_combatSource, _combatWeight * MusicVolume * CombatBaseGain * CurrentDuckMultiplier);
        }

        internal void RegisterPlayer(Transform playerTransform)
        {
            if (playerTransform != null)
            {
                _playerTransform = playerTransform;
            }
        }

        internal void UnregisterPlayer(Transform playerTransform)
        {
            if (_playerTransform == playerTransform)
            {
                _playerTransform = null;
            }
        }

        public bool HasClip(AlchemySfxType sfxType)
        {
            return _clips.TryGetValue(sfxType, out AudioClip clip) && clip != null;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMusicVolumeKey, MusicVolume);
            _prefsDirty = true;
            _prefSaveTimer = PrefSaveDelay;
            ApplyAmbientVolumesImmediate();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVolumeKey, SfxVolume);
            _prefsDirty = true;
            _prefSaveTimer = PrefSaveDelay;
        }

        public void PlaySfx(AlchemySfxType sfxType, float pitchJitter = 0.08f, float volumeScale = 1.0f)
        {
            AlchemySfxType resolved = sfxType;
            if (resolved == AlchemySfxType.Footstep && _playerTransform != null)
            {
                resolved = ResolveFootstepSfx(_playerTransform.position);
            }
            PlaySfxCore(resolved, pitchJitter, volumeScale);
        }

        public void PlaySfxPitched(AlchemySfxType sfxType, float exactPitch, float volumeScale = 1.0f)
        {
            if (!_clips.TryGetValue(sfxType, out AudioClip clip) || clip == null)
            {
                return;
            }
            AudioSource src = AcquireVoice(_sfxPool2D, _pool2DUseSeq);
            if (src == null)
            {
                return;
            }
            PlayOnVoice(src, clip, exactPitch, volumeScale);
        }

        public void PlaySfxAt(AlchemySfxType sfxType, Vector3 worldPos, float pitchJitter = 0.08f, float volumeScale = 1.0f)
        {
            if (!_clips.TryGetValue(sfxType, out AudioClip clip) || clip == null)
            {
                return;
            }
            AudioSource src = AcquireVoice(_sfxPool3D, _pool3DUseSeq);
            if (src == null)
            {
                return;
            }
            src.transform.position = worldPos;
            float jitter = Mathf.Max(0.0f, pitchJitter);
            float pitch = 1.0f + UnityEngine.Random.Range(-jitter, jitter);
            PlayOnVoice(src, clip, pitch, volumeScale);
        }

        public void PlayFootstepForPosition(Vector3 worldPos)
        {
            PlaySfxCore(ResolveFootstepSfx(worldPos), 0.10f, 0.72f);
        }

        public static AlchemySfxType ResolveFootstepSfx(Vector3 worldPos)
        {
            if (Mathf.Abs(worldPos.x) <= 5.0f && worldPos.z >= -0.6f && worldPos.z <= 8.2f)
            {
                return AlchemySfxType.FootstepWood;
            }
            Vector2 planar = new Vector2(worldPos.x, worldPos.z);
            if (Vector2.Distance(planar, new Vector2(15.5f, -13.5f)) < 8.5f)
            {
                return AlchemySfxType.FootstepMud;
            }
            if (Vector2.Distance(planar, new Vector2(21.5f, 18.0f)) < 11.0f
                || Vector2.Distance(planar, new Vector2(10.5f, -5.8f)) < 4.5f)
            {
                return AlchemySfxType.FootstepStone;
            }
            return AlchemySfxType.Footstep;
        }

        public static string ResolveBiomeAmbienceName(Vector3 worldPos, bool isNight)
        {
            if (Mathf.Abs(worldPos.x) <= 5.2f && worldPos.z >= -0.6f && worldPos.z <= 8.4f)
            {
                return "Cottage";
            }
            Vector2 planar = new Vector2(worldPos.x, worldPos.z);
            if (Vector2.Distance(planar, new Vector2(21.5f, 18.0f)) < 11.5f)
            {
                return "Cavern";
            }
            if (Vector2.Distance(planar, new Vector2(10.5f, -5.8f)) < 6.8f)
            {
                return "Creek";
            }
            if (Vector2.Distance(planar, new Vector2(15.5f, -13.5f)) < 9.0f || isNight)
            {
                return "NightMire";
            }
            return "Woodland";
        }

        public static float ResolveDuckMultiplier(GameShellState shellState, bool isModalOpen)
        {
            if (shellState == GameShellState.Paused)
            {
                return 0.38f;
            }
            if (isModalOpen)
            {
                return 0.62f;
            }
            return 1.0f;
        }

        private void PlaySfxCore(AlchemySfxType sfxType, float pitchJitter, float volumeScale)
        {
            if (!_clips.TryGetValue(sfxType, out AudioClip clip) || clip == null)
            {
                return;
            }
            AudioSource src = AcquireVoice(_sfxPool2D, _pool2DUseSeq);
            if (src == null)
            {
                return;
            }
            float jitter = Mathf.Max(0.0f, pitchJitter);
            float pitch = 1.0f + UnityEngine.Random.Range(-jitter, jitter);
            PlayOnVoice(src, clip, pitch, volumeScale);
        }

        private void PlayOnVoice(AudioSource src, AudioClip clip, float pitch, float volumeScale)
        {
            src.Stop();
            src.clip = clip;
            src.pitch = Mathf.Clamp(pitch, 0.25f, 3.0f);
            src.volume = Mathf.Clamp01(SfxVolume * Mathf.Max(0.0f, volumeScale));
            if (src.isActiveAndEnabled)
            {
                src.Play();
            }
        }

        private AudioSource AcquireVoice(AudioSource[] pool, long[] useSeq)
        {
            if (pool == null || pool.Length == 0 || useSeq == null)
            {
                return null;
            }
            int bestFreeIdx = -1;
            long oldestFreeSeq = long.MaxValue;
            int oldestBusyIdx = -1;
            long oldestBusySeq = long.MaxValue;

            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource src = pool[i];
                if (src == null)
                {
                    continue;
                }
                if (!src.isPlaying)
                {
                    if (bestFreeIdx < 0 || useSeq[i] < oldestFreeSeq)
                    {
                        bestFreeIdx = i;
                        oldestFreeSeq = useSeq[i];
                    }
                }
                else if (oldestBusyIdx < 0 || useSeq[i] < oldestBusySeq)
                {
                    oldestBusyIdx = i;
                    oldestBusySeq = useSeq[i];
                }
            }

            int chosen = bestFreeIdx >= 0 ? bestFreeIdx : oldestBusyIdx;
            if (chosen < 0)
            {
                return null;
            }
            useSeq[chosen] = ++_voiceSeq;
            return pool[chosen];
        }

        private void InitializeVoicePools()
        {
            _sfxPool2D = new AudioSource[Pool2DSize];
            _pool2DUseSeq = new long[Pool2DSize];
            for (int i = 0; i < Pool2DSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0.0f;
                _sfxPool2D[i] = src;
            }

            _sfxPool3D = new AudioSource[Pool3DSize];
            _pool3DUseSeq = new long[Pool3DSize];
            for (int i = 0; i < Pool3DSize; i++)
            {
                GameObject voiceGo = new GameObject("SfxVoice3D_" + i);
                voiceGo.transform.SetParent(transform, false);
                AudioSource src = voiceGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1.0f;
                src.minDistance = 2.5f;
                src.maxDistance = 24.0f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.dopplerLevel = 0.0f;
                _sfxPool3D[i] = src;
            }
        }

        private void InitializeAmbientStems()
        {
            int count = BiomeStemNames.Length;
            _biomeSources = new AudioSource[count];
            _biomeClips = new AudioClip[count];
            _biomeWeights = new float[count];

            for (int i = 0; i < count; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 0.0f;
                src.volume = 0.0f;
                _biomeSources[i] = src;
                _biomeWeights[i] = i == 0 ? 1.0f : 0.0f;
            }

            _combatSource = gameObject.AddComponent<AudioSource>();
            _combatSource.loop = true;
            _combatSource.playOnAwake = false;
            _combatSource.spatialBlend = 0.0f;
            _combatSource.volume = 0.0f;
            _combatWeight = 0.0f;
        }

        private void AssignAndStartInitialAmbience()
        {
            for (int i = 0; i < _biomeSources.Length; i++)
            {
                if (_biomeSources[i] != null && _biomeClips[i] != null)
                {
                    _biomeSources[i].clip = _biomeClips[i];
                }
            }
            if (_combatSource != null && _combatClip != null)
            {
                _combatSource.clip = _combatClip;
            }
            ApplyAmbientVolumesImmediate();
        }

        private void SyncInitialBiomeState()
        {
            bool isNight = _dayNight != null && _dayNight.IsNight;
            string initialBiome = _playerTransform != null
                ? ResolveBiomeAmbienceName(_playerTransform.position, isNight)
                : (isNight ? "NightMire" : "Woodland");
            ActiveBiomeAmbience = initialBiome;
            if (_biomeWeights != null)
            {
                for (int i = 0; i < _biomeWeights.Length; i++)
                {
                    _biomeWeights[i] = string.Equals(BiomeStemNames[i], initialBiome, StringComparison.Ordinal) ? 1.0f : 0.0f;
                }
            }
            ApplyAmbientVolumesImmediate();
        }

        private void ApplyAmbientVolumesImmediate()
        {
            float ambientGain = MusicVolume * AmbientBaseGain * CurrentDuckMultiplier;
            if (_biomeSources != null && _biomeWeights != null)
            {
                for (int i = 0; i < _biomeSources.Length; i++)
                {
                    UpdateStemSource(_biomeSources[i], _biomeWeights[i] * ambientGain);
                }
            }
            UpdateStemSource(_combatSource, _combatWeight * MusicVolume * CombatBaseGain * CurrentDuckMultiplier);
        }

        private static void UpdateStemSource(AudioSource src, float targetVolume)
        {
            if (src == null || src.clip == null)
            {
                return;
            }
            src.volume = targetVolume;
            if (targetVolume > 0.001f)
            {
                if (!src.isPlaying && src.isActiveAndEnabled)
                {
                    src.Play();
                }
            }
            else if (src.isPlaying)
            {
                src.Pause();
            }
        }

        private static bool ComputeCombatTensionActive(GameShellState shellState)
        {
            if (shellState == GameShellState.Title)
            {
                return false;
            }
            List<EnemyCreatureAI> enemies = EnemyCreatureAI.ActiveEnemies;
            if (enemies == null)
            {
                return false;
            }
            int count = enemies.Count;
            for (int i = 0; i < count; i++)
            {
                EnemyCreatureAI enemy = enemies[i];
                if (enemy == null
                    || enemy.Species == CreatureSpecies.PassiveFrog
                    || enemy.CurrentHealth <= 0.0f
                    || !enemy.gameObject.activeInHierarchy)
                {
                    continue;
                }
                EnemyAiState st = enemy.CurrentState;
                if (st == EnemyAiState.Chase
                    || st == EnemyAiState.Attack
                    || st == EnemyAiState.AttackWindup
                    || st == EnemyAiState.AttackRecovery)
                {
                    return true;
                }
            }
            return false;
        }

        private void FlushPrefsIfDirty()
        {
            if (_prefsDirty)
            {
                _prefsDirty = false;
                PlayerPrefs.Save();
            }
        }

        private void CleanupVoicePool(AudioSource[] pool, bool destroyChildGameObjects)
        {
            if (pool == null)
            {
                return;
            }
            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource src = pool[i];
                pool[i] = null;
                if (src == null)
                {
                    continue;
                }
                src.Stop();
                src.clip = null;
                if (Application.isPlaying)
                {
                    if (destroyChildGameObjects)
                    {
                        GameObject childGo = src.gameObject;
                        if (childGo != null && childGo != gameObject)
                        {
                            Destroy(childGo);
                        }
                    }
                    else
                    {
                        Destroy(src);
                    }
                }
            }
        }

        private void CleanupAmbientStems()
        {
            if (_biomeSources != null)
            {
                for (int i = 0; i < _biomeSources.Length; i++)
                {
                    AudioSource src = _biomeSources[i];
                    _biomeSources[i] = null;
                    if (src != null)
                    {
                        src.Stop();
                        src.clip = null;
                        if (Application.isPlaying)
                        {
                            Destroy(src);
                        }
                    }
                }
                _biomeSources = null;
            }
            if (_biomeClips != null)
            {
                for (int i = 0; i < _biomeClips.Length; i++)
                {
                    DestroyObjectSafe(_biomeClips[i]);
                    _biomeClips[i] = null;
                }
                _biomeClips = null;
            }
            if (_combatSource != null)
            {
                _combatSource.Stop();
                _combatSource.clip = null;
                if (Application.isPlaying)
                {
                    Destroy(_combatSource);
                }
                _combatSource = null;
            }
            if (_combatClip != null)
            {
                DestroyObjectSafe(_combatClip);
                _combatClip = null;
            }
        }

        private void CleanupClipMap()
        {
            foreach (KeyValuePair<AlchemySfxType, AudioClip> pair in _clips)
            {
                DestroyObjectSafe(pair.Value);
            }
            _clips.Clear();
        }

        private static void DestroyObjectSafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void BuildAllClips()
        {
            _biomeClips[0] = CreateAmbientWoodland("AmbientWoodland", 8.0f);
            _biomeClips[1] = CreateAmbientCottage("AmbientCottage", 6.0f);
            _biomeClips[2] = CreateAmbientCreek("AmbientCreek", 6.0f);
            _biomeClips[3] = CreateAmbientCavern("AmbientCavern", 6.0f);
            _biomeClips[4] = CreateAmbientNightMire("AmbientNightMire", 6.0f);
            _combatClip = CreateCombatTensionLoop("CombatTensionLoop", 6.0f);

            _clips[AlchemySfxType.UiClick] = CreateFilteredNoise("UiClick", 0.03f, 0.25f, 0.25f);
            _clips[AlchemySfxType.GatherChime] = CreateSweepTone("GatherChime", 0.14f, 680.0f, 1280.0f, 0.42f);
            _clips[AlchemySfxType.MineClink] = CreateHarmonicClink("MineClink", 0.16f, 940.0f, 1880.0f, 0.45f);
            _clips[AlchemySfxType.Footstep] = CreateFilteredNoise("Footstep", 0.06f, 0.18f, 0.55f);
            _clips[AlchemySfxType.WaterSplash] = CreateFilteredNoise("WaterSplash", 0.22f, 0.34f, 0.22f);
            _clips[AlchemySfxType.MortarThud] = CreateSweepTone("MortarThud", 0.12f, 240.0f, 95.0f, 0.50f);
            _clips[AlchemySfxType.BellowsWhoosh] = CreateFilteredNoise("BellowsWhoosh", 0.26f, 0.30f, 0.38f);
            _clips[AlchemySfxType.CrystalChime] = CreateTriad("CrystalChime", new[] { 1046.5f, 1318.5f, 1568.0f }, 0.08f, 0.35f);
            _clips[AlchemySfxType.CauldronBubble] = CreateSweepTone("CauldronBubble", 0.15f, 260.0f, 520.0f, 0.36f);
            _clips[AlchemySfxType.DiscoveryFanfare] = CreateTriad("DiscoveryFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.45f);
            _clips[AlchemySfxType.PotionDrink] = CreateSweepTone("PotionDrink", 0.24f, 420.0f, 760.0f, 0.38f);
            _clips[AlchemySfxType.PotionThrow] = CreateFilteredNoise("PotionThrow", 0.14f, 0.28f, 0.32f);
            _clips[AlchemySfxType.PotionSplash] = CreateSweepTone("PotionSplash", 0.20f, 580.0f, 190.0f, 0.45f);
            _clips[AlchemySfxType.FrogRibbit] = CreateSweepTone("FrogRibbit", 0.18f, 190.0f, 340.0f, 0.48f);
            _clips[AlchemySfxType.StaffSwing] = CreateSweepTone("StaffSwing", 0.13f, 440.0f, 145.0f, 0.38f);
            _clips[AlchemySfxType.StaffHit] = CreateHarmonicClink("StaffHit", 0.15f, 320.0f, 640.0f, 0.52f);
            _clips[AlchemySfxType.BrewCutsceneReveal] = CreateTriad("BrewCutsceneReveal", new[] { 587.33f, 739.99f, 880.0f, 1174.66f }, 0.14f, 0.48f);
            _clips[AlchemySfxType.DashWhoosh] = CreateFilteredNoise("DashWhoosh", 0.16f, 0.42f, 0.36f);
            _clips[AlchemySfxType.EnemyTelegraph] = CreateSweepTone("EnemyTelegraph", 0.22f, 220.0f, 410.0f, 0.42f);
            _clips[AlchemySfxType.LootMagnet] = CreateHarmonicClink("LootMagnet", 0.12f, 880.0f, 1320.0f, 0.38f);
            _clips[AlchemySfxType.QuestComplete] = CreateTriad("QuestComplete", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.10f, 0.46f);
            _clips[AlchemySfxType.RestChime] = CreateTriad("RestChime", new[] { 392.0f, 493.88f, 587.33f, 783.99f }, 0.16f, 0.36f);
            _clips[AlchemySfxType.PageFlip] = CreateFilteredNoise("PageFlip", 0.06f, 0.24f, 0.30f);

            _clips[AlchemySfxType.CryoFreeze] = CreateCryoFreezeClip("CryoFreeze");
            _clips[AlchemySfxType.PyroBlast] = CreatePyroBlastClip("PyroBlast");
            _clips[AlchemySfxType.ToxicHiss] = CreateToxicHissClip("ToxicHiss");
            _clips[AlchemySfxType.PlayerHurt] = CreatePlayerHurtClip("PlayerHurt");
            _clips[AlchemySfxType.PlayerJump] = CreatePlayerJumpClip("PlayerJump");
            _clips[AlchemySfxType.EnemyDissolve] = CreateEnemyDissolveClip("EnemyDissolve");
            _clips[AlchemySfxType.UiHover] = CreateUiHoverClip("UiHover");
            _clips[AlchemySfxType.ActionDenied] = CreateActionDeniedClip("ActionDenied");
            _clips[AlchemySfxType.CoinClink] = CreateCoinClinkClip("CoinClink");
            _clips[AlchemySfxType.DoorCreak] = CreateDoorCreakClip("DoorCreak");
            _clips[AlchemySfxType.ChargePulse] = CreateChargePulseClip("ChargePulse");
            _clips[AlchemySfxType.FootstepWood] = CreateFootstepWoodClip("FootstepWood");
            _clips[AlchemySfxType.FootstepStone] = CreateFootstepStoneClip("FootstepStone");
            _clips[AlchemySfxType.FootstepMud] = CreateFootstepMudClip("FootstepMud");
            _clips[AlchemySfxType.ArmorClang] = CreateArmorClangClip("ArmorClang");
        }

        private static void ApplyFadeEnvelope(float[] samples, float fadeSeconds = 0.005f)
        {
            int fadeCount = Mathf.Min(samples.Length / 3, Mathf.RoundToInt(SampleRate * fadeSeconds));
            for (int i = 0; i < fadeCount; i++)
            {
                float g = i / (float)Mathf.Max(1, fadeCount);
                samples[i] *= g;
                samples[samples.Length - 1 - i] *= g;
            }
        }

        private static float QuantizeLoopFreq(float freq, float duration)
        {
            float cycles = Mathf.Max(1.0f, Mathf.Round(freq * duration));
            return cycles / duration;
        }

        private static void FoldSeamlessTail(float[] buffer, int loopLen, int overlapLen)
        {
            for (int i = 0; i < overlapLen; i++)
            {
                float u = i / (float)Mathf.Max(1, overlapLen);
                float fadeIn = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * u);
                buffer[i] = buffer[i] * fadeIn + buffer[loopLen + i] * (1.0f - fadeIn);
            }
        }

        private static AudioClip FinalizeOneShot(string name, float[] data, float fadeSeconds = 0.005f)
        {
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.92f, 0.92f);
            }
            ApplyFadeEnvelope(data, fadeSeconds);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSweepTone(string name, float duration, float fStart, float fEnd, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            float phase = 0.0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += (2.0f * Mathf.PI * freq) / SampleRate;
                float env = (1.0f - t) * (1.0f - t);
                data[i] = Mathf.Sin(phase) * amp * env;
            }
            return FinalizeOneShot(name, data);
        }

        private static AudioClip CreateHarmonicClink(string name, float duration, float f1, float f2, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 22.0f);
                data[i] = (Mathf.Sin(2.0f * Mathf.PI * f1 * t) * 0.65f + Mathf.Sin(2.0f * Mathf.PI * f2 * t) * 0.35f) * amp * env;
            }
            return FinalizeOneShot(name, data);
        }

        private static AudioClip CreateFilteredNoise(string name, float duration, float amp, float lpCoeff)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp = 0.0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * lpCoeff;
                float env = 1.0f - t;
                data[i] = lp * amp * env;
            }
            return FinalizeOneShot(name, data);
        }

        private static AudioClip CreateTriad(string name, float[] notes, float noteStep, float amp)
        {
            float totalDur = notes.Length * noteStep + 0.25f;
            int len = Mathf.RoundToInt(SampleRate * totalDur);
            float[] data = new float[len];
            for (int n = 0; n < notes.Length; n++)
            {
                int startSample = Mathf.RoundToInt(n * noteStep * SampleRate);
                float freq = notes[n];
                for (int i = startSample; i < len; i++)
                {
                    float localT = (i - startSample) / (float)SampleRate;
                    float env = Mathf.Exp(-localT * 7.5f);
                    data[i] += Mathf.Sin(2.0f * Mathf.PI * freq * localT) * amp * 0.5f * env;
                }
            }
            return FinalizeOneShot(name, data);
        }

        private static AudioClip CreateCryoFreezeClip(string name)
        {
            float duration = 0.36f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7101);
            float[] shards = { 1760.0f, 2489.02f, 3520.0f, 4698.64f };
            float prevWhite = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float shimmer = 0.0f;
                for (int s = 0; s < shards.Length; s++)
                {
                    float onset = s * 0.018f;
                    if (t >= onset)
                    {
                        float lt = t - onset;
                        float env = Mathf.Exp(-lt * (10.5f + s * 2.2f));
                        shimmer += Mathf.Sin(2.0f * Mathf.PI * shards[s] * lt) * env * (0.24f / (1.0f + s * 0.35f));
                    }
                }
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = white - prevWhite;
                prevWhite = white;
                float crackleEnv = Mathf.Exp(-t * 14.0f) * (0.55f + 0.45f * Mathf.Sin(t * 95.0f));
                data[i] = shimmer + hp * 0.14f * crackleEnv;
            }
            return FinalizeOneShot(name, data, 0.004f);
        }

        private static AudioClip CreatePyroBlastClip(string name)
        {
            float duration = 0.44f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7202);
            float phase = 0.0f;
            float lpLow = 0.0f;
            float lpMid = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float freq = Mathf.Lerp(130.0f, 36.0f, Mathf.Pow(u, 0.55f));
                phase += (2.0f * Mathf.PI * freq) / SampleRate;
                float boomEnv = Mathf.Exp(-t * 7.2f);
                float boom = Mathf.Sin(phase) * 0.56f * boomEnv;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpLow += (white - lpLow) * 0.11f;
                lpMid += (white - lpMid) * 0.42f;
                float crackle = (lpMid - lpLow) * (rng.NextDouble() > 0.965 ? 1.8f : 0.45f);
                float roarEnv = Mathf.Exp(-t * 4.8f);
                float raw = boom + lpLow * 0.48f * roarEnv + crackle * 0.22f * Mathf.Exp(-t * 6.0f);
                data[i] = (float)Math.Tanh(raw * 1.15f) * 0.85f;
            }
            return FinalizeOneShot(name, data, 0.004f);
        }

        private static AudioClip CreateToxicHissClip(string name)
        {
            float duration = 0.36f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7303);
            float lpFast = 0.0f;
            float lpSlow = 0.0f;
            float[] bubbleStarts = { 0.03f, 0.11f, 0.19f, 0.26f };

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * 0.48f;
                lpSlow += (white - lpSlow) * 0.12f;
                float hiss = (lpFast - lpSlow) * 0.48f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.65f));

                float bubbles = 0.0f;
                for (int b = 0; b < bubbleStarts.Length; b++)
                {
                    float lt = t - bubbleStarts[b];
                    if (lt >= 0.0f && lt < 0.075f)
                    {
                        float bu = lt / 0.075f;
                        float bf = Mathf.Lerp(280.0f + b * 45.0f, 640.0f + b * 60.0f, bu);
                        bubbles += Mathf.Sin(2.0f * Mathf.PI * bf * lt) * Mathf.Sin(Mathf.PI * bu) * 0.16f;
                    }
                }
                data[i] = hiss + bubbles;
            }
            return FinalizeOneShot(name, data, 0.008f);
        }

        private static AudioClip CreatePlayerHurtClip(string name)
        {
            float duration = 0.24f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7404);
            float thudPhase = 0.0f;
            float gruntPhase = 0.0f;
            float lp = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float thudFreq = Mathf.Lerp(175.0f, 64.0f, u);
                thudPhase += (2.0f * Mathf.PI * thudFreq) / SampleRate;
                float thud = Mathf.Sin(thudPhase) * 0.45f * Mathf.Exp(-t * 16.0f);

                float gruntFreq = Mathf.Lerp(235.0f, 132.0f, u);
                gruntPhase += (2.0f * Mathf.PI * gruntFreq) / SampleRate;
                float gruntEnv = Mathf.Clamp01(t / 0.018f) * Mathf.Exp(-t * 10.5f);
                float grunt = (Mathf.Sin(gruntPhase) * 0.72f + Mathf.Sin(gruntPhase * 2.0f) * 0.28f) * 0.28f * gruntEnv;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.18f;
                float punch = lp * 0.22f * Mathf.Exp(-t * 24.0f);
                data[i] = thud + grunt + punch;
            }
            return FinalizeOneShot(name, data, 0.004f);
        }

        private static AudioClip CreatePlayerJumpClip(string name)
        {
            float duration = 0.16f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7505);
            float phase = 0.0f;
            float lpFast = 0.0f;
            float lpSlow = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float u = i / (float)len;
                float env = Mathf.Sin(Mathf.PI * u);
                float freq = Mathf.Lerp(230.0f, 510.0f, u * u);
                phase += (2.0f * Mathf.PI * freq) / SampleRate;
                float liftTone = Mathf.Sin(phase) * 0.18f * env;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * Mathf.Lerp(0.18f, 0.45f, u);
                lpSlow += (white - lpSlow) * 0.07f;
                float air = (lpFast - lpSlow) * 0.34f * env;
                data[i] = liftTone + air;
            }
            return FinalizeOneShot(name, data, 0.005f);
        }

        private static AudioClip CreateEnemyDissolveClip(string name)
        {
            float duration = 0.46f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7606);
            float[] notes = { 1174.66f, 880.0f, 659.25f, 493.88f };
            float lpFast = 0.0f;
            float lpSlow = 0.0f;

            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * 0.062f * SampleRate);
                float f = notes[n];
                for (int i = start; i < len; i++)
                {
                    float lt = (i - start) / (float)SampleRate;
                    float env = Mathf.Exp(-lt * 7.8f);
                    float chime = (Mathf.Sin(2.0f * Mathf.PI * f * lt) * 0.72f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 1.006f) * lt) * 0.28f) * 0.22f * env;
                    data[i] += chime;
                }
            }

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * 0.52f;
                lpSlow += (white - lpSlow) * 0.18f;
                float whisper = (lpFast - lpSlow) * 0.22f * Mathf.Exp(-t * 4.5f);
                data[i] += whisper;
            }
            return FinalizeOneShot(name, data, 0.006f);
        }

        private static AudioClip CreateUiHoverClip(string name)
        {
            float duration = 0.028f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 145.0f);
                data[i] = (Mathf.Sin(2.0f * Mathf.PI * 1320.0f * t) * 0.65f
                    + Mathf.Sin(2.0f * Mathf.PI * 2240.0f * t) * 0.35f) * 0.16f * env;
            }
            return FinalizeOneShot(name, data, 0.002f);
        }

        private static AudioClip CreateActionDeniedClip(string name)
        {
            float duration = 0.23f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            float[] pulseTimes = { 0.0f, 0.105f };
            float[] pulseFreqs = { 192.0f, 148.0f };

            for (int p = 0; p < pulseTimes.Length; p++)
            {
                int start = Mathf.RoundToInt(pulseTimes[p] * SampleRate);
                int segLen = Mathf.Min(len - start, Mathf.RoundToInt(0.095f * SampleRate));
                float f = pulseFreqs[p];
                for (int k = 0; k < segLen; k++)
                {
                    float lt = k / (float)SampleRate;
                    float attack = Mathf.Clamp01(lt / 0.006f);
                    float decay = Mathf.Exp(-lt * 26.0f);
                    float tone = Mathf.Sin(2.0f * Mathf.PI * f * lt) * 0.72f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 2.0f) * lt) * 0.20f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 3.0f) * lt) * 0.08f;
                    data[start + k] += tone * 0.38f * attack * decay;
                }
            }
            return FinalizeOneShot(name, data, 0.004f);
        }

        private static AudioClip CreateCoinClinkClip(string name)
        {
            float duration = 0.28f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            float[] strikeOffsets = { 0.0f, 0.056f };
            float[] strikeBase = { 2637.02f, 3135.96f };

            for (int s = 0; s < strikeOffsets.Length; s++)
            {
                int start = Mathf.RoundToInt(strikeOffsets[s] * SampleRate);
                float f = strikeBase[s];
                for (int i = start; i < len; i++)
                {
                    float lt = (i - start) / (float)SampleRate;
                    float env = Mathf.Exp(-lt * 17.5f);
                    float bell = Mathf.Sin(2.0f * Mathf.PI * f * lt) * 0.55f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 1.503f) * lt) * 0.30f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 2.012f) * lt) * 0.15f;
                    data[i] += bell * (s == 0 ? 0.30f : 0.34f) * env;
                }
            }
            return FinalizeOneShot(name, data, 0.003f);
        }

        private static AudioClip CreateDoorCreakClip(string name)
        {
            float duration = 0.34f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            float phase = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float env = Mathf.Sin(Mathf.PI * u);
                float freq = 162.0f + 78.0f * Mathf.Sin(Mathf.PI * u * 1.15f) + 12.0f * Mathf.Sin(t * 36.0f);
                phase += (2.0f * Mathf.PI * freq) / SampleRate;
                float stickSlip = 0.62f + 0.38f * Mathf.Sin(2.0f * Mathf.PI * 26.0f * t);
                float woodBody = Mathf.Sin(phase) * 0.58f
                    + Mathf.Sin(phase * 2.02f) * 0.28f
                    + Mathf.Sin(phase * 3.05f) * 0.14f;
                float latchKnock = Mathf.Sin(2.0f * Mathf.PI * 128.0f * t) * Mathf.Exp(-t * 42.0f) * 0.24f;
                data[i] = woodBody * 0.32f * env * stickSlip + latchKnock;
            }
            return FinalizeOneShot(name, data, 0.006f);
        }

        private static AudioClip CreateChargePulseClip(string name)
        {
            float duration = 0.22f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.008f);
                float decay = Mathf.Exp(-t * 14.5f);
                float chime = Mathf.Sin(2.0f * Mathf.PI * 783.99f * t) * 0.58f
                    + Mathf.Sin(2.0f * Mathf.PI * 1567.98f * t) * 0.28f
                    + Mathf.Sin(2.0f * Mathf.PI * 2351.97f * t) * 0.14f;
                data[i] = chime * 0.38f * attack * decay;
            }
            return FinalizeOneShot(name, data, 0.003f);
        }

        private static AudioClip CreateFootstepWoodClip(string name)
        {
            float duration = 0.078f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7707);
            float phase = 0.0f;
            float lp = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                float freq = Mathf.Lerp(168.0f, 96.0f, u);
                phase += (2.0f * Mathf.PI * freq) / SampleRate;
                float plank = Mathf.Sin(phase) * 0.36f * Mathf.Exp(-t * 38.0f);
                float cavity = Mathf.Sin(2.0f * Mathf.PI * 335.0f * t) * 0.18f * Mathf.Exp(-t * 58.0f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.24f;
                float tap = lp * 0.22f * Mathf.Exp(-t * 68.0f);
                data[i] = plank + cavity + tap;
            }
            return FinalizeOneShot(name, data, 0.002f);
        }

        private static AudioClip CreateFootstepStoneClip(string name)
        {
            float duration = 0.056f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7808);
            float lpFast = 0.0f;
            float lpSlow = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float click = (Mathf.Sin(2.0f * Mathf.PI * 940.0f * t) * 0.55f
                    + Mathf.Sin(2.0f * Mathf.PI * 1760.0f * t) * 0.45f) * 0.24f * Mathf.Exp(-t * 88.0f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * 0.55f;
                lpSlow += (white - lpSlow) * 0.15f;
                float grit = (lpFast - lpSlow) * 0.30f * Mathf.Exp(-t * 72.0f);
                data[i] = click + grit;
            }
            return FinalizeOneShot(name, data, 0.002f);
        }

        private static AudioClip CreateFootstepMudClip(string name)
        {
            float duration = 0.115f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7909);
            float thumpPhase = 0.0f;
            float squelchPhase = 0.0f;
            float lp = 0.0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)len;
                thumpPhase += (2.0f * Mathf.PI * Mathf.Lerp(118.0f, 68.0f, u)) / SampleRate;
                float thump = Mathf.Sin(thumpPhase) * 0.26f * Mathf.Exp(-t * 28.0f);

                float squelchFreq = Mathf.Lerp(210.0f, 470.0f, u * u);
                squelchPhase += (2.0f * Mathf.PI * squelchFreq) / SampleRate;
                float squelch = Mathf.Sin(squelchPhase) * 0.16f * Mathf.Sin(Mathf.PI * u);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.20f;
                float wet = lp * 0.28f * (1.0f - u);
                data[i] = thump + squelch + wet;
            }
            return FinalizeOneShot(name, data, 0.003f);
        }

        private static AudioClip CreateArmorClangClip(string name)
        {
            float duration = 0.32f;
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(8010);
            float[] partials = { 620.0f, 1148.0f, 1835.0f, 2790.0f, 3640.0f };
            float[] weights = { 0.34f, 0.28f, 0.20f, 0.12f, 0.08f };
            float[] decays = { 9.5f, 12.0f, 15.5f, 21.0f, 27.0f };

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float ring = 0.0f;
                for (int p = 0; p < partials.Length; p++)
                {
                    ring += Mathf.Sin(2.0f * Mathf.PI * partials[p] * t) * weights[p] * Mathf.Exp(-t * decays[p]);
                }
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float strike = white * 0.24f * Mathf.Exp(-t * 110.0f);
                data[i] = ring * 0.65f + strike;
            }
            return FinalizeOneShot(name, data, 0.002f);
        }

        private static AudioClip CreateAmbientWoodland(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            int overlap = Mathf.RoundToInt(SampleRate * 0.45f);
            float[] work = new float[len];
            System.Random rng = new System.Random(4242);
            float brown = 0.0f;
            float[] scale = { 293.66f, 329.63f, 369.99f, 440.00f, 493.88f, 587.33f, 440.00f, 369.99f, 329.63f, 440.00f, 587.33f, 659.25f };
            float noteStep = duration / scale.Length;

            for (int n = 0; n < scale.Length; n++)
            {
                float freq = scale[n];
                int startSample = Mathf.RoundToInt(n * noteStep * SampleRate);
                int noteSamples = Mathf.RoundToInt(SampleRate * 1.05f);
                for (int k = 0; k < noteSamples; k++)
                {
                    float localT = k / (float)SampleRate;
                    float attack = Mathf.Clamp01(localT / 0.025f);
                    float decay = Mathf.Exp(-localT * 3.8f);
                    float pluck = Mathf.Sin(2.0f * Mathf.PI * freq * localT) * 0.65f
                        + Mathf.Sin(2.0f * Mathf.PI * (freq * 2.0f) * localT) * 0.22f
                        + Mathf.Sin(2.0f * Mathf.PI * (freq * 0.5f) * localT) * 0.13f;
                    int idx = (startSample + k) % len;
                    work[idx] += pluck * attack * decay * 0.13f;
                }
            }

            float padF1 = QuantizeLoopFreq(146.83f, duration);
            float padF2 = QuantizeLoopFreq(220.00f, duration);
            float padF3 = QuantizeLoopFreq(293.66f, duration);
            float[] noiseBuf = new float[len + overlap];
            for (int i = 0; i < noiseBuf.Length; i++)
            {
                float t = (i % len) / (float)SampleRate;
                float loopPhase = (t / duration) * Mathf.PI * 2.0f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.988f + white * 0.012f, -0.25f, 0.25f);
                float breezeSwell = 0.65f + 0.35f * Mathf.Sin(loopPhase);
                noiseBuf[i] = brown * 0.16f * breezeSwell;
            }
            FoldSeamlessTail(noiseBuf, len, overlap);

            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float pad = Mathf.Sin(2.0f * Mathf.PI * padF1 * t) * 0.022f
                    + Mathf.Sin(2.0f * Mathf.PI * padF2 * t) * 0.018f
                    + Mathf.Sin(2.0f * Mathf.PI * padF3 * t) * 0.012f;
                data[i] = Mathf.Clamp(work[i] + noiseBuf[i] + pad, -0.85f, 0.85f);
            }

            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientCottage(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            int overlap = Mathf.RoundToInt(SampleRate * 0.4f);
            float[] bed = new float[len + overlap];
            System.Random rng = new System.Random(5151);
            float brown = 0.0f;
            float lp2 = 0.0f;

            for (int i = 0; i < bed.Length; i++)
            {
                float t = (i % len) / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.992f + white * 0.008f, -0.22f, 0.22f);
                lp2 += (brown - lp2) * 0.06f;
                float flameLick = 0.72f + 0.28f * Mathf.Sin(2.0f * Mathf.PI * (2.0f / duration) * t + 0.8f);
                bed[i] = lp2 * 0.36f * flameLick;
            }
            FoldSeamlessTail(bed, len, overlap);

            float humF1 = QuantizeLoopFreq(110.0f, duration);
            float humF2 = QuantizeLoopFreq(164.81f, duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float hum = Mathf.Sin(2.0f * Mathf.PI * humF1 * t) * 0.032f
                    + Mathf.Sin(2.0f * Mathf.PI * humF2 * t) * 0.018f;
                data[i] = bed[i] + hum;
            }

            for (int c = 0; c < 18; c++)
            {
                int start = rng.Next(0, len);
                int popLen = Mathf.RoundToInt(SampleRate * (0.012f + (float)rng.NextDouble() * 0.018f));
                float popFreq = 900.0f + (float)rng.NextDouble() * 1900.0f;
                float popAmp = 0.04f + (float)rng.NextDouble() * 0.08f;
                for (int k = 0; k < popLen; k++)
                {
                    float lt = k / (float)SampleRate;
                    float env = Mathf.Exp(-lt * 190.0f);
                    float nVal = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float crack = (Mathf.Sin(2.0f * Mathf.PI * popFreq * lt) * 0.45f + nVal * 0.55f) * popAmp * env;
                    int idx = (start + k) % len;
                    data[idx] += crack;
                }
            }

            for (int i = 0; i < len; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientCreek(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            int overlap = Mathf.RoundToInt(SampleRate * 0.4f);
            float[] stream = new float[len + overlap];
            System.Random rng = new System.Random(6262);
            float lpFast = 0.0f;
            float lpMid = 0.0f;
            float lpSlow = 0.0f;

            for (int i = 0; i < stream.Length; i++)
            {
                float t = (i % len) / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (white - lpFast) * 0.34f;
                lpMid += (white - lpMid) * 0.14f;
                lpSlow += (white - lpSlow) * 0.03f;
                float babble = 0.68f + 0.20f * Mathf.Sin(2.0f * Mathf.PI * (3.0f / duration) * t)
                    + 0.12f * Mathf.Sin(2.0f * Mathf.PI * (7.0f / duration) * t + 1.1f);
                stream[i] = ((lpFast - lpMid) * 0.18f + (lpMid - lpSlow) * 0.24f) * babble;
            }
            FoldSeamlessTail(stream, len, overlap);

            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                data[i] = stream[i];
            }

            for (int d = 0; d < 12; d++)
            {
                int start = rng.Next(0, len);
                int dropLen = Mathf.RoundToInt(SampleRate * 0.055f);
                float fStart = 580.0f + (float)rng.NextDouble() * 340.0f;
                float fEnd = fStart * 1.65f;
                float phase = 0.0f;
                for (int k = 0; k < dropLen; k++)
                {
                    float u = k / (float)dropLen;
                    phase += (2.0f * Mathf.PI * Mathf.Lerp(fStart, fEnd, u)) / SampleRate;
                    float drop = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * u) * 0.035f;
                    int idx = (start + k) % len;
                    data[idx] += drop;
                }
            }

            for (int i = 0; i < len; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientCavern(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(7373);

            float droneF1 = QuantizeLoopFreq(98.0f, duration);
            float droneF2 = QuantizeLoopFreq(146.83f, duration);
            float crysF1 = QuantizeLoopFreq(587.33f, duration);
            float crysF2 = QuantizeLoopFreq(880.0f, duration);
            float crysF3 = QuantizeLoopFreq(1174.66f, duration);
            float crysF4 = QuantizeLoopFreq(1760.0f, duration);

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float lp1 = (t / duration) * Mathf.PI * 2.0f;
                float drone = Mathf.Sin(2.0f * Mathf.PI * droneF1 * t) * 0.048f
                    + Mathf.Sin(2.0f * Mathf.PI * droneF2 * t) * 0.028f;
                float s1 = (0.5f + 0.5f * Mathf.Sin(lp1)) * Mathf.Sin(2.0f * Mathf.PI * crysF1 * t) * 0.024f;
                float s2 = (0.5f + 0.5f * Mathf.Sin(lp1 * 2.0f + 1.2f)) * Mathf.Sin(2.0f * Mathf.PI * crysF2 * t) * 0.018f;
                float s3 = (0.5f + 0.5f * Mathf.Sin(lp1 + 2.6f)) * Mathf.Sin(2.0f * Mathf.PI * crysF3 * t) * 0.014f;
                float s4 = (0.5f + 0.5f * Mathf.Sin(lp1 * 3.0f + 0.4f)) * Mathf.Sin(2.0f * Mathf.PI * crysF4 * t) * 0.008f;
                data[i] = drone + s1 + s2 + s3 + s4;
            }

            for (int d = 0; d < 4; d++)
            {
                int start = Mathf.RoundToInt((0.6f + d * 1.45f) * SampleRate);
                int echoLen = Mathf.RoundToInt(SampleRate * 0.22f);
                float dripF = 920.0f + (float)rng.NextDouble() * 420.0f;
                for (int k = 0; k < echoLen; k++)
                {
                    float lt = k / (float)SampleRate;
                    float env = Mathf.Exp(-lt * 16.0f);
                    int idx = (start + k) % len;
                    data[idx] += Mathf.Sin(2.0f * Mathf.PI * dripF * lt) * 0.042f * env;
                }
            }

            for (int i = 0; i < len; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientNightMire(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            int overlap = Mathf.RoundToInt(SampleRate * 0.4f);
            float[] air = new float[len + overlap];
            System.Random rng = new System.Random(8484);
            float brown = 0.0f;

            for (int i = 0; i < air.Length; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.990f + white * 0.010f, -0.20f, 0.20f);
                air[i] = brown * 0.12f;
            }
            FoldSeamlessTail(air, len, overlap);

            float[] data = new float[len];
            float padF = QuantizeLoopFreq(123.47f, duration);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = air[i] + Mathf.Sin(2.0f * Mathf.PI * padF * t) * 0.018f;
            }

            float[] chirpClusters = { 0.4f, 1.85f, 3.35f, 4.75f };
            for (int c = 0; c < chirpClusters.Length; c++)
            {
                float baseFreq = 3720.0f + (c % 2) * 240.0f;
                for (int p = 0; p < 3; p++)
                {
                    int start = Mathf.RoundToInt((chirpClusters[c] + p * 0.068f) * SampleRate);
                    int pLen = Mathf.RoundToInt(SampleRate * 0.042f);
                    for (int k = 0; k < pLen; k++)
                    {
                        float u = k / (float)pLen;
                        float lt = k / (float)SampleRate;
                        float env = Mathf.Sin(Mathf.PI * u);
                        int idx = (start + k) % len;
                        data[idx] += Mathf.Sin(2.0f * Mathf.PI * baseFreq * lt) * 0.026f * env;
                    }
                }
            }

            float[] frogTimes = { 1.15f, 4.10f };
            for (int f = 0; f < frogTimes.Length; f++)
            {
                int start = Mathf.RoundToInt(frogTimes[f] * SampleRate);
                int fLen = Mathf.RoundToInt(SampleRate * 0.24f);
                float phase = 0.0f;
                for (int k = 0; k < fLen; k++)
                {
                    float u = k / (float)fLen;
                    float lt = k / (float)SampleRate;
                    float freq = Mathf.Lerp(165.0f, 255.0f, u);
                    phase += (2.0f * Mathf.PI * freq) / SampleRate;
                    float mod = 0.6f + 0.4f * Mathf.Sin(2.0f * Mathf.PI * 28.0f * lt);
                    float env = Mathf.Sin(Mathf.PI * u);
                    int idx = (start + k) % len;
                    data[idx] += (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.0f) * 0.28f) * 0.045f * env * mod;
                }
            }

            for (int i = 0; i < len; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.85f, 0.85f);
            }
            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCombatTensionLoop(string name, float duration)
        {
            int len = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(9595);

            float[] bassPattern =
            {
                73.42f, 110.00f, 73.42f, 87.31f,
                73.42f, 110.00f, 98.00f, 87.31f,
                73.42f, 110.00f, 73.42f, 98.00f
            };
            float beatDur = duration / bassPattern.Length;

            for (int b = 0; b < bassPattern.Length; b++)
            {
                int start = Mathf.RoundToInt(b * beatDur * SampleRate);
                int noteLen = Mathf.RoundToInt(SampleRate * 0.34f);
                float f = bassPattern[b];
                for (int k = 0; k < noteLen; k++)
                {
                    float lt = k / (float)SampleRate;
                    float attack = Mathf.Clamp01(lt / 0.008f);
                    float decay = Mathf.Exp(-lt * 10.5f);
                    float pizz = Mathf.Sin(2.0f * Mathf.PI * f * lt) * 0.68f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 2.0f) * lt) * 0.24f
                        + Mathf.Sin(2.0f * Mathf.PI * (f * 3.0f) * lt) * 0.08f;
                    int idx = (start + k) % len;
                    data[idx] += pizz * 0.20f * attack * decay;
                }

                int offStart = Mathf.RoundToInt((b + 0.5f) * beatDur * SampleRate);
                int tickLen = Mathf.RoundToInt(SampleRate * 0.045f);
                float lp = 0.0f;
                for (int k = 0; k < tickLen; k++)
                {
                    float lt = k / (float)SampleRate;
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (white - lp) * 0.32f;
                    int idx = (offStart + k) % len;
                    data[idx] += lp * 0.06f * Mathf.Exp(-lt * 65.0f);
                }
            }

            float droneLow = QuantizeLoopFreq(73.42f, duration);
            float droneFifth = QuantizeLoopFreq(110.0f, duration);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float swell = 0.72f + 0.28f * Mathf.Sin(2.0f * Mathf.PI * (2.0f / duration) * t);
                float bed = (Mathf.Sin(2.0f * Mathf.PI * droneLow * t) * 0.038f
                    + Mathf.Sin(2.0f * Mathf.PI * droneFifth * t) * 0.022f) * swell;
                data[i] = Mathf.Clamp(data[i] + bed, -0.85f, 0.85f);
            }

            AudioClip clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
