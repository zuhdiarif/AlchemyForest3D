using AlchemyForest.Core;
using AlchemyForest.Procedural;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class LootPickupOrb : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly RaycastHit[] GroundHitBuffer = new RaycastHit[16];

        private static Material _sharedOrbMat;
        private static MaterialPropertyBlock _sharedOrbBlock;

        public string ResourceId;
        public int GoldAmount;
        public float MagnetRadius = 3.8f;
        public float CollectRadius = 0.85f;
        public float MoveSpeed = 9.5f;

        private Vector3 _velocity;
        private float _age;
        private float _baseY;
        private PlayerAlchemistController _player;
        private GameStateHub _hub;

        public static void SpawnLootBurst(Vector3 origin, string resourceId, int reagentCount, int goldAmount)
        {
            if (!Application.isPlaying)
            {
                return;
            }
            for (int i = 0; i < reagentCount; i++)
            {
                Vector2 jitter = Random.insideUnitCircle.normalized * Random.Range(0.45f, 0.95f);
                CreateOrb(origin + Vector3.up * 0.65f, resourceId, 0, new Vector3(jitter.x * 2.4f, Random.Range(3.4f, 4.8f), jitter.y * 2.4f));
            }
            if (goldAmount > 0)
            {
                Vector2 gJit = Random.insideUnitCircle.normalized * Random.Range(0.35f, 0.85f);
                CreateOrb(origin + Vector3.up * 0.65f, string.Empty, goldAmount, new Vector3(gJit.x * 2.2f, Random.Range(3.6f, 5.0f), gJit.y * 2.2f));
            }
        }

        private static void CreateOrb(Vector3 startPos, string resourceId, int goldAmount, Vector3 initialVel)
        {
            GameObject go = ProceduralRuntimePrimitives.CreateMeshObject(
                goldAmount > 0 ? "GoldLootOrb" : ("LootOrb_" + resourceId),
                ProceduralPrimitiveKind.Sphere
            );
            go.transform.position = startPos;
            go.transform.localScale = goldAmount > 0 ? new Vector3(0.24f, 0.24f, 0.24f) : new Vector3(0.30f, 0.30f, 0.30f);

            LootPickupOrb orb = go.AddComponent<LootPickupOrb>();
            orb.ResourceId = resourceId;
            orb.GoldAmount = goldAmount;
            orb._velocity = initialVel;

            Color tint = goldAmount > 0 ? AlchemyPalette.GoldAccent : AlchemyPalette.ArcaneTeal;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Material sharedMat = GetSharedOrbMaterial();
                if (sharedMat != null)
                {
                    mr.sharedMaterial = sharedMat;
                }
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (_sharedOrbBlock == null)
                {
                    _sharedOrbBlock = new MaterialPropertyBlock();
                }
                _sharedOrbBlock.Clear();
                _sharedOrbBlock.SetColor(BaseColorId, tint);
                _sharedOrbBlock.SetColor(ColorId, tint);
                mr.SetPropertyBlock(_sharedOrbBlock);
            }

            Light glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.intensity = 1.6f;
            glow.range = 2.4f;
        }

        private static Material GetSharedOrbMaterial()
        {
            if (_sharedOrbMat != null)
            {
                return _sharedOrbMat;
            }
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh != null)
            {
                _sharedOrbMat = new Material(sh);
                _sharedOrbMat.name = "M_LootPickupOrb";
                _sharedOrbMat.hideFlags = HideFlags.HideAndDontSave;
                return _sharedOrbMat;
            }
            return AlchemyVfxHelper.GetCleanUnlitTrailMaterial();
        }

        private void Awake()
        {
            _baseY = SampleBaseY(transform.position);
        }

        private static float SampleBaseY(Vector3 worldPos)
        {
            Vector3 origin = worldPos + Vector3.up * 2.0f;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, GroundHitBuffer, 12.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = GroundHitBuffer[i].collider;
                if (col == null) continue;
                if (col.GetComponentInParent<PlayerAlchemistController>() != null) continue;
                if (col.GetComponentInParent<EnemyCreatureAI>() != null) continue;
                if (col.GetComponentInParent<LootPickupOrb>() != null) continue;
                if (GroundHitBuffer[i].normal.y < 0.45f) continue;
                if (GroundHitBuffer[i].point.y > worldPos.y + 1.5f) continue;
                if (GroundHitBuffer[i].point.y > bestY)
                {
                    bestY = GroundHitBuffer[i].point.y;
                    found = true;
                }
            }
            return found ? bestY + 0.35f : Mathf.Max(0.35f, worldPos.y);
        }

        private void Start()
        {
            _player = FindFirstObjectByType<PlayerAlchemistController>();
            _hub = FindFirstObjectByType<GameStateHub>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;

            if (_age >= 0.32f && _player != null && _hub != null)
            {
                Vector3 target = _player.transform.position + Vector3.up * 0.65f;
                float dist = Vector3.Distance(transform.position, target);
                if (dist <= MagnetRadius)
                {
                    _velocity = Vector3.zero;
                    float speedScale = Mathf.Lerp(MoveSpeed * 1.4f, MoveSpeed * 0.6f, dist / MagnetRadius);
                    transform.position = Vector3.MoveTowards(transform.position, target, speedScale * dt);
                    transform.Rotate(Vector3.up, 130.0f * dt, Space.World);
                    if (Vector3.Distance(transform.position, target) <= CollectRadius)
                    {
                        Collect();
                    }
                    return;
                }
            }

            if (transform.position.y > _baseY || _velocity.y > 0.0f)
            {
                _velocity.y -= 13.5f * dt;
                transform.position += _velocity * dt;
                if (transform.position.y <= _baseY)
                {
                    Vector3 p = transform.position;
                    p.y = _baseY;
                    transform.position = p;
                    _velocity = Vector3.zero;
                }
            }
            else
            {
                Vector3 p = transform.position;
                p.y = _baseY + Mathf.Sin(_age * 3.8f) * 0.08f;
                transform.position = p;
                transform.Rotate(Vector3.up, 95.0f * dt, Space.World);
            }
        }

        private void Collect()
        {
            if (_hub != null)
            {
                if (GoldAmount > 0)
                {
                    _hub.Inventory.Gold += GoldAmount;
                    _hub.PostToast("+" + GoldAmount + "g");
                    GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, "+" + GoldAmount + "g", AlchemyPalette.GoldAccent);
                }
                else if (!string.IsNullOrEmpty(ResourceId))
                {
                    SubstanceProfile sub = _hub.CreateSubstanceById(ResourceId);
                    if (sub != null)
                    {
                        _hub.Inventory.AddReagent(sub);
                        _hub.NotifyItemGathered(sub.Id);
                        _hub.PostToast("Collected " + sub.DisplayName);
                        GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, "+ " + sub.DisplayName, AlchemyPalette.ArcaneTeal);
                    }
                }
                _hub.NotifyInventoryChanged();
            }

            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.LootMagnet, 0.09f);
            GameFeelManager.Instance?.EmitBurst(transform.position, GoldAmount > 0 ? AlchemyPalette.GoldAccent : AlchemyPalette.ArcaneTeal, 10, 2.2f);
            Destroy(gameObject);
        }
    }
}
