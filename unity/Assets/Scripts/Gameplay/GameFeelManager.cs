using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            float u = 1.0f - Mathf.Clamp01(t);
            return 1.0f - u * u * u;
        }

        public static float OutBack(float t)
        {
            float c1 = 1.70158f;
            float c3 = c1 + 1.0f;
            float x = Mathf.Clamp01(t) - 1.0f;
            return 1.0f + c3 * x * x * x + c1 * x * x;
        }

        public static float OutElastic(float t)
        {
            float x = Mathf.Clamp01(t);
            if (x <= 0.0f) return 0.0f;
            if (x >= 1.0f) return 1.0f;
            float c4 = (2.0f * Mathf.PI) / 3.0f;
            return Mathf.Pow(2.0f, -10.0f * x) * Mathf.Sin((x * 10.0f - 0.75f) * c4) + 1.0f;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            float safeDur = Mathf.Max(0.01f, duration);
            float elapsed = 0.0f;
            while (elapsed < safeDur)
            {
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / safeDur);
                apply?.Invoke(ease != null ? ease(u) : u);
                yield return null;
            }
            apply?.Invoke(1.0f);
        }
    }

    public sealed class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        public event Action<Vector3, string, Color> OnFloatingText;

        private ParticleSystem _burstSystem;
        private ParticleSystem _dustSystem;
        private GameStateHub _hub;
        private float _hitStopEndRealtime;
        private bool _isHitStopped;
        private readonly Dictionary<Transform, Coroutine> _activePops = new Dictionary<Transform, Coroutine>();
        private readonly Dictionary<Transform, Vector3> _baselineScales = new Dictionary<Transform, Vector3>();
        private readonly List<Transform> _stalePopKeys = new List<Transform>();

        private void Awake()
        {
            Instance = this;
            _hub = FindFirstObjectByType<GameStateHub>();
            _burstSystem = CreatePooledSystem("PooledBurstVfx", 0.55f, 0.18f, 0.35f, true);
            _dustSystem = CreatePooledSystem("PooledFootstepDustVfx", 0.35f, 0.16f, -0.05f, false);
        }

        private void OnDisable()
        {
            RestoreTimeScaleAfterHitStop();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleAfterHitStop();
            _activePops.Clear();
            _baselineScales.Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private ParticleSystem CreatePooledSystem(string objName, float lifetime, float size, float gravity, bool additive)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.maxParticles = 256;

            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;

            ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve curve = new AnimationCurve(new Keyframe(0.0f, 1.0f), new Keyframe(1.0f, 0.0f));
            sol.size = new ParticleSystem.MinMaxCurve(1.0f, curve);

            ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                new[] { new GradientAlphaKey(0.95f, 0.0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0.0f, 1.0f) });
            colLife.color = new ParticleSystem.MinMaxGradient(fadeGrad);

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material mat = AlchemyVfxHelper.GetParticleMaterial(additive);
            if (mat != null)
            {
                psr.sharedMaterial = mat;
            }
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            return ps;
        }

        public void EmitBurst(Vector3 worldPos, Color color, int count = 12, float speed = 2.8f)
        {
            if (_burstSystem == null)
            {
                return;
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.85f + 0.25f;
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + Vector3.up * 0.25f,
                    velocity = dir.normalized * UnityEngine.Random.Range(speed * 0.6f, speed * 1.15f),
                    startColor = color,
                    startSize = UnityEngine.Random.Range(0.14f, 0.24f),
                    startLifetime = UnityEngine.Random.Range(0.35f, 0.65f)
                };
                _burstSystem.Emit(ep, 1);
            }
        }

        public void EmitFootstepDust(Vector3 worldPos)
        {
            EmitFootstepDust(worldPos, Vector3.zero, false, false);
        }

        public void EmitFootstepDust(Vector3 worldPos, Vector3 moveDir, bool isSprint, bool isLand)
        {
            if (_dustSystem == null)
            {
                return;
            }
            Vector2 xz = new Vector2(worldPos.x, worldPos.z);
            bool inWater = Vector2.Distance(xz, new Vector2(9.5f, -4.6f)) < 2.25f
                || Vector2.Distance(xz, new Vector2(12.2f, -7.8f)) < 1.75f;
            Color dustColor = inWater
                ? new Color(0.55f, 0.90f, 1.0f, 0.72f)
                : AlchemyVfxHelper.SampleGroundColorForPosition(worldPos);
            Vector3 backDir = moveDir.sqrMagnitude > 0.01f ? -moveDir.normalized : Vector3.zero;
            int puffCount = isLand ? 10 : (isSprint ? 7 : 5);

            for (int i = 0; i < puffCount; i++)
            {
                Vector2 rnd = UnityEngine.Random.insideUnitCircle;
                Vector3 trailVel = backDir * UnityEngine.Random.Range(0.25f, isSprint ? 1.15f : 0.75f);
                Vector3 spreadVel = new Vector3(
                    rnd.x * (isLand ? 1.45f : 0.85f),
                    UnityEngine.Random.Range(isLand ? 0.45f : 0.22f, isLand ? 1.05f : 0.58f),
                    rnd.y * (isLand ? 1.45f : 0.85f)
                );
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + new Vector3(rnd.x * 0.14f, 0.02f, rnd.y * 0.14f),
                    velocity = trailVel + spreadVel,
                    startColor = dustColor,
                    startSize = UnityEngine.Random.Range(isSprint || isLand ? 0.18f : 0.13f, isLand ? 0.28f : 0.22f),
                    startLifetime = UnityEngine.Random.Range(0.28f, isLand ? 0.48f : 0.36f)
                };
                _dustSystem.Emit(ep, 1);
            }

            if (isLand || inWater)
            {
                SpawnGroundRingRipple(worldPos, dustColor, isLand ? 1.15f : 0.78f, isLand ? 0.26f : 0.20f);
            }
        }

        public void SpawnGroundRingRipple(Vector3 worldPos, Color tint, float maxDiameter, float duration = 0.25f)
        {
            if (!Application.isPlaying)
            {
                return;
            }
            Shader sh = Shader.Find("AlchemyForest/GroundRingAura");
            if (sh == null)
            {
                sh = Shader.Find("Sprites/Default");
            }
            if (sh == null)
            {
                return;
            }
            GameObject ring = Procedural.ProceduralRuntimePrimitives.CreateMeshObject("GroundStepRipple", Procedural.ProceduralPrimitiveKind.Quad);
            ring.transform.position = new Vector3(worldPos.x, worldPos.y + 0.025f, worldPos.z);
            ring.transform.rotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            ring.transform.localScale = new Vector3(0.28f, 0.28f, 1.0f);
            MeshRenderer mr = ring.GetComponent<MeshRenderer>();
            Material mat = new Material(sh);
            mat.hideFlags = HideFlags.HideAndDontSave;
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            StartCoroutine(AnimateRippleRoutine(ring, mr, mat, tint, maxDiameter, duration));
        }

        private static IEnumerator AnimateRippleRoutine(GameObject ring, MeshRenderer mr, Material mat, Color tint, float maxDiameter, float duration)
        {
            int baseColorId = Shader.PropertyToID("_BaseColor");
            int colorId = Shader.PropertyToID("_Color");
            float safeDur = Mathf.Max(0.08f, duration);
            float elapsed = 0.0f;
            while (elapsed < safeDur && ring != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / safeDur);
                float eased = Ease.OutCubic(u);
                float dia = Mathf.Lerp(0.28f, maxDiameter, eased);
                ring.transform.localScale = new Vector3(dia, dia, 1.0f);
                if (mat != null)
                {
                    Color c = new Color(tint.r, tint.g, tint.b, (1.0f - u) * 0.72f);
                    if (mat.HasProperty(baseColorId)) mat.SetColor(baseColorId, c);
                    if (mat.HasProperty(colorId)) mat.SetColor(colorId, c);
                }
                yield return null;
            }
            if (mat != null) Destroy(mat);
            if (ring != null) Destroy(ring);
        }

        public void PopScale(Transform target, float peakFactor = 1.22f, float duration = 0.16f)
        {
            PruneDestroyedPopTargets();
            if (target == null)
            {
                return;
            }
            if (!_baselineScales.TryGetValue(target, out Vector3 baseScale))
            {
                baseScale = target.localScale;
                _baselineScales[target] = baseScale;
            }
            if (_activePops.TryGetValue(target, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
            }
            _activePops[target] = StartCoroutine(PopRoutine(target, baseScale, peakFactor, duration));
        }

        private void PruneDestroyedPopTargets()
        {
            if (_baselineScales.Count == 0 && _activePops.Count == 0)
            {
                return;
            }
            _stalePopKeys.Clear();
            foreach (KeyValuePair<Transform, Vector3> kv in _baselineScales)
            {
                if (kv.Key == null)
                {
                    _stalePopKeys.Add(kv.Key);
                }
            }
            for (int i = 0; i < _stalePopKeys.Count; i++)
            {
                Transform k = _stalePopKeys[i];
                _baselineScales.Remove(k);
                _activePops.Remove(k);
            }
            _stalePopKeys.Clear();
            foreach (KeyValuePair<Transform, Coroutine> kv in _activePops)
            {
                if (kv.Key == null)
                {
                    _stalePopKeys.Add(kv.Key);
                }
            }
            for (int i = 0; i < _stalePopKeys.Count; i++)
            {
                _activePops.Remove(_stalePopKeys[i]);
            }
            _stalePopKeys.Clear();
        }

        private IEnumerator PopRoutine(Transform target, Vector3 baseScale, float peakFactor, float duration)
        {
            float half = duration * 0.45f;
            yield return Ease.Tween(half, u =>
            {
                if (target != null)
                {
                    target.localScale = baseScale * Mathf.Lerp(1.0f, peakFactor, u);
                }
            }, Ease.OutCubic, false);
            yield return Ease.Tween(duration - half, u =>
            {
                if (target != null)
                {
                    target.localScale = baseScale * Mathf.LerpUnclamped(peakFactor, 1.0f, u);
                }
            }, Ease.OutBack, false);
            if (target != null)
            {
                target.localScale = baseScale;
            }
            if (!object.ReferenceEquals(target, null))
            {
                _activePops.Remove(target);
                _baselineScales.Remove(target);
            }
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color)
        {
            OnFloatingText?.Invoke(worldPos, text, color);
        }

        private Coroutine _hitStopRoutine;

        public void TriggerHitStop(float duration = 0.055f)
        {
            if (_hub == null)
            {
                _hub = FindFirstObjectByType<GameStateHub>();
            }
            if (_hub != null && _hub.ShellState == GameShellState.Paused)
            {
                return;
            }
            if (!_isHitStopped && Time.timeScale <= 0.01f)
            {
                return;
            }
            float clamped = Mathf.Clamp(duration, 0.02f, 0.15f);
            _hitStopEndRealtime = Mathf.Max(_hitStopEndRealtime, Time.unscaledTime + clamped);
            if (_hitStopRoutine == null)
            {
                _hitStopRoutine = StartCoroutine(HitStopRoutine());
            }
        }

        private IEnumerator HitStopRoutine()
        {
            _isHitStopped = true;
            Time.timeScale = 0.06f;
            while (Time.unscaledTime < _hitStopEndRealtime)
            {
                if (_hub != null && _hub.ShellState == GameShellState.Paused)
                {
                    break;
                }
                yield return null;
            }
            _isHitStopped = false;
            _hitStopRoutine = null;
            if ((_hub == null || _hub.ShellState != GameShellState.Paused) && Time.timeScale > 0.01f)
            {
                Time.timeScale = 1.0f;
            }
        }

        private void RestoreTimeScaleAfterHitStop()
        {
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
                _hitStopRoutine = null;
            }
            if (_isHitStopped)
            {
                _isHitStopped = false;
                if ((_hub == null || _hub.ShellState != GameShellState.Paused) && Time.timeScale > 0.01f)
                {
                    Time.timeScale = 1.0f;
                }
            }
        }
    }
}
