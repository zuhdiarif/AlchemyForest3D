using UnityEngine;

namespace AlchemyForest.Procedural
{
    public enum AlchemistAtlasTile
    {
        Face = 0,
        HatPurple = 1,
        HairBrown = 2,
        ScarfOrange = 3,
        TunicTeal = 4,
        LeatherBrown = 5,
        GoldBuckle = 6,
        BootsDark = 7,
        ApronCream = 8,
        FeatherCyan = 9,
        HatRimGold = 10,
        WoodCork = 11,
        SkinCream = 12
    }

    public sealed class ProceduralTextureSet
    {
        public Texture2D BaseColor;
        public Texture2D NormalMap;
        public Texture2D MetallicSmoothness;
    }

    public static class ProceduralTextureFactory
    {
        public const int AtlasSize = 1024;
        private const int CellSize = 256;
        private const float TileMarginUv = 14.0f / AtlasSize;

        public static Rect GetAlchemistAtlasRect(AlchemistAtlasTile tile)
        {
            if (tile == AlchemistAtlasTile.Face)
            {
                return new Rect(
                    0.0f + TileMarginUv,
                    0.5f + TileMarginUv,
                    0.5f - TileMarginUv * 2.0f,
                    0.5f - TileMarginUv * 2.0f
                );
            }

            int col = 0;
            int row = 0;
            GetCellCoords(tile, out col, out row);
            float u0 = col * 0.25f + TileMarginUv;
            float v0 = row * 0.25f + TileMarginUv;
            float span = 0.25f - TileMarginUv * 2.0f;
            return new Rect(u0, v0, span, span);
        }

        private static void GetCellCoords(AlchemistAtlasTile tile, out int col, out int row)
        {
            switch (tile)
            {
                case AlchemistAtlasTile.HatPurple: col = 2; row = 3; return;
                case AlchemistAtlasTile.HairBrown: col = 3; row = 3; return;
                case AlchemistAtlasTile.ScarfOrange: col = 2; row = 2; return;
                case AlchemistAtlasTile.TunicTeal: col = 3; row = 2; return;
                case AlchemistAtlasTile.LeatherBrown: col = 0; row = 1; return;
                case AlchemistAtlasTile.GoldBuckle: col = 1; row = 1; return;
                case AlchemistAtlasTile.BootsDark: col = 2; row = 1; return;
                case AlchemistAtlasTile.ApronCream: col = 3; row = 1; return;
                case AlchemistAtlasTile.FeatherCyan: col = 0; row = 0; return;
                case AlchemistAtlasTile.HatRimGold: col = 1; row = 0; return;
                case AlchemistAtlasTile.WoodCork: col = 2; row = 0; return;
                case AlchemistAtlasTile.SkinCream: col = 3; row = 0; return;
                default: col = 3; row = 0; return;
            }
        }

