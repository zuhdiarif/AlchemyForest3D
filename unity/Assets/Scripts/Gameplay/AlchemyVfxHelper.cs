using UnityEngine;
using UnityEngine.Rendering;

namespace AlchemyForest.Gameplay
{
    public static class AlchemyVfxHelper
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int UseRadialFalloffId = Shader.PropertyToID("_UseRadialFalloff");
        private static readonly int SoftnessId = Shader.PropertyToID("_Softness");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        private static Texture2D _softGlowTexture;
        private static Texture2D _softSmokeTexture;
        private static Material _additiveParticleMat;
        private static Material _alphaParticleMat;
        private static Material _cleanTrailMat;
        private static Material _contactShadowMat;

        public static Texture2D GetSoftGlowTexture()
        {
            if (_softGlowTexture != null)
            {
                return _softGlowTexture;
            }

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ProceduralSoftGlow";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2.0f - 1.0f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2.0f - 1.0f;
                    float r2 = nx * nx + ny * ny;
                    float r = Mathf.Sqrt(r2);
                    float edgeFade = 1.0f - SmoothStepEdge(0.58f, 1.0f, r);
                    float alpha = Mathf.Clamp01(Mathf.Exp(-r2 * 3.2f) * edgeFade);
                    pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _softGlowTexture = tex;
            return _softGlowTexture;
        }

        public static Texture2D GetSoftSmokeTexture()
        {
            if (_softSmokeTexture != null)
            {
                return _softSmokeTexture;
            }

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ProceduralSoftSmoke";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size;
                float ny = py * 2.0f - 1.0f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size;
                    float nx = px * 2.0f - 1.0f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float radial = Mathf.Pow(Mathf.Clamp01(1.0f - r), 1.15f);
                    float n1 = Mathf.PerlinNoise(px * 3.4f + 4.1f, py * 3.4f + 7.3f);
                    float n2 = Mathf.PerlinNoise(px * 6.8f + 11.7f, py * 6.8f + 2.9f);
                    float puffNoise = n1 * 0.65f + n2 * 0.35f;
                    float edgeFade = 1.0f - SmoothStepEdge(0.64f, 1.0f, r);
                    float alpha = Mathf.Clamp01(radial * Mathf.Lerp(0.60f, 1.25f, puffNoise) * edgeFade);
                    pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _softSmokeTexture = tex;
            return _softSmokeTexture;
        }

