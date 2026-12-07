using System;
using System.Collections.Generic;
using System.IO;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

public static class AlchemyUiAssetBaker
{
    private const string FontsDir = "Assets/Resources/UI/Fonts";
    private const string IconsDir = "Assets/Resources/UI/Icons";
    private const string ArtDir = "Assets/Resources/UI/Art";
    private const string ProcPrefabsDir = ProceduralAssetBaker.PrefabsDir;

    private const string AsciiCharset =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 " +
        ".,;:!?-+*/=()[]{}<>%&#@'\"_|~/\\•°—×";

    public static void BakeAllUiAssets()
    {
        EnsureDirectories();
        EnsureTmpEssentialResources();
        BakeSdfFonts();
        BakeProceduralArtSprites();
        BakeAll3DIcons();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[AlchemyUiAssetBaker] All HD 2048px SSD fonts, 3D icons, and illustrated UI sprites baked cleanly.");
    }

    private static void EnsureDirectories()
    {
        Directory.CreateDirectory(FontsDir);
        Directory.CreateDirectory(IconsDir);
        Directory.CreateDirectory(ArtDir);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void EnsureTmpEssentialResources()
    {
        if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
        {
            return;
        }
        string[] candidates = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
        if (candidates.Length > 0)
        {
            AssetDatabase.ImportPackage(candidates[0], false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[AlchemyUiAssetBaker] Imported TMP Essential Resources from " + candidates[0]);
        }
        else
        {
            Debug.LogWarning("[AlchemyUiAssetBaker] Could not locate TMP Essential Resources.unitypackage");
        }
    }

    private static void BakeSdfFonts()
    {
        BakeSingleSdfFont(FontsDir + "/AlchemyDisplay.ttf", FontsDir + "/AlchemyDisplaySDF.asset");
        BakeSingleSdfFont(FontsDir + "/AlchemyBody.ttf", FontsDir + "/AlchemyBodySDF.asset");
        BakeSingleSdfFont(FontsDir + "/AlchemyBodyBold.ttf", FontsDir + "/AlchemyBodyBoldSDF.asset");
    }

    private static void BakeSingleSdfFont(string ttfPath, string outAssetPath)
    {
        Font srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (srcFont == null)
        {
            Debug.LogWarning("[AlchemyUiAssetBaker] Missing font file: " + ttfPath);
            return;
        }

        if (File.Exists(outAssetPath))
        {
            AssetDatabase.DeleteAsset(outAssetPath);
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            srcFont,
            96,
            10,
            GlyphRenderMode.SDFAA,
            2048,
            2048,
            AtlasPopulationMode.Dynamic,
            true
        );

        fontAsset.name = Path.GetFileNameWithoutExtension(outAssetPath);
        fontAsset.TryAddCharacters(AsciiCharset, out _);

        TMP_FontAsset liberationFallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (liberationFallback != null)
        {
            if (fontAsset.fallbackFontAssetTable == null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!fontAsset.fallbackFontAssetTable.Contains(liberationFallback))
            {
                fontAsset.fallbackFontAssetTable.Add(liberationFallback);
            }
        }

        SerializedObject fontSo = new SerializedObject(fontAsset);
        SerializedProperty clearDynProp = fontSo.FindProperty("m_ClearDynamicDataOnBuild");
        if (clearDynProp != null)
        {
            clearDynProp.boolValue = false;
            fontSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Shader sdfShader = Shader.Find("TextMeshPro/Distance Field SSD");
        if (sdfShader == null) sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field SSD");
        if (sdfShader == null) sdfShader = Shader.Find("TextMeshPro/Distance Field");

        AssetDatabase.CreateAsset(fontAsset, outAssetPath);

        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
            fontAsset.atlasTexture.filterMode = FilterMode.Bilinear;
            fontAsset.atlasTexture.anisoLevel = 0;
            fontAsset.atlasTexture.mipMapBias = -0.5f;
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, outAssetPath);
        }

        if (fontAsset.material != null)
        {
            fontAsset.material.name = fontAsset.name + " Material";
            if (sdfShader != null)
            {
                fontAsset.material.shader = sdfShader;
            }
            if (fontAsset.material.HasProperty("_TextureWidth")) fontAsset.material.SetFloat("_TextureWidth", 2048.0f);
            if (fontAsset.material.HasProperty("_TextureHeight")) fontAsset.material.SetFloat("_TextureHeight", 2048.0f);
            if (fontAsset.material.HasProperty("_GradientScale")) fontAsset.material.SetFloat("_GradientScale", 11.0f);
            if (fontAsset.material.HasProperty("_Sharpness")) fontAsset.material.SetFloat("_Sharpness", 0.45f);
            if (fontAsset.material.HasProperty("_FaceDilate")) fontAsset.material.SetFloat("_FaceDilate", 0.025f);
            if (fontAsset.material.HasProperty("_PerspectiveFilter")) fontAsset.material.SetFloat("_PerspectiveFilter", 0.0f);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.material.mainTexture = fontAsset.atlasTexture;
            }
            AssetDatabase.AddObjectToAsset(fontAsset.material, outAssetPath);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
    }

    private static void BakeAll3DIcons()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogWarning("[AlchemyUiAssetBaker] Skipping 3D icon bake in -nographics mode to preserve existing icon PNGs.");
            return;
        }

