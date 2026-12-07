using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public static class AlchemyPalette
    {
        public static readonly Color Parchment = new Color(0.953f, 0.914f, 0.824f, 0.97f);
        public static readonly Color ParchmentDark = new Color(0.878f, 0.816f, 0.690f, 0.96f);
        public static readonly Color ParchmentTranslucent = new Color(0.953f, 0.914f, 0.824f, 0.92f);
        public static readonly Color InkDark = new Color(0.110f, 0.078f, 0.055f, 1.0f);
        public static readonly Color InkMuted = new Color(0.245f, 0.184f, 0.133f, 1.0f);
        public static readonly Color CedarFrame = new Color(0.286f, 0.184f, 0.129f, 0.98f);
        public static readonly Color CedarDark = new Color(0.188f, 0.122f, 0.086f, 0.98f);
        public static readonly Color GoldAccent = new Color(0.941f, 0.722f, 0.255f, 1.0f);
        public static readonly Color GoldDeep = new Color(0.718f, 0.494f, 0.129f, 1.0f);
        public static readonly Color EmeraldAction = new Color(0.184f, 0.565f, 0.424f, 1.0f);
        public static readonly Color ArcaneTeal = new Color(0.165f, 0.686f, 0.659f, 1.0f);
        public static readonly Color CoralAlert = new Color(0.761f, 0.271f, 0.239f, 1.0f);
        public static readonly Color TwilightScrim = new Color(0.102f, 0.125f, 0.110f, 0.72f);

        public static readonly Color SkyZenith = new Color(0.24f, 0.58f, 0.86f, 1.0f);
        public static readonly Color SkyHorizon = new Color(0.74f, 0.90f, 0.88f, 1.0f);
        public static readonly Color SunWarmKey = new Color(1.0f, 0.94f, 0.80f, 1.0f);
        public static readonly Color HutWarmGlow = new Color(1.0f, 0.86f, 0.64f, 1.0f);
        public static readonly Color DustMeadow = new Color(0.56f, 0.64f, 0.42f, 0.65f);

        public static readonly Color[] EssenceColors =
        {
            new Color(0.92f, 0.36f, 0.16f, 1.0f),
            new Color(0.24f, 0.76f, 0.94f, 1.0f),
            new Color(0.64f, 0.46f, 0.24f, 1.0f),
            new Color(0.28f, 0.74f, 0.38f, 1.0f),
            new Color(0.46f, 0.38f, 0.90f, 1.0f),
            new Color(0.48f, 0.78f, 0.18f, 1.0f),
            new Color(0.86f, 0.24f, 0.34f, 1.0f),
            new Color(0.86f, 0.34f, 0.88f, 1.0f)
        };

        public static Color ForEssence(EssenceType essence)
        {
            int idx = (int)essence;
            if (idx >= 0 && idx < EssenceColors.Length)
            {
                return EssenceColors[idx];
            }
            return ArcaneTeal;
        }
    }
}