        public static Material GetParticleMaterial(bool additive)
        {
            if (additive && _additiveParticleMat != null)
            {
                return _additiveParticleMat;
            }
            if (!additive && _alphaParticleMat != null)
            {
                return _alphaParticleMat;
            }

            Shader softShader = Shader.Find("AlchemyForest/ParticleSoftGlow");
            bool isSoftShader = softShader != null;
            Shader sh = softShader;
            if (sh == null)
            {
                sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (sh == null)
            {
                sh = Shader.Find("Sprites/Default");
            }
            if (sh == null)
            {
                return null;
            }

            Material mat = new Material(sh);
            mat.name = additive ? "M_AlchemyVfxParticleAdditive" : "M_AlchemyVfxParticleAlpha";
            mat.hideFlags = HideFlags.HideAndDontSave;
            Texture2D tex = additive ? GetSoftGlowTexture() : GetSoftSmokeTexture();

            if (mat.HasProperty(MainTexId)) mat.SetTexture(MainTexId, tex);
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, tex);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, Color.white);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, Color.white);

            if (isSoftShader)
            {
                mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
                mat.SetFloat(DstBlendId, (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                mat.SetFloat(UseRadialFalloffId, 1.0f);
                mat.SetFloat(SoftnessId, additive ? 0.90f : 0.60f);
                mat.SetFloat(IntensityId, additive ? 1.45f : 1.05f);
                mat.renderQueue = 3000;
            }
            else
            {
                ConfigureFallbackTransparent(mat, additive);
            }

            if (additive)
            {
                _additiveParticleMat = mat;
            }
            else
            {
                _alphaParticleMat = mat;
            }
            return mat;
        }

        public static Material GetCleanUnlitTrailMaterial()
        {
            if (_cleanTrailMat != null)
            {
                return _cleanTrailMat;
            }

            Shader softShader = Shader.Find("AlchemyForest/ParticleSoftGlow");
            bool isSoftShader = softShader != null;
            Shader sh = softShader;
            if (sh == null)
            {
                sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (sh == null)
            {
                sh = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (sh == null)
            {
                sh = Shader.Find("Sprites/Default");
            }
            if (sh == null)
            {
                return null;
            }

            Material mat = new Material(sh);
            mat.name = "M_AlchemyVfxCleanTrail";
            mat.hideFlags = HideFlags.HideAndDontSave;

            if (mat.HasProperty(MainTexId)) mat.SetTexture(MainTexId, Texture2D.whiteTexture);
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, Texture2D.whiteTexture);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, Color.white);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, Color.white);

            if (isSoftShader)
            {
                mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
                mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat(UseRadialFalloffId, 0.0f);
                mat.SetFloat(SoftnessId, 1.0f);
                mat.SetFloat(IntensityId, 1.15f);
                mat.renderQueue = 3000;
            }
            else
            {
                ConfigureFallbackTransparent(mat, false);
            }

            _cleanTrailMat = mat;
            return _cleanTrailMat;
        }

        public static Material GetContactShadowMaterial()
        {
            if (_contactShadowMat != null)
            {
                return _contactShadowMat;
            }
            Shader softShader = Shader.Find("AlchemyForest/ParticleSoftGlow");
            bool isSoftShader = softShader != null;
            Shader sh = softShader != null ? softShader : Shader.Find("Sprites/Default");
            if (sh == null)
            {
                return null;
            }

            Material mat = new Material(sh);
            mat.name = "M_AlchemyContactShadow";
            mat.hideFlags = HideFlags.HideAndDontSave;
            Texture2D tex = isSoftShader ? Texture2D.whiteTexture : GetSoftGlowTexture();
            if (mat.HasProperty(MainTexId)) mat.SetTexture(MainTexId, tex);
            if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, tex);
            Color baseShadow = new Color(0.04f, 0.05f, 0.06f, 0.48f);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, baseShadow);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseShadow);
            if (isSoftShader)
            {
                mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
                mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat(UseRadialFalloffId, 1.0f);
                mat.SetFloat(SoftnessId, 1.55f);
                mat.SetFloat(IntensityId, 1.0f);
                mat.renderQueue = 2990;
            }
            else
            {
                ConfigureFallbackTransparent(mat, false);
            }
            _contactShadowMat = mat;
            return _contactShadowMat;
        }

        public static Color SampleGroundColorForPosition(Vector3 worldPos)
        {
            if (Mathf.Abs(worldPos.x) <= 5.0f && worldPos.z >= -0.6f && worldPos.z <= 8.2f)
            {
                return new Color(0.78f, 0.64f, 0.46f, 0.55f);
            }

            Vector2 xz = new Vector2(worldPos.x, worldPos.z);
            if (Vector2.Distance(xz, new Vector2(15.5f, -13.5f)) < 8.5f)
            {
                return new Color(0.54f, 0.68f, 0.52f, 0.62f);
            }
            if (Vector2.Distance(xz, new Vector2(-16.5f, 14.0f)) < 8.5f)
            {
                return new Color(0.48f, 0.52f, 0.68f, 0.62f);
            }
            if (Vector2.Distance(xz, new Vector2(21.5f, 18.0f)) < 10.5f || Vector2.Distance(xz, new Vector2(9.5f, -4.5f)) < 5.5f)
            {
                return new Color(0.76f, 0.80f, 0.82f, 0.58f);
            }
            return AlchemyPalette.DustMeadow;
        }

        private static float SmoothStepEdge(float edge0, float edge1, float x)
        {
            float denom = edge1 - edge0;
            if (Mathf.Abs(denom) < 1e-5f)
            {
                return x >= edge1 ? 1.0f : 0.0f;
            }
            float u = Mathf.Clamp01((x - edge0) / denom);
            return u * u * (3.0f - 2.0f * u);
        }

        private static void ConfigureFallbackTransparent(Material mat, bool additive)
        {
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1.0f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, additive ? 2.0f : 0.0f);
            if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
        }
    }
}