        string prevScenePath = SceneManager.GetActiveScene().path;
        Scene tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        bool prevFog = RenderSettings.fog;
        AmbientMode prevAmb = RenderSettings.ambientMode;
        Color prevAmbLight = RenderSettings.ambientLight;
        Material prevSky = RenderSettings.skybox;

        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.58f, 1.0f);
        RenderSettings.skybox = null;

        GameObject keyGo = new GameObject("IconKeyLight");
        Light keyLight = keyGo.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.color = new Color(1.0f, 0.96f, 0.88f, 1.0f);
        keyLight.intensity = 1.45f;
        keyGo.transform.rotation = Quaternion.Euler(34.0f, -155.0f, 0.0f);

        GameObject rimGo = new GameObject("IconRimLight");
        Light rimLight = rimGo.AddComponent<Light>();
        rimLight.type = LightType.Directional;
        rimLight.color = new Color(0.72f, 0.90f, 1.0f, 1.0f);
        rimLight.intensity = 0.65f;
        rimGo.transform.rotation = Quaternion.Euler(20.0f, 35.0f, 0.0f);

        GameObject camGo = new GameObject("IconCam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.0f, 0.0f, 0.0f, 0.0f);
        cam.fieldOfView = 30.0f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40.0f;
        cam.allowHDR = false;
        cam.allowMSAA = true;
        UniversalAdditionalCameraData ucd = camGo.AddComponent<UniversalAdditionalCameraData>();
        ucd.renderPostProcessing = false;

        Shader phongShader = AlchemyForestSceneBuilder.LoadShaderOrFallback("AlchemyForest/StylizedPhong");
        Dictionary<string, Material> customMats = AlchemyForestSceneBuilder.CreateCustomMaterials();
        Dictionary<string, Material> convertedCache = new Dictionary<string, Material>();

        RenderIcon(cam, ProcPrefabsDir + "/Alchemist.prefab", IconsDir + "/icon_alchemist_portrait.png", customMats, convertedCache, phongShader, new Vector3(0.28f, 0.14f, 0.95f), isAlchemist: true, portraitBustOnly: true);
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Emberleaf.prefab", IconsDir + "/icon_emberleaf.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.45f, 0.68f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Mooncap.prefab", IconsDir + "/icon_mooncap.png", customMats, convertedCache, phongShader, new Vector3(0.56f, 0.42f, 0.71f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Mooncap.prefab", IconsDir + "/icon_mooncap_mutated.png", customMats, convertedCache, phongShader, new Vector3(0.56f, 0.42f, 0.71f), useMutatedHerb: true);
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Dewberry.prefab", IconsDir + "/icon_dewberry.png", customMats, convertedCache, phongShader, new Vector3(0.60f, 0.46f, 0.65f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Sunbloom.prefab", IconsDir + "/icon_sunbloom.png", customMats, convertedCache, phongShader, new Vector3(0.56f, 0.46f, 0.68f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Frostmint.prefab", IconsDir + "/icon_frostmint.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.44f, 0.68f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Venommoss.prefab", IconsDir + "/icon_venommoss.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.45f, 0.68f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Nightshade.prefab", IconsDir + "/icon_nightshade.png", customMats, convertedCache, phongShader, new Vector3(0.56f, 0.42f, 0.71f));
        RenderIcon(cam, ProcPrefabsDir + "/Herb_Cinderroot.prefab", IconsDir + "/icon_cinderroot.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.45f, 0.68f));

        RenderIcon(cam, ProcPrefabsDir + "/Node_OreVein.prefab", IconsDir + "/icon_ore_iron.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.44f, 0.70f), oreCrystalMat: customMats["ore_iron"]);
        RenderIcon(cam, ProcPrefabsDir + "/Node_OreVein.prefab", IconsDir + "/icon_ore_sulfur.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.44f, 0.70f), oreCrystalMat: customMats["ore_sulfur"]);
        RenderIcon(cam, ProcPrefabsDir + "/Node_OreVein.prefab", IconsDir + "/icon_ore_quartz.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.44f, 0.70f), oreCrystalMat: customMats["ore_quartz"]);
        RenderIcon(cam, ProcPrefabsDir + "/Node_OreVein.prefab", IconsDir + "/icon_ore_diamond.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.44f, 0.70f), oreCrystalMat: customMats["ore_diamond"]);

        RenderIcon(cam, ProcPrefabsDir + "/Prop_Cauldron.prefab", IconsDir + "/icon_cauldron.png", customMats, convertedCache, phongShader, new Vector3(0.45f, 0.40f, 0.80f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_AlchemyTable.prefab", IconsDir + "/icon_station_trituration.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.42f, 0.69f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_AblutionBasin.prefab", IconsDir + "/icon_station_ablution.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.45f, 0.70f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_CrucibleFurnace.prefab", IconsDir + "/icon_station_calcination.png", customMats, convertedCache, phongShader, new Vector3(0.45f, 0.32f, 0.84f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_MacerationRack.prefab", IconsDir + "/icon_station_maceration.png", customMats, convertedCache, phongShader, new Vector3(0.50f, 0.34f, 0.79f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_AlembicStill.prefab", IconsDir + "/icon_station_distillation.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.36f, 0.75f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_CrystallizerPress.prefab", IconsDir + "/icon_station_crystallization.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.38f, 0.74f));

        RenderIcon(cam, ProcPrefabsDir + "/Enemy_SporeSlime.prefab", IconsDir + "/icon_creature_slime.png", customMats, convertedCache, phongShader, new Vector3(0.42f, 0.34f, 0.84f));
        RenderIcon(cam, ProcPrefabsDir + "/Enemy_MireBeetle.prefab", IconsDir + "/icon_creature_beetle.png", customMats, convertedCache, phongShader, new Vector3(0.58f, 0.40f, 0.71f));
        RenderIcon(cam, ProcPrefabsDir + "/Enemy_ShadowWolf.prefab", IconsDir + "/icon_creature_wolf.png", customMats, convertedCache, phongShader, new Vector3(0.62f, 0.32f, 0.72f));
        RenderIcon(cam, ProcPrefabsDir + "/Enemy_StoneGolem.prefab", IconsDir + "/icon_creature_golem.png", customMats, convertedCache, phongShader, new Vector3(0.45f, 0.28f, 0.85f));
        RenderIcon(cam, ProcPrefabsDir + "/Morph_Frog.prefab", IconsDir + "/icon_creature_frog.png", customMats, convertedCache, phongShader, new Vector3(0.55f, 0.38f, 0.74f));
        RenderIcon(cam, ProcPrefabsDir + "/NPC_Merchant.prefab", IconsDir + "/icon_merchant.png", customMats, convertedCache, phongShader, new Vector3(0.28f, 0.16f, 0.94f), portraitBustOnly: true);
        RenderIcon(cam, ProcPrefabsDir + "/Prop_ThrownPotion.prefab", IconsDir + "/icon_potion_3d.png", customMats, convertedCache, phongShader, new Vector3(0.42f, 0.30f, 0.86f));
        RenderIcon(cam, ProcPrefabsDir + "/Prop_AlchemistStaffBlade.prefab", IconsDir + "/icon_staff_blade.png", customMats, convertedCache, phongShader, new Vector3(0.62f, 0.25f, 0.74f));

        RenderSettings.fog = prevFog;
        RenderSettings.ambientMode = prevAmb;
        RenderSettings.ambientLight = prevAmbLight;
        RenderSettings.skybox = prevSky;

        if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
        {
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
        }
        else
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    private static void RenderIcon(
        Camera cam,
        string assetPath,
        string outPngPath,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader,
        Vector3 viewDir,
        bool isAlchemist = false,
        bool useMutatedHerb = false,
        Material oreCrystalMat = null,
        bool portraitBustOnly = false
    )
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("[AlchemyUiAssetBaker] Missing prefab for icon: " + assetPath);
            return;
        }

        GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        AlchemyForestSceneBuilder.ApplyMaterialsToAsset(go, customMats, convertedCache, phongShader, isAlchemist, useMutatedHerb, false, oreCrystalMat);

        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(Vector3.zero, Vector3.one * 0.5f);
        bool hasBounds = false;
        foreach (Renderer r in renderers)
        {
            if (!hasBounds)
            {
                b = r.bounds;
                hasBounds = true;
            }
            else
            {
                b.Encapsulate(r.bounds);
            }
        }

        Vector3 focusCenter = b.center;
        float radius = Mathf.Max(0.25f, b.extents.magnitude);
        if (portraitBustOnly)
        {
            focusCenter = b.center + Vector3.up * (b.extents.y * 0.28f);
            radius = Mathf.Max(0.28f, b.extents.y * 0.62f);
        }

        Vector3 dir = viewDir.normalized;
        float halfFovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float dist = (radius / Mathf.Tan(halfFovRad)) * (portraitBustOnly ? 1.12f : 1.08f);

        cam.transform.position = focusCenter + dir * dist;
        cam.transform.LookAt(focusCenter, Vector3.up);

        int size = 256;
        RenderTexture rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture = rt;
        Texture2D readTex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        cam.backgroundColor = new Color(0.0f, 0.0f, 0.0f, 1.0f);
        cam.Render();
        RenderTexture.active = rt;
        readTex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        Color[] blackPx = readTex.GetPixels();

        cam.backgroundColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        cam.Render();
        RenderTexture.active = rt;
        readTex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        Color[] whitePx = readTex.GetPixels();

        Color[] outPx = new Color[blackPx.Length];
        for (int i = 0; i < blackPx.Length; i++)
        {
            float diff = ((whitePx[i].r - blackPx[i].r) + (whitePx[i].g - blackPx[i].g) + (whitePx[i].b - blackPx[i].b)) / 3.0f;
            float a = Mathf.Clamp01(1.0f - diff);
            if (a < 0.02f)
            {
                outPx[i] = new Color(0.0f, 0.0f, 0.0f, 0.0f);
            }
            else
            {
                outPx[i] = new Color(
                    Mathf.Clamp01(blackPx[i].r / a),
                    Mathf.Clamp01(blackPx[i].g / a),
                    Mathf.Clamp01(blackPx[i].b / a),
                    a
                );
            }
        }

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(outPx);
        tex.Apply();

        File.WriteAllBytes(outPngPath, tex.EncodeToPNG());

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(readTex);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(go);

        ConfigureSpriteImporter(outPngPath, Vector4.zero);
    }

    private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = 100.0f;
            if (border != Vector4.zero)
            {
                ti.spriteBorder = border;
            }
            ti.SaveAndReimport();
        }
    }

    private static void SaveTextureSprite(Texture2D tex, string assetPath, Vector4 border)
    {
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        ConfigureSpriteImporter(assetPath, border);
    }

    private static void BakeProceduralArtSprites()
    {
        SaveTextureSprite(BuildCedarFrame(256, 48.0f), ArtDir + "/ui_frame_cedar.png", new Vector4(48, 48, 48, 48));
        SaveTextureSprite(BuildParchmentFrame(256, 40.0f), ArtDir + "/ui_frame_parchment.png", new Vector4(40, 40, 40, 40));
        SaveTextureSprite(BuildGlossButton(256, 128, 28.0f), ArtDir + "/ui_button_gloss.png", new Vector4(32, 32, 32, 32));
        SaveTextureSprite(BuildRibbonBanner(512, 128), ArtDir + "/ui_ribbon_banner.png", new Vector4(64, 24, 64, 24));
        SaveTextureSprite(BuildBookSpread(1600, 1000), ArtDir + "/ui_book_spread.png", Vector4.zero);
        SaveTextureSprite(BuildPortraitRing(256), ArtDir + "/ui_portrait_ring.png", Vector4.zero);
        SaveTextureSprite(BuildWaxSeal(192), ArtDir + "/ui_wax_seal.png", Vector4.zero);
        SaveTextureSprite(BuildPhaseWheel(512), ArtDir + "/ui_phase_wheel.png", Vector4.zero);
        SaveTextureSprite(BuildBagIcon(128), ArtDir + "/ui_bag.png", Vector4.zero);
        SaveTextureSprite(BuildGlowHalo(256), ArtDir + "/ui_glow_halo.png", Vector4.zero);
        SaveTextureSprite(BuildSparkleStar(128), ArtDir + "/ui_sparkle_star.png", Vector4.zero);

        SaveTextureSprite(BuildWaveDiagram(256, 112, 0), ArtDir + "/ui_wave_inphase.png", Vector4.zero);
        SaveTextureSprite(BuildWaveDiagram(256, 112, 1), ArtDir + "/ui_wave_hybrid.png", Vector4.zero);
        SaveTextureSprite(BuildWaveDiagram(256, 112, 2), ArtDir + "/ui_wave_antiphase.png", Vector4.zero);

        SaveTextureSprite(BuildEssenceEmblem(128, 0), ArtDir + "/emblem_ignis.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 1), ArtDir + "/emblem_cryo.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 2), ArtDir + "/emblem_terra.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 3), ArtDir + "/emblem_vitalis.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 4), ArtDir + "/emblem_aether.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 5), ArtDir + "/emblem_venom.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 6), ArtDir + "/emblem_feral.png", Vector4.zero);
        SaveTextureSprite(BuildEssenceEmblem(128, 7), ArtDir + "/emblem_flux.png", Vector4.zero);

        SaveTextureSprite(BuildUtilityIcon(128, 0), ArtDir + "/ui_heart.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 1), ArtDir + "/ui_coin.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 2), ArtDir + "/ui_vial.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 3), ArtDir + "/ui_pickaxe.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 4), ArtDir + "/ui_book.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 5), ArtDir + "/ui_droplet.png", Vector4.zero);
        SaveTextureSprite(BuildUtilityIcon(128, 6), ArtDir + "/ui_prism.png", Vector4.zero);

        SaveTextureSprite(BuildFlaskLayer(128, true), ArtDir + "/ui_flask_liquid.png", Vector4.zero);
        SaveTextureSprite(BuildFlaskLayer(128, false), ArtDir + "/ui_flask_glass.png", Vector4.zero);

        SaveTextureSprite(BuildDeliveryFormIcon(128, 0), ArtDir + "/ui_form_drink.png", Vector4.zero);
        SaveTextureSprite(BuildDeliveryFormIcon(128, 1), ArtDir + "/ui_form_splash.png", Vector4.zero);
        SaveTextureSprite(BuildDeliveryFormIcon(128, 2), ArtDir + "/ui_form_cloud.png", Vector4.zero);
        SaveTextureSprite(BuildDeliveryFormIcon(128, 3), ArtDir + "/ui_form_bomb.png", Vector4.zero);
    }

    private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (b - new Vector2(r, r));
        return new Vector2(Mathf.Max(q.x, 0.0f), Mathf.Max(q.y, 0.0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0.0f) - r;
    }

    private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    private static Texture2D BuildCedarFrame(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = SdRoundedBox(p, new Vector2(half - 4.0f, half - 4.0f), radius);
                float alpha = Mathf.Clamp01(0.5f - d);
                float woodGrain = Mathf.Sin((y + Mathf.Sin(x * 0.06f) * 4.0f) * 0.25f) * 0.06f;
                Color c = new Color(0.86f + woodGrain, 0.80f + woodGrain * 0.8f, 0.74f + woodGrain * 0.6f, 1.0f);
                float outerBevel = Mathf.Exp(-Mathf.Abs(d + 5.0f) * 0.35f);
                c = Color.Lerp(c, new Color(1.0f, 0.88f, 0.56f, 1.0f), outerBevel * 0.75f);
                if (d > -2.5f)
                {
                    c = Color.Lerp(c, new Color(0.45f, 0.30f, 0.18f, 1.0f), 0.55f);
                }
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildParchmentFrame(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float d = SdRoundedBox(p, new Vector2(half - 3.0f, half - 3.0f), radius);
                float alpha = Mathf.Clamp01(0.5f - d);
                float paperGrain = (Mathf.Sin(x * 0.35f) * Mathf.Cos(y * 0.41f)) * 0.015f;
                float edgeShade = Mathf.SmoothStep(-24.0f, 0.0f, d) * 0.08f;
                Color c = new Color(1.0f + paperGrain - edgeShade, 0.99f + paperGrain - edgeShade * 1.1f, 0.96f - edgeShade * 1.2f, 1.0f);
                float innerLine = Mathf.Exp(-Mathf.Abs(d + 11.0f) * 0.95f);
                c = Color.Lerp(c, new Color(0.76f, 0.58f, 0.28f, 1.0f), innerLine * 0.52f);
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildGlossButton(int w, int h, float radius)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)h;
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - hw, y + 0.5f - hh);
                float d = SdRoundedBox(p, new Vector2(hw - 3.0f, hh - 3.0f), radius);
                float alpha = Mathf.Clamp01(0.5f - d);
                float topGloss = Mathf.SmoothStep(0.45f, 0.95f, ny) * 0.16f;
                float botShade = Mathf.SmoothStep(0.35f, 0.0f, ny) * 0.14f;
                Color c = new Color(0.94f + topGloss - botShade, 0.94f + topGloss - botShade, 0.92f + topGloss - botShade, 1.0f);
                float rim = Mathf.Exp(-Mathf.Abs(d + 3.5f) * 0.7f);
                c = Color.Lerp(c, new Color(1.0f, 0.95f, 0.76f, 1.0f), rim * 0.65f);
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildRibbonBanner(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f - hh) / hh;
            for (int x = 0; x < w; x++)
            {
                float ax = Mathf.Abs(x + 0.5f - hw);
                float notch = Mathf.Max(0.0f, 28.0f * (1.0f - Mathf.Abs(ny)));
                float dx = ax - (hw - 6.0f - notch);
                float dy = Mathf.Abs(y + 0.5f - hh) - (hh - 8.0f);
                float d = Mathf.Max(dx, dy);
                float alpha = Mathf.Clamp01(0.5f - d);
                float sheen = (1.0f - Mathf.Abs(ny)) * 0.14f;
                float goldLine = Mathf.Exp(-Mathf.Abs(Mathf.Abs(ny) - 0.80f) * 14.0f);
                Color baseCol = new Color(0.92f + sheen, 0.88f + sheen, 0.82f + sheen, 1.0f);
                Color c = Color.Lerp(baseCol, new Color(1.0f, 0.86f, 0.44f, 1.0f), goldLine * 0.85f);
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildBookSpread(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - hw, y + 0.5f - hh);
                float coverDist = SdRoundedBox(p, new Vector2(hw - 6.0f, hh - 6.0f), 26.0f);
                float alpha = Mathf.Clamp01(0.5f - coverDist);

                Color leather = new Color(0.30f, 0.18f, 0.12f, 1.0f);
                float grain = Mathf.Sin(x * 0.23f + y * 0.17f) * 0.015f;
                leather = new Color(leather.r + grain, leather.g + grain, leather.b + grain, 1.0f);

                bool cornerClasp = Mathf.Abs(p.x) > hw - 58.0f && Mathf.Abs(p.y) > hh - 58.0f && coverDist > -48.0f;
                if (cornerClasp)
                {
                    leather = Color.Lerp(leather, new Color(0.86f, 0.68f, 0.26f, 1.0f), 0.78f);
                }

                float pageDist = SdRoundedBox(p, new Vector2(hw - 26.0f, hh - 24.0f), 14.0f);
                float pageMask = Mathf.Clamp01(0.5f - pageDist);

                float edgeStack = SdRoundedBox(p + new Vector2(0.0f, 3.0f), new Vector2(hw - 19.0f, hh - 19.0f), 16.0f);
                float stackMask = Mathf.Clamp01(0.5f - edgeStack) * (1.0f - pageMask);
                Color col = Color.Lerp(leather, new Color(0.76f, 0.69f, 0.56f, 1.0f), stackMask);

                float spineDist = Mathf.Abs(p.x);
                float spineShadow = Mathf.Exp(-spineDist * 0.048f) * 0.24f;
                float paperFiber = (Mathf.Sin(x * 0.37f) * Mathf.Cos(y * 0.43f)) * 0.012f;
                float edgeVignette = Mathf.SmoothStep(-36.0f, 0.0f, pageDist) * 0.07f;

                Color paper = new Color(
                    Mathf.Clamp01(0.965f - spineShadow - edgeVignette + paperFiber),
                    Mathf.Clamp01(0.925f - spineShadow * 1.05f - edgeVignette * 1.1f + paperFiber),
                    Mathf.Clamp01(0.835f - spineShadow * 1.15f - edgeVignette * 1.2f),
                    1.0f
                );

                float pageRule = Mathf.Exp(-Mathf.Abs(pageDist + 14.0f) * 0.85f);
                paper = Color.Lerp(paper, new Color(0.74f, 0.56f, 0.26f, 1.0f), pageRule * 0.48f);

                if (spineDist < 4.5f)
                {
                    float stitch = Mathf.Abs(Mathf.Sin(y * 0.22f)) > 0.75f ? 0.5f : 0.25f;
                    paper = Color.Lerp(paper, new Color(0.24f, 0.15f, 0.10f, 1.0f), stitch);
                }

                col = Color.Lerp(col, paper, pageMask);
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildPortraitRing(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        float rOuter = half - 4.0f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float r = p.magnitude;
                float alpha = Mathf.Clamp01(rOuter - r + 0.5f);
                float norm = r / rOuter;
                Color bg = Color.Lerp(new Color(0.96f, 0.92f, 0.82f, 1.0f), new Color(0.84f, 0.78f, 0.64f, 1.0f), norm * norm);
                float goldRing = Mathf.Exp(-Mathf.Abs(norm - 0.90f) * 24.0f);
                float darkRim = Mathf.Exp(-Mathf.Abs(norm - 0.83f) * 32.0f) + Mathf.Exp(-Mathf.Abs(norm - 0.97f) * 36.0f);
                Color col = Color.Lerp(bg, new Color(0.94f, 0.74f, 0.28f, 1.0f), goldRing * 0.95f);
                col = Color.Lerp(col, new Color(0.26f, 0.16f, 0.10f, 1.0f), Mathf.Clamp01(darkRim) * 0.85f);
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildWaxSeal(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        float baseR = half * 0.80f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x);
                float edgeR = baseR + Mathf.Sin(ang * 12.0f) * 4.5f;
                float alpha = Mathf.Clamp01(edgeR - r + 0.5f);
                float ridge = Mathf.Exp(-Mathf.Abs(r - baseR * 0.76f) * 0.28f);
                float starAngle = Mathf.Abs(Mathf.Cos(ang * 4.0f));
                float star = r < baseR * (0.28f + 0.22f * Mathf.Pow(starAngle, 3.0f)) ? 1.0f : 0.0f;
                Color wax = new Color(0.72f + ridge * 0.16f, 0.18f + ridge * 0.05f, 0.16f + ridge * 0.04f, 1.0f);
                wax = Color.Lerp(wax, new Color(0.96f, 0.78f, 0.34f, 1.0f), Mathf.Max(star * 0.85f, ridge * 0.35f));
                wax.a = alpha;
                tex.SetPixel(x, y, wax);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildPhaseWheel(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        float rMax = half - 4.0f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float r = p.magnitude;
                float normR = r / rMax;
                float alpha = Mathf.Clamp01(rMax - r + 0.5f);
                float deg = (Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 360.0f) % 360.0f;
                int sector = Mathf.Clamp(Mathf.FloorToInt(deg / 45.0f), 0, 7);
                Color sectorCol = AlchemyPalette.EssenceColors[sector];

                Color bg = Color.Lerp(new Color(0.14f, 0.11f, 0.10f, 1.0f), sectorCol, 0.22f);
                float ringOuter = Mathf.Exp(-Mathf.Abs(normR - 0.92f) * 34.0f);
                float ringMid = Mathf.Exp(-Mathf.Abs(normR - 0.62f) * 40.0f) * 0.75f;
                float ringInner = Mathf.Exp(-Mathf.Abs(normR - 0.24f) * 42.0f) * 0.65f;

                float mod45 = Mathf.Abs(((deg + 22.5f) % 45.0f) - 22.5f);
                float spoke = normR < 0.92f && normR > 0.24f ? Mathf.Exp(-mod45 * r * 0.025f) * 0.45f : 0.0f;

                Color gold = new Color(0.94f, 0.76f, 0.32f, 1.0f);
                Color col = Color.Lerp(bg, gold, Mathf.Clamp01(ringOuter + ringMid + ringInner + spoke));
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildGlowHalo(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float nr = Mathf.Clamp01(p.magnitude / half);
                float a = Mathf.Pow(1.0f - nr, 2.2f);
                tex.SetPixel(x, y, new Color(1.0f, 0.92f, 0.68f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildSparkleStar(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                float dStar = Mathf.Min(Mathf.Abs(p.x) + Mathf.Abs(p.y) * 4.2f, Mathf.Abs(p.y) + Mathf.Abs(p.x) * 4.2f);
                float a = Mathf.Clamp01((1.0f - dStar) * 1.4f) * Mathf.Clamp01(1.0f - p.magnitude);
                float core = Mathf.Exp(-p.magnitude * 4.0f);
                a = Mathf.Clamp01(Mathf.Max(a, core));
                tex.SetPixel(x, y, new Color(1.0f, 0.95f, 0.72f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildWaveDiagram(int w, int h, int mode)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            float ny = (y / (float)h) * 2.0f - 1.0f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)w) * Mathf.PI * 4.0f;
                float axis = Mathf.Exp(-Mathf.Abs(ny) * 24.0f) * 0.25f;
                Color bg = new Color(0.15f, 0.12f, 0.10f, 0.94f);
                bg = Color.Lerp(bg, new Color(0.55f, 0.48f, 0.36f, 1.0f), axis);

                float w1 = Mathf.Sin(nx) * 0.44f;
                float w2 = mode == 0 ? Mathf.Sin(nx + 0.18f) * 0.44f
                    : (mode == 1 ? Mathf.Cos(nx) * 0.44f : -Mathf.Sin(nx) * 0.44f);
                float sum = mode == 0 ? Mathf.Clamp((w1 + w2) * 0.95f, -0.82f, 0.82f) : (w1 + w2) * 0.65f;

                float d1 = Mathf.Exp(-Mathf.Abs(ny - w1) * 18.0f);
                float d2 = Mathf.Exp(-Mathf.Abs(ny - w2) * 18.0f);
                float dSum = Mathf.Exp(-Mathf.Abs(ny - sum) * 14.0f);

                Color c1 = mode == 0 ? new Color(0.96f, 0.78f, 0.26f, 1.0f) : (mode == 1 ? new Color(0.24f, 0.84f, 0.92f, 1.0f) : new Color(0.88f, 0.32f, 0.34f, 1.0f));
                Color c2 = mode == 0 ? new Color(1.0f, 0.92f, 0.54f, 1.0f) : (mode == 1 ? new Color(0.28f, 0.86f, 0.46f, 1.0f) : new Color(0.68f, 0.36f, 0.96f, 1.0f));
                Color cSum = mode == 0 ? new Color(1.0f, 0.96f, 0.76f, 1.0f) : (mode == 1 ? new Color(0.74f, 0.98f, 0.88f, 1.0f) : new Color(1.0f, 0.72f, 0.98f, 1.0f));

                Color px = Color.Lerp(bg, c1, d1 * 0.85f);
                px = Color.Lerp(px, c2, d2 * 0.85f);
                px = Color.Lerp(px, cSum, dSum * 0.95f);
                px.a = 1.0f;
                tex.SetPixel(x, y, px);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildEssenceEmblem(int size, int essenceIdx)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        Color accent = AlchemyPalette.EssenceColors[essenceIdx];
        Color bright = Color.Lerp(accent, Color.white, 0.55f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                float r = p.magnitude;
                float badgeAlpha = Mathf.Clamp01((0.92f - r) * 28.0f);
                float ring = Mathf.Exp(-Mathf.Abs(r - 0.84f) * 24.0f);
                Color bg = Color.Lerp(new Color(0.16f, 0.13f, 0.11f, 1.0f), accent, 0.28f);
                bg = Color.Lerp(bg, accent, ring * 0.92f);

                float glyph = EvaluateEssenceGlyphMask(p, essenceIdx);
                Color col = Color.Lerp(bg, bright, glyph);
                col.a = badgeAlpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static float EvaluateEssenceGlyphMask(Vector2 p, int idx)
    {
        switch (idx)
        {
            case 0:
            {
                float dOuter = new Vector2(p.x * 1.45f, p.y - 0.1f).magnitude - (0.48f - p.y * 0.35f);
                float dInner = new Vector2(p.x * 1.8f, p.y + 0.08f).magnitude - 0.16f;
                return Mathf.Clamp01((-dOuter * 18.0f) - Mathf.Max(0.0f, -dInner * 12.0f) * 0.5f);
            }
            case 1:
            {
                float d1 = SdSegment(p, new Vector2(-0.52f, 0.0f), new Vector2(0.52f, 0.0f));
                Vector2 r1 = new Vector2(p.x * 0.5f - p.y * 0.866f, p.x * 0.866f + p.y * 0.5f);
                Vector2 r2 = new Vector2(p.x * 0.5f + p.y * 0.866f, -p.x * 0.866f + p.y * 0.5f);
                float d2 = SdSegment(r1, new Vector2(-0.52f, 0.0f), new Vector2(0.52f, 0.0f));
                float d3 = SdSegment(r2, new Vector2(-0.52f, 0.0f), new Vector2(0.52f, 0.0f));
                float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                return Mathf.Clamp01((0.065f - d) * 26.0f);
            }
            case 2:
            {
                float oct = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) * 0.86f + Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)) * 0.38f;
                return Mathf.Clamp01((0.46f - oct) * 24.0f);
            }
            case 3:
            {
                Vector2 q = new Vector2(Mathf.Abs(p.x), p.y - 0.04f);
                float dL = SdSegment(q, new Vector2(0.0f, -0.36f), new Vector2(0.32f, 0.12f));
                float dTip = new Vector2(q.x - 0.18f, q.y - 0.14f).magnitude - 0.22f;
                return Mathf.Clamp01(Mathf.Max((0.07f - dL) * 24.0f, -dTip * 18.0f));
            }
            case 4:
            {
                float outer = p.magnitude - 0.48f;
                float cutout = (p - new Vector2(0.22f, 0.12f)).magnitude - 0.40f;
                return Mathf.Clamp01(Mathf.Min(-outer, cutout) * 24.0f);
            }
            case 5:
            {
                float drop = new Vector2(p.x * (1.25f + p.y * 0.4f), p.y + 0.08f).magnitude - 0.42f;
                return Mathf.Clamp01(-drop * 22.0f);
            }
            case 6:
            {
                float s1 = SdSegment(p, new Vector2(-0.42f, -0.32f), new Vector2(0.02f, 0.42f));
                float s2 = SdSegment(p, new Vector2(-0.14f, -0.40f), new Vector2(0.30f, 0.34f));
                float s3 = SdSegment(p, new Vector2(0.14f, -0.34f), new Vector2(0.46f, 0.22f));
                float d = Mathf.Min(s1, Mathf.Min(s2, s3));
                return Mathf.Clamp01((0.055f - d) * 28.0f);
            }
            default:
            {
                float ang = Mathf.Atan2(p.y, p.x);
                float r = p.magnitude;
                float spiral = Mathf.Abs(Mathf.Sin(r * 16.0f - ang * 2.0f));
                return r < 0.56f ? Mathf.Clamp01((0.42f - spiral) * 6.0f) : 0.0f;
            }
        }
    }

    private static Texture2D BuildUtilityIcon(int size, int kind)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                Color c = Color.clear;
                if (kind == 0)
                {
                    Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
                    float d = q.y + q.x * 0.85f > 0.05f
                        ? (q - new Vector2(0.26f, 0.18f)).magnitude - 0.34f
                        : SdSegment(q, new Vector2(0.0f, -0.58f), new Vector2(0.44f, 0.04f)) - 0.16f;
                    float a = Mathf.Clamp01(-d * 20.0f);
                    c = new Color(0.92f, 0.24f, 0.28f, a);
                }
                else if (kind == 1)
                {
                    float r = p.magnitude;
                    float a = Mathf.Clamp01((0.82f - r) * 24.0f);
                    float rim = Mathf.Exp(-Mathf.Abs(r - 0.64f) * 20.0f);
                    c = Color.Lerp(new Color(0.96f, 0.76f, 0.22f, 1.0f), new Color(1.0f, 0.94f, 0.56f, 1.0f), rim);
                    c.a = a;
                }
                else if (kind == 2)
                {
                    float bulb = (p - new Vector2(0.0f, -0.18f)).magnitude - 0.44f;
                    float neck = SdRoundedBox(p - new Vector2(0.0f, 0.38f), new Vector2(0.16f, 0.28f), 0.05f);
                    float cork = SdRoundedBox(p - new Vector2(0.0f, 0.70f), new Vector2(0.18f, 0.10f), 0.04f);
                    float glass = Mathf.Min(bulb, neck);
                    float a = Mathf.Clamp01(-Mathf.Min(glass, cork) * 24.0f);
                    c = cork < 0.0f ? new Color(0.72f, 0.48f, 0.26f, 1.0f) : new Color(0.72f, 0.94f, 0.98f, 1.0f);
                    c.a = a;
                }
                else if (kind == 3)
                {
                    float handle = SdSegment(p, new Vector2(-0.56f, -0.56f), new Vector2(0.46f, 0.46f)) - 0.10f;
                    float head = SdSegment(p, new Vector2(-0.22f, 0.64f), new Vector2(0.64f, -0.22f)) - 0.13f;
                    float a = Mathf.Clamp01(-Mathf.Min(handle, head) * 22.0f);
                    c = head < handle ? new Color(0.52f, 0.60f, 0.72f, 1.0f) : new Color(0.48f, 0.28f, 0.14f, 1.0f);
                    c.a = a;
                }
                else if (kind == 4)
                {
                    float cover = SdRoundedBox(p, new Vector2(0.68f, 0.72f), 0.10f);
                    float spine = SdRoundedBox(p - new Vector2(-0.56f, 0.0f), new Vector2(0.12f, 0.72f), 0.04f);
                    float page = SdRoundedBox(p - new Vector2(0.04f, 0.0f), new Vector2(0.54f, 0.60f), 0.06f);
                    float a = Mathf.Clamp01(-cover * 24.0f);
                    c = new Color(0.46f, 0.24f, 0.14f, 1.0f);
                    if (spine < 0.0f) c = new Color(0.88f, 0.68f, 0.24f, 1.0f);
                    else if (page < 0.0f) c = new Color(0.96f, 0.91f, 0.78f, 1.0f);
                    c.a = a;
                }
                else if (kind == 5)
                {
                    float d = new Vector2(p.x * (1.28f + p.y * 0.42f), p.y + 0.12f).magnitude - 0.48f;
                    float a = Mathf.Clamp01(-d * 22.0f);
                    float spec = Mathf.Exp(-(p - new Vector2(-0.16f, -0.05f)).magnitude * 8.0f);
                    c = Color.Lerp(new Color(0.32f, 0.82f, 0.98f, 1.0f), Color.white, spec * 0.7f);
                    c.a = a;
                }
                else
                {
                    float d = Mathf.Abs(p.x) * 1.15f + Mathf.Abs(p.y) * 0.78f - 0.68f;
                    float a = Mathf.Clamp01(-d * 24.0f);
                    float facet = Mathf.Clamp01(0.5f + p.x * 0.8f - p.y * 0.5f);
                    c = Color.Lerp(new Color(0.46f, 0.86f, 1.0f, 1.0f), new Color(0.94f, 0.72f, 1.0f, 1.0f), facet);
                    c.a = a;
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildFlaskLayer(int size, bool isLiquid)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                float bulb = (p - new Vector2(0.0f, -0.22f)).magnitude - 0.48f;
                float neck = SdRoundedBox(p - new Vector2(0.0f, 0.36f), new Vector2(0.16f, 0.28f), 0.05f);
                float lip = SdRoundedBox(p - new Vector2(0.0f, 0.60f), new Vector2(0.22f, 0.07f), 0.03f);
                float cork = SdRoundedBox(p - new Vector2(0.0f, 0.74f), new Vector2(0.15f, 0.11f), 0.04f);

                if (isLiquid)
                {
                    float fill = Mathf.Max(bulb + 0.06f, p.y - 0.06f);
                    float a = Mathf.Clamp01(-fill * 26.0f);
                    float highlight = Mathf.Exp(-(p - new Vector2(-0.18f, -0.18f)).magnitude * 6.0f) * 0.35f;
                    tex.SetPixel(x, y, new Color(0.88f + highlight, 0.88f + highlight, 0.88f + highlight, a));
                }
                else
                {
                    float glass = Mathf.Min(bulb, Mathf.Min(neck, lip));
                    float outline = Mathf.Exp(-Mathf.Abs(glass) * 28.0f);
                    float shine = Mathf.Exp(-(p - new Vector2(-0.22f, -0.16f)).magnitude * 10.0f) * 0.85f;
                    float corkMask = Mathf.Clamp01(-cork * 24.0f);
                    Color col = new Color(0.86f, 0.96f, 1.0f, Mathf.Clamp01(outline * 0.88f + shine));
                    if (corkMask > 0.05f)
                    {
                        col = Color.Lerp(col, new Color(0.74f, 0.50f, 0.26f, corkMask), corkMask);
                    }
                    tex.SetPixel(x, y, col);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildDeliveryFormIcon(int size, int formIdx)
    {
        if (formIdx == 0)
        {
            return BuildFlaskLayer(size, true);
        }
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                float a = 0.0f;
                Color col = Color.white;
                if (formIdx == 1)
                {
                    float core = p.magnitude - 0.28f;
                    float s1 = (p - new Vector2(-0.42f, 0.26f)).magnitude - 0.14f;
                    float s2 = (p - new Vector2(0.45f, 0.20f)).magnitude - 0.12f;
                    float s3 = (p - new Vector2(0.18f, -0.44f)).magnitude - 0.13f;
                    float s4 = (p - new Vector2(-0.34f, -0.36f)).magnitude - 0.11f;
                    a = Mathf.Clamp01(-Mathf.Min(core, Mathf.Min(Mathf.Min(s1, s2), Mathf.Min(s3, s4))) * 22.0f);
                    col = new Color(0.32f, 0.88f, 0.96f, a);
                }
                else if (formIdx == 2)
                {
                    float c1 = (p - new Vector2(-0.26f, -0.06f)).magnitude - 0.30f;
                    float c2 = (p - new Vector2(0.24f, -0.06f)).magnitude - 0.30f;
                    float c3 = (p - new Vector2(0.0f, 0.18f)).magnitude - 0.34f;
                    a = Mathf.Clamp01(-Mathf.Min(c1, Mathf.Min(c2, c3)) * 20.0f);
                    col = new Color(0.62f, 0.92f, 0.46f, a);
                }
                else
                {
                    float orb = (p - new Vector2(0.0f, -0.08f)).magnitude - 0.44f;
                    float fuse = SdSegment(p, new Vector2(0.12f, 0.32f), new Vector2(0.42f, 0.58f)) - 0.06f;
                    float spark = (p - new Vector2(0.46f, 0.62f)).magnitude - 0.14f;
                    a = Mathf.Clamp01(-Mathf.Min(orb, Mathf.Min(fuse, spark)) * 22.0f);
                    col = spark < 0.0f ? new Color(1.0f, 0.78f, 0.24f, a) : new Color(0.88f, 0.32f, 0.22f, a);
                }
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildBagIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                float body = SdRoundedBox(p - new Vector2(0.0f, -0.14f), new Vector2(0.66f, 0.48f), 0.14f);
                float flap = SdRoundedBox(p - new Vector2(0.0f, 0.14f), new Vector2(0.68f, 0.24f), 0.12f);
                float strap = Mathf.Abs(p.magnitude - 0.52f) - 0.07f;
                bool strapZone = p.y > 0.22f && strap < 0.0f;
                float buckle = SdRoundedBox(p - new Vector2(0.0f, -0.06f), new Vector2(0.14f, 0.11f), 0.03f);
                float a = Mathf.Clamp01(-Mathf.Min(body, Mathf.Min(flap, strapZone ? -0.1f : 1.0f)) * 24.0f);
                Color leather = flap < 0.0f ? new Color(0.54f, 0.32f, 0.18f, 1.0f) : new Color(0.42f, 0.24f, 0.13f, 1.0f);
                if (strapZone && flap > 0.0f) leather = new Color(0.32f, 0.18f, 0.10f, 1.0f);
                if (buckle < 0.0f) leather = new Color(0.94f, 0.76f, 0.28f, 1.0f);
                leather.a = a;
                tex.SetPixel(x, y, leather);
            }
        }
        tex.Apply();
        return tex;
    }
}
