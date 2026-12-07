using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public readonly struct EssenceChannelValue
    {
        public readonly EssenceType Essence;
        public readonly float Amount;

        public EssenceChannelValue(EssenceType essence, float amount)
        {
            Essence = essence;
            Amount = amount;
        }
    }

    [Serializable]
    public sealed class EssenceSpectrum
    {
        public const int ChannelCount = 8;

        private readonly float[] _channels;

        public EssenceSpectrum()
        {
            _channels = new float[ChannelCount];
        }

        public EssenceSpectrum(float[] values)
        {
            _channels = new float[ChannelCount];
            if (values != null)
            {
                int len = Math.Min(ChannelCount, values.Length);
                for (int i = 0; i < len; i++)
                {
                    _channels[i] = values[i] > 0.0f ? values[i] : 0.0f;
                }
            }
        }

        public float Get(EssenceType essence)
        {
            return _channels[(int)essence];
        }

        public void Set(EssenceType essence, float value)
        {
            _channels[(int)essence] = value > 0.0f ? value : 0.0f;
        }

        public void Add(EssenceType essence, float delta)
        {
            float next = _channels[(int)essence] + delta;
            _channels[(int)essence] = next > 0.0f ? next : 0.0f;
        }

        public void AddScaled(EssenceSpectrum other, float scale)
        {
            if (other == null)
            {
                return;
            }
            for (int i = 0; i < ChannelCount; i++)
            {
                float next = _channels[i] + other._channels[i] * scale;
                _channels[i] = next > 0.0f ? next : 0.0f;
            }
        }

        public void Scale(float factor)
        {
            float safeFactor = factor > 0.0f ? factor : 0.0f;
            for (int i = 0; i < ChannelCount; i++)
            {
                _channels[i] *= safeFactor;
            }
        }

        public EssenceSpectrum Clone()
        {
            return new EssenceSpectrum(_channels);
        }

        public float TotalMagnitude()
        {
            float sum = 0.0f;
            for (int i = 0; i < ChannelCount; i++)
            {
                sum += _channels[i];
            }
            return sum;
        }

        public List<EssenceChannelValue> GetSortedChannels()
        {
            List<EssenceChannelValue> list = new List<EssenceChannelValue>(ChannelCount);
            for (int i = 0; i < ChannelCount; i++)
            {
                if (_channels[i] > 0.001f)
                {
                    list.Add(new EssenceChannelValue((EssenceType)i, _channels[i]));
                }
            }
            list.Sort((a, b) => b.Amount.CompareTo(a.Amount));
            return list;
        }

        public float ComputeDominantHue01()
        {
            float[] baseHues = { 0.04f, 0.54f, 0.11f, 0.34f, 0.72f, 0.28f, 0.96f, 0.82f };
            float sumSin = 0.0f;
            float sumCos = 0.0f;
            float total = 0.0f;
            for (int i = 0; i < ChannelCount; i++)
            {
                float w = _channels[i];
                if (w <= 0.001f)
                {
                    continue;
                }
                double rad = baseHues[i] * Math.PI * 2.0;
                sumSin += (float)Math.Sin(rad) * w;
                sumCos += (float)Math.Cos(rad) * w;
                total += w;
            }
            if (total <= 0.001f)
            {
                return 0.5f;
            }
            double angle = Math.Atan2(sumSin, sumCos);
            if (angle < 0.0)
            {
                angle += Math.PI * 2.0;
            }
            return (float)(angle / (Math.PI * 2.0));
        }

        public float[] RawCopy()
        {
            float[] copy = new float[ChannelCount];
            Array.Copy(_channels, copy, ChannelCount);
            return copy;
        }
    }
}
