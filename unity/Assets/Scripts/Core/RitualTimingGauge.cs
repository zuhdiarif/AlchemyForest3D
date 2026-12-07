using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public enum RitualHitZone
    {
        Coarse = 0,
        SweetSpot = 1,
        Bullseye = 2,
        OverProcessed = 3
    }

    public sealed class RitualGaugeEvaluation
    {
        public RitualHitZone Zone;
        public float MappedOperatorParam;
        public float CoherenceDelta;
        public float PotencyBonusRatio;
        public float EntropyDelta;
        public string BonusTag;
        public string ZoneLabel;
    }

    public sealed class RitualTimingGaugeState
    {
        private uint _rngState = 0x9E3779B9u;

        public float Needle01 { get; private set; } = 0.50f;
        public int NeedleDirection { get; private set; } = 1;
        public float SweetMin { get; private set; } = 0.34f;
        public float SweetMax { get; private set; } = 0.62f;
        public float BullseyeMin { get; private set; } = 0.43f;
        public float BullseyeMax { get; private set; } = 0.53f;
        public float SweetWidth { get; private set; } = 0.26f;
        public float NeedleSpeed { get; private set; } = 0.92f;
        public float SweetDriftSpeed { get; private set; } = 0.14f;
        public int SweetDriftDir { get; private set; } = 1;
        public int BounceCount { get; private set; }

        public void ResetAndRollTarget(ProcessStationType station, bool hasStationMastery, int? deterministicSeed = null)
        {
            if (deterministicSeed.HasValue)
            {
                _rngState = unchecked((uint)(deterministicSeed.Value ^ ((int)station * 7919) ^ 0x45D9F3Bu));
                if (_rngState == 0u) _rngState = 0x6D2B79F5u;
            }
            else if (_rngState == 0u)
            {
                _rngState = 0x6D2B79F5u;
            }

            float width = GetBaseWidth(station) + (hasStationMastery ? 0.05f : 0.0f);
            SweetWidth = Clamp01Range(width, 0.16f, 0.38f);

            float minCenter = Math.Max(0.18f, SweetWidth * 0.5f + 0.08f);
            float maxCenter = Math.Min(0.84f, 0.92f - SweetWidth * 0.5f);
            float r0 = NextFloat01();
            float r1 = NextFloat01();
            float center = minCenter + r0 * (maxCenter - minCenter);

            SetSweetBoundsFromCenter(center);

            float baseNeedleSpeed = GetBaseNeedleSpeed(station);
            NeedleSpeed = baseNeedleSpeed * (0.94f + r1 * 0.14f);
            SweetDriftSpeed = GetBaseDriftSpeed(station) * (0.90f + NextFloat01() * 0.25f);
            SweetDriftDir = (NextFloat01() >= 0.5f) ? 1 : -1;

            Needle01 = Clamp01Range((SweetMin + SweetMax) * 0.5f, 0.08f, 0.92f);
            NeedleDirection = 1;
            BounceCount = 0;
        }

        public void BeginHoldSweep()
        {
            Needle01 = 0.04f;
            NeedleDirection = 1;
            BounceCount = 0;
        }

        public void SetNeedleForTest(float value01, int direction = 1)
        {
            Needle01 = Clamp01Range(value01, 0.0f, 1.0f);
            NeedleDirection = direction >= 0 ? 1 : -1;
        }

        public bool Tick(float dt)
        {
            if (dt <= 0.0f) return false;
            float clampedDt = Math.Min(dt, 0.05f);

            bool bounced = false;
            float nextNeedle = Needle01 + NeedleDirection * NeedleSpeed * clampedDt;
            for (int guard = 0; guard < 3; guard++)
            {
                if (nextNeedle >= 1.0f)
                {
                    nextNeedle = 2.0f - nextNeedle;
                    NeedleDirection = -1;
                    BounceCount++;
                    bounced = true;
                }
                else if (nextNeedle <= 0.0f)
                {
                    nextNeedle = -nextNeedle;
                    NeedleDirection = 1;
                    BounceCount++;
                    bounced = true;
                }
                else
                {
                    break;
                }
            }
            Needle01 = Clamp01Range(nextNeedle, 0.0f, 1.0f);

            float center = (SweetMin + SweetMax) * 0.5f;
            float minCenter = 0.08f + SweetWidth * 0.5f;
            float maxCenter = 0.92f - SweetWidth * 0.5f;
            float nextCenter = center + SweetDriftDir * SweetDriftSpeed * clampedDt;
            if (nextCenter >= maxCenter)
            {
                nextCenter = maxCenter - (nextCenter - maxCenter);
                SweetDriftDir = -1;
            }
            else if (nextCenter <= minCenter)
            {
                nextCenter = minCenter + (minCenter - nextCenter);
                SweetDriftDir = 1;
            }
            SetSweetBoundsFromCenter(Clamp01Range(nextCenter, minCenter, maxCenter));

            return bounced;
        }

        public RitualGaugeEvaluation Evaluate(float needle01)
        {
            float n = Clamp01Range(needle01, 0.0f, 1.0f);
            if (n >= BullseyeMin && n <= BullseyeMax)
            {
                return new RitualGaugeEvaluation
                {
                    Zone = RitualHitZone.Bullseye,
                    MappedOperatorParam = 0.60f,
                    CoherenceDelta = 12.0f,
                    PotencyBonusRatio = 0.22f,
                    EntropyDelta = -6.0f,
                    BonusTag = "PerfectRefined",
                    ZoneLabel = "GOLD BULLSEYE"
                };
            }
            if (n >= SweetMin && n <= SweetMax)
            {
                return new RitualGaugeEvaluation
                {
                    Zone = RitualHitZone.SweetSpot,
                    MappedOperatorParam = 0.58f,
                    CoherenceDelta = 7.0f,
                    PotencyBonusRatio = 0.14f,
                    EntropyDelta = -2.0f,
                    BonusTag = "MasterRefined",
                    ZoneLabel = "SWEET SPOT"
                };
            }
            if (n < SweetMin)
            {
                float ratio = SweetMin > 0.01f ? Clamp01Range(n / SweetMin, 0.0f, 1.0f) : 0.5f;
                return new RitualGaugeEvaluation
                {
                    Zone = RitualHitZone.Coarse,
                    MappedOperatorParam = 0.08f + ratio * 0.26f,
                    CoherenceDelta = 0.0f,
                    PotencyBonusRatio = -0.04f,
                    EntropyDelta = -4.0f,
                    BonusTag = "LongDuration",
                    ZoneLabel = "COARSE"
                };
            }

            float overSpan = 1.0f - SweetMax;
            float overRatio = overSpan > 0.01f ? Clamp01Range((n - SweetMax) / overSpan, 0.0f, 1.0f) : 0.5f;
            return new RitualGaugeEvaluation
            {
                Zone = RitualHitZone.OverProcessed,
                MappedOperatorParam = 0.86f + overRatio * 0.14f,
                CoherenceDelta = -10.0f,
                PotencyBonusRatio = 0.16f,
                EntropyDelta = 16.0f,
                BonusTag = "VolatileOvercharge",
                ZoneLabel = "OVER-PROCESSED"
            };
        }

        public static void ApplyEvaluationBonuses(SubstanceProfile output, RitualGaugeEvaluation eval)
        {
            if (output == null || eval == null) return;
            output.Coherence = SubstanceProfile.Clamp(output.Coherence + eval.CoherenceDelta, 0.0f, 100.0f);
            output.Entropy = SubstanceProfile.Clamp(output.Entropy + eval.EntropyDelta, 0.0f, 100.0f);
            if (output.ActiveSpectrum != null && Math.Abs(eval.PotencyBonusRatio) > 0.001f)
            {
                List<EssenceChannelValue> top = output.ActiveSpectrum.GetSortedChannels();
                if (top.Count > 0)
                {
                    EssenceType dom = top[0].Essence;
                    float nextVal = Math.Max(1.0f, top[0].Amount * (1.0f + eval.PotencyBonusRatio));
                    output.ActiveSpectrum.Set(dom, nextVal);
                }
            }
            if (!string.IsNullOrEmpty(eval.BonusTag))
            {
                output.Tags.Add(eval.BonusTag);
            }
            if (eval.Zone == RitualHitZone.Bullseye || eval.Zone == RitualHitZone.SweetSpot)
            {
                output.Tags.Add("MasterRefined");
            }
        }

        private void SetSweetBoundsFromCenter(float center)
        {
            float half = SweetWidth * 0.5f;
            SweetMin = Clamp01Range(center - half, 0.06f, 0.94f);
            SweetMax = Clamp01Range(center + half, 0.06f, 0.94f);
            float bullHalf = SweetWidth * 0.18f;
            BullseyeMin = center - bullHalf;
            BullseyeMax = center + bullHalf;
        }

        private static float GetBaseWidth(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Ablution: return 0.28f;
                case ProcessStationType.Trituration: return 0.26f;
                case ProcessStationType.Maceration: return 0.26f;
                case ProcessStationType.Distillation: return 0.23f;
                case ProcessStationType.Calcination: return 0.22f;
                case ProcessStationType.Crystallization: return 0.21f;
                default: return 0.25f;
            }
        }

        private static float GetBaseNeedleSpeed(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Ablution: return 0.82f;
                case ProcessStationType.Trituration: return 0.92f;
                case ProcessStationType.Maceration: return 0.88f;
                case ProcessStationType.Distillation: return 0.98f;
                case ProcessStationType.Calcination: return 1.06f;
                case ProcessStationType.Crystallization: return 1.12f;
                default: return 0.92f;
            }
        }

        private static float GetBaseDriftSpeed(ProcessStationType station)
        {
            switch (station)
            {
                case ProcessStationType.Ablution: return 0.09f;
                case ProcessStationType.Trituration: return 0.13f;
                case ProcessStationType.Maceration: return 0.11f;
                case ProcessStationType.Distillation: return 0.15f;
                case ProcessStationType.Calcination: return 0.17f;
                case ProcessStationType.Crystallization: return 0.19f;
                default: return 0.13f;
            }
        }

        private float NextFloat01()
        {
            uint x = _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x != 0u ? x : 0x6D2B79F5u;
            return (_rngState & 0x00FFFFFFu) / 16777216.0f;
        }

        private static float Clamp01Range(float val, float min, float max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }
    }
}