        public static ProceduralTextureSet GenerateAlchemistTextures()
        {
            int n = AtlasSize;
            Color[] basePixels = new Color[n * n];
            Color[] msPixels = new Color[n * n];
            float[] heightMap = new float[n * n];

            PaintFaceRegion(basePixels, msPixels, heightMap, n);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.HatPurple, EvaluateHatPurple);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.HairBrown, EvaluateHairBrown);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.ScarfOrange, EvaluateScarfOrange);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.TunicTeal, EvaluateTunicTeal);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.LeatherBrown, EvaluateLeather);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.GoldBuckle, EvaluateGold);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.BootsDark, EvaluateBoots);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.ApronCream, EvaluateApron);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.FeatherCyan, EvaluateFeather);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.HatRimGold, EvaluateHatRimGold);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.WoodCork, EvaluateCork);
            PaintTile(basePixels, msPixels, heightMap, n, AlchemistAtlasTile.SkinCream, EvaluateSkinCream);

            Color[] normalPixels = ComputeSobelNormalMap(heightMap, n, 2.2f);

            Texture2D baseTex = new Texture2D(n, n, TextureFormat.RGBA32, true, false);
            baseTex.name = "T_Proc_Alchemist_BaseColor";
            baseTex.wrapMode = TextureWrapMode.Clamp;
            baseTex.filterMode = FilterMode.Bilinear;
            baseTex.SetPixels(basePixels);
            baseTex.Apply(true, false);

            Texture2D normalTex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
            normalTex.name = "T_Proc_Alchemist_Normal";
            normalTex.wrapMode = TextureWrapMode.Clamp;
            normalTex.filterMode = FilterMode.Bilinear;
            normalTex.SetPixels(normalPixels);
            normalTex.Apply(true, false);

            Texture2D msTex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
            msTex.name = "T_Proc_Alchemist_MetallicSmoothness";
            msTex.wrapMode = TextureWrapMode.Clamp;
            msTex.filterMode = FilterMode.Bilinear;
            msTex.SetPixels(msPixels);
            msTex.Apply(true, false);

            return new ProceduralTextureSet
            {
                BaseColor = baseTex,
                NormalMap = normalTex,
                MetallicSmoothness = msTex
            };
        }

        private delegate void TexelEvaluator(float u, float v, out Color col, out float metallic, out float smoothness, out float height);

        private static void PaintTile(
            Color[] basePx,
            Color[] msPx,
            float[] heightMap,
            int n,
            AlchemistAtlasTile tile,
            TexelEvaluator eval
        )
        {
            GetCellCoords(tile, out int colIdx, out int rowIdx);
            int x0 = colIdx * CellSize;
            int y0 = rowIdx * CellSize;
            for (int dy = 0; dy < CellSize; dy++)
            {
                float v = (dy + 0.5f) / CellSize;
                int y = y0 + dy;
                for (int dx = 0; dx < CellSize; dx++)
                {
                    float u = (dx + 0.5f) / CellSize;
                    int x = x0 + dx;
                    eval(u, v, out Color c, out float met, out float smooth, out float h);
                    int idx = y * n + x;
                    c.a = 1.0f;
                    basePx[idx] = c;
                    msPx[idx] = new Color(met, met, met, smooth);
                    heightMap[idx] = h;
                }
            }
        }

        private static void PaintFaceRegion(Color[] basePx, Color[] msPx, float[] heightMap, int n)
        {
            int regionSize = CellSize * 2;
            int x0 = 0;
            int y0 = CellSize * 2;

            Color skinLight = new Color(0.99f, 0.94f, 0.84f, 1.0f);
            Color skinWarm = new Color(0.95f, 0.86f, 0.72f, 1.0f);
            Color blushColor = new Color(0.96f, 0.68f, 0.58f, 1.0f);
            Color eyeDark = new Color(0.06f, 0.05f, 0.06f, 1.0f);
            Color eyeRim = new Color(0.22f, 0.13f, 0.09f, 1.0f);
            Color cyanCatch = new Color(0.32f, 0.94f, 0.98f, 1.0f);
            Color browColor = new Color(0.24f, 0.14f, 0.09f, 1.0f);
            Color mouthDark = new Color(0.38f, 0.12f, 0.12f, 1.0f);
            Color tongueCoral = new Color(0.94f, 0.44f, 0.40f, 1.0f);

            for (int dy = 0; dy < regionSize; dy++)
            {
                float v = (dy + 0.5f) / regionSize;
                int y = y0 + dy;
                for (int dx = 0; dx < regionSize; dx++)
                {
                    float u = (dx + 0.5f) / regionSize;
                    int x = x0 + dx;

                    float skinGrad = Mathf.Clamp01(v * 0.75f + 0.15f - Mathf.Abs(u - 0.5f) * 0.22f);
                    Color c = Color.Lerp(skinWarm, skinLight, skinGrad);
                    float met = 0.0f;
                    float smooth = 0.22f;
                    float h = 0.50f;

                    float blushL = EllipseDist(u, v, 0.295f, 0.375f, 0.072f, 0.044f);
                    float blushR = EllipseDist(u, v, 0.705f, 0.375f, 0.072f, 0.044f);
                    float blushMask = Mathf.Max(1.0f - SmoothStep(0.35f, 1.0f, blushL), 1.0f - SmoothStep(0.35f, 1.0f, blushR));
                    c = Color.Lerp(c, blushColor, blushMask * 0.45f);

                    float browMask = EvaluateBrowMask(u, v);
                    if (browMask > 0.001f)
                    {
                        c = Color.Lerp(c, browColor, browMask);
                        h += browMask * 0.04f;
                    }

                    float eyeSide = u < 0.5f ? -1.0f : 1.0f;
                    float eyeCx = u < 0.5f ? 0.355f : 0.645f;
                    float eyeCy = 0.485f;
                    float eyeD = EllipseDist(u, v, eyeCx, eyeCy, 0.062f, 0.078f);
                    if (eyeD < 1.12f)
                    {
                        float rim = 1.0f - SmoothStep(0.95f, 1.12f, eyeD);
                        float core = 1.0f - SmoothStep(0.86f, 0.98f, eyeD);
                        c = Color.Lerp(c, eyeRim, rim * 0.85f);
                        c = Color.Lerp(c, eyeDark, core);
                        smooth = Mathf.Lerp(smooth, 0.90f, core);
                        h -= core * 0.08f;

                        float cyanD = EllipseDist(u, v, eyeCx - eyeSide * 0.014f, eyeCy - 0.016f, 0.022f, 0.024f);
                        float cyanMask = (1.0f - SmoothStep(0.75f, 1.0f, cyanD)) * core;
                        c = Color.Lerp(c, cyanCatch, cyanMask * 0.92f);

                        float specD = EllipseDist(u, v, eyeCx + 0.018f, eyeCy + 0.026f, 0.017f, 0.020f);
                        float specMask = (1.0f - SmoothStep(0.65f, 1.0f, specD)) * core;
                        c = Color.Lerp(c, Color.white, specMask);
                    }

                    float mouthD = EvaluateMouthMask(u, v, out float tongueMask);
                    if (mouthD > 0.001f)
                    {
                        Color mCol = Color.Lerp(mouthDark, tongueCoral, tongueMask);
                        c = Color.Lerp(c, mCol, mouthD);
                        h -= mouthD * 0.05f;
                    }

                    float noseD = EllipseDist(u, v, 0.5f, 0.425f, 0.012f, 0.009f);
                    if (noseD < 1.0f)
                    {
                        float nMask = (1.0f - SmoothStep(0.3f, 1.0f, noseD)) * 0.24f;
                        c = Color.Lerp(c, eyeRim, nMask);
                        h += nMask * 0.04f;
                    }

                    int idx = y * n + x;
                    c.a = 1.0f;
                    basePx[idx] = c;
                    msPx[idx] = new Color(met, met, met, smooth);
                    heightMap[idx] = h;
                }
            }
        }

        private static float EvaluateBrowMask(float u, float v)
        {
            float sx = u < 0.5f ? 0.355f : 0.645f;
            float lx = u - sx;
            if (Mathf.Abs(lx) > 0.058f) return 0.0f;
            float archY = 0.605f - lx * lx * 4.2f;
            float dy = Mathf.Abs(v - archY);
            float endTaper = 1.0f - SmoothStep(0.036f, 0.058f, Mathf.Abs(lx));
            return (1.0f - SmoothStep(0.004f, 0.010f, dy)) * endTaper;
        }

        private static float EvaluateMouthMask(float u, float v, out float tongueMask)
        {
            tongueMask = 0.0f;
            float dx = Mathf.Abs(u - 0.5f);
            if (dx > 0.055f || v < 0.28f || v > 0.37f) return 0.0f;
            float smileTop = 0.342f - (dx * dx) * 2.2f;
            float smileBot = 0.300f + (dx * dx) * 9.5f;
            if (v > smileTop + 0.008f || v < smileBot - 0.008f) return 0.0f;
            float topFade = 1.0f - SmoothStep(smileTop - 0.003f, smileTop + 0.005f, v);
            float botFade = SmoothStep(smileBot - 0.005f, smileBot + 0.003f, v);
            float mask = Mathf.Min(topFade, botFade);
            float tDist = EllipseDist(u, v, 0.5f, 0.308f, 0.032f, 0.022f);
            tongueMask = 1.0f - SmoothStep(0.70f, 1.0f, tDist);
            return mask;
        }

        private static void EvaluateHatPurple(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float twill = Mathf.Sin((u + v) * 90.0f) * 0.5f + 0.5f;
            float noise = ValueNoise2D(u * 18.0f, v * 18.0f);
            Color baseC = new Color(0.28f, 0.16f, 0.40f, 1.0f);
            Color weaveC = new Color(0.32f, 0.19f, 0.45f, 1.0f);
            col = Color.Lerp(baseC, weaveC, twill * 0.20f + noise * 0.18f);
            met = 0.0f;
            smooth = 0.16f;
            h = 0.5f + twill * 0.025f + noise * 0.03f;
        }

        private static void EvaluateHairBrown(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float strand = Mathf.Sin(u * 160.0f + Mathf.Sin(v * 18.0f) * 2.4f) * 0.5f + 0.5f;
            float sheen = Mathf.Sin(v * Mathf.PI);
            Color dark = new Color(0.18f, 0.10f, 0.06f, 1.0f);
            Color light = new Color(0.31f, 0.19f, 0.12f, 1.0f);
            col = Color.Lerp(dark, light, strand * 0.55f + sheen * 0.25f);
            met = 0.0f;
            smooth = 0.46f + strand * 0.14f;
            h = 0.5f + strand * 0.10f;
        }

        private static void EvaluateScarfOrange(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float knitX = Mathf.Sin(u * 110.0f);
            float knitY = Mathf.Sin(v * 95.0f + Mathf.Abs(knitX) * 1.4f);
            float knit = (knitX * knitY) * 0.5f + 0.5f;
            Color warm = new Color(0.94f, 0.50f, 0.10f, 1.0f);
            Color deep = new Color(0.76f, 0.34f, 0.06f, 1.0f);
            col = Color.Lerp(deep, warm, knit * 0.65f + 0.25f);
            met = 0.0f;
            smooth = 0.14f;
            h = 0.5f + knit * 0.16f;
        }

        private static void EvaluateTunicTeal(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float weave = (Mathf.Sin(u * 130.0f) * Mathf.Cos(v * 130.0f)) * 0.5f + 0.5f;
            float n = ValueNoise2D(u * 14.0f, v * 14.0f);
            Color baseC = new Color(0.14f, 0.38f, 0.33f, 1.0f);
            Color hiC = new Color(0.22f, 0.50f, 0.44f, 1.0f);
            col = Color.Lerp(baseC, hiC, weave * 0.35f + n * 0.25f);
            if (v < 0.11f)
            {
                col = Color.Lerp(col, new Color(0.84f, 0.64f, 0.24f, 1.0f), 0.72f);
            }
            met = 0.0f;
            smooth = 0.20f;
            h = 0.5f + weave * 0.06f;
        }

        private static void EvaluateLeather(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float grain = ValueNoise2D(u * 36.0f, v * 36.0f);
            Color dark = new Color(0.26f, 0.14f, 0.08f, 1.0f);
            Color warm = new Color(0.40f, 0.22f, 0.12f, 1.0f);
            col = Color.Lerp(dark, warm, grain * 0.75f);
            float stitchLine = Mathf.Exp(-Mathf.Abs(v - 0.16f) * 85.0f) * Mathf.Clamp01(Mathf.Sin(u * 90.0f));
            col = Color.Lerp(col, new Color(0.84f, 0.68f, 0.36f, 1.0f), stitchLine * 0.8f);
            met = 0.0f;
            smooth = 0.36f;
            h = 0.5f + grain * 0.09f + stitchLine * 0.06f;
        }

        private static void EvaluateGold(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float brush = Mathf.Sin(u * 120.0f) * 0.04f + ValueNoise2D(u * 16.0f, v * 16.0f) * 0.08f;
            col = new Color(0.92f + brush, 0.72f + brush, 0.26f, 1.0f);
            met = 0.86f;
            smooth = 0.74f;
            h = 0.5f + brush * 0.25f;
        }

        private static void EvaluateBoots(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float grain = ValueNoise2D(u * 28.0f, v * 28.0f);
            col = Color.Lerp(new Color(0.14f, 0.09f, 0.07f, 1.0f), new Color(0.23f, 0.15f, 0.11f, 1.0f), grain);
            met = 0.05f;
            smooth = 0.38f;
            h = 0.5f + grain * 0.07f;
        }

        private static void EvaluateApron(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float linen = (Mathf.Sin(u * 140.0f) + Mathf.Sin(v * 140.0f)) * 0.25f + 0.5f;
            col = Color.Lerp(new Color(0.85f, 0.79f, 0.67f, 1.0f), new Color(0.95f, 0.91f, 0.82f, 1.0f), linen * 0.6f);
            met = 0.0f;
            smooth = 0.18f;
            h = 0.5f + linen * 0.05f;
        }

        private static void EvaluateFeather(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float barb = Mathf.Sin((v * 55.0f) - Mathf.Abs(u - 0.5f) * 32.0f) * 0.5f + 0.5f;
            float quill = Mathf.Exp(-Mathf.Abs(u - 0.5f) * 28.0f);
            Color cyan = new Color(0.24f, 0.90f, 0.98f, 1.0f);
            Color bright = new Color(0.65f, 0.98f, 1.0f, 1.0f);
            col = Color.Lerp(cyan, bright, barb * 0.75f);
            col = Color.Lerp(col, new Color(0.92f, 0.70f, 0.24f, 1.0f), quill * 0.85f);
            met = 0.12f;
            smooth = 0.62f;
            h = 0.5f + barb * 0.10f + quill * 0.12f;
        }

        private static void EvaluateHatRimGold(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float braid = Mathf.Sin(u * 100.0f + v * 30.0f) * 0.5f + 0.5f;
            col = Color.Lerp(new Color(0.76f, 0.52f, 0.14f, 1.0f), new Color(0.96f, 0.76f, 0.28f, 1.0f), braid);
            met = 0.45f;
            smooth = 0.55f;
            h = 0.5f + braid * 0.08f;
        }

        private static void EvaluateCork(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float pore = ValueNoise2D(u * 42.0f, v * 42.0f);
            col = Color.Lerp(new Color(0.56f, 0.41f, 0.24f, 1.0f), new Color(0.74f, 0.57f, 0.35f, 1.0f), pore);
            met = 0.0f;
            smooth = 0.14f;
            h = 0.5f + pore * 0.12f;
        }

        private static void EvaluateSkinCream(float u, float v, out Color col, out float met, out float smooth, out float h)
        {
            float n = ValueNoise2D(u * 8.0f, v * 8.0f);
            col = Color.Lerp(new Color(0.95f, 0.86f, 0.72f, 1.0f), new Color(0.99f, 0.94f, 0.84f, 1.0f), n * 0.5f + 0.35f);
            met = 0.0f;
            smooth = 0.22f;
            h = 0.5f;
        }

        private static Color[] ComputeSobelNormalMap(float[] h, int n, float strength)
        {
            Color[] outPx = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int minX;
                    int maxX;
                    int minY;
                    int maxY;
                    if (x < CellSize * 2 && y >= CellSize * 2)
                    {
                        minX = 0; maxX = CellSize * 2 - 1;
                        minY = CellSize * 2; maxY = n - 1;
                    }
                    else
                    {
                        minX = (x / CellSize) * CellSize;
                        maxX = minX + CellSize - 1;
                        minY = (y / CellSize) * CellSize;
                        maxY = minY + CellSize - 1;
                    }

                    int xm = Mathf.Max(minX, x - 1);
                    int xp = Mathf.Min(maxX, x + 1);
                    int ym = Mathf.Max(minY, y - 1);
                    int yp = Mathf.Min(maxY, y + 1);

                    float tl = h[yp * n + xm];
                    float t = h[yp * n + x];
                    float tr = h[yp * n + xp];
                    float l = h[y * n + xm];
                    float r = h[y * n + xp];
                    float bl = h[ym * n + xm];
                    float b = h[ym * n + x];
                    float br = h[ym * n + xp];

                    float dX = (tr + 2.0f * r + br) - (tl + 2.0f * l + bl);
                    float dY = (tl + 2.0f * t + tr) - (bl + 2.0f * b + br);

                    Vector3 normal = new Vector3(-dX * strength, -dY * strength, 1.0f).normalized;
                    outPx[y * n + x] = new Color(
                        normal.x * 0.5f + 0.5f,
                        normal.y * 0.5f + 0.5f,
                        normal.z * 0.5f + 0.5f,
                        1.0f
                    );
                }
            }
            return outPx;
        }

        private static float EllipseDist(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / Mathf.Max(1e-5f, rx);
            float dy = (v - cy) / Mathf.Max(1e-5f, ry);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-6f, e1 - e0));
            return t * t * (3.0f - 2.0f * t);
        }

        private static float ValueNoise2D(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3.0f - 2.0f * fx);
            float uy = fy * fy * (3.0f - 2.0f * fy);

            float n00 = Hash21(ix, iy);
            float n10 = Hash21(ix + 1, iy);
            float n01 = Hash21(ix, iy + 1);
            float n11 = Hash21(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, ux), Mathf.Lerp(n01, n11, ux), uy);
        }

        private static float Hash21(int x, int y)
        {
            float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }
    }
}
