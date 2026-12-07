using System;
using System.Collections.Generic;
using System.IO;
using AlchemyForest.Core;
using AlchemyForest.Data;
using AlchemyForest.Gameplay;
using AlchemyForest.Procedural;
using AlchemyForest.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class AlchemyForestSceneBuilder
{
    private const string EnvDir = "Assets/Art/Environment";
    private const string ProcPrefabsDir = ProceduralAssetBaker.PrefabsDir;
    private const string MaterialsDir = "Assets/Art/Materials";
    private const string TexturesDir = "Assets/Art/Textures";
    private const string DataDir = "Assets/Data";
    private const string ScenePath = "Assets/Scenes/AlchemyForest.unity";
    private const string VolumeProfilePath = "Assets/Settings/AlchemyForestVolumeProfile.asset";
    private const string GroundTexPath = "Assets/Art/Environment/T_ForestGround.png";
    private const string TerrainMeshPath = "Assets/Art/Environment/ForestTerrainMesh.asset";
    private const string CreekStreamMeshPath = "Assets/Art/Environment/MistyCreekStreamMesh.asset";
    private const string PurePondMeshPath = "Assets/Art/Environment/PurePondSurfaceMesh.asset";
    private const string MuddyPondMeshPath = "Assets/Art/Environment/MuddyPondSurfaceMesh.asset";
    private const string ParticleGlowTexPath = "Assets/Art/Textures/T_ParticleSoftGlow.png";
    private const string ParticleSmokeTexPath = "Assets/Art/Textures/T_ParticleSoftSmoke.png";

    [MenuItem("AlchemyForest/Build Initial Scene")]
    public static void BuildInitialScene()
    {
        EnsureDirectories();
        GenerateForestGroundTexture();
        GenerateParticleTextures();
        ProceduralAssetBaker.BakeAlchemistTextures();
        AssetDatabase.Refresh();

        ConfigureTextures();
        AssetDatabase.Refresh();

        Dictionary<string, Material> customMats = CreateCustomMaterials();
        ProceduralAssetBaker.BakeEnvironmentHerbsAndProps(customMats);
        ProceduralAssetBaker.BakeCharacters(customMats);

        AlchemyUiAssetBaker.BakeAllUiAssets();

        Mesh terrainMesh = BuildAndSaveTerrainMesh();
        Dictionary<string, RuntimeAnimatorController> controllers = BuildAllAnimatorControllers();
        AlchemyDatabaseSO database = BuildStarterDatabase();
        customMats = CreateCustomMaterials();

        BuildSceneContents(terrainMesh, controllers, database, customMats);

        EnsureAlwaysIncludedShaders();

        AssetDatabase.SaveAssets();
        Debug.Log("[AlchemyForest3D] Initial scene build complete: " + ScenePath);
    }

    private static void EnsureAlwaysIncludedShaders()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0 || assets[0] == null)
        {
            return;
        }
        SerializedObject graphicsSettings = new SerializedObject(assets[0]);
        SerializedProperty alwaysIncluded = graphicsSettings.FindProperty("m_AlwaysIncludedShaders");
        if (alwaysIncluded == null || !alwaysIncluded.isArray)
        {
            return;
        }
        string[] requiredShaderNames =
        {
            "AlchemyForest/GroundRingAura",
            "AlchemyForest/SlashArcVfx",
            "AlchemyForest/ParticleSoftGlow",
            "Universal Render Pipeline/Unlit"
        };
        bool modified = false;
        for (int s = 0; s < requiredShaderNames.Length; s++)
        {
            Shader shader = Shader.Find(requiredShaderNames[s]);
            if (shader == null)
            {
                continue;
            }
            bool exists = false;
            for (int i = 0; i < alwaysIncluded.arraySize; i++)
            {
                if (alwaysIncluded.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int idx = alwaysIncluded.arraySize;
                alwaysIncluded.InsertArrayElementAtIndex(idx);
                alwaysIncluded.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                modified = true;
            }
        }
        if (modified)
        {
            graphicsSettings.ApplyModifiedProperties();
        }
    }

    private static void EnsureDirectories()
    {
        string[] dirs =
        {
            "Assets/Art",
            "Assets/Art/Environment",
            ProceduralAssetBaker.ProceduralRoot,
            ProceduralAssetBaker.MeshesDir,
            ProceduralAssetBaker.PrefabsDir,
            ProceduralAssetBaker.TexturesDir,
            ProceduralAssetBaker.AnimationsDir,
            ProceduralAssetBaker.ControllersDir,
            "Assets/Art/Materials",
            "Assets/Art/Textures",
            "Assets/Data",
            "Assets/Data/Ingredients",
            "Assets/Data/Contracts",
            "Assets/Data/Shop",
            "Assets/Scenes",
            "Assets/Settings"
        };
        foreach (string dir in dirs)
        {
            if (!AssetDatabase.IsValidFolder(dir))
            {
                string parent = Path.GetDirectoryName(dir).Replace("\\", "/");
                string folderName = Path.GetFileName(dir);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }

    private static void GenerateForestGroundTexture()
    {
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color baseMeadow = new Color(0.28f, 0.50f, 0.18f, 1.0f);
        Color warmOlive = new Color(0.36f, 0.58f, 0.21f, 1.0f);
        Color deepPineFloor = new Color(0.19f, 0.37f, 0.15f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            float ay = v * Mathf.PI * 2.0f;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float ax = u * Mathf.PI * 2.0f;

                float wave1 = Mathf.Sin(ax * 2.0f + Mathf.Cos(ay * 2.0f)) * 0.5f + 0.5f;
                float wave2 = Mathf.Sin(ax * 4.0f - ay * 3.0f) * Mathf.Cos(ay * 4.0f + ax * 2.0f) * 0.5f + 0.5f;
                float grain = Mathf.Sin(ax * 14.0f + wave2 * 3.0f) * Mathf.Cos(ay * 14.0f - wave1 * 3.0f) * 0.5f + 0.5f;

                float oliveMix = Mathf.SmoothStep(0.30f, 0.72f, wave1 * 0.65f + wave2 * 0.35f);
                Color col = Color.Lerp(baseMeadow, warmOlive, oliveMix);
                col = Color.Lerp(col, deepPineFloor, (1.0f - wave2) * 0.22f + (grain - 0.5f) * 0.08f);
                col.a = 1.0f;
                tex.SetPixel(x, y, col);
            }
        }

        SavePngTexture(tex, GroundTexPath);
    }

    private static void SavePngTexture(Texture2D tex, string path)
    {
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        File.WriteAllBytes(path, png);
    }

    private static float SmoothStepEdge(float edge0, float edge1, float x)
    {
        float u = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
        return u * u * (3.0f - 2.0f * u);
    }

    private static void GenerateParticleTextures()
    {
        int size = 64;
        Texture2D glowTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2.0f - 1.0f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2.0f - 1.0f;
                float r2 = u * u + v * v;
                float r = Mathf.Sqrt(r2);
                float edge = 1.0f - SmoothStepEdge(0.68f, 1.0f, r);
                float alpha = Mathf.Clamp01(Mathf.Exp(-r2 * 4.5f) * edge);
                glowTex.SetPixel(x, y, new Color(1.0f, 1.0f, 1.0f, alpha));
            }
        }
        SavePngTexture(glowTex, ParticleGlowTexPath);

        Texture2D smokeTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2[] lobeCenters =
        {
            new Vector2(0.0f, 0.0f),
            new Vector2(-0.22f, 0.18f),
            new Vector2(0.24f, 0.14f),
            new Vector2(-0.18f, -0.20f),
            new Vector2(0.20f, -0.17f)
        };
        float[] lobeWeights = { 0.72f, 0.48f, 0.44f, 0.40f, 0.40f };
        float[] lobeScales = { 4.2f, 6.8f, 7.2f, 7.6f, 7.4f };

        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2.0f - 1.0f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2.0f - 1.0f;
                Vector2 p = new Vector2(u, v);
                float r = p.magnitude;
                float edge = 1.0f - SmoothStepEdge(0.72f, 1.0f, r);
                float puff = 0.0f;
                for (int i = 0; i < lobeCenters.Length; i++)
                {
                    float d2 = (p - lobeCenters[i]).sqrMagnitude;
                    puff += lobeWeights[i] * Mathf.Exp(-d2 * lobeScales[i]);
                }
                float alpha = Mathf.Clamp01(puff * 0.78f * edge);
                float tint = 0.92f + 0.08f * Mathf.Clamp01(puff);
                smokeTex.SetPixel(x, y, new Color(tint, tint, tint, alpha));
            }
        }
        SavePngTexture(smokeTex, ParticleSmokeTexPath);
    }

    private static float SampleTerrainHeight(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        if (r <= 28.5f)
        {
            Vector2 p = new Vector2(x, z);
            float distPure = Vector2.Distance(p, new Vector2(9.5f, -4.6f));
            float bowlPure = -0.44f * (1.0f - SmoothStepEdge(0.45f, 1.92f, distPure));
            float distMuddy = Vector2.Distance(p, new Vector2(12.2f, -7.8f));
            float bowlMuddy = -0.38f * (1.0f - SmoothStepEdge(0.35f, 1.42f, distMuddy));
            float distStream = DistanceToSegment2D(p, new Vector2(9.5f, -4.6f), new Vector2(12.2f, -7.8f));
            float streamBed = -0.18f * (1.0f - SmoothStepEdge(0.25f, 0.85f, distStream));
            return Mathf.Min(bowlPure, Mathf.Min(bowlMuddy, streamBed));
        }
        float ramp = Mathf.SmoothStep(0.0f, 1.0f, (r - 28.5f) / 14.5f);
        float hills = Mathf.Sin(x * 0.12f) * Mathf.Cos(z * 0.11f) * 2.2f
            + Mathf.Sin((x + z) * 0.07f) * 2.4f
            + 3.2f;
        return Mathf.Max(0.0f, hills * ramp);
    }

    private static float DistanceToSegment2D(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 1e-6f)
        {
            return Vector2.Distance(p, a);
        }
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    private static float EvaluatePathMask(Vector2 p, Vector2 a, Vector2 b, float halfWidth, float wobbleAmp)
    {
        Vector2 dir = (b - a).normalized;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float minDist = float.MaxValue;
        const int segs = 6;
        Vector2 prev = a;
        for (int i = 1; i <= segs; i++)
        {
            float t = i / (float)segs;
            float wobble = Mathf.Sin(t * Mathf.PI * 2.0f) * wobbleAmp;
            Vector2 cur = Vector2.Lerp(a, b, t) + perp * wobble;
            float d = DistanceToSegment2D(p, prev, cur);
            if (d < minDist)
            {
                minDist = d;
            }
            prev = cur;
        }
        return 1.0f - SmoothStepEdge(halfWidth * 0.45f, halfWidth * 1.35f, minDist);
    }

    private static Color32 SampleTerrainVertexColor(float x, float z)
    {
        Vector2 p = new Vector2(x, z);

        float g = 1.0f - SmoothStepEdge(4.8f, 8.6f, Vector2.Distance(p, new Vector2(15.5f, -13.5f)));
        float b = 1.0f - SmoothStepEdge(4.8f, 8.6f, Vector2.Distance(p, new Vector2(-16.5f, 14.0f)));

        float quarry = 1.0f - SmoothStepEdge(6.0f, 10.4f, Vector2.Distance(p, new Vector2(21.5f, 18.0f)));
        float dCreekMain = DistanceToSegment2D(p, new Vector2(6.5f, -6.2f), new Vector2(13.2f, -2.8f));
        float creekMain = 1.0f - SmoothStepEdge(1.25f, 2.85f, dCreekMain);
        float dCreekPools = DistanceToSegment2D(p, new Vector2(9.5f, -4.6f), new Vector2(12.2f, -7.8f));
        float creekPools = 1.0f - SmoothStepEdge(1.25f, 2.75f, dCreekPools);
        float creekClear = Mathf.Clamp01(Mathf.Max(creekMain, creekPools));
        float a = Mathf.Clamp01(Mathf.Max(quarry, creekClear));
        g *= 1.0f - 0.75f * creekPools;

        float clearing = 1.0f - SmoothStepEdge(4.2f, 7.2f, Vector2.Distance(p, new Vector2(0.0f, 0.5f)));
        float pMerchant = EvaluatePathMask(p, new Vector2(0.0f, -2.5f), new Vector2(-11.5f, -2.0f), 1.65f, 0.45f);
        float pCreek = EvaluatePathMask(p, new Vector2(0.0f, -2.5f), new Vector2(9.0f, -5.0f), 1.55f, 0.45f);
        float pQuarryA = EvaluatePathMask(p, new Vector2(0.0f, -2.5f), new Vector2(5.2f, 1.0f), 1.65f, 0.30f);
        float pQuarryB = EvaluatePathMask(p, new Vector2(5.2f, 1.0f), new Vector2(18.0f, 14.0f), 1.65f, 0.45f);
        float pMireA = EvaluatePathMask(p, new Vector2(9.0f, -5.0f), new Vector2(14.2f, -11.5f), 1.45f, 0.40f);
        float pDenA = EvaluatePathMask(p, new Vector2(0.0f, -2.5f), new Vector2(-5.6f, 4.4f), 1.55f, 0.35f);
        float pDenB = EvaluatePathMask(p, new Vector2(-5.6f, 4.4f), new Vector2(-14.2f, 11.5f), 1.55f, 0.45f);

        float paths = Mathf.Max(
            Mathf.Max(pMerchant, pCreek),
            Mathf.Max(Mathf.Max(pQuarryA, pQuarryB), Mathf.Max(pMireA, Mathf.Max(pDenA, pDenB)))
        );
        float r = Mathf.Clamp01(Mathf.Max(clearing, paths));
        r *= 1.0f - 0.65f * Mathf.Clamp01(Mathf.Max(g, Mathf.Max(b, quarry)));
        r *= 1.0f - 0.85f * creekClear;

        return new Color32(
            (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255.0f),
            (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255.0f),
            (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255.0f),
            (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255.0f)
        );
    }

    private static Mesh BuildAndSaveTerrainMesh()
    {
        int cells = 96;
        float span = 116.0f;
        float half = span * 0.5f;
        float step = span / cells;

        Vector3[,] grid = new Vector3[cells + 1, cells + 1];
        Vector2[,] uvs = new Vector2[cells + 1, cells + 1];
        Color32[,] vCols = new Color32[cells + 1, cells + 1];
        for (int gz = 0; gz <= cells; gz++)
        {
            for (int gx = 0; gx <= cells; gx++)
            {
                float wx = -half + gx * step;
                float wz = -half + gz * step;
                float wy = SampleTerrainHeight(wx, wz);
                grid[gx, gz] = new Vector3(wx, wy, wz);
                uvs[gx, gz] = new Vector2(gx / (float)cells, gz / (float)cells);
                vCols[gx, gz] = SampleTerrainVertexColor(wx, wz);
            }
        }

        int triCount = cells * cells * 2;
        Vector3[] verts = new Vector3[triCount * 3];
        Vector2[] outUvs = new Vector2[triCount * 3];
        Color32[] colors = new Color32[triCount * 3];
        int[] tris = new int[triCount * 3];

        int vIdx = 0;
        for (int gz = 0; gz < cells; gz++)
        {
            for (int gx = 0; gx < cells; gx++)
            {
                Vector3 v00 = grid[gx, gz];
                Vector3 v10 = grid[gx + 1, gz];
                Vector3 v01 = grid[gx, gz + 1];
                Vector3 v11 = grid[gx + 1, gz + 1];

                Vector2 uv00 = uvs[gx, gz];
                Vector2 uv10 = uvs[gx + 1, gz];
                Vector2 uv01 = uvs[gx, gz + 1];
                Vector2 uv11 = uvs[gx + 1, gz + 1];

                Color32 c00 = vCols[gx, gz];
                Color32 c10 = vCols[gx + 1, gz];
                Color32 c01 = vCols[gx, gz + 1];
                Color32 c11 = vCols[gx + 1, gz + 1];

                verts[vIdx] = v00; outUvs[vIdx] = uv00; colors[vIdx] = c00; tris[vIdx] = vIdx; vIdx++;
                verts[vIdx] = v01; outUvs[vIdx] = uv01; colors[vIdx] = c01; tris[vIdx] = vIdx; vIdx++;
                verts[vIdx] = v11; outUvs[vIdx] = uv11; colors[vIdx] = c11; tris[vIdx] = vIdx; vIdx++;

                verts[vIdx] = v00; outUvs[vIdx] = uv00; colors[vIdx] = c00; tris[vIdx] = vIdx; vIdx++;
                verts[vIdx] = v11; outUvs[vIdx] = uv11; colors[vIdx] = c11; tris[vIdx] = vIdx; vIdx++;
                verts[vIdx] = v10; outUvs[vIdx] = uv10; colors[vIdx] = c10; tris[vIdx] = vIdx; vIdx++;
            }
        }

        return SaveOrUpdateMeshAsset(TerrainMeshPath, verts, null, outUvs, tris, colors);
    }

    private static void ConfigureTextures()
    {
        ConfigureTexture(GroundTexPath, TextureImporterType.Default, true, FilterMode.Trilinear, TextureWrapMode.Repeat, 8);
        ConfigureTexture(ParticleGlowTexPath, TextureImporterType.Default, true, FilterMode.Bilinear, TextureWrapMode.Clamp, 1);
        ConfigureTexture(ParticleSmokeTexPath, TextureImporterType.Default, true, FilterMode.Bilinear, TextureWrapMode.Clamp, 1);
    }

    private static void ConfigureTexture(
        string path,
        TextureImporterType texType,
        bool isSrgb,
        FilterMode filterMode,
        TextureWrapMode wrapMode,
        int anisoLevel
    )
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        bool dirty = false;
        if (importer.textureType != texType) { importer.textureType = texType; dirty = true; }
        if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
        if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
        if (importer.filterMode != filterMode) { importer.filterMode = filterMode; dirty = true; }
        if (importer.wrapMode != wrapMode) { importer.wrapMode = wrapMode; dirty = true; }
        if (importer.anisoLevel != anisoLevel) { importer.anisoLevel = anisoLevel; dirty = true; }
        if (dirty) importer.SaveAndReimport();
    }

    private static AvatarMask BuildAlchemistUpperMask()
    {
        string maskPath = ProceduralAssetBaker.ControllersDir + "/AlchemistUpperMask.mask";
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(maskPath) != null)
        {
            AssetDatabase.DeleteAsset(maskPath);
        }

        AvatarMask upperMask = new AvatarMask();
        HashSet<string> upperBoneLeaves = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Spine",
            "Neck",
            "Head",
            "HatBase",
            "HatTip",
            "Satchel",
            "ScarfTail",
            "UpperArm.L",
            "LowerArm.L",
            "Hand.L",
            "UpperArm.R",
            "LowerArm.R",
            "Hand.R"
        };

        GameObject alchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProcPrefabsDir + "/Alchemist.prefab");
        if (alchPrefab != null)
        {
            upperMask.AddTransformPath(alchPrefab.transform, true);
            for (int i = 0; i < upperMask.transformCount; i++)
            {
                string path = upperMask.GetTransformPath(i);
                int slash = path.LastIndexOf('/');
                string leaf = slash >= 0 ? path.Substring(slash + 1) : path;
                upperMask.SetTransformActive(i, upperBoneLeaves.Contains(leaf));
            }
        }
        else
        {
            string[] fallbackPaths =
            {
                "",
                "Alch_Armature",
                "Alch_Armature/Root",
                "Alch_Armature/Root/Hips",
                "Alch_Armature/Root/Hips/WaistVial",
                "Alch_Armature/Root/Hips/Leg.L",
                "Alch_Armature/Root/Hips/Leg.L/Foot.L",
                "Alch_Armature/Root/Hips/Leg.R",
                "Alch_Armature/Root/Hips/Leg.R/Foot.R",
                "Alch_Armature/Root/Hips/Spine",
                "Alch_Armature/Root/Hips/Spine/Neck",
                "Alch_Armature/Root/Hips/Spine/Neck/Head",
                "Alch_Armature/Root/Hips/Spine/Neck/Head/HatBase",
                "Alch_Armature/Root/Hips/Spine/Neck/Head/HatBase/HatTip",
                "Alch_Armature/Root/Hips/Spine/Satchel",
                "Alch_Armature/Root/Hips/Spine/ScarfTail",
                "Alch_Armature/Root/Hips/Spine/UpperArm.L",
                "Alch_Armature/Root/Hips/Spine/UpperArm.L/LowerArm.L",
                "Alch_Armature/Root/Hips/Spine/UpperArm.L/LowerArm.L/Hand.L",
                "Alch_Armature/Root/Hips/Spine/UpperArm.R",
                "Alch_Armature/Root/Hips/Spine/UpperArm.R/LowerArm.R",
                "Alch_Armature/Root/Hips/Spine/UpperArm.R/LowerArm.R/Hand.R"
            };
            upperMask.transformCount = fallbackPaths.Length;
            for (int i = 0; i < fallbackPaths.Length; i++)
            {
                string path = fallbackPaths[i];
                upperMask.SetTransformPath(i, path);
                int slash = path.LastIndexOf('/');
                string leaf = slash >= 0 ? path.Substring(slash + 1) : path;
                upperMask.SetTransformActive(i, upperBoneLeaves.Contains(leaf));
            }
        }

        AssetDatabase.CreateAsset(upperMask, maskPath);
        EditorUtility.SetDirty(upperMask);
        return upperMask;
    }

    private static AnimatorState AddAlchemistTriggerReturnState(
        AnimatorStateMachine sm,
        AnimatorState returnState,
        Dictionary<string, AnimationClip> clips,
        string stateName,
        string triggerName,
        AnimationClip fallbackClip,
        float enterDuration,
        float exitTime,
        float exitDuration
    )
    {
        AnimatorState st = sm.AddState(stateName);
        st.motion = clips.TryGetValue(stateName, out AnimationClip clip) ? clip : fallbackClip;
        AnimatorStateTransition anyToSt = sm.AddAnyStateTransition(st);
        anyToSt.AddCondition(AnimatorConditionMode.If, 0, triggerName);
        anyToSt.AddCondition(AnimatorConditionMode.IfNot, 0, "IsKnockedOut");
        anyToSt.hasExitTime = false;
        anyToSt.duration = enterDuration;
        anyToSt.canTransitionToSelf = false;
        AnimatorStateTransition stBack = st.AddTransition(returnState);
        stBack.hasExitTime = true;
        stBack.exitTime = exitTime;
        stBack.duration = exitDuration;
        return st;
    }

    private static RuntimeAnimatorController BuildAlchemistController()
    {
        string ctrlPath = ProceduralAssetBaker.ControllersDir + "/AlchemistController.controller";
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "IsGrounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ctrl.AddParameter("IsAiming", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsKnockedOut", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("AttackStep", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Drink", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("CoatBlade", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Gather", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("MineStrike", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Brew", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        Dictionary<string, AnimationClip> clips = ProceduralAnimationFactory.BakeCharacterClips("Alchemist");
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState locoState = sm.AddState("Locomotion");
        BlendTree tree = new BlendTree
        {
            name = "LocomotionBlendTree",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };
        AssetDatabase.AddObjectToAsset(tree, ctrlPath);

        clips.TryGetValue("Idle", out AnimationClip idleClip);
        if (idleClip != null)
        {
            tree.AddChild(idleClip, 0.0f);
        }
        if (clips.TryGetValue("Walk", out AnimationClip walkClip))
        {
            tree.AddChild(walkClip, 0.50f);
        }
        if (clips.TryGetValue("Run", out AnimationClip runClip))
        {
            tree.AddChild(runClip, 1.0f);
        }
        else if (walkClip != null)
        {
            tree.AddChild(walkClip, 1.0f);
            ChildMotion[] children = tree.children;
            if (children.Length >= 3)
            {
                children[2].timeScale = 1.45f;
                tree.children = children;
            }
        }

        locoState.motion = tree;
        sm.defaultState = locoState;

        AnimatorState fallState = sm.AddState("Fall");
        fallState.motion = clips.TryGetValue("Fall", out AnimationClip fallClip) ? fallClip : idleClip;
        AnimatorStateTransition locoToFall = locoState.AddTransition(fallState);
        locoToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        locoToFall.hasExitTime = false;
        locoToFall.duration = 0.10f;
        AnimatorStateTransition fallToLoco = fallState.AddTransition(locoState);
        fallToLoco.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        fallToLoco.hasExitTime = false;
        fallToLoco.duration = 0.10f;

        AnimatorState jumpState = sm.AddState("Jump");
        jumpState.motion = clips.TryGetValue("Jump", out AnimationClip jumpClip) ? jumpClip : idleClip;
        AnimatorStateTransition anyToJump = sm.AddAnyStateTransition(jumpState);
        anyToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        anyToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsKnockedOut");
        anyToJump.hasExitTime = false;
        anyToJump.duration = 0.06f;
        anyToJump.canTransitionToSelf = false;
        AnimatorStateTransition jumpToFall = jumpState.AddTransition(fallState);
        jumpToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        jumpToFall.hasExitTime = true;
        jumpToFall.exitTime = 0.85f;
        jumpToFall.duration = 0.12f;
        AnimatorStateTransition jumpToLoco = jumpState.AddTransition(locoState);
        jumpToLoco.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        jumpToLoco.hasExitTime = true;
        jumpToLoco.exitTime = 0.85f;
        jumpToLoco.duration = 0.12f;

        AddAlchemistTriggerReturnState(sm, locoState, clips, "Dash", "Dash", idleClip, 0.05f, 0.86f, 0.10f);
        AddAlchemistTriggerReturnState(sm, locoState, clips, "Hurt", "Hurt", idleClip, 0.05f, 0.85f, 0.12f);
        AddAlchemistTriggerReturnState(sm, locoState, clips, "Gather", "Gather", idleClip, 0.08f, 0.88f, 0.14f);
        AddAlchemistTriggerReturnState(sm, locoState, clips, "MineStrike", "MineStrike", idleClip, 0.06f, 0.88f, 0.12f);
        AddAlchemistTriggerReturnState(sm, locoState, clips, "Brew", "Brew", idleClip, 0.08f, 0.88f, 0.14f);

        AnimatorState koState = sm.AddState("Knockout");
        koState.motion = clips.TryGetValue("Knockout", out AnimationClip koClip) ? koClip : idleClip;
        AnimatorStateTransition anyToKo = sm.AddAnyStateTransition(koState);
        anyToKo.AddCondition(AnimatorConditionMode.If, 0, "IsKnockedOut");
        anyToKo.hasExitTime = false;
        anyToKo.duration = 0.12f;
        anyToKo.canTransitionToSelf = false;
        AnimatorStateTransition koToLoco = koState.AddTransition(locoState);
        koToLoco.AddCondition(AnimatorConditionMode.IfNot, 0, "IsKnockedOut");
        koToLoco.hasExitTime = false;
        koToLoco.duration = 0.16f;

        AvatarMask upperMask = BuildAlchemistUpperMask();
        ctrl.AddLayer("UpperBody");
        AnimatorControllerLayer[] layers = ctrl.layers;
        layers[1].avatarMask = upperMask;
        layers[1].defaultWeight = 1.0f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        ctrl.layers = layers;

        AnimatorStateMachine upperSm = ctrl.layers[1].stateMachine;
        AnimatorState upperEmpty = upperSm.AddState("UpperEmpty");
        upperEmpty.motion = null;
        upperSm.defaultState = upperEmpty;

        AnimatorStateTransition koClearUpper = upperSm.AddAnyStateTransition(upperEmpty);
        koClearUpper.AddCondition(AnimatorConditionMode.If, 0, "IsKnockedOut");
        koClearUpper.hasExitTime = false;
        koClearUpper.duration = 0.08f;
        koClearUpper.canTransitionToSelf = false;

        AnimatorStateTransition dashClearUpper = upperSm.AddAnyStateTransition(upperEmpty);
        dashClearUpper.AddCondition(AnimatorConditionMode.If, 0, "Dash");
        dashClearUpper.hasExitTime = false;
        dashClearUpper.duration = 0.05f;
        dashClearUpper.canTransitionToSelf = false;

        AnimatorState aimThrowState = upperSm.AddState("AimThrow");
        aimThrowState.motion = clips.TryGetValue("AimThrow", out AnimationClip aimClip) ? aimClip : null;
        AnimatorStateTransition emptyToAim = upperEmpty.AddTransition(aimThrowState);
        emptyToAim.AddCondition(AnimatorConditionMode.If, 0, "IsAiming");
        emptyToAim.AddCondition(AnimatorConditionMode.IfNot, 0, "IsKnockedOut");
        emptyToAim.hasExitTime = false;
        emptyToAim.duration = 0.10f;
        AnimatorStateTransition aimToEmpty = aimThrowState.AddTransition(upperEmpty);
        aimToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0, "IsAiming");
        aimToEmpty.hasExitTime = false;
        aimToEmpty.duration = 0.10f;

        AddAlchemistTriggerReturnState(upperSm, upperEmpty, clips, "Throw", "Throw", null, 0.05f, 0.88f, 0.12f);
        AddAlchemistTriggerReturnState(upperSm, upperEmpty, clips, "Drink", "Drink", null, 0.08f, 0.88f, 0.12f);
        AddAlchemistTriggerReturnState(upperSm, upperEmpty, clips, "CoatBlade", "CoatBlade", null, 0.08f, 0.88f, 0.12f);

        for (int step = 0; step < 3; step++)
        {
            string atkName = "Attack" + (step + 1);
            AnimatorState atkState = upperSm.AddState(atkName);
            atkState.motion = clips.TryGetValue(atkName, out AnimationClip atkClip) ? atkClip : null;
            AnimatorStateTransition anyToAtk = upperSm.AddAnyStateTransition(atkState);
            anyToAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            anyToAtk.AddCondition(AnimatorConditionMode.Equals, step, "AttackStep");
            anyToAtk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsKnockedOut");
            anyToAtk.hasExitTime = false;
            anyToAtk.duration = 0.05f;
            anyToAtk.canTransitionToSelf = false;
            AnimatorStateTransition atkBack = atkState.AddTransition(upperEmpty);
            atkBack.hasExitTime = true;
            atkBack.exitTime = 0.88f;
            atkBack.duration = 0.10f;
        }

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static RuntimeAnimatorController BuildCreatureController(string characterName, string controllerPath, string moveClipName, string attackClipName)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

        Dictionary<string, AnimationClip> clips = ProceduralAnimationFactory.BakeCharacterClips(characterName);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle");
        if (clips.TryGetValue("Idle", out AnimationClip idleClip)) idleState.motion = idleClip;
        sm.defaultState = idleState;

        if (!string.IsNullOrEmpty(moveClipName) && clips.TryGetValue(moveClipName, out AnimationClip moveClip))
        {
            AnimatorState moveState = sm.AddState(moveClipName);
            moveState.motion = moveClip;
            AnimatorStateTransition t1 = idleState.AddTransition(moveState);
            t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            t1.hasExitTime = false;
            t1.duration = 0.12f;
            AnimatorStateTransition t2 = moveState.AddTransition(idleState);
            t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            t2.hasExitTime = false;
            t2.duration = 0.12f;
        }

        if (!string.IsNullOrEmpty(attackClipName) && clips.TryGetValue(attackClipName, out AnimationClip atkClip))
        {
            AnimatorState atkState = sm.AddState(attackClipName);
            atkState.motion = atkClip;
            AnimatorStateTransition anyToAtk = sm.AddAnyStateTransition(atkState);
            anyToAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            anyToAtk.hasExitTime = false;
            anyToAtk.duration = 0.08f;
            anyToAtk.canTransitionToSelf = false;
            AnimatorStateTransition back = atkState.AddTransition(idleState);
            back.hasExitTime = true;
            back.exitTime = 0.88f;
            back.duration = 0.12f;
        }

        if (clips.TryGetValue("Hit", out AnimationClip hitClip))
        {
            AnimatorState hitState = sm.AddState("Hit");
            hitState.motion = hitClip;
            AnimatorStateTransition anyToHit = sm.AddAnyStateTransition(hitState);
            anyToHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
            anyToHit.hasExitTime = false;
            anyToHit.duration = 0.06f;
            anyToHit.canTransitionToSelf = false;
            AnimatorStateTransition hitBack = hitState.AddTransition(idleState);
            hitBack.hasExitTime = true;
            hitBack.exitTime = 0.85f;
            hitBack.duration = 0.12f;
        }

        if (clips.TryGetValue("Greet", out AnimationClip greetClip))
        {
            ctrl.AddParameter("Greet", AnimatorControllerParameterType.Trigger);
            AnimatorState greetState = sm.AddState("Greet");
            greetState.motion = greetClip;
            AnimatorStateTransition anyToGreet = sm.AddAnyStateTransition(greetState);
            anyToGreet.AddCondition(AnimatorConditionMode.If, 0, "Greet");
            anyToGreet.hasExitTime = false;
            anyToGreet.duration = 0.10f;
            anyToGreet.canTransitionToSelf = false;
            AnimatorStateTransition greetBack = greetState.AddTransition(idleState);
            greetBack.hasExitTime = true;
            greetBack.exitTime = 0.90f;
            greetBack.duration = 0.14f;
        }

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static Dictionary<string, RuntimeAnimatorController> BuildAllAnimatorControllers()
    {
        string ctrlDir = ProceduralAssetBaker.ControllersDir;
        Dictionary<string, RuntimeAnimatorController> dict = new Dictionary<string, RuntimeAnimatorController>();
        dict["alchemist"] = BuildAlchemistController();
        dict["slime"] = BuildCreatureController("Enemy_SporeSlime", ctrlDir + "/SlimeController.controller", "Hop", "Attack");
        dict["beetle"] = BuildCreatureController("Enemy_MireBeetle", ctrlDir + "/BeetleController.controller", "Crawl", "Attack");
        dict["wolf"] = BuildCreatureController("Enemy_ShadowWolf", ctrlDir + "/WolfController.controller", "Run", "Attack");
        dict["golem"] = BuildCreatureController("Enemy_StoneGolem", ctrlDir + "/GolemController.controller", "Walk", "Slam");
        dict["merchant"] = BuildCreatureController("NPC_Merchant", ctrlDir + "/MerchantController.controller", "", "");
        dict["frog"] = BuildCreatureController("Morph_Frog", ctrlDir + "/FrogController.controller", "Hop", "");
        return dict;
    }

    private static T CreateOrUpdateAsset<T>(string path, Action<T> setup) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
        }
        else
        {
            setup(asset);
            EditorUtility.SetDirty(asset);
        }
        return asset;
    }

    private static IngredientDefinitionSO MakeIngredient(
        string id,
        string displayName,
        bool isSolvent,
        float coherence,
        float entropy,
        float phaseDeg,
        DeliveryForm form,
        float[] active,
        float[] hidden,
        params string[] tags
    )
    {
        string path = DataDir + "/Ingredients/Ing_" + id + ".asset";
        return CreateOrUpdateAsset<IngredientDefinitionSO>(path, so =>
        {
            so.Id = id;
            so.DisplayName = displayName;
            so.IsSolvent = isSolvent;
            so.BaseCoherence = coherence;
            so.BaseEntropy = entropy;
            so.BasePhaseAngle = phaseDeg;
            so.PreferredForm = form;
            so.ActiveEssences = active;
            so.HiddenEssences = hidden;
            so.Tags = new List<string>(tags);
        });
    }

    private static AlchemyDatabaseSO BuildStarterDatabase()
    {
        List<IngredientDefinitionSO> ingredients = new List<IngredientDefinitionSO>
        {
            MakeIngredient("Emberleaf", "Emberleaf", false, 68, 32, 15, DeliveryForm.ThrowSplash,
                new float[] { 26, 0, 0, 6, 4, 0, 0, 0 }, new float[] { 12, 0, 6, 0, 8, 0, 0, 0 }, "Herb", "Flora"),
            MakeIngredient("Mooncap", "Mooncap", false, 72, 24, 210, DeliveryForm.Drink,
                new float[] { 0, 10, 0, 8, 24, 0, 0, 14 }, new float[] { 0, 8, 0, 0, 14, 0, 0, 18 }, "Herb", "Fungus"),
            MakeIngredient("Dewberry", "Dewberry", false, 78, 16, 45, DeliveryForm.Drink,
                new float[] { 0, 14, 4, 26, 8, 0, 0, 0 }, new float[] { 0, 10, 0, 16, 10, 0, 0, 0 }, "Herb", "Fruit"),
            MakeIngredient("PureWater", "Clear Spring Water", true, 88, 12, 15, DeliveryForm.Drink,
                new float[] { 0, 6, 0, 12, 4, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0, 0, 0, 0 }, "PureWater", "Solvent"),
            MakeIngredient("MuddyWater", "Muddy Groundwater", true, 36, 22, 30, DeliveryForm.Drink,
                new float[] { 0, 0, 34, 4, 0, 4, 0, 0 }, new float[] { 0, 0, 16, 0, 0, 0, 0, 0 }, "Muddy", "TerraSoil", "Solvent"),
            MakeIngredient("WolfBlood", "Shadow Wolf Blood", true, 48, 42, 80, DeliveryForm.ThrowSplash,
                new float[] { 6, 0, 0, 6, 0, 4, 32, 6 }, new float[] { 0, 0, 0, 0, 8, 0, 18, 10 }, "WolfBlood", "Feral", "Solvent"),
            MakeIngredient("Moondew", "Luminous Moondew", true, 82, 26, 240, DeliveryForm.Drink,
                new float[] { 0, 8, 0, 6, 22, 0, 0, 24 }, new float[] { 0, 0, 0, 0, 14, 0, 0, 16 }, "Moondew", "Solvent"),
            MakeIngredient("ForestOil", "Pressed Forest Oil", true, 76, 36, 20, DeliveryForm.StickyPool,
                new float[] { 18, 0, 8, 4, 0, 6, 0, 0 }, new float[] { 12, 0, 10, 0, 0, 0, 0, 0 }, "ForestOil", "Solvent"),
            MakeIngredient("PureSpirit", "Distilled Spirit", true, 80, 58, 12, DeliveryForm.GasCloud,
                new float[] { 14, 0, 0, 0, 18, 0, 0, 8 }, new float[] { 0, 0, 0, 0, 0, 0, 0, 0 }, "PureSpirit", "Solvent"),
            MakeIngredient("IronOre", "Quarry Iron Ore", false, 70, 18, 25, DeliveryForm.Drink,
                new float[] { 0, 0, 32, 0, 0, 0, 4, 0 }, new float[] { 10, 0, 22, 0, 0, 0, 8, 0 }, "Ore", "Metal"),
            MakeIngredient("Sulfur", "Brimstone Sulfur", false, 58, 56, 8, DeliveryForm.ClusterBomb,
                new float[] { 34, 0, 8, 0, 0, 12, 0, 0 }, new float[] { 22, 0, 0, 0, 0, 14, 0, 0 }, "Ore", "Explosive"),
            MakeIngredient("MoonQuartz", "Moon Quartz", false, 86, 20, 195, DeliveryForm.Drink,
                new float[] { 0, 18, 10, 8, 26, 0, 0, 8 }, new float[] { 0, 14, 0, 0, 20, 0, 0, 12 }, "Ore", "Crystal"),
            MakeIngredient("RoughDiamond", "Rough Diamond", false, 82, 16, 0, DeliveryForm.Drink,
                new float[] { 0, 0, 14, 0, 18, 0, 0, 0 }, new float[] { 10, 10, 10, 10, 24, 0, 0, 10 }, "RoughDiamond", "Ore", "Prism"),
            MakeIngredient("SporeGel", "Spore Slime Gel", false, 52, 38, 120, DeliveryForm.ThrowSplash,
                new float[] { 0, 0, 0, 4, 6, 22, 0, 22 }, new float[] { 0, 0, 0, 0, 10, 14, 0, 18 }, "MonsterLoot", "SporeDust"),
            MakeIngredient("ToadMucus", "Enchanted Toad Mucus", false, 64, 34, 108, DeliveryForm.ThrowSplash,
                new float[] { 0, 6, 4, 8, 10, 10, 14, 28 }, new float[] { 0, 0, 0, 0, 8, 0, 14, 20 }, "MonsterLoot", "Amphibian"),
            MakeIngredient("Sunbloom", "Sunbloom Blossom", false, 80, 18, 22, DeliveryForm.Drink,
                new float[] { 24, 0, 0, 18, 8, 0, 0, 0 }, new float[] { 12, 0, 0, 14, 6, 0, 0, 0 }, "Herb", "Flora"),
            MakeIngredient("Frostmint", "Creek Frostmint", false, 76, 22, 190, DeliveryForm.ThrowSplash,
                new float[] { 0, 28, 0, 10, 8, 0, 0, 0 }, new float[] { 0, 16, 0, 6, 10, 0, 0, 0 }, "Herb", "Flora"),
            MakeIngredient("Venommoss", "Mire Venommoss", false, 60, 50, 125, DeliveryForm.GasCloud,
                new float[] { 0, 0, 12, 0, 0, 26, 0, 8 }, new float[] { 0, 0, 8, 0, 0, 18, 0, 10 }, "Herb", "Mire"),
            MakeIngredient("Nightshade", "Den Nightshade", false, 56, 54, 255, DeliveryForm.ThrowSplash,
                new float[] { 0, 4, 0, 0, 6, 18, 10, 24 }, new float[] { 0, 0, 0, 0, 8, 12, 12, 16 }, "Herb", "Flora"),
            MakeIngredient("Cinderroot", "Mine Cinderroot", false, 64, 64, 28, DeliveryForm.ClusterBomb,
                new float[] { 28, 0, 16, 0, 0, 0, 8, 0 }, new float[] { 18, 0, 12, 0, 0, 0, 10, 0 }, "Herb", "Cave"),
            MakeIngredient("VenomGland", "Mire Beetle Venom Gland", false, 58, 48, 115, DeliveryForm.ToolCoat,
                new float[] { 0, 0, 8, 0, 0, 32, 14, 0 }, new float[] { 0, 0, 6, 0, 0, 20, 10, 6 }, "MonsterLoot", "Chitin")
        };

        MerchantContractSO c1 = CreateOrUpdateAsset<MerchantContractSO>(DataDir + "/Contracts/Contract_QuarryShield.asset", so =>
        {
            so.ContractId = "quarry_shield";
            so.Title = "Quarry Cave-In Protection";
            so.RequestDescription = "Need a drinkable Stone Skin or Earth shield elixir for our miners (dirty water calcinated ores work great!).";
            so.RequiredEssence = EssenceType.Terra;
            so.MinEssenceAmount = 22.0f;
            so.EnforceDeliveryForm = true;
            so.RequiredForm = DeliveryForm.Drink;
            so.MinCoherence = 55.0f;
            so.ForbiddenEssence = EssenceType.Ignis;
            so.ForbiddenMaxAmount = 999.0f;
            so.RewardBonusGold = 55;
        });

        MerchantContractSO c2 = CreateOrUpdateAsset<MerchantContractSO>(DataDir + "/Contracts/Contract_WolfDeterrent.asset", so =>
        {
            so.ContractId = "wolf_deterrent";
            so.Title = "Non-Flammable Wolf Deterrent";
            so.RequestDescription = "Deliver a throwable potion against Shadow Wolves without igniting dry pines (avoid high Ignis!).";
            so.RequiredEssence = EssenceType.Cryo;
            so.MinEssenceAmount = 14.0f;
            so.EnforceDeliveryForm = true;
            so.RequiredForm = DeliveryForm.ThrowSplash;
            so.MinCoherence = 45.0f;
            so.ForbiddenEssence = EssenceType.Ignis;
            so.ForbiddenMaxAmount = 8.0f;
            so.RewardBonusGold = 65;
        });

        MerchantContractSO c3 = CreateOrUpdateAsset<MerchantContractSO>(DataDir + "/Contracts/Contract_SwampAntidote.asset", so =>
        {
            so.ContractId = "swamp_antidote";
            so.Title = "Slime Mire Antidote";
            so.RequestDescription = "Mire expedition needs a drinkable Vitality & Sunbloom tonic with low chaos!";
            so.RequiredEssence = EssenceType.Vitalis;
            so.MinEssenceAmount = 20.0f;
            so.EnforceDeliveryForm = true;
            so.RequiredForm = DeliveryForm.Drink;
            so.MinCoherence = 62.0f;
            so.ForbiddenEssence = EssenceType.Venom;
            so.ForbiddenMaxAmount = 8.0f;
            so.RewardBonusGold = 60;
        });

        MerchantContractSO c4 = CreateOrUpdateAsset<MerchantContractSO>(DataDir + "/Contracts/Contract_MineDemolition.asset", so =>
        {
            so.ContractId = "mine_demolition";
            so.Title = "Crystal Cave Clearing Bomb";
            so.RequestDescription = "Bring an explosive Cinderroot or Sulfur Cluster Bomb to clear deep crystal veins!";
            so.RequiredEssence = EssenceType.Ignis;
            so.MinEssenceAmount = 22.0f;
            so.EnforceDeliveryForm = true;
            so.RequiredForm = DeliveryForm.ClusterBomb;
            so.MinCoherence = 35.0f;
            so.ForbiddenEssence = EssenceType.Vitalis;
            so.ForbiddenMaxAmount = 999.0f;
            so.RewardBonusGold = 75;
        });

        List<ShopItemSO> shop = new List<ShopItemSO>
        {
            CreateShopItem("CrystalVialPack", "5x Empty Crystal Vials", ShopItemCategory.Vial, 25, 1, "Refill your vial belt (+5 Empty Vials)."),
            CreateShopItem("ForestOil", "2x Pressed Forest Oil", ShopItemCategory.Solvent, 35, 1, "Specialty oily solvent for StickyPool brews."),
            CreateShopItem("PureSpirit", "2x Distilled Spirit", ShopItemCategory.Solvent, 45, 2, "High-volatility solvent ideal for explosive clouds."),
            CreateShopItem("Moondew", "Crystal Moondew", ShopItemCategory.Solvent, 28, 1, "Nocturnal creek solvent that shifts Phase toward Lunar harmony (240 deg)."),
            CreateShopItem("ArcanePickaxe", "Tier 2 Arcane Pickaxe", ShopItemCategory.Tool, 95, 2, "Allows mining Sulfur, Moon Quartz & Rough Diamond."),
            CreateShopItem("SilverMortar", "Silver Mortar Upgrade", ShopItemCategory.StationUpgrade, 110, 2, "+18% Trituration potency & +8% Purity when grinding reagents."),
            CreateShopItem("PickaxeT3", "Tier 3: Astral Pickaxe", ShopItemCategory.Tool, 145, 3, "Shatters Moon Quartz & Rough Diamond veins rapidly."),
            CreateShopItem("RunedBlade", "Runed Staff-Blade", ShopItemCategory.StationUpgrade, 160, 2, "Inscribed rune edge (+35% melee damage & stronger armor stagger)."),
            CreateShopItem("Bandolier8", "Master Alchemist Bandolier", ShopItemCategory.StationUpgrade, 135, 2, "Expands active potion belt from 6 to 8 quick-slots."),
            CreateShopItem("StationMastery", "Master Still & Mortar Set", ShopItemCategory.StationUpgrade, 150, 2, "Permanent +8% potency & +5% purity across all 6 workstations.")
        };

        return CreateOrUpdateAsset<AlchemyDatabaseSO>(DataDir + "/AlchemyDatabase.asset", db =>
        {
            db.Ingredients = ingredients;
            db.StarterContracts = new List<MerchantContractSO> { c1, c2, c3, c4 };
            db.ShopItems = shop;
        });
    }

    private static ShopItemSO CreateShopItem(string id, string label, ShopItemCategory cat, int price, int tier, string desc)
    {
        return CreateOrUpdateAsset<ShopItemSO>(DataDir + "/Shop/Shop_" + id + ".asset", so =>
        {
            so.ItemId = id;
            so.DisplayName = label;
            so.Category = cat;
            so.PriceGold = price;
            so.Tier = tier;
            so.Description = desc;
        });
    }

    internal static Shader LoadShaderOrFallback(string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader;
    }

    private static Material CreateOrSaveMaterial(string matName, Shader shader, Action<Material> configure)
    {
        string path = MaterialsDir + "/" + matName + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            configure?.Invoke(mat);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
        }
        if (shader != null && (
            shader.name == "AlchemyForest/StylizedPhong" ||
            shader.name == "AlchemyForest/StylizedFoliage" ||
            shader.name == "AlchemyForest/MutatedHerbPulse" ||
            shader.name == "AlchemyForest/StylizedTerrain"))
        {
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static Material CreateFoliageMaterial(
        string matName,
        Shader foliageShader,
        Color baseColor,
        Color tipColor,
        Color backlitColor,
        float windSpeed,
        float windStrength,
        float windHeightStart
    )
    {
        return CreateOrSaveMaterial(matName, foliageShader, m =>
        {
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_TipColor", tipColor);
            m.SetColor("_BacklitColor", backlitColor);
            m.SetFloat("_BacklitIntensity", 0.65f);
            m.SetFloat("_DiffuseWrap", 0.45f);
            m.SetFloat("_Shininess", 16.0f);
            m.SetFloat("_SpecularIntensity", 0.14f);
            m.SetColor("_RimColor", new Color(0.45f, 0.84f, 0.44f, 1.0f));
            m.SetFloat("_RimIntensity", 0.18f);
            m.SetColor("_ShadowTint", new Color(0.32f, 0.41f, 0.58f, 1.0f));
            m.SetFloat("_WindSpeed", windSpeed);
            m.SetFloat("_WindStrength", windStrength);
            m.SetFloat("_WindHeightStart", windHeightStart);
        });
    }

    internal static Dictionary<string, Material> CreateCustomMaterials()
    {
        Shader phongShader = LoadShaderOrFallback("AlchemyForest/StylizedPhong");
        Shader terrainShader = LoadShaderOrFallback("AlchemyForest/StylizedTerrain");
        Shader waterShader = LoadShaderOrFallback("AlchemyForest/StylizedWater");
        Shader foliageShader = LoadShaderOrFallback("AlchemyForest/StylizedFoliage");
        Shader particleShader = LoadShaderOrFallback("AlchemyForest/ParticleSoftGlow");
        Shader wobbleShader = LoadShaderOrFallback("AlchemyForest/PotionLiquidWobble");
        Shader herbShader = LoadShaderOrFallback("AlchemyForest/MutatedHerbPulse");
        Shader dissolveShader = LoadShaderOrFallback("AlchemyForest/EnemyDissolve");
        Shader brewCircleShader = LoadShaderOrFallback("AlchemyForest/BrewCircleVfx");
        Shader groundRingShader = LoadShaderOrFallback("AlchemyForest/GroundRingAura");
        Shader skyShader = LoadShaderOrFallback("AlchemyForest/SunlitGradientSky");
        Shader urpLit = LoadShaderOrFallback("Universal Render Pipeline/Lit");

        Dictionary<string, Material> mats = new Dictionary<string, Material>();

        Texture2D alchBase = AssetDatabase.LoadAssetAtPath<Texture2D>(ProceduralAssetBaker.AlchemistBaseTexPath);
        Texture2D alchNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(ProceduralAssetBaker.AlchemistNormalTexPath);
        Texture2D alchMs = AssetDatabase.LoadAssetAtPath<Texture2D>(ProceduralAssetBaker.AlchemistMsTexPath);
        Texture2D particleGlowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleGlowTexPath);
        Texture2D particleSmokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleSmokeTexPath);

        mats["sunlit_sky"] = CreateOrSaveMaterial("M_SunlitSky", skyShader, m =>
        {
            m.SetColor("_TopColor", AlchemyPalette.SkyZenith);
            m.SetColor("_HorizonColor", AlchemyPalette.SkyHorizon);
            m.SetColor("_GroundColor", new Color(0.17f, 0.29f, 0.16f, 1.0f));
            m.SetColor("_SunColor", AlchemyPalette.SunWarmKey);
            m.SetVector("_SunDirection", new Vector4(0.48f, 0.56f, 0.67f, 0.0f));
            m.SetFloat("_SunSize", 0.055f);
            m.SetFloat("_SunHaloIntensity", 0.65f);
        });

        mats["particle_additive"] = CreateOrSaveMaterial("M_ParticleSoftAdditive", particleShader, m =>
        {
            m.SetTexture("_MainTex", particleGlowTex);
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Softness", 2.2f);
            m.SetFloat("_Intensity", 1.35f);
            m.SetFloat("_UseRadialFalloff", 1.0f);
            m.SetFloat("_SrcBlend", 5.0f);
            m.SetFloat("_DstBlend", 1.0f);
            m.renderQueue = 3000;
        });

        mats["particle_alpha"] = CreateOrSaveMaterial("M_ParticleSoftAlpha", particleShader, m =>
        {
            m.SetTexture("_MainTex", particleSmokeTex);
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Softness", 1.6f);
            m.SetFloat("_Intensity", 1.0f);
            m.SetFloat("_UseRadialFalloff", 1.0f);
            m.SetFloat("_SrcBlend", 5.0f);
            m.SetFloat("_DstBlend", 10.0f);
            m.renderQueue = 3000;
        });

        mats["alch_body"] = CreateOrSaveMaterial("M_Alchemist_Body", phongShader, m =>
        {
            m.SetTexture("_BaseMap", alchBase);
            m.SetTexture("_BumpMap", alchNormal);
            m.SetTexture("_MetallicSmoothnessMap", alchMs);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_BumpScale", 0.9f);
            m.SetFloat("_UsePackedMetallic", 1.0f);
            m.SetFloat("_SpecularIntensity", 0.22f);
            m.SetFloat("_DiffuseWrap", 0.34f);
            m.SetColor("_RimColor", new Color(0.55f, 0.92f, 0.78f, 1.0f));
            m.SetFloat("_RimIntensity", 0.14f);
        });

        mats["alch_glass"] = CreateOrSaveMaterial("M_Alchemist_Glass", urpLit, m =>
        {
            m.SetFloat("_Surface", 1.0f);
            m.SetFloat("_Blend", 0.0f);
            m.SetFloat("_ZWrite", 0.0f);
            m.SetColor("_BaseColor", new Color(0.75f, 0.94f, 0.96f, 0.36f));
            m.SetFloat("_Smoothness", 0.92f);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        });

        mats["alch_emissive"] = CreateOrSaveMaterial("M_Alchemist_Emissive", wobbleShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.16f, 0.88f, 0.86f, 1.0f));
            m.SetColor("_DeepColor", new Color(0.04f, 0.28f, 0.36f, 1.0f));
            m.SetColor("_SwirlColor", new Color(0.55f, 1.0f, 0.94f, 1.0f));
            m.SetFloat("_WobbleAmplitude", 0.008f);
            m.SetFloat("_GlowIntensity", 1.4f);
        });

        mats["ground"] = CreateOrSaveMaterial("M_Forest_Ground", terrainShader, m =>
        {
            m.SetColor("_MeadowColor", new Color(0.32f, 0.56f, 0.25f, 1.0f));
            m.SetColor("_MeadowDarkColor", new Color(0.20f, 0.40f, 0.19f, 1.0f));
            m.SetColor("_DirtColor", new Color(0.56f, 0.44f, 0.30f, 1.0f));
            m.SetColor("_MireColor", new Color(0.19f, 0.41f, 0.30f, 1.0f));
            m.SetColor("_MireGlowColor", new Color(0.52f, 0.34f, 0.78f, 1.0f));
            m.SetColor("_DenColor", new Color(0.19f, 0.23f, 0.32f, 1.0f));
            m.SetColor("_StoneColor", new Color(0.57f, 0.60f, 0.59f, 1.0f));
            m.SetColor("_CliffColor", new Color(0.35f, 0.39f, 0.44f, 1.0f));
            m.SetColor("_ShadowTint", new Color(0.34f, 0.43f, 0.62f, 1.0f));
            m.SetFloat("_NoiseScale", 0.26f);
            m.SetFloat("_MicroDetailScale", 2.5f);
            m.SetFloat("_SlopeThreshold", 0.62f);
            m.SetFloat("_CelSmoothness", 0.32f);
        });

        mats["foliage_pine_light"] = CreateFoliageMaterial(
            "M_Foliage_PineLight",
            foliageShader,
            new Color(0.34f, 0.58f, 0.18f, 1.0f),
            new Color(0.58f, 0.80f, 0.28f, 1.0f),
            new Color(0.76f, 0.96f, 0.38f, 1.0f),
            1.30f,
            0.075f,
            1.65f
        );

        mats["foliage_pine_deep"] = CreateFoliageMaterial(
            "M_Foliage_PineDeep",
            foliageShader,
            new Color(0.14f, 0.36f, 0.20f, 1.0f),
            new Color(0.28f, 0.54f, 0.24f, 1.0f),
            new Color(0.62f, 0.88f, 0.40f, 1.0f),
            1.25f,
            0.068f,
            1.65f
        );

        mats["foliage_fern"] = CreateFoliageMaterial(
            "M_Foliage_Fern",
            foliageShader,
            new Color(0.24f, 0.52f, 0.22f, 1.0f),
            new Color(0.46f, 0.74f, 0.30f, 1.0f),
            new Color(0.74f, 0.95f, 0.42f, 1.0f),
            1.75f,
            0.18f,
            0.0f
        );

        mats["foliage_grass_light"] = CreateFoliageMaterial(
            "M_Foliage_GrassLight",
            foliageShader,
            new Color(0.38f, 0.66f, 0.20f, 1.0f),
            new Color(0.62f, 0.86f, 0.32f, 1.0f),
            new Color(0.78f, 0.98f, 0.44f, 1.0f),
            1.95f,
            0.14f,
            0.04f
        );

        mats["foliage_grass_dark"] = CreateFoliageMaterial(
            "M_Foliage_GrassDark",
            foliageShader,
            new Color(0.20f, 0.46f, 0.18f, 1.0f),
            new Color(0.38f, 0.68f, 0.26f, 1.0f),
            new Color(0.68f, 0.92f, 0.40f, 1.0f),
            1.90f,
            0.13f,
            0.04f
        );

        mats["stepping_stone"] = CreateOrSaveMaterial("M_SteppingStone", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.52f, 0.52f, 0.50f, 1.0f));
            m.SetFloat("_Shininess", 8.0f);
            m.SetFloat("_SpecularIntensity", 0.05f);
            m.SetFloat("_DiffuseWrap", 0.24f);
            m.SetFloat("_RimIntensity", 0.04f);
        });

        mats["cauldron_brew"] = CreateOrSaveMaterial("M_Cauldron_Brew", wobbleShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.14f, 0.86f, 0.72f, 1.0f));
            m.SetColor("_DeepColor", new Color(0.04f, 0.26f, 0.30f, 1.0f));
            m.SetColor("_SwirlColor", new Color(0.52f, 1.0f, 0.88f, 1.0f));
            m.SetColor("_RimColor", new Color(0.68f, 1.0f, 0.95f, 1.0f));
            m.SetFloat("_WobbleAmplitude", 0.024f);
            m.SetFloat("_GlowIntensity", 1.45f);
        });

        mats["brew_circle"] = CreateOrSaveMaterial("M_Cauldron_BrewCircle", brewCircleShader, m =>
        {
            m.SetFloat("_PrimaryHue", 0.48f);
            m.SetFloat("_SecondaryHue", 0.78f);
            m.SetFloat("_Intensity", 0.0f);
            m.SetFloat("_Progress", 0.0f);
            m.SetFloat("_PetalSymmetry", 8.0f);
            m.SetFloat("_SpinSpeed", 1.6f);
            m.SetFloat("_RingMode", 0.0f);
        });

        mats["basin_water"] = CreateOrSaveMaterial("M_Basin_Water", wobbleShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.24f, 0.76f, 0.94f, 1.0f));
            m.SetColor("_DeepColor", new Color(0.08f, 0.34f, 0.56f, 1.0f));
            m.SetColor("_SwirlColor", new Color(0.65f, 0.94f, 1.0f, 1.0f));
            m.SetFloat("_WobbleAmplitude", 0.008f);
            m.SetFloat("_GlowIntensity", 1.05f);
        });

        Material pureWaterMat = CreateOrSaveMaterial("M_Creek_PureWater", waterShader, m =>
        {
            m.SetColor("_ShallowColor", new Color(0.22f, 0.80f, 0.78f, 0.76f));
            m.SetColor("_DeepColor", new Color(0.06f, 0.34f, 0.54f, 0.94f));
            m.SetColor("_FoamColor", new Color(0.94f, 0.98f, 1.0f, 0.96f));
            m.SetColor("_ReflectionColor", new Color(0.72f, 0.90f, 1.0f, 1.0f));
            m.SetFloat("_DepthRange", 0.45f);
            m.SetFloat("_FoamDepth", 0.085f);
            m.SetFloat("_FoamCutoff", 0.56f);
            m.SetFloat("_WaveSpeed", 0.95f);
            m.SetFloat("_WaveAmp", 0.008f);
            m.SetVector("_FlowDir", new Vector4(0.55f, -0.75f, 0.0f, 0.0f));
            m.SetFloat("_RefractionStrength", 0.020f);
            m.SetFloat("_SpecPower", 64.0f);
            m.SetFloat("_SpecIntensity", 1.05f);
            m.SetFloat("_Transparency", 0.92f);
            m.renderQueue = 3000;
        });
        mats["water_pure"] = pureWaterMat;
        mats["creek_pure"] = pureWaterMat;

        Material muddyWaterMat = CreateOrSaveMaterial("M_Creek_MuddyWater", waterShader, m =>
        {
            m.SetColor("_ShallowColor", new Color(0.48f, 0.40f, 0.24f, 0.86f));
            m.SetColor("_DeepColor", new Color(0.22f, 0.18f, 0.10f, 0.96f));
            m.SetColor("_FoamColor", new Color(0.84f, 0.80f, 0.68f, 0.72f));
            m.SetColor("_ReflectionColor", new Color(0.62f, 0.68f, 0.60f, 1.0f));
            m.SetFloat("_DepthRange", 0.36f);
            m.SetFloat("_FoamDepth", 0.085f);
            m.SetFloat("_FoamCutoff", 0.56f);
            m.SetFloat("_WaveSpeed", 0.45f);
            m.SetFloat("_WaveAmp", 0.005f);
            m.SetVector("_FlowDir", new Vector4(0.35f, -0.50f, 0.0f, 0.0f));
            m.SetFloat("_RefractionStrength", 0.010f);
            m.SetFloat("_SpecPower", 28.0f);
            m.SetFloat("_SpecIntensity", 0.42f);
            m.SetFloat("_Transparency", 0.92f);
            m.renderQueue = 3000;
        });
        mats["water_muddy"] = muddyWaterMat;
        mats["creek_muddy"] = muddyWaterMat;

        mats["potion_aqua"] = CreateOrSaveMaterial("M_Potion_Aqua", wobbleShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.16f, 0.84f, 0.94f, 1.0f));
            m.SetColor("_DeepColor", new Color(0.04f, 0.24f, 0.42f, 1.0f));
            m.SetColor("_SwirlColor", new Color(0.55f, 0.98f, 1.0f, 1.0f));
            m.SetFloat("_WobbleAmplitude", 0.008f);
            m.SetFloat("_GlowIntensity", 1.55f);
        });

        mats["potion_amber"] = CreateOrSaveMaterial("M_Potion_Amber", wobbleShader, m =>
        {
            m.SetColor("_BaseColor", new Color(1.0f, 0.62f, 0.16f, 1.0f));
            m.SetColor("_DeepColor", new Color(0.45f, 0.14f, 0.04f, 1.0f));
            m.SetColor("_SwirlColor", new Color(1.0f, 0.90f, 0.42f, 1.0f));
            m.SetFloat("_WobbleAmplitude", 0.008f);
            m.SetFloat("_GlowIntensity", 1.55f);
        });

        mats["herb_emberleaf"] = CreateOrSaveMaterial("M_Herb_Emberleaf", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.92f, 0.38f, 0.14f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(1.0f, 0.56f, 0.16f, 1.0f));
            m.SetFloat("_MutationAmount", 0.20f);
        });

        mats["herb_mooncap"] = CreateOrSaveMaterial("M_Herb_Mooncap", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.22f, 0.70f, 0.94f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.42f, 0.92f, 1.0f, 1.0f));
            m.SetFloat("_MutationAmount", 0.18f);
        });

        mats["herb_mooncap_mutated"] = CreateOrSaveMaterial("M_Herb_Mooncap_Mutated", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.22f, 0.70f, 0.94f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.98f, 0.28f, 0.88f, 1.0f));
            m.SetFloat("_MutationAmount", 0.95f);
            m.SetFloat("_PulseAmplitude", 0.032f);
        });

        mats["herb_dewberry"] = CreateOrSaveMaterial("M_Herb_Dewberry", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.20f, 0.56f, 0.34f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.68f, 0.34f, 0.98f, 1.0f));
            m.SetFloat("_MutationAmount", 0.20f);
        });

        mats["enemy_slime"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_SporeSlime",
            dissolveShader,
            new Color(0.38f, 0.24f, 0.66f, 1.0f),
            new Color(0.34f, 0.20f, 0.70f, 1.0f) * 0.25f,
            new Color(0.35f, 0.86f, 1.0f, 1.0f),
            new Color(0.82f, 0.44f, 0.98f, 1.0f)
        );

        mats["enemy_wolf"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_ShadowWolf",
            dissolveShader,
            new Color(0.20f, 0.22f, 0.32f, 1.0f),
            Color.black,
            new Color(0.42f, 0.88f, 1.0f, 1.0f),
            new Color(0.55f, 0.38f, 0.85f, 1.0f)
        );

        mats["enemy_golem"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_StoneGolem",
            dissolveShader,
            new Color(0.34f, 0.38f, 0.44f, 1.0f),
            Color.black,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.36f, 0.86f, 0.96f, 1.0f)
        );

        mats["ore_iron"] = CreateOrSaveMaterial("M_Ore_Iron", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.58f, 0.62f, 0.70f, 1.0f));
            m.SetFloat("_Metallic", 0.75f);
            m.SetFloat("_Shininess", 46.0f);
            m.SetFloat("_SpecularIntensity", 0.55f);
        });

        mats["ore_sulfur"] = CreateOrSaveMaterial("M_Ore_Sulfur", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.96f, 0.78f, 0.16f, 1.0f));
            m.SetColor("_EmissionColor", new Color(0.55f, 0.35f, 0.04f, 1.0f));
            m.SetFloat("_Shininess", 28.0f);
        });

        mats["ore_quartz"] = CreateOrSaveMaterial("M_Ore_Quartz", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.48f, 0.88f, 1.0f, 1.0f));
            m.SetColor("_EmissionColor", new Color(0.18f, 0.58f, 0.78f, 1.0f));
            m.SetFloat("_Shininess", 64.0f);
        });

        mats["ore_diamond"] = CreateOrSaveMaterial("M_Ore_Diamond", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.90f, 0.96f, 1.0f, 1.0f));
            m.SetColor("_EmissionColor", new Color(0.45f, 0.78f, 0.95f, 1.0f));
            m.SetFloat("_Shininess", 96.0f);
            m.SetColor("_RimColor", new Color(0.85f, 0.65f, 1.0f, 1.0f));
            m.SetFloat("_RimIntensity", 0.45f);
        });

        mats["cave_stone"] = CreateOrSaveMaterial("M_CaveStone", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.42f, 0.44f, 0.50f, 1.0f));
            m.SetFloat("_Shininess", 10.0f);
            m.SetFloat("_SpecularIntensity", 0.08f);
            m.SetFloat("_DiffuseWrap", 0.28f);
            m.SetFloat("_RimIntensity", 0.06f);
        });

        mats["mire_ground"] = CreateOrSaveMaterial("M_MireGround", phongShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.18f, 0.26f, 0.19f, 1.0f));
            m.SetFloat("_Shininess", 22.0f);
            m.SetFloat("_SpecularIntensity", 0.18f);
            m.SetFloat("_DiffuseWrap", 0.30f);
        });

        mats["herb_sunbloom"] = CreateOrSaveMaterial("M_Herb_Sunbloom", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.96f, 0.76f, 0.14f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(1.0f, 0.88f, 0.32f, 1.0f));
            m.SetFloat("_MutationAmount", 0.24f);
        });

        mats["herb_frostmint"] = CreateOrSaveMaterial("M_Herb_Frostmint", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.28f, 0.88f, 0.94f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.56f, 0.98f, 1.0f, 1.0f));
            m.SetFloat("_MutationAmount", 0.26f);
        });

        mats["herb_venommoss"] = CreateOrSaveMaterial("M_Herb_Venommoss", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.28f, 0.76f, 0.22f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.56f, 1.0f, 0.24f, 1.0f));
            m.SetFloat("_MutationAmount", 0.28f);
        });

        mats["herb_nightshade"] = CreateOrSaveMaterial("M_Herb_Nightshade", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.52f, 0.18f, 0.74f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.84f, 0.34f, 0.98f, 1.0f));
            m.SetFloat("_MutationAmount", 0.28f);
        });

        mats["herb_cinderroot"] = CreateOrSaveMaterial("M_Herb_Cinderroot", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.76f, 0.24f, 0.10f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(1.0f, 0.56f, 0.16f, 1.0f));
            m.SetFloat("_MutationAmount", 0.36f);
        });

        mats["enemy_beetle"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_MireBeetle",
            dissolveShader,
            new Color(0.14f, 0.36f, 0.30f, 1.0f),
            new Color(0.16f, 0.44f, 0.38f, 1.0f) * 0.25f,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.56f, 1.0f, 0.24f, 1.0f)
        );

        mats["beetle_acid"] = ConvertEnemySubMaterialToDissolve(
            "M_Beetle_Acid",
            dissolveShader,
            new Color(0.52f, 0.98f, 0.18f, 1.0f),
            new Color(0.58f, 1.0f, 0.22f, 1.0f) * 2.0f,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.78f, 1.0f, 0.34f, 1.0f)
        );

        mats["wolf_mane"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_WolfMane",
            dissolveShader,
            new Color(0.36f, 0.32f, 0.48f, 1.0f),
            Color.black,
            new Color(0.42f, 0.88f, 1.0f, 1.0f),
            new Color(0.55f, 0.38f, 0.85f, 1.0f)
        );

        mats["wolf_eye"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_WolfEye",
            dissolveShader,
            new Color(1.0f, 0.34f, 0.14f, 1.0f),
            new Color(1.0f, 0.34f, 0.10f, 1.0f) * 2.4f,
            new Color(0.42f, 0.88f, 1.0f, 1.0f),
            new Color(1.0f, 0.42f, 0.18f, 1.0f)
        );

        mats["golem_core"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_GolemCore",
            dissolveShader,
            new Color(0.28f, 0.92f, 1.0f, 1.0f),
            new Color(0.32f, 0.95f, 1.0f, 1.0f) * 2.4f,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.36f, 0.90f, 1.0f, 1.0f)
        );

        mats["golem_moss"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_GolemMoss",
            dissolveShader,
            new Color(0.30f, 0.54f, 0.20f, 1.0f),
            Color.black,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.42f, 0.82f, 0.65f, 1.0f)
        );

        mats["spore_cap"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_SporeCap",
            dissolveShader,
            new Color(0.72f, 0.24f, 0.62f, 1.0f),
            new Color(0.82f, 0.30f, 0.72f, 1.0f) * 0.55f,
            new Color(0.35f, 0.86f, 1.0f, 1.0f),
            new Color(0.92f, 0.42f, 0.84f, 1.0f)
        );

        mats["spore_eye"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_SporeEye",
            dissolveShader,
            new Color(1.0f, 0.86f, 0.24f, 1.0f),
            new Color(1.0f, 0.82f, 0.20f, 1.0f) * 2.2f,
            new Color(0.35f, 0.86f, 1.0f, 1.0f),
            new Color(1.0f, 0.86f, 0.36f, 1.0f)
        );

        mats["beetle_eye"] = ConvertEnemySubMaterialToDissolve(
            "M_Enemy_BeetleEye",
            dissolveShader,
            new Color(1.0f, 0.84f, 0.24f, 1.0f),
            new Color(1.0f, 0.80f, 0.18f, 1.0f) * 2.0f,
            new Color(0.38f, 0.88f, 1.0f, 1.0f),
            new Color(0.78f, 1.0f, 0.34f, 1.0f)
        );

        mats["wood_dark"] = CreatePropPhongMaterial("M_Prop_M_WoodDark", phongShader, new Color(0.24f, 0.16f, 0.11f, 1.0f), Color.black);
        mats["wood_warm"] = CreatePropPhongMaterial("M_Prop_M_WoodWarm", phongShader, new Color(0.50f, 0.32f, 0.18f, 1.0f), Color.black);
        mats["wood_heart"] = CreatePropPhongMaterial("M_Prop_M_WoodHeart", phongShader, new Color(0.68f, 0.50f, 0.30f, 1.0f), Color.black);
        mats["pine_bark"] = CreatePropPhongMaterial("M_Prop_M_PineBark", phongShader, new Color(0.28f, 0.19f, 0.14f, 1.0f), Color.black);
        mats["bark"] = CreatePropPhongMaterial("M_Prop_M_Bark", phongShader, new Color(0.32f, 0.21f, 0.14f, 1.0f), Color.black);
        mats["warm_plaster"] = CreatePropPhongMaterial("M_Prop_M_WarmPlaster", phongShader, new Color(0.86f, 0.80f, 0.68f, 1.0f), Color.black);
        mats["roof_shingle"] = CreatePropPhongMaterial("M_Prop_M_RoofShingle", phongShader, new Color(0.24f, 0.28f, 0.34f, 1.0f), Color.black);
        mats["stone_wall"] = CreatePropPhongMaterial("M_Prop_M_StoneWall", phongShader, new Color(0.40f, 0.40f, 0.42f, 1.0f), Color.black);
        mats["forest_rock"] = CreatePropPhongMaterial("M_Prop_M_ForestRock", phongShader, new Color(0.36f, 0.38f, 0.41f, 1.0f), Color.black);
        mats["moss"] = CreatePropPhongMaterial("M_Prop_M_Moss", phongShader, new Color(0.30f, 0.54f, 0.20f, 1.0f), Color.black);
        mats["cast_iron"] = CreatePropPhongMaterial("M_Prop_M_CastIron", phongShader, new Color(0.22f, 0.24f, 0.27f, 1.0f), Color.black, 0.55f, 28.0f, 0.32f, 0.07f);
        mats["brass_trim"] = CreatePropPhongMaterial("M_Prop_M_BrassTrim", phongShader, new Color(0.84f, 0.64f, 0.28f, 1.0f), Color.black, 0.72f, 36.0f, 0.42f, 0.08f);
        mats["copper"] = CreatePropPhongMaterial("M_Prop_M_Copper", phongShader, new Color(0.82f, 0.46f, 0.24f, 1.0f), Color.black, 0.72f, 36.0f, 0.42f, 0.08f);
        mats["ceramic"] = CreatePropPhongMaterial("M_Prop_M_Ceramic", phongShader, new Color(0.78f, 0.72f, 0.64f, 1.0f), Color.black, 0.0f, 24.0f, 0.18f, 0.07f);
        mats["cork"] = CreatePropPhongMaterial("M_Prop_M_Cork", phongShader, new Color(0.66f, 0.50f, 0.30f, 1.0f), Color.black);
        mats["parchment"] = CreatePropPhongMaterial("M_Prop_M_Parchment", phongShader, new Color(0.90f, 0.84f, 0.70f, 1.0f), Color.black);
        mats["table_leather"] = CreatePropPhongMaterial("M_Prop_M_TableLeather", phongShader, new Color(0.38f, 0.24f, 0.16f, 1.0f), Color.black, 0.0f, 12.0f, 0.08f, 0.07f);
        mats["wax_seal"] = CreatePropPhongMaterial("M_Prop_M_WaxSeal", phongShader, new Color(0.76f, 0.20f, 0.22f, 1.0f), Color.black, 0.0f, 20.0f, 0.18f, 0.08f);
        mats["obsidian"] = CreatePropPhongMaterial("M_Prop_M_Obsidian", phongShader, new Color(0.14f, 0.15f, 0.20f, 1.0f), Color.black, 0.0f, 48.0f, 0.38f, 0.14f);
        mats["mushroom_stem"] = CreatePropPhongMaterial("M_Prop_M_MushroomStem", phongShader, new Color(0.88f, 0.84f, 0.74f, 1.0f), Color.black);
        mats["bracket_fungus"] = CreatePropPhongMaterial("M_Prop_M_BracketFungus", phongShader, new Color(0.88f, 0.56f, 0.24f, 1.0f), new Color(0.35f, 0.12f, 0.016f, 0.4f));
        mats["dew_fruit"] = CreatePropPhongMaterial("M_Prop_M_DewFruit", phongShader, new Color(0.64f, 0.30f, 0.88f, 1.0f), new Color(0.36f, 0.08f, 0.74f, 0.85f), 0.0f, 24.0f, 0.22f, 0.14f);
        mats["ember_bud"] = CreatePropPhongMaterial("M_Prop_M_EmberBud", phongShader, new Color(1.0f, 0.62f, 0.18f, 1.0f), new Color(2.2f, 0.60f, 0.04f, 2.2f), 0.0f, 16.0f, 0.16f, 0.18f);
        mats["ember_glow"] = CreatePropPhongMaterial("M_Prop_M_EmberGlow", phongShader, new Color(0.96f, 0.42f, 0.12f, 1.0f), new Color(2.8f, 0.55f, 0.04f, 2.8f), 0.0f, 16.0f, 0.18f, 0.18f);
        mats["lantern_glow"] = CreatePropPhongMaterial("M_Prop_M_LanternGlow", phongShader, new Color(1.0f, 0.80f, 0.34f, 1.0f), new Color(3.2f, 1.95f, 0.28f, 3.2f), 0.0f, 16.0f, 0.16f, 0.14f);
        mats["maceration_liquid"] = CreatePropPhongMaterial("M_Prop_M_Maceration_Liquid", phongShader, new Color(0.68f, 0.32f, 0.90f, 1.0f), new Color(0.71f, 0.15f, 1.28f, 1.4f), 0.0f, 24.0f, 0.22f, 0.14f);
        mats["moon_spots"] = CreatePropPhongMaterial("M_Prop_M_MoonSpots", phongShader, new Color(0.68f, 0.96f, 1.0f, 1.0f), new Color(0.73f, 1.78f, 2.0f, 2.0f), 0.0f, 16.0f, 0.16f, 0.14f);
        mats["prism_crystal"] = CreatePropPhongMaterial("M_Prop_M_PrismCrystal", phongShader, new Color(0.48f, 0.88f, 1.0f, 1.0f), new Color(0.60f, 1.91f, 2.20f, 2.2f), 0.0f, 64.0f, 0.45f, 0.24f);
        mats["rune_glow"] = CreatePropPhongMaterial("M_Prop_M_RuneGlow", phongShader, new Color(0.18f, 0.86f, 0.88f, 1.0f), new Color(0.11f, 2.19f, 1.99f, 2.4f), 0.0f, 24.0f, 0.20f, 0.18f);
        mats["merchant_awning"] = CreatePropPhongMaterial("M_Prop_M_MerchantAwning", phongShader, new Color(0.68f, 0.22f, 0.24f, 1.0f), Color.black);
        mats["merchant_robe"] = CreatePropPhongMaterial("M_Prop_M_MerchantRobe", phongShader, new Color(0.52f, 0.20f, 0.28f, 1.0f), Color.black);
        mats["cream_face"] = CreatePropPhongMaterial("M_Prop_M_CreamFace", phongShader, new Color(0.94f, 0.86f, 0.74f, 1.0f), Color.black);
        mats["frog_skin"] = CreatePropPhongMaterial("M_Prop_M_FrogSkin", phongShader, new Color(0.24f, 0.64f, 0.28f, 1.0f), Color.black, 0.0f, 18.0f, 0.16f, 0.14f);
        mats["frog_belly"] = CreatePropPhongMaterial("M_Prop_M_FrogBelly", phongShader, new Color(0.86f, 0.88f, 0.66f, 1.0f), Color.black);
        mats["gold_eye"] = CreatePropPhongMaterial("M_Prop_M_GoldEye", phongShader, new Color(1.0f, 0.84f, 0.24f, 1.0f), new Color(2.6f, 1.66f, 0.09f, 2.6f), 0.0f, 24.0f, 0.20f, 0.14f);

        mats["herb_sunbloom_leaf"] = CreateOrSaveMaterial("M_Prop_M_Herb_SunbloomLeaf", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.26f, 0.58f, 0.22f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.85f, 0.78f, 0.26f, 1.0f));
            m.SetFloat("_MutationAmount", 0.14f);
        });

        mats["herb_nightshade_leaf"] = CreateOrSaveMaterial("M_Prop_M_Herb_NightshadeLeaf", herbShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.22f, 0.36f, 0.28f, 1.0f));
            m.SetColor("_MutatedGlowColor", new Color(0.58f, 0.22f, 0.86f, 1.0f));
            m.SetFloat("_MutationAmount", 0.14f);
        });

        mats["crystallizer_mandala"] = CreateOrSaveMaterial("M_Crystallizer_Mandala", groundRingShader, m =>
        {
            m.SetColor("_BaseColor", new Color(0.28f, 0.94f, 0.90f, 0.68f));
            m.SetFloat("_InnerAlpha", 0.22f);
            m.SetFloat("_RimWidth", 0.085f);
            m.SetFloat("_RingRadius", 0.45f);
            m.SetFloat("_PulseSpeed", 2.6f);
            m.SetFloat("_DashCount", 8.0f);
            m.renderQueue = 3000;
        });

        mats["contact_shadow"] = CreateOrSaveMaterial("M_Alchemist_ContactShadow", particleShader, m =>
        {
            m.SetTexture("_MainTex", Texture2D.whiteTexture);
            m.SetColor("_Color", new Color(0.04f, 0.05f, 0.06f, 0.48f));
            m.SetFloat("_Softness", 1.55f);
            m.SetFloat("_Intensity", 1.0f);
            m.SetFloat("_UseRadialFalloff", 1.0f);
            m.SetFloat("_SrcBlend", 5.0f);
            m.SetFloat("_DstBlend", 10.0f);
            m.renderQueue = 2990;
        });

        return mats;
    }

    private static Material CreatePropPhongMaterial(
        string matName,
        Shader phongShader,
        Color baseColor,
        Color emissionColor,
        float metallic = 0.0f,
        float shininess = 8.0f,
        float specIntensity = 0.05f,
        float rimIntensity = 0.07f
    )
    {
        return CreateOrSaveMaterial(matName, phongShader, m =>
        {
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_EmissionColor", emissionColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_UsePackedMetallic", 0.0f);
            m.SetFloat("_Shininess", shininess);
            m.SetFloat("_SpecularIntensity", specIntensity);
            m.SetFloat("_DiffuseWrap", 0.24f);
            m.SetColor("_RimColor", new Color(0.35f, 0.80f, 0.78f, 1.0f));
            m.SetFloat("_RimIntensity", rimIntensity);
        });
    }

    private static Material ConvertEnemySubMaterialToDissolve(
        string assetMatName,
        Shader dissolveShader,
        Color baseColor,
        Color emissionColor,
        Color frostColor,
        Color rimColor
    )
    {
        return CreateOrSaveMaterial(assetMatName, dissolveShader, m =>
        {
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_EmissionColor", emissionColor);
            m.SetColor("_FrostColor", frostColor);
            m.SetColor("_RimColor", rimColor);
            m.SetFloat("_FrostAmount", 0.0f);
            m.SetFloat("_DissolveAmount", 0.0f);
        });
    }

    private static Material ConvertImportedMaterialToPhong(Material srcMat, Shader phongShader, Dictionary<string, Material> cache)
    {
        if (srcMat == null) return null;
        string cleanName = srcMat.name.Replace(" (Instance)", "").Trim();
        string matKey = "Converted_" + cleanName;
        if (cache.TryGetValue(matKey, out Material cached)) return cached;

        Color baseCol = srcMat.HasProperty("_BaseColor") ? srcMat.GetColor("_BaseColor") : Color.white;
        Color emisCol = srcMat.HasProperty("_EmissionColor") ? srcMat.GetColor("_EmissionColor") : Color.black;
        Texture baseTex = srcMat.HasProperty("_BaseMap") ? srcMat.GetTexture("_BaseMap") : null;
        float metallic = srcMat.HasProperty("_Metallic") ? srcMat.GetFloat("_Metallic") : 0.0f;

        Material converted = CreateOrSaveMaterial("M_Prop_" + cleanName, phongShader, m =>
        {
            if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_EmissionColor", emisCol);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_UsePackedMetallic", 0.0f);
            m.SetFloat("_Shininess", metallic > 0.4f ? 32.0f : 8.0f);
            m.SetFloat("_SpecularIntensity", metallic > 0.4f ? 0.35f : 0.05f);
            m.SetFloat("_DiffuseWrap", 0.24f);
            m.SetFloat("_RimIntensity", 0.07f);
        });
        cache[matKey] = converted;
        return converted;
    }

    internal static void ApplyMaterialsToAsset(
        GameObject instance,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader,
        bool isAlchemist = false,
        bool useMutatedHerb = false,
        bool useAmberPotion = false,
        Material oreCrystalMat = null
    )
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        bool isEnemyAsset = instance.name.StartsWith("Enemy_", StringComparison.OrdinalIgnoreCase);
        if (!isEnemyAsset)
        {
            foreach (Renderer er in renderers)
            {
                Material[] matsCheck = er.sharedMaterials;
                for (int k = 0; k < matsCheck.Length; k++)
                {
                    if (matsCheck[k] == null) continue;
                    string mn = matsCheck[k].name;
                    if (mn.IndexOf("M_BeetleShell", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mn.IndexOf("M_SporeSlime", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mn.IndexOf("M_WolfCoat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mn.IndexOf("M_GolemStone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mn.IndexOf("M_Enemy_", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        isEnemyAsset = true;
                        break;
                    }
                }
                if (isEnemyAsset) break;
            }
        }

        foreach (Renderer r in renderers)
        {
            Material[] srcMats = r.sharedMaterials;
            Material[] dstMats = new Material[srcMats.Length];

            for (int i = 0; i < srcMats.Length; i++)
            {
                Material src = srcMats[i];
                string matName = src != null ? src.name : "";
                string objName = r.gameObject.name;

                if (isAlchemist)
                {
                    if (objName.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["alch_glass"];
                    else if (objName.IndexOf("Emissive", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["alch_emissive"];
                    else dstMats[i] = customMats["alch_body"];
                }
                else if (objName.IndexOf("Cauldron_Liquid", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_Cauldron_Liquid", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["cauldron_brew"];
                else if (objName.IndexOf("Basin_Liquid", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_Basin_Liquid", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["basin_water"];
                else if (objName.IndexOf("OreVein_Crystals", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_OreCrystal", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = oreCrystalMat != null ? oreCrystalMat : customMats["ore_quartz"];
                else if (objName.IndexOf("Potion_Liquid", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_Potion_Liquid", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = useAmberPotion ? customMats["potion_amber"] : customMats["potion_aqua"];
                else if (matName.IndexOf("M_PotionGlass", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["alch_glass"];
                else if (matName.IndexOf("M_Herb_Emberleaf", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_emberleaf"];
                else if (matName.IndexOf("M_Herb_Mooncap", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = useMutatedHerb ? customMats["herb_mooncap_mutated"] : customMats["herb_mooncap"];
                else if (matName.IndexOf("M_Herb_Dewberry", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_dewberry"];
                else if (matName.IndexOf("M_Herb_SunbloomPetal", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_sunbloom"];
                else if (matName.IndexOf("M_Herb_FrostmintLeaf", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_frostmint"];
                else if (matName.IndexOf("M_Herb_Venommoss", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_venommoss"];
                else if (matName.IndexOf("M_Herb_NightshadeBell", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_nightshade"];
                else if (matName.IndexOf("M_Herb_CinderrootBark", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["herb_cinderroot"];
                else if (matName.IndexOf("M_CaveStone", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["cave_stone"];
                else if (matName.IndexOf("M_MireGround", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["mire_ground"];
                else if (matName.IndexOf("M_PineFoliage_Light", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_ForestCanopy_A", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["foliage_pine_light"];
                else if (matName.IndexOf("M_PineFoliage_Deep", StringComparison.OrdinalIgnoreCase) >= 0 || matName.IndexOf("M_ForestCanopy_B", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["foliage_pine_deep"];
                else if (matName.IndexOf("M_FernLeaf", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["foliage_fern"];
                else if (matName.IndexOf("M_GrassLight", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["foliage_grass_light"];
                else if (matName.IndexOf("M_GrassDark", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["foliage_grass_dark"];
                else if (matName.IndexOf("M_BeetleShell", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["enemy_beetle"];
                else if (matName.IndexOf("M_BeetleAcid", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["beetle_acid"];
                else if (matName.IndexOf("M_SporeSlime", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["enemy_slime"];
                else if (matName.IndexOf("M_WolfCoat", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["enemy_wolf"];
                else if (matName.IndexOf("M_GolemStone", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["enemy_golem"];
                else if (isEnemyAsset && matName.IndexOf("M_WolfMane", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["wolf_mane"];
                else if (isEnemyAsset && matName.IndexOf("M_WolfEye", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["wolf_eye"];
                else if (isEnemyAsset && matName.IndexOf("M_GolemCore", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["golem_core"];
                else if (isEnemyAsset && matName.IndexOf("M_Moss", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["golem_moss"];
                else if (isEnemyAsset && matName.IndexOf("M_SporeCap", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["spore_cap"];
                else if (isEnemyAsset && matName.IndexOf("M_SporeEye", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["spore_eye"];
                else if (isEnemyAsset && matName.IndexOf("M_GoldEye", StringComparison.OrdinalIgnoreCase) >= 0) dstMats[i] = customMats["beetle_eye"];
                else if (src != null && src.shader != null && (src.shader.name.StartsWith("AlchemyForest/", StringComparison.Ordinal) || (customMats.TryGetValue("alch_glass", out Material glassMat) && src == glassMat))) dstMats[i] = src;
                else dstMats[i] = ConvertImportedMaterialToPhong(src, phongShader, convertedCache);
            }
            r.sharedMaterials = dstMats;
        }
    }

    private static GameObject SpawnFbx(
        string assetPath,
        string name,
        Vector3 position,
        Vector3 eulerRot,
        float scale,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader,
        bool isAlchemist = false,
        bool useMutatedHerb = false,
        bool useAmberPotion = false,
        Material oreCrystalMat = null,
        bool localSpace = false
    )
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("[AlchemyForest3D] Missing model asset: " + assetPath);
            return null;
        }
        GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        if (localSpace)
        {
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(eulerRot);
        }
        else
        {
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(eulerRot);
        }
        go.transform.localScale = Vector3.one * scale;
        ApplyMaterialsToAsset(go, customMats, convertedCache, phongShader, isAlchemist, useMutatedHerb, useAmberPotion, oreCrystalMat);
        return go;
    }

    private static void AddPointLight(string name, Vector3 pos, Color color, float intensity, float range, Transform parent, bool localSpace = false)
    {
        GameObject lo = new GameObject(name);
        lo.transform.SetParent(parent, false);
        if (localSpace)
        {
            lo.transform.localPosition = pos;
        }
        else
        {
            lo.transform.position = pos;
        }
        Light light = lo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    private static ParticleSystem CreateAmbientParticleEmitter(
        string name,
        Transform parent,
        Vector3 pos,
        Material mat,
        int maxParticles,
        float lifetime,
        float speed,
        float size,
        Color startColor,
        float gravityModifier,
        float emissionRate,
        ParticleSystemShapeType shapeType,
        Vector3 shapeScale,
        float shapeRadius = 0.25f,
        bool localSpace = false,
        Vector3? driftVelocity = null
    )
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (localSpace)
        {
            go.transform.localPosition = pos;
        }
        else
        {
            go.transform.position = pos;
        }

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.duration = 4.0f;
        main.maxParticles = maxParticles;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = startColor;
        main.gravityModifier = gravityModifier;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = emissionRate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = shapeType;
        if (shapeType == ParticleSystemShapeType.Box)
        {
            shape.scale = shapeScale;
        }
        else
        {
            shape.radius = shapeRadius;
        }

        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0.0f),
                new GradientColorKey(Color.white, 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.16f),
                new GradientAlphaKey(1.0f, 0.72f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(grad);

        if (driftVelocity.HasValue)
        {
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = driftVelocity.Value.x;
            vel.y = driftVelocity.Value.y;
            vel.z = driftVelocity.Value.z;
        }

        ParticleSystemRenderer ren = go.GetComponent<ParticleSystemRenderer>();
        ren.sharedMaterial = mat;

        if (emissionRate > 0.0f)
        {
            ps.Play();
        }
        return ps;
    }

    private static Transform CreateFocusAnchor(string name, Transform parent, Vector3 localOffset)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localOffset;
        return go.transform;
    }

    private static Transform CreateWorldFocusAnchor(string name, Transform parent, Vector3 worldPos)
    {
        GameObject go = new GameObject(name);
        go.transform.position = worldPos;
        go.transform.SetParent(parent, true);
        return go.transform;
    }

    private static VolumeProfile CreateVolumeProfile()
    {
        if (File.Exists(VolumeProfilePath))
        {
            AssetDatabase.DeleteAsset(VolumeProfilePath);
        }
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumeProfilePath);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.88f);
        bloom.intensity.Override(0.42f);
        bloom.scatter.Override(0.64f);
        AssetDatabase.AddObjectToAsset(bloom, profile);

        Tonemapping tonemap = profile.Add<Tonemapping>(true);
        tonemap.mode.Override(TonemappingMode.ACES);
        AssetDatabase.AddObjectToAsset(tonemap, profile);

        ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.Override(0.10f);
        colorAdj.contrast.Override(8.0f);
        colorAdj.saturation.Override(10.0f);
        AssetDatabase.AddObjectToAsset(colorAdj, profile);

        ShadowsMidtonesHighlights smh = profile.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.92f, 0.96f, 1.06f, 0.0f));
        smh.midtones.Override(new Vector4(1.0f, 1.0f, 1.0f, 0.0f));
        smh.highlights.Override(new Vector4(1.05f, 1.01f, 0.94f, 0.0f));
        smh.shadowsStart.Override(0.0f);
        smh.shadowsEnd.Override(0.32f);
        smh.highlightsStart.Override(0.55f);
        smh.highlightsEnd.Override(1.0f);
        AssetDatabase.AddObjectToAsset(smh, profile);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.18f);
        vignette.smoothness.Override(0.45f);
        AssetDatabase.AddObjectToAsset(vignette, profile);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static GameObject AttachMorphFrogChild(GameObject parent, Dictionary<string, Material> customMats, Dictionary<string, Material> convertedCache, Shader phongShader, RuntimeAnimatorController frogCtrl)
    {
        GameObject frog = SpawnFbx(ProcPrefabsDir + "/Morph_Frog.prefab", "FrogVisual", Vector3.zero, Vector3.zero, 1.0f, parent.transform, customMats, convertedCache, phongShader, localSpace: true);
        if (frog != null)
        {
            Animator fa = frog.GetComponent<Animator>();
            if (fa != null) fa.runtimeAnimatorController = frogCtrl;
            frog.SetActive(false);
        }
        return frog;
    }

    private static void BuildSceneContents(
        Mesh terrainMesh,
        Dictionary<string, RuntimeAnimatorController> controllers,
        AlchemyDatabaseSO database,
        Dictionary<string, Material> customMats
    )
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Shader phongShader = LoadShaderOrFallback("AlchemyForest/StylizedPhong");
        Dictionary<string, Material> convertedCache = new Dictionary<string, Material>();

        RenderSettings.skybox = customMats["sunlit_sky"];
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.76f, 0.90f, 0.86f, 1.0f);
        RenderSettings.fogDensity = 0.0050f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.54f, 0.76f, 0.72f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.52f, 0.36f, 1.0f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.25f, 0.14f, 1.0f);

        GameObject lightGo = new GameObject("Sunlight_Key");
        Light dirLight = lightGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = AlchemyPalette.SunWarmKey;
        dirLight.intensity = 1.45f;
        dirLight.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(36.0f, -38.0f, 0.0f);

        GameObject gmGo = new GameObject("GameManager");
        GameStateHub hub = gmGo.AddComponent<GameStateHub>();
        hub.Database = database;
        gmGo.AddComponent<AlchemyAudioManager>();
        gmGo.AddComponent<GameFeelManager>();
        gmGo.AddComponent<AlchemyQuestController>();
        gmGo.AddComponent<DayNightCycleController>();
        gmGo.AddComponent<AlchemySaveSystem>();
        gmGo.AddComponent<GameShellUi>();
        gmGo.AddComponent<AlchemyHudPresenter>();
        gmGo.AddComponent<EnemyWorldHudController>();
        gmGo.AddComponent<InventoryUi>();
        gmGo.AddComponent<WorkstationAndCauldronUi>();
        gmGo.AddComponent<GrimoireAndMerchantUi>();
        BrewCutsceneController brewCutscene = gmGo.AddComponent<BrewCutsceneController>();

        GameObject thrownTemplate = SpawnFbx(ProcPrefabsDir + "/Prop_ThrownPotion.prefab", "ThrownPotion_Template", new Vector3(0.0f, -20.0f, 0.0f), Vector3.zero, 1.0f, gmGo.transform, customMats, convertedCache, phongShader);
        if (thrownTemplate != null)
        {
            thrownTemplate.SetActive(false);
            hub.ThrownPotionTemplate = thrownTemplate;
        }

        GameObject esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        GameObject envRoot = new GameObject("WhisperingForest");
        GameObject terrainGo = new GameObject("Forest_Ground");
        terrainGo.transform.SetParent(envRoot.transform, false);
        MeshFilter tMf = terrainGo.AddComponent<MeshFilter>();
        tMf.sharedMesh = terrainMesh;
        MeshRenderer tMr = terrainGo.AddComponent<MeshRenderer>();
        tMr.sharedMaterial = customMats["ground"];
        MeshCollider tMc = terrainGo.AddComponent<MeshCollider>();
        tMc.sharedMesh = terrainMesh;

        CreateAmbientParticleEmitter(
            "SunlitMotes",
            envRoot.transform,
            new Vector3(0.0f, 2.2f, 2.0f),
            customMats["particle_additive"],
            24,
            5.5f,
            0.25f,
            0.13f,
            new Color(1.0f, 0.96f, 0.78f, 0.56f),
            -0.02f,
            4.0f,
            ParticleSystemShapeType.Box,
            new Vector3(22.0f, 3.0f, 22.0f)
        );

        CreateAmbientParticleEmitter(
            "NightFireflies",
            envRoot.transform,
            new Vector3(1.5f, 1.8f, -1.5f),
            customMats["particle_additive"],
            48,
            4.2f,
            0.45f,
            0.18f,
            new Color(0.84f, 1.0f, 0.42f, 0.92f),
            -0.01f,
            0.0f,
            ParticleSystemShapeType.Box,
            new Vector3(26.0f, 2.8f, 26.0f)
        );

        CreateAmbientParticleEmitter(
            "Forest_FallingLeaves",
            envRoot.transform,
            new Vector3(0.0f, 8.5f, 0.0f),
            customMats["particle_alpha"],
            36,
            6.5f,
            0.30f,
            0.18f,
            new Color(0.84f, 0.72f, 0.30f, 0.78f),
            0.08f,
            5.5f,
            ParticleSystemShapeType.Box,
            new Vector3(36.0f, 1.5f, 36.0f),
            driftVelocity: new Vector3(0.22f, 0.0f, 0.14f)
        );

        GameObject hutRoot = new GameObject("AlchemistHut");
        GameObject hutModel = SpawnFbx(ProcPrefabsDir + "/Env_AlchemistHut.prefab", "Env_AlchemistHut", new Vector3(0.0f, 0.0f, 3.75f), new Vector3(0.0f, 180.0f, 0.0f), 1.0f, hutRoot.transform, customMats, convertedCache, phongShader);
        if (hutModel != null)
        {
            BuildHutCompoundColliders(hutRoot.transform);
        }
        GameObject hutDoor = SpawnFbx(ProcPrefabsDir + "/Prop_HutDoor.prefab", "Prop_HutDoor", new Vector3(-0.88f, 0.24f, -0.45f), new Vector3(0.0f, 180.0f, 0.0f), 1.0f, hutRoot.transform, customMats, convertedCache, phongShader);
        if (hutDoor != null)
        {
            BoxCollider doorCol = hutDoor.AddComponent<BoxCollider>();
            doorCol.center = new Vector3(-0.88f, 1.24f, 0.0f);
            doorCol.size = new Vector3(1.76f, 2.46f, 0.14f);
            hutDoor.AddComponent<CottageDoorInteractable>();
        }

        AddPointLight("Hut_HearthGlow", new Vector3(-2.90f, 1.05f, 6.75f), new Color(1.0f, 0.56f, 0.22f), 3.8f, 9.5f, hutRoot.transform);
        AddPointLight("Hut_WarmFill", new Vector3(0.0f, 3.45f, 3.60f), AlchemyPalette.HutWarmGlow, 3.6f, 13.5f, hutRoot.transform);
        AddPointLight("Hut_PorchGlow", new Vector3(0.0f, 2.25f, -1.35f), AlchemyPalette.HutWarmGlow, 2.2f, 7.0f, hutRoot.transform);

        CreateAmbientParticleEmitter(
            "ChimneySmoke",
            hutRoot.transform,
            new Vector3(-2.90f, 7.60f, 7.67f),
            customMats["particle_alpha"],
            32,
            3.8f,
            0.75f,
            0.58f,
            new Color(0.92f, 0.92f, 0.90f, 0.36f),
            -0.06f,
            3.5f,
            ParticleSystemShapeType.Sphere,
            Vector3.one,
            0.22f
        );

        CreateAmbientParticleEmitter(
            "Hut_HearthEmbers",
            hutRoot.transform,
            new Vector3(-2.90f, 0.62f, 7.05f),
            customMats["particle_additive"],
            28,
            1.8f,
            0.38f,
            0.08f,
            new Color(1.0f, 0.56f, 0.18f, 0.92f),
            -0.18f,
            9.0f,
            ParticleSystemShapeType.Sphere,
            Vector3.one,
            0.26f
        );

        GameObject cauldron = SpawnFbx(ProcPrefabsDir + "/Prop_Cauldron.prefab", "Prop_Cauldron", new Vector3(0.0f, 0.28f, 3.40f), Vector3.zero, 1.0f, hutRoot.transform, customMats, convertedCache, phongShader);
        if (cauldron != null)
        {
            hub.CauldronTransform = cauldron.transform;
            SphereCollider col = cauldron.AddComponent<SphereCollider>();
            col.center = new Vector3(0.0f, 0.5f, 0.0f);
            col.radius = 0.85f;
            CauldronInteractable ci = cauldron.AddComponent<CauldronInteractable>();
            ci.CameraFocusPoint = CreateWorldFocusAnchor("FocusAnchor", cauldron.transform, new Vector3(0.35f, 1.68f, 1.15f));

            GameObject circleQuad = ProceduralRuntimePrimitives.CreateMeshObject("Cauldron_BrewCircle", ProceduralPrimitiveKind.Quad, customMats["brew_circle"]);
            circleQuad.transform.SetParent(cauldron.transform, false);
            circleQuad.transform.localPosition = new Vector3(0.0f, 0.04f, 0.0f);
            circleQuad.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            circleQuad.transform.localScale = new Vector3(2.8f, 2.8f, 2.8f);
            MeshRenderer circleRen = circleQuad.GetComponent<MeshRenderer>();

            GameObject clGo = new GameObject("Cauldron_Glow");
            clGo.transform.SetParent(cauldron.transform, false);
            clGo.transform.localPosition = new Vector3(0.0f, 1.15f, 0.0f);
            Light cl = clGo.AddComponent<Light>();
            cl.type = LightType.Point;
            cl.color = new Color(0.24f, 0.96f, 0.86f);
            cl.intensity = 3.2f;
            cl.range = 6.5f;

            CauldronBrewVfxController vfx = cauldron.AddComponent<CauldronBrewVfxController>();
            Transform liqTr = cauldron.transform.Find("Cauldron_Liquid");
            vfx.LiquidRenderer = liqTr != null ? liqTr.GetComponent<Renderer>() : null;
            vfx.BrewCircleRenderer = circleRen;
            vfx.CauldronLight = cl;
            vfx.CenterPoint = CreateFocusAnchor("CenterPoint", cauldron.transform, new Vector3(0.0f, 0.82f, 0.0f));
        }

        SpawnStation(ProcPrefabsDir + "/Prop_AlchemyTable.prefab", "Station_Trituration", "Mortar & Pestle Table", ProcessStationType.Trituration, new Vector3(-3.35f, 0.25f, 1.80f), new Vector3(0.0f, 45.0f, 0.0f), new Vector3(-1.45f, 1.65f, 2.75f), hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnStation(ProcPrefabsDir + "/Prop_AblutionBasin.prefab", "Station_Ablution", "Ablution Basin", ProcessStationType.Ablution, new Vector3(3.35f, 0.25f, 1.80f), new Vector3(0.0f, -45.0f, 0.0f), new Vector3(1.45f, 1.65f, 2.75f), hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnStation(ProcPrefabsDir + "/Prop_CrucibleFurnace.prefab", "Station_Calcination", "Crucible Furnace", ProcessStationType.Calcination, new Vector3(-3.45f, 0.25f, 5.20f), new Vector3(0.0f, 135.0f, 0.0f), new Vector3(-1.55f, 1.65f, 4.30f), hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnStation(ProcPrefabsDir + "/Prop_MacerationRack.prefab", "Station_Maceration", "Maceration Rack", ProcessStationType.Maceration, new Vector3(-0.45f, 0.25f, 6.65f), new Vector3(0.0f, 180.0f, 0.0f), new Vector3(-0.45f, 1.65f, 4.45f), hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnStation(ProcPrefabsDir + "/Prop_AlembicStill.prefab", "Station_Distillation", "Alembic Still", ProcessStationType.Distillation, new Vector3(2.75f, 0.25f, 5.85f), new Vector3(0.0f, -135.0f, 0.0f), new Vector3(1.05f, 1.65f, 4.40f), hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnStation(ProcPrefabsDir + "/Prop_CrystallizerPress.prefab", "Station_Crystallization", "Crystallizer Press [FORM SHAPER]", ProcessStationType.Crystallization, new Vector3(4.20f, 0.0f, -1.85f), new Vector3(0.0f, -128.0f, 0.0f), new Vector3(2.35f, 1.62f, -3.15f), hutRoot.transform, customMats, convertedCache, phongShader);

        SpawnFbx(ProcPrefabsDir + "/Prop_ThrownPotion.prefab", "Table_Potion_Aqua", new Vector3(-3.05f, 1.08f, 1.73f), Vector3.zero, 1.0f, hutRoot.transform, customMats, convertedCache, phongShader);
        SpawnFbx(ProcPrefabsDir + "/Prop_ThrownPotion.prefab", "Table_Potion_Amber", new Vector3(-3.20f, 1.08f, 1.98f), new Vector3(0.0f, 40.0f, 0.0f), 0.92f, hutRoot.transform, customMats, convertedCache, phongShader, useAmberPotion: true);

        BuildSteppingStonePath("Path_Merchant", new Vector3(-1.4f, 0.0f, -1.8f), new Vector3(-10.0f, 0.0f, -2.0f), 8, envRoot.transform, customMats, convertedCache, phongShader);
        BuildSteppingStonePath("Path_Crystallizer", new Vector3(1.55f, 0.0f, -1.55f), new Vector3(3.35f, 0.0f, -1.78f), 3, envRoot.transform, customMats, convertedCache, phongShader);
        BuildSteppingStonePath("Path_Creek", new Vector3(1.6f, 0.0f, -1.6f), new Vector3(7.6f, 0.0f, -4.0f), 7, envRoot.transform, customMats, convertedCache, phongShader);
        BuildSteppingStonePath("Path_Quarry", new Vector3(5.2f, 0.0f, 1.0f), new Vector3(16.6f, 0.0f, 13.1f), 12, envRoot.transform, customMats, convertedCache, phongShader);
        BuildSteppingStonePath("Path_Mire", new Vector3(11.8f, 0.0f, -10.2f), new Vector3(13.6f, 0.0f, -11.4f), 3, envRoot.transform, customMats, convertedCache, phongShader);
        BuildSteppingStonePath("Path_Den", new Vector3(-5.6f, 0.0f, 4.4f), new Vector3(-13.8f, 0.0f, 11.0f), 9, envRoot.transform, customMats, convertedCache, phongShader);

        GameObject creekRoot = new GameObject("MistyCreek");
        SpawnStoneRimmedPond(
            "Pool_PureWater",
            "Clear Spring Pool",
            "PureWater",
            new Vector3(9.5f, 0.0f, -4.6f),
            2.1f,
            PurePondMeshPath,
            customMats["water_pure"],
            creekRoot.transform,
            customMats,
            convertedCache,
            phongShader,
            new[] { 20.0f, -50.0f }
        );
        SpawnStoneRimmedPond(
            "Pool_MuddyWater",
            "Muddy Groundwater Pool",
            "MuddyWater",
            new Vector3(12.2f, 0.0f, -7.8f),
            1.55f,
            MuddyPondMeshPath,
            customMats["water_muddy"],
            creekRoot.transform,
            customMats,
            convertedCache,
            phongShader,
            new[] { 130.0f }
        );
        BuildMistyCreekStream(creekRoot.transform, customMats, convertedCache, phongShader);
        SpawnCreature(ProcPrefabsDir + "/Morph_Frog.prefab", "Creek_Frog_01", CreatureSpecies.PassiveFrog, "ToadMucus", 25.0f, new Vector3(8.0f, 0.0f, -6.2f), new Vector3(0.0f, -35.0f, 0.0f), creekRoot.transform, customMats, convertedCache, phongShader, controllers["frog"], controllers["frog"]);

        GameObject quarryRoot = new GameObject("CrystalQuarry");
        GameObject caveRoot = new GameObject("CrystalMineCavern");
        caveRoot.transform.SetParent(quarryRoot.transform, false);
        caveRoot.transform.position = new Vector3(21.5f, 0.0f, 18.0f);
        caveRoot.transform.rotation = Quaternion.Euler(0.0f, -135.0f, 0.0f);

        SpawnFbx(ProcPrefabsDir + "/Env_CrystalMineCave.prefab", "Env_CrystalMineCave", Vector3.zero, Vector3.zero, 1.0f, caveRoot.transform, customMats, convertedCache, phongShader, localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_WallL", new Vector3(-3.9f, 2.0f, -0.4f), new Vector3(1.8f, 4.2f, 11.2f), localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_WallR", new Vector3(3.9f, 2.0f, -0.4f), new Vector3(1.8f, 4.2f, 11.2f), localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_BackWall", new Vector3(0.0f, 2.1f, -5.85f), new Vector3(8.6f, 4.4f, 1.8f), localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_CeilingVault", new Vector3(0.0f, 4.25f, -0.4f), new Vector3(9.2f, 1.3f, 11.6f), localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_PortalPostL", new Vector3(-2.55f, 1.75f, 4.85f), new Vector3(0.42f, 3.5f, 0.42f), localSpace: true);
        AddSolidBox(caveRoot.transform, "Cave_PortalPostR", new Vector3(2.55f, 1.75f, 4.85f), new Vector3(0.42f, 3.5f, 0.42f), localSpace: true);

        GameObject mineCart = SpawnFbx(ProcPrefabsDir + "/Prop_MineCart.prefab", "Prop_MineCart", new Vector3(1.25f, 0.0f, 1.40f), new Vector3(0.0f, 6.0f, 0.0f), 1.0f, caveRoot.transform, customMats, convertedCache, phongShader, localSpace: true);
        if (mineCart != null)
        {
            BoxCollider cartBox = mineCart.AddComponent<BoxCollider>();
            cartBox.center = new Vector3(0.0f, 0.45f, 0.0f);
            cartBox.size = new Vector3(1.05f, 0.90f, 1.45f);
        }

        AddPointLight("Cave_Lantern_Entry", caveRoot.transform.TransformPoint(new Vector3(0.0f, 2.95f, 4.85f)), new Color(1.0f, 0.68f, 0.30f), 3.2f, 9.0f, caveRoot.transform);
        AddPointLight("Cave_Lantern_Mid", caveRoot.transform.TransformPoint(new Vector3(0.0f, 2.95f, 1.55f)), new Color(1.0f, 0.68f, 0.30f), 3.0f, 9.0f, caveRoot.transform);
        AddPointLight("Cave_Crystal_Heart", caveRoot.transform.TransformPoint(new Vector3(0.0f, 1.65f, -3.60f)), new Color(0.32f, 0.90f, 1.0f), 3.6f, 11.5f, caveRoot.transform);
        CreateAmbientParticleEmitter(
            "Cave_CrystalMotes",
            caveRoot.transform,
            new Vector3(0.0f, 1.8f, -2.5f),
            customMats["particle_additive"],
            32,
            4.0f,
            0.22f,
            0.13f,
            new Color(0.42f, 0.92f, 1.0f, 0.78f),
            -0.03f,
            6.0f,
            ParticleSystemShapeType.Box,
            new Vector3(4.5f, 2.2f, 5.5f),
            localSpace: true
        );

        SpawnOreVein("Ore_Iron_01", "IronOre", "Iron Vein", 1, caveRoot.transform.TransformPoint(new Vector3(-1.70f, 0.0f, 3.80f)), customMats["ore_iron"], quarryRoot.transform, customMats, convertedCache, phongShader);
        SpawnOreVein("Ore_Sulfur_01", "Sulfur", "Brimstone Sulfur Vein", 2, caveRoot.transform.TransformPoint(new Vector3(-1.85f, 0.0f, 0.15f)), customMats["ore_sulfur"], quarryRoot.transform, customMats, convertedCache, phongShader);
        SpawnOreVein("Ore_Quartz_01", "MoonQuartz", "Moon Quartz Vein", 2, caveRoot.transform.TransformPoint(new Vector3(1.85f, 0.0f, -2.50f)), customMats["ore_quartz"], quarryRoot.transform, customMats, convertedCache, phongShader);
        SpawnOreVein("Ore_Diamond_01", "RoughDiamond", "Rough Diamond Vein", 2, caveRoot.transform.TransformPoint(new Vector3(-1.45f, 0.0f, -3.55f)), customMats["ore_diamond"], quarryRoot.transform, customMats, convertedCache, phongShader);
        SpawnCreature(ProcPrefabsDir + "/Enemy_StoneGolem.prefab", "Enemy_StoneGolem_01", CreatureSpecies.StoneGolem, "MoonQuartz", 220.0f, caveRoot.transform.TransformPoint(new Vector3(-0.20f, 0.0f, -0.80f)), new Vector3(0.0f, -135.0f, 0.0f), quarryRoot.transform, customMats, convertedCache, phongShader, controllers["golem"], controllers["frog"]);

        GameObject mireRoot = new GameObject("SlimeMire");
        mireRoot.transform.SetParent(envRoot.transform, false);
        SpawnFbx(ProcPrefabsDir + "/Env_SlimeSporePatch.prefab", "Env_SlimeSporePatch", new Vector3(15.5f, 0.0f, -13.5f), new Vector3(0.0f, 25.0f, 0.0f), 1.15f, mireRoot.transform, customMats, convertedCache, phongShader);
        AddPointLight("Mire_SporeGlow", new Vector3(15.5f, 2.2f, -13.5f), new Color(0.68f, 0.36f, 0.98f), 3.0f, 11.0f, mireRoot.transform);
        CreateAmbientParticleEmitter(
            "Mire_SporeWisps",
            mireRoot.transform,
            new Vector3(15.5f, 0.9f, -13.5f),
            customMats["particle_additive"],
            36,
            3.8f,
            0.28f,
            0.16f,
            new Color(0.72f, 0.44f, 1.0f, 0.76f),
            -0.04f,
            7.0f,
            ParticleSystemShapeType.Box,
            new Vector3(6.8f, 1.8f, 6.8f)
        );

        GameObject denRoot = new GameObject("ShadowPineDen");
        denRoot.transform.SetParent(envRoot.transform, false);
        GameObject denRocks = SpawnFbx(ProcPrefabsDir + "/Env_WolfDenRocks.prefab", "Env_WolfDenRocks", new Vector3(-16.5f, 0.0f, 14.0f), new Vector3(0.0f, 145.0f, 0.0f), 1.15f, denRoot.transform, customMats, convertedCache, phongShader);
        if (denRocks != null)
        {
            BoxCollider dw1 = denRocks.AddComponent<BoxCollider>();
            dw1.center = new Vector3(0.0f, 1.35f, -2.15f);
            dw1.size = new Vector3(3.6f, 2.7f, 1.6f);
            BoxCollider dw2 = denRocks.AddComponent<BoxCollider>();
            dw2.center = new Vector3(-2.05f, 1.05f, -0.45f);
            dw2.size = new Vector3(1.4f, 2.1f, 2.4f);
            BoxCollider dw3 = denRocks.AddComponent<BoxCollider>();
            dw3.center = new Vector3(2.05f, 1.05f, -0.45f);
            dw3.size = new Vector3(1.4f, 2.1f, 2.4f);
        }
        AddPointLight("Den_TwilightGlow", new Vector3(-16.5f, 1.9f, 13.5f), new Color(0.46f, 0.56f, 0.98f), 2.8f, 10.5f, denRoot.transform);
        CreateAmbientParticleEmitter(
            "Den_ShadowMist",
            denRoot.transform,
            new Vector3(-16.5f, 0.95f, 14.0f),
            customMats["particle_alpha"],
            28,
            5.2f,
            0.18f,
            1.65f,
            new Color(0.36f, 0.44f, 0.68f, 0.22f),
            0.0f,
            4.5f,
            ParticleSystemShapeType.Box,
            new Vector3(7.5f, 1.2f, 7.5f)
        );
        Vector3[] denTrees =
        {
            new Vector3(-21.2f, 0.0f, 16.5f),
            new Vector3(-19.0f, 0.0f, 19.6f),
            new Vector3(-13.4f, 0.0f, 19.2f),
            new Vector3(-22.0f, 0.0f, 11.2f),
            new Vector3(-11.8f, 0.0f, 17.5f)
        };
        for (int dtIdx = 0; dtIdx < denTrees.Length; dtIdx++)
        {
            Vector3 tp = denTrees[dtIdx];
            tp.y = SampleTerrainHeight(tp.x, tp.z);
            GameObject dTree = SpawnFbx(ProcPrefabsDir + "/Env_AlchemyTree_B.prefab", "Den_Pine_" + (dtIdx + 1), tp, new Vector3(0.0f, dtIdx * 72.0f, 0.0f), 1.25f, denRoot.transform, customMats, convertedCache, phongShader);
            if (dTree != null)
            {
                CapsuleCollider dpc = dTree.AddComponent<CapsuleCollider>();
                dpc.center = new Vector3(0.0f, 1.4f, 0.0f);
                dpc.radius = 0.42f;
                dpc.height = 3.0f;
            }
        }

        Vector3[] signSpawns =
        {
            new Vector3(7.2f, 0.0f, 1.4f),
            new Vector3(9.45f, 0.0f, -8.35f),
            new Vector3(-9.2f, 0.0f, 5.8f)
        };
        float[] signYaws = { 45.0f, -40.0f, 135.0f };
        for (int sIdx = 0; sIdx < signSpawns.Length; sIdx++)
        {
            GameObject signGo = SpawnFbx(ProcPrefabsDir + "/Prop_BiomeSignpost.prefab", "Prop_BiomeSignpost_" + (sIdx + 1), signSpawns[sIdx], new Vector3(0.0f, signYaws[sIdx], 0.0f), 1.0f, envRoot.transform, customMats, convertedCache, phongShader);
            if (signGo != null)
            {
                CapsuleCollider sc = signGo.AddComponent<CapsuleCollider>();
                sc.center = new Vector3(0.0f, 1.0f, 0.0f);
                sc.radius = 0.25f;
                sc.height = 2.0f;
            }
        }

        GameObject merchantRoot = new GameObject("MerchantStall");
        GameObject cart = SpawnFbx(ProcPrefabsDir + "/Prop_MerchantCart.prefab", "Prop_MerchantCart", new Vector3(-12.2f, 0.0f, -2.4f), new Vector3(0.0f, 65.0f, 0.0f), 1.0f, merchantRoot.transform, customMats, convertedCache, phongShader);
        if (cart != null)
        {
            BoxCollider cartCol = cart.AddComponent<BoxCollider>();
            cartCol.center = new Vector3(0.0f, 1.1f, 0.0f);
            cartCol.size = new Vector3(2.6f, 2.2f, 1.7f);
        }
        GameObject merchantNpc = SpawnFbx(ProcPrefabsDir + "/NPC_Merchant.prefab", "NPC_Merchant", new Vector3(-11.0f, 0.0f, -2.0f), new Vector3(0.0f, 75.0f, 0.0f), 1.0f, merchantRoot.transform, customMats, convertedCache, phongShader);
        if (merchantNpc != null)
        {
            Animator mAnim = merchantNpc.GetComponent<Animator>();
            if (mAnim != null) mAnim.runtimeAnimatorController = controllers["merchant"];
            CapsuleCollider mc = merchantNpc.AddComponent<CapsuleCollider>();
            mc.center = new Vector3(0.0f, 0.6f, 0.0f);
            mc.radius = 0.7f;
            mc.height = 1.4f;
            MerchantInteractable mi = merchantNpc.AddComponent<MerchantInteractable>();
            mi.CameraFocusPoint = CreateFocusAnchor("FocusAnchor", merchantNpc.transform, new Vector3(0.0f, 1.55f, 3.0f));
        }

        for (int i = 0; i < 34; i++)
        {
            float ang = i * (360.0f / 34.0f) * Mathf.Deg2Rad;
            if (Mathf.Sin(ang) < -0.55f && Mathf.Abs(Mathf.Cos(ang)) < 0.45f)
            {
                continue;
            }
            float rad = 24.5f + (i % 3) * 4.5f;
            float tx = Mathf.Cos(ang) * rad;
            float tz = Mathf.Sin(ang) * rad;
            Vector2 p2 = new Vector2(tx, tz);
            if (Vector2.Distance(p2, new Vector2(21.5f, 18.0f)) < 8.5f ||
                Vector2.Distance(p2, new Vector2(15.5f, -13.5f)) < 7.2f ||
                Vector2.Distance(p2, new Vector2(-16.5f, 14.0f)) < 7.2f)
            {
                continue;
            }
            float ty = SampleTerrainHeight(tx, tz);
            string treeAsset = (i % 2 == 0) ? ProcPrefabsDir + "/Env_AlchemyTree_A.prefab" : ProcPrefabsDir + "/Env_AlchemyTree_B.prefab";
            GameObject pineGo = SpawnFbx(treeAsset, $"Env_Pine_{i + 1:00}", new Vector3(tx, ty, tz), new Vector3(0.0f, i * 47.0f, 0.0f), 0.95f + (i % 4) * 0.14f, envRoot.transform, customMats, convertedCache, phongShader);
            if (pineGo != null)
            {
                CapsuleCollider pc = pineGo.AddComponent<CapsuleCollider>();
                pc.center = new Vector3(0.0f, 1.4f, 0.0f);
                pc.radius = 0.42f;
                pc.height = 3.0f;
            }
        }

        for (int g = 0; g < 92; g++)
        {
            float ang = g * 2.39996f;
            float rad = 6.5f + Mathf.Sqrt(g / 92.0f) * 20.5f;
            float gx = Mathf.Cos(ang) * rad;
            float gz = Mathf.Sin(ang) * rad;
            if (gx > -6.2f && gx < 6.2f && gz > -2.4f && gz < 9.2f)
            {
                continue;
            }
            float gy = SampleTerrainHeight(gx, gz);
            if (gy < -0.01f)
            {
                Vector2 dirFromPure = new Vector2(gx - 9.5f, gz + 4.6f);
                if (dirFromPure.sqrMagnitude > 1e-4f)
                {
                    Vector2 bankPt = new Vector2(9.5f, -4.6f) + dirFromPure.normalized * 2.55f;
                    gx = bankPt.x;
                    gz = bankPt.y;
                    gy = SampleTerrainHeight(gx, gz);
                }
            }
            string grassAsset = (g % 5 == 0) ? ProcPrefabsDir + "/Env_FernCluster.prefab" : ProcPrefabsDir + "/Env_GrassClump.prefab";
            float gScale = 0.88f + (g % 4) * 0.18f;
            SpawnFbx(grassAsset, $"Env_Foliage_{g + 1:00}", new Vector3(gx, gy, gz), new Vector3(0.0f, (g * 53.0f) % 360.0f, 0.0f), gScale, envRoot.transform, customMats, convertedCache, phongShader);
        }

        Vector3[] rockPositions =
        {
            new Vector3(-7.4f, 0.0f, 7.6f),
            new Vector3(6.8f, 0.0f, 7.2f),
            new Vector3(7.4f, 0.0f, -2.6f),
            new Vector3(-7.2f, 0.0f, -4.4f),
            new Vector3(2.2f, 0.0f, 10.6f),
            new Vector3(-16.0f, 0.0f, 5.2f)
        };
        for (int i = 0; i < rockPositions.Length; i++)
        {
            Vector3 rp = rockPositions[i];
            rp.y = SampleTerrainHeight(rp.x, rp.z);
            GameObject rockGo = SpawnFbx(ProcPrefabsDir + "/Env_MossRock.prefab", $"Env_MossRock_{i + 1:00}", rp, new Vector3(0.0f, i * 63.0f, 0.0f), 0.95f + (i % 3) * 0.22f, envRoot.transform, customMats, convertedCache, phongShader);
            if (rockGo != null)
            {
                SphereCollider rc = rockGo.AddComponent<SphereCollider>();
                rc.center = new Vector3(0.0f, 0.4f, 0.0f);
                rc.radius = 0.82f;
            }
        }

        Vector3[] logPositions =
        {
            new Vector3(-5.2f, 0.0f, 8.8f),
            new Vector3(7.2f, 0.0f, 3.8f),
            new Vector3(-8.4f, 0.0f, 1.4f)
        };
        for (int i = 0; i < logPositions.Length; i++)
        {
            Vector3 lp = logPositions[i];
            lp.y = SampleTerrainHeight(lp.x, lp.z);
            GameObject logGo = SpawnFbx(ProcPrefabsDir + "/Env_MushroomLog.prefab", $"Env_MushroomLog_{i + 1:00}", lp, new Vector3(0.0f, 25.0f + i * 75.0f, 0.0f), 1.0f, envRoot.transform, customMats, convertedCache, phongShader);
            if (logGo != null)
            {
                BoxCollider lc = logGo.AddComponent<BoxCollider>();
                lc.center = new Vector3(0.0f, 0.35f, 0.0f);
                lc.size = new Vector3(1.65f, 0.7f, 0.78f);
            }
        }

        GameObject lanternHut = SpawnFbx(ProcPrefabsDir + "/Prop_LanternPost.prefab", "Prop_LanternPost_Hut", new Vector3(-6.10f, 0.0f, -1.20f), new Vector3(0.0f, -25.0f, 0.0f), 1.0f, hutRoot.transform, customMats, convertedCache, phongShader);
        if (lanternHut != null)
        {
            CapsuleCollider lc1 = lanternHut.AddComponent<CapsuleCollider>();
            lc1.center = new Vector3(0.0f, 1.2f, 0.0f);
            lc1.radius = 0.22f;
            lc1.height = 2.5f;
            AddPointLight("LanternPost_Hut_Light", new Vector3(0.0f, 2.08f, 0.30f), new Color(1.0f, 0.72f, 0.34f), 2.8f, 9.0f, lanternHut.transform, localSpace: true);
        }
        GameObject lanternMerch = SpawnFbx(ProcPrefabsDir + "/Prop_LanternPost.prefab", "Prop_LanternPost_Merchant", new Vector3(-9.4f, 0.0f, -1.6f), new Vector3(0.0f, 160.0f, 0.0f), 1.0f, merchantRoot.transform, customMats, convertedCache, phongShader);
        if (lanternMerch != null)
        {
            CapsuleCollider lc2 = lanternMerch.AddComponent<CapsuleCollider>();
            lc2.center = new Vector3(0.0f, 1.2f, 0.0f);
            lc2.radius = 0.22f;
            lc2.height = 2.5f;
            AddPointLight("LanternPost_Merchant_Light", new Vector3(0.0f, 2.08f, 0.30f), new Color(1.0f, 0.72f, 0.34f), 2.8f, 9.0f, lanternMerch.transform, localSpace: true);
        }

        BuildWorldBoundary(envRoot.transform);

        GameObject herbsRoot = new GameObject("Herbs");
        SpawnHerb(ProcPrefabsDir + "/Herb_Emberleaf.prefab", "Herb_Emberleaf_01", "Emberleaf", "Emberleaf", new Vector3(6.35f, 0.0f, -1.55f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Emberleaf.prefab", "Herb_Emberleaf_02", "Emberleaf", "Emberleaf", new Vector3(-6.2f, 0.0f, 3.4f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Sunbloom.prefab", "Herb_Sunbloom_01", "Sunbloom", "Sunbloom Blossom", new Vector3(4.4f, 0.0f, -5.0f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Sunbloom.prefab", "Herb_Sunbloom_02", "Sunbloom", "Sunbloom Blossom", new Vector3(-7.2f, 0.0f, -0.6f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Dewberry.prefab", "Herb_Dewberry_01", "Dewberry", "Dewberry", new Vector3(6.8f, 0.0f, -4.4f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Dewberry.prefab", "Herb_Dewberry_02", "Dewberry", "Dewberry", new Vector3(13.4f, 0.0f, -5.5f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Frostmint.prefab", "Herb_Frostmint_01", "Frostmint", "Creek Frostmint", new Vector3(11.8f, 0.0f, -3.5f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Frostmint.prefab", "Herb_Frostmint_02", "Frostmint", "Creek Frostmint", new Vector3(7.6f, 0.0f, -6.5f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Frostmint.prefab", "Herb_Moondew_01", "Moondew", "Crystal Moondew", new Vector3(9.2f, 0.0f, -2.1f), true, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Venommoss.prefab", "Herb_Venommoss_01", "Venommoss", "Mire Venommoss", new Vector3(13.8f, 0.0f, -12.6f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Venommoss.prefab", "Herb_Venommoss_02", "Venommoss", "Mire Venommoss", new Vector3(17.2f, 0.0f, -15.0f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Mooncap.prefab", "Herb_Mooncap_01", "Mooncap", "Mooncap", new Vector3(-14.6f, 0.0f, 12.2f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Mooncap.prefab", "Herb_Mooncap_Mutated", "Mooncap", "Mooncap", new Vector3(-17.8f, 0.0f, 11.4f), true, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Nightshade.prefab", "Herb_Nightshade_01", "Nightshade", "Den Nightshade", new Vector3(-14.2f, 0.0f, 15.2f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Nightshade.prefab", "Herb_Nightshade_02", "Nightshade", "Den Nightshade", new Vector3(-18.6f, 0.0f, 14.6f), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Cinderroot.prefab", "Herb_Cinderroot_01", "Cinderroot", "Mine Cinderroot", caveRoot.transform.TransformPoint(new Vector3(1.80f, 0.0f, 3.10f)), false, herbsRoot.transform, customMats, convertedCache, phongShader);
        SpawnHerb(ProcPrefabsDir + "/Herb_Cinderroot.prefab", "Herb_Cinderroot_02", "Cinderroot", "Mine Cinderroot", caveRoot.transform.TransformPoint(new Vector3(-1.60f, 0.0f, -1.60f)), false, herbsRoot.transform, customMats, convertedCache, phongShader);

        GameObject charRoot = new GameObject("Characters");
        SpawnCreature(ProcPrefabsDir + "/Enemy_SporeSlime.prefab", "Enemy_SporeSlime_01", CreatureSpecies.SporeSlime, "SporeGel", 95.0f, new Vector3(14.2f, 0.0f, -11.4f), new Vector3(0.0f, -120.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["slime"], controllers["frog"]);
        SpawnCreature(ProcPrefabsDir + "/Enemy_SporeSlime.prefab", "Enemy_SporeSlime_02", CreatureSpecies.SporeSlime, "SporeGel", 95.0f, new Vector3(17.0f, 0.0f, -13.2f), new Vector3(0.0f, 130.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["slime"], controllers["frog"]);
        SpawnCreature(ProcPrefabsDir + "/Enemy_MireBeetle.prefab", "Enemy_MireBeetle_01", CreatureSpecies.MireBeetle, "VenomGland", 125.0f, new Vector3(15.6f, 0.0f, -15.8f), new Vector3(0.0f, -45.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["beetle"], controllers["frog"]);
        SpawnCreature(ProcPrefabsDir + "/Enemy_MireBeetle.prefab", "Enemy_MireBeetle_02", CreatureSpecies.MireBeetle, "VenomGland", 125.0f, new Vector3(12.8f, 0.0f, -14.8f), new Vector3(0.0f, 25.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["beetle"], controllers["frog"]);
        SpawnCreature(ProcPrefabsDir + "/Enemy_ShadowWolf.prefab", "Enemy_ShadowWolf_01", CreatureSpecies.ShadowWolf, "WolfBlood", 145.0f, new Vector3(-15.5f, 0.0f, 13.0f), new Vector3(0.0f, 145.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["wolf"], controllers["frog"]);
        SpawnCreature(ProcPrefabsDir + "/Enemy_ShadowWolf.prefab", "Enemy_ShadowWolf_02", CreatureSpecies.ShadowWolf, "WolfBlood", 145.0f, new Vector3(-18.2f, 0.0f, 11.8f), new Vector3(0.0f, 130.0f, 0.0f), charRoot.transform, customMats, convertedCache, phongShader, controllers["wolf"], controllers["frog"]);

        GameObject playerRoot = new GameObject("Player_Alchemist");
        playerRoot.transform.SetParent(charRoot.transform, false);
        playerRoot.transform.position = new Vector3(0.0f, 0.0f, -3.5f);

        CharacterController cc = playerRoot.AddComponent<CharacterController>();
        cc.center = new Vector3(0.0f, 0.65f, 0.0f);
        cc.radius = 0.35f;
        cc.height = 1.30f;
        cc.stepOffset = 0.35f;
        cc.skinWidth = 0.015f;

        GameObject playerVisual = SpawnFbx(ProcPrefabsDir + "/Alchemist.prefab", "AlchemistVisual", Vector3.zero, Vector3.zero, 1.0f, playerRoot.transform, customMats, convertedCache, phongShader, isAlchemist: true, localSpace: true);
        Animator pAnim = playerVisual != null ? playerVisual.GetComponent<Animator>() : null;
        if (pAnim != null) pAnim.runtimeAnimatorController = controllers["alchemist"];

        CharacterMotionJuice motionJuice = playerRoot.AddComponent<CharacterMotionJuice>();
        motionJuice.VisualRoot = playerVisual != null ? playerVisual.transform : null;

        GameObject playerShadow = ProceduralRuntimePrimitives.CreateMeshObject("AlchemistContactShadow", ProceduralPrimitiveKind.Quad, customMats["contact_shadow"], false, false);
        playerShadow.transform.SetParent(playerRoot.transform, false);
        playerShadow.transform.localPosition = new Vector3(0.0f, 0.018f, 0.0f);
        playerShadow.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
        playerShadow.transform.localScale = new Vector3(0.92f, 0.92f, 1.0f);

        Transform rightSideHandBone = FindDescendantByName(playerVisual != null ? playerVisual.transform : null, "Hand.L");
        GameObject weaponSocketGo = new GameObject("WeaponSocket");
        Transform socketParent = rightSideHandBone != null ? rightSideHandBone : playerRoot.transform;
        weaponSocketGo.transform.SetParent(socketParent, false);
        if (rightSideHandBone != null)
        {
            weaponSocketGo.transform.position = rightSideHandBone.position + new Vector3(0.02f, 0.04f, 0.06f);
            weaponSocketGo.transform.rotation = Quaternion.Euler(28.0f, 15.0f, -14.0f);
        }
        else
        {
            weaponSocketGo.transform.localPosition = new Vector3(0.28f, 0.45f, 0.12f);
            weaponSocketGo.transform.localRotation = Quaternion.Euler(28.0f, 15.0f, -14.0f);
        }
        SpawnFbx(ProcPrefabsDir + "/Prop_AlchemistStaffBlade.prefab", "StarterPedangTongkat", Vector3.zero, Vector3.zero, 1.05f, weaponSocketGo.transform, customMats, convertedCache, phongShader, localSpace: true);

        GameObject bladeTipGo = new GameObject("BladeTip");
        bladeTipGo.transform.SetParent(weaponSocketGo.transform, false);
        bladeTipGo.transform.localPosition = new Vector3(0.0f, 0.84f, 0.0f);

        AlchemistWeaponController weaponCtrl = playerRoot.AddComponent<AlchemistWeaponController>();
        weaponCtrl.WeaponSocket = weaponSocketGo.transform;
        weaponCtrl.BladeTipPoint = bladeTipGo.transform;
        weaponCtrl.MotionJuice = motionJuice;
        weaponCtrl.CharacterController = cc;

        GameObject playerFrog = AttachMorphFrogChild(playerRoot, customMats, convertedCache, phongShader, controllers["frog"]);
        PlayerStatusController statusCtrl = playerRoot.AddComponent<PlayerStatusController>();
        statusCtrl.NormalVisualRoot = playerVisual != null ? playerVisual.transform : null;
        statusCtrl.FrogVisualChild = playerFrog;

        LineRenderer aimLine = playerRoot.AddComponent<LineRenderer>();
        aimLine.startWidth = 0.06f;
        aimLine.endWidth = 0.03f;
        aimLine.useWorldSpace = true;
        aimLine.sharedMaterial = customMats["alch_emissive"];
        aimLine.enabled = false;

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 52.0f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 180.0f;
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;

        ThirdPersonOrbitCamera orbitCam = camGo.AddComponent<ThirdPersonOrbitCamera>();
        orbitCam.Target = playerRoot.transform;
        orbitCam.Hub = hub;
        camGo.transform.position = new Vector3(0.24f, 2.00f, -7.25f);
        camGo.transform.LookAt(new Vector3(0.24f, 1.00f, -3.50f));

        PlayerAlchemistController playerCtrl = playerRoot.AddComponent<PlayerAlchemistController>();
        playerCtrl.Hub = hub;
        playerCtrl.OrbitCamera = orbitCam;
        playerCtrl.Status = statusCtrl;
        playerCtrl.CharacterAnimator = pAnim;
        playerCtrl.MotionJuice = motionJuice;
        playerCtrl.AimArcRenderer = aimLine;
        playerCtrl.Weapon = weaponCtrl;

        weaponCtrl.OrbitCamera = orbitCam;
        weaponCtrl.Status = statusCtrl;

        brewCutscene.Hub = hub;
        brewCutscene.OrbitCamera = orbitCam;
        brewCutscene.Player = playerCtrl;
        brewCutscene.Weapon = weaponCtrl;
        brewCutscene.MotionJuice = motionJuice;

        GameObject volGo = new GameObject("Global Volume");
        Volume vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = CreateVolumeProfile();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    private static Mesh SaveOrUpdateMeshAsset(
        string assetPath,
        Vector3[] verts,
        Vector3[] normals,
        Vector2[] uvs,
        int[] tris,
        Color32[] colors = null
    )
    {
        Vector3[] finalNormals = normals;
        Vector4[] finalTangents;
        if (finalNormals == null)
        {
            ProceduralMeshBuilder.ApplyManualNormalsAndTangents(verts, uvs, tris, out finalNormals, out finalTangents, true);
        }
        else
        {
            List<List<int>> submeshes = new List<List<int>>(1) { new List<int>(tris) };
            finalTangents = ProceduralMeshBuilder.ComputeManualTangents(verts, finalNormals, uvs, submeshes);
        }
        Bounds manualBounds = ProceduralMeshBuilder.ComputeManualBounds(verts);

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = finalNormals;
            mesh.uv = uvs;
            mesh.tangents = finalTangents;
            if (colors != null) mesh.colors32 = colors;
            mesh.triangles = tris;
            mesh.bounds = manualBounds;
            AssetDatabase.CreateAsset(mesh, assetPath);
        }
        else
        {
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = finalNormals;
            mesh.uv = uvs;
            mesh.tangents = finalTangents;
            if (colors != null) mesh.colors32 = colors;
            mesh.triangles = tris;
            mesh.bounds = manualBounds;
            EditorUtility.SetDirty(mesh);
        }
        return mesh;
    }

    private static Mesh BuildAndSaveDiscMeshAsset(string assetPath, float radius, int radialSegs, int ringSegs)
    {
        int vertCount = 1 + radialSegs * ringSegs;
        Vector3[] verts = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        verts[0] = Vector3.zero;
        normals[0] = Vector3.up;
        uvs[0] = new Vector2(0.5f, 0.5f);

        int vIdx = 1;
        for (int r = 1; r <= ringSegs; r++)
        {
            float frac = r / (float)ringSegs;
            float dist = radius * frac;
            for (int s = 0; s < radialSegs; s++)
            {
                float ang = s * (2.0f * Mathf.PI / radialSegs);
                float ca = Mathf.Cos(ang);
                float sa = Mathf.Sin(ang);
                verts[vIdx] = new Vector3(ca * dist, 0.0f, sa * dist);
                normals[vIdx] = Vector3.up;
                uvs[vIdx] = new Vector2(0.5f + ca * 0.5f * frac, 0.5f + sa * 0.5f * frac);
                vIdx++;
            }
        }

        List<int> tris = new List<int>(radialSegs * 3 + radialSegs * (ringSegs - 1) * 6);
        for (int s = 0; s < radialSegs; s++)
        {
            int ns = (s + 1) % radialSegs;
            tris.Add(0);
            tris.Add(1 + ns);
            tris.Add(1 + s);
        }
        for (int r = 1; r < ringSegs; r++)
        {
            int ringA = 1 + (r - 1) * radialSegs;
            int ringB = 1 + r * radialSegs;
            for (int s = 0; s < radialSegs; s++)
            {
                int ns = (s + 1) % radialSegs;
                int a0 = ringA + s;
                int a1 = ringA + ns;
                int b0 = ringB + s;
                int b1 = ringB + ns;
                tris.Add(a0);
                tris.Add(a1);
                tris.Add(b1);
                tris.Add(a0);
                tris.Add(b1);
                tris.Add(b0);
            }
        }

        return SaveOrUpdateMeshAsset(assetPath, verts, normals, uvs, tris.ToArray());
    }

    private static void AppendCreekRibbon(
        List<Vector3> verts,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> tris,
        Vector2[] controlPts,
        float startHalfWidth,
        float endHalfWidth,
        int lengthSteps,
        int widthCols,
        float surfaceOffset
    )
    {
        int baseVert = verts.Count;
        float accumLen = 0.0f;
        Vector2 prevCenter = controlPts[0];

        for (int i = 0; i <= lengthSteps; i++)
        {
            float t = i / (float)lengthSteps;
            float u = t * (controlPts.Length - 1);
            int idx0 = Mathf.Min(controlPts.Length - 2, Mathf.FloorToInt(u));
            float frac = u - idx0;
            Vector2 p0 = controlPts[Mathf.Max(0, idx0 - 1)];
            Vector2 p1 = controlPts[idx0];
            Vector2 p2 = controlPts[idx0 + 1];
            Vector2 p3 = controlPts[Mathf.Min(controlPts.Length - 1, idx0 + 2)];
            float f2 = frac * frac;
            float f3 = f2 * frac;
            Vector2 center = 0.5f * (
                (2.0f * p1)
                + (-p0 + p2) * frac
                + (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * f2
                + (-p0 + 3.0f * p1 - 3.0f * p2 + p3) * f3
            );

            Vector2 tan = 0.5f * (
                (-p0 + p2)
                + 2.0f * (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * frac
                + 3.0f * (-p0 + 3.0f * p1 - 3.0f * p2 + p3) * f2
            );
            if (tan.sqrMagnitude < 1e-5f)
            {
                tan = (p2 - p1);
            }
            tan.Normalize();
            Vector2 side = new Vector2(-tan.y, tan.x);

            if (i > 0)
            {
                accumLen += Vector2.Distance(prevCenter, center);
            }
            prevCenter = center;

            float hw = Mathf.Lerp(startHalfWidth, endHalfWidth, t);
            for (int c = 0; c < widthCols; c++)
            {
                float cFrac = c / (float)(widthCols - 1);
                float lat = (cFrac * 2.0f - 1.0f) * hw;
                Vector2 wp = center + side * lat;
                float edgeY = (c == 0 || c == widthCols - 1) ? 0.004f : surfaceOffset;
                float wy = Mathf.Max(0.0f, SampleTerrainHeight(wp.x, wp.y)) + edgeY;
                verts.Add(new Vector3(wp.x, wy, wp.y));
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(cFrac, accumLen * 0.45f));
            }
        }

        for (int i = 0; i < lengthSteps; i++)
        {
            int rowA = baseVert + i * widthCols;
            int rowB = baseVert + (i + 1) * widthCols;
            for (int c = 0; c < widthCols - 1; c++)
            {
                int a0 = rowA + c;
                int a1 = rowA + c + 1;
                int b0 = rowB + c;
                int b1 = rowB + c + 1;
                tris.Add(a0);
                tris.Add(a1);
                tris.Add(b1);
                tris.Add(a0);
                tris.Add(b1);
                tris.Add(b0);
            }
        }
    }

    private static Mesh BuildAndSaveCreekStreamMeshAsset()
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        AppendCreekRibbon(
            verts,
            normals,
            uvs,
            tris,
            new[]
            {
                new Vector2(13.05f, -3.35f),
                new Vector2(12.25f, -3.82f),
                new Vector2(11.50f, -4.12f)
            },
            0.34f,
            0.56f,
            12,
            5,
            0.025f
        );

        AppendCreekRibbon(
            verts,
            normals,
            uvs,
            tris,
            new[]
            {
                new Vector2(10.78f, -6.18f),
                new Vector2(11.02f, -6.45f),
                new Vector2(11.24f, -6.70f)
            },
            0.85f,
            0.80f,
            12,
            5,
            0.025f
        );

        return SaveOrUpdateMeshAsset(CreekStreamMeshPath, verts.ToArray(), normals.ToArray(), uvs.ToArray(), tris.ToArray());
    }

    private static void BuildMistyCreekStream(
        Transform creekRoot,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader
    )
    {
        Mesh streamMesh = BuildAndSaveCreekStreamMeshAsset();
        GameObject streamGo = new GameObject("MistyCreek_Stream");
        streamGo.transform.SetParent(creekRoot, false);
        MeshFilter mf = streamGo.AddComponent<MeshFilter>();
        mf.sharedMesh = streamMesh;
        MeshRenderer mr = streamGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = customMats["water_pure"];

        Vector2[] pebbleSpots =
        {
            new Vector2(12.65f, -3.00f),
            new Vector2(12.40f, -4.32f),
            new Vector2(11.55f, -4.65f),
            new Vector2(13.25f, -3.72f),
            new Vector2(10.12f, -6.32f),
            new Vector2(11.52f, -5.88f),
            new Vector2(11.88f, -6.45f)
        };
        for (int i = 0; i < pebbleSpots.Length; i++)
        {
            Vector2 p2 = pebbleSpots[i];
            float py = SampleTerrainHeight(p2.x, p2.y) - 0.04f;
            float sc = 0.24f + (i % 3) * 0.045f;
            SpawnFbx(
                ProcPrefabsDir + "/Env_MossRock.prefab",
                "CreekPebble_" + i,
                new Vector3(p2.x, py, p2.y),
                new Vector3(0.0f, i * 67.0f, 0.0f),
                sc,
                streamGo.transform,
                customMats,
                convertedCache,
                phongShader
            );
        }
    }

    private static void BuildSteppingStonePath(
        string name,
        Vector3 start,
        Vector3 end,
        int count,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader
    )
    {
        GameObject pathRoot = new GameObject(name);
        pathRoot.transform.SetParent(parent, false);
        for (int i = 0; i < count; i++)
        {
            float t = (i + 0.5f) / count;
            Vector3 pt = Vector3.Lerp(start, end, t);
            float wobble = Mathf.Sin(t * Mathf.PI * 2.0f) * 0.45f;
            Vector3 perp = Vector3.Cross((end - start).normalized, Vector3.up);
            pt += perp * wobble;
            pt.y = SampleTerrainHeight(pt.x, pt.z);
            float stoneScale = 0.88f + (i % 3) * 0.10f;
            float stoneYaw = i * 42.0f + (i % 2) * 18.0f;
            GameObject stone = SpawnFbx(
                ProcPrefabsDir + "/Prop_SteppingStone.prefab",
                "Step_" + i,
                pt,
                new Vector3(0.0f, stoneYaw, 0.0f),
                stoneScale,
                pathRoot.transform,
                customMats,
                convertedCache,
                phongShader
            );
            if (stone == null)
            {
                stone = ProceduralRuntimePrimitives.CreateMeshObject("Step_" + i, ProceduralPrimitiveKind.Cylinder, customMats["stepping_stone"], true, true);
                stone.transform.SetParent(pathRoot.transform, false);
                stone.transform.position = new Vector3(pt.x, pt.y - 0.02f, pt.z);
                stone.transform.rotation = Quaternion.Euler(0.0f, stoneYaw, 0.0f);
                stone.transform.localScale = new Vector3(0.65f + (i % 3) * 0.14f, 0.04f, 0.52f + ((i + 1) % 2) * 0.16f);
            }
        }
    }

    private static void SpawnStoneRimmedPond(
        string name,
        string label,
        string resourceId,
        Vector3 pos,
        float radius,
        string meshAssetPath,
        Material waterMat,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader,
        float[] skipAnglesDeg = null
    )
    {
        GameObject pondRoot = new GameObject(name);
        pondRoot.transform.SetParent(parent, false);
        pondRoot.transform.position = pos;

        GameObject water = new GameObject("WaterSurface");
        water.transform.SetParent(pondRoot.transform, false);
        water.transform.localPosition = new Vector3(0.0f, 0.035f, 0.0f);
        MeshFilter waterMf = water.AddComponent<MeshFilter>();
        waterMf.sharedMesh = BuildAndSaveDiscMeshAsset(meshAssetPath, radius, 28, 6);
        MeshRenderer waterMr = water.AddComponent<MeshRenderer>();
        waterMr.sharedMaterial = waterMat;

        SphereCollider waterCol = water.AddComponent<SphereCollider>();
        waterCol.isTrigger = true;
        waterCol.center = Vector3.zero;
        waterCol.radius = radius;

        GatherableResourceNode node = water.AddComponent<GatherableResourceNode>();
        node.ResourceId = resourceId;
        node.DisplayLabel = label;
        node.IsLiquidSource = true;

        int ringCount = 9;
        for (int i = 0; i < ringCount; i++)
        {
            float ang = i * (2.0f * Mathf.PI / ringCount);
            float angDeg = ang * Mathf.Rad2Deg;
            bool skipRock = false;
            if (skipAnglesDeg != null)
            {
                for (int sIdx = 0; sIdx < skipAnglesDeg.Length; sIdx++)
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(angDeg, skipAnglesDeg[sIdx])) < 24.0f)
                    {
                        skipRock = true;
                        break;
                    }
                }
            }
            if (skipRock)
            {
                continue;
            }
            float rOff = radius + 0.16f;
            float rx = pos.x + Mathf.Cos(ang) * rOff;
            float rz = pos.z + Mathf.Sin(ang) * rOff;
            Vector3 rp = new Vector3(rx, Mathf.Max(-0.02f, SampleTerrainHeight(rx, rz) - 0.015f), rz);
            GameObject bankRock = SpawnFbx(ProcPrefabsDir + "/Env_MossRock.prefab", "BankRock_" + i, rp, new Vector3(0.0f, i * 51.0f, 0.0f), 0.42f + (i % 3) * 0.10f, pondRoot.transform, customMats, convertedCache, phongShader);
            if (bankRock != null)
            {
                SphereCollider brc = bankRock.AddComponent<SphereCollider>();
                brc.center = new Vector3(0.0f, 0.35f, 0.0f);
                brc.radius = 0.52f;
            }
            if (i % 3 == 0)
            {
                float fx = pos.x + Mathf.Cos(ang + 0.25f) * (rOff + 0.45f);
                float fz = pos.z + Mathf.Sin(ang + 0.25f) * (rOff + 0.45f);
                Vector3 fp = new Vector3(fx, SampleTerrainHeight(fx, fz), fz);
                SpawnFbx(ProcPrefabsDir + "/Env_FernCluster.prefab", "BankFern_" + i, fp, new Vector3(0.0f, i * 70.0f, 0.0f), 1.0f, pondRoot.transform, customMats, convertedCache, phongShader);
            }
        }
    }

    private static void SpawnStation(
        string fbxPath,
        string name,
        string label,
        ProcessStationType stationType,
        Vector3 pos,
        Vector3 rot,
        Vector3 worldFocusPos,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader
    )
    {
        GameObject go = SpawnFbx(fbxPath, name, pos, rot, 1.0f, parent, customMats, convertedCache, phongShader);
        if (go == null) return;
        BoxCollider col = go.AddComponent<BoxCollider>();
        bool isCryst = stationType == ProcessStationType.Crystallization;
        col.center = new Vector3(0.0f, isCryst ? 0.92f : 0.55f, 0.0f);
        col.size = new Vector3(isCryst ? 1.35f : 1.2f, isCryst ? 1.85f : 1.1f, isCryst ? 1.35f : 1.0f);
        AlchemyStationInteractable st = go.AddComponent<AlchemyStationInteractable>();
        st.StationType = stationType;
        st.StationLabel = label;
        st.CameraFocusPoint = CreateWorldFocusAnchor("FocusAnchor", go.transform, worldFocusPos);
        if (isCryst)
        {
            GameObject mandalaGo = ProceduralRuntimePrimitives.CreateMeshObject("CrystallizerFloorMandala", ProceduralPrimitiveKind.Quad, customMats["crystallizer_mandala"], false, false);
            mandalaGo.transform.SetParent(go.transform, false);
            mandalaGo.transform.localPosition = new Vector3(0.0f, 0.04f, 0.0f);
            mandalaGo.transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            mandalaGo.transform.localScale = new Vector3(2.9f, 2.9f, 1.0f);

            GameObject heroLightGo = new GameObject("CrystallizerHeroLight");
            heroLightGo.transform.SetParent(go.transform, false);
            heroLightGo.transform.localPosition = new Vector3(0.0f, 1.52f, 0.0f);
            Light heroLight = heroLightGo.AddComponent<Light>();
            heroLight.type = LightType.Point;
            heroLight.color = new Color(0.36f, 0.94f, 0.92f, 1.0f);
            heroLight.intensity = 2.4f;
            heroLight.range = 6.8f;
            heroLight.shadows = LightShadows.None;

            CrystallizerHeroFx heroFx = go.AddComponent<CrystallizerHeroFx>();
            heroFx.HeroLight = heroLight;
        }
    }

    private static void SpawnOreVein(
        string name,
        string oreId,
        string label,
        int tier,
        Vector3 pos,
        Material crystalMat,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader
    )
    {
        GameObject go = SpawnFbx(ProcPrefabsDir + "/Node_OreVein.prefab", name, pos, new Vector3(0.0f, pos.x * 19.0f, 0.0f), 1.1f, parent, customMats, convertedCache, phongShader, oreCrystalMat: crystalMat);
        if (go == null) return;
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.center = new Vector3(0.0f, 0.4f, 0.0f);
        col.radius = 0.85f;
        MineableOreNode ore = go.AddComponent<MineableOreNode>();
        ore.OreResourceId = oreId;
        ore.DisplayLabel = label;
        ore.RequiredPickaxeTier = tier;
    }

    private static void SpawnHerb(
        string fbxPath,
        string name,
        string resId,
        string label,
        Vector3 pos,
        bool mutated,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader
    )
    {
        GameObject go = SpawnFbx(fbxPath, name, pos, new Vector3(0.0f, pos.x * 23.0f, 0.0f), 1.2f, parent, customMats, convertedCache, phongShader, useMutatedHerb: mutated);
        if (go == null) return;
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0.0f, 0.3f, 0.0f);
        col.radius = 0.65f;
        GatherableResourceNode node = go.AddComponent<GatherableResourceNode>();
        node.ResourceId = resId;
        node.DisplayLabel = label;
        node.IsMutated = mutated;
    }

    private static void SpawnCreature(
        string fbxPath,
        string name,
        CreatureSpecies species,
        string dropId,
        float maxHp,
        Vector3 pos,
        Vector3 rot,
        Transform parent,
        Dictionary<string, Material> customMats,
        Dictionary<string, Material> convertedCache,
        Shader phongShader,
        RuntimeAnimatorController animCtrl,
        RuntimeAnimatorController frogCtrl
    )
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(rot);

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0.0f, 0.6f, 0.0f);
        col.radius = 0.65f;
        col.height = 1.4f;

        GameObject visual = SpawnFbx(fbxPath, "Visual", Vector3.zero, Vector3.zero, 1.0f, root.transform, customMats, convertedCache, phongShader, localSpace: true);
        Animator anim = visual != null ? visual.GetComponent<Animator>() : null;
        if (anim != null) anim.runtimeAnimatorController = animCtrl;

        GameObject frogChild = AttachMorphFrogChild(root, customMats, convertedCache, phongShader, frogCtrl);
        EnemyCreatureAI ai = root.AddComponent<EnemyCreatureAI>();
        ai.Species = species;
        ai.DropResourceId = dropId;
        ai.MaxHealth = maxHp;
        ai.MoveSpeed = species == CreatureSpecies.ShadowWolf ? 3.9f : (species == CreatureSpecies.StoneGolem ? 2.1f : 2.65f);
        ai.AttackDamage = species == CreatureSpecies.StoneGolem ? 34.0f : (species == CreatureSpecies.ShadowWolf ? 26.0f : (species == CreatureSpecies.MireBeetle ? 22.0f : 18.0f));
        ai.CreatureAnimator = anim;
        ai.NormalVisualRoot = visual != null ? visual.transform : null;
        ai.FrogVisualChild = frogChild;
    }

    private static void BuildHutCompoundColliders(Transform hutRoot)
    {
        GameObject colGroup = new GameObject("HutColliders");
        colGroup.transform.SetParent(hutRoot, false);

        AddSolidBox(colGroup.transform, "Hut_FloorDeck", new Vector3(0.0f, 0.12f, 3.75f), new Vector3(10.2f, 0.24f, 8.6f));
        AddSolidBox(colGroup.transform, "Hut_FrontStep", new Vector3(0.0f, 0.08f, -1.10f), new Vector3(2.9f, 0.16f, 1.35f));
        AddSolidBox(colGroup.transform, "Hut_BackWall", new Vector3(0.0f, 2.15f, 7.95f), new Vector3(10.0f, 4.1f, 0.42f));
        AddSolidBox(colGroup.transform, "Hut_HearthChimney", new Vector3(-2.90f, 2.20f, 7.57f), new Vector3(1.85f, 4.2f, 1.20f));
        AddSolidBox(colGroup.transform, "Hut_LeftWall", new Vector3(-4.90f, 2.15f, 3.75f), new Vector3(0.42f, 4.1f, 8.5f));
        AddSolidBox(colGroup.transform, "Hut_RightWall", new Vector3(4.90f, 2.15f, 3.75f), new Vector3(0.42f, 4.1f, 8.5f));
        AddSolidBox(colGroup.transform, "Hut_FrontWallLeft", new Vector3(-2.95f, 2.15f, -0.45f), new Vector3(3.95f, 4.1f, 0.42f));
        AddSolidBox(colGroup.transform, "Hut_FrontWallRight", new Vector3(2.95f, 2.15f, -0.45f), new Vector3(3.95f, 4.1f, 0.42f));
        AddSolidBox(colGroup.transform, "Hut_FrontDoorLintel", new Vector3(0.0f, 3.45f, -0.45f), new Vector3(2.15f, 1.55f, 0.42f));
        AddSolidBox(colGroup.transform, "Hut_PorchPostLeft", new Vector3(-1.38f, 1.40f, -1.45f), new Vector3(0.28f, 2.6f, 0.28f));
        AddSolidBox(colGroup.transform, "Hut_PorchPostRight", new Vector3(1.38f, 1.40f, -1.45f), new Vector3(0.28f, 2.6f, 0.28f));
        AddSolidBox(colGroup.transform, "Hut_Bookshelf", new Vector3(1.65f, 1.35f, 7.57f), new Vector3(1.95f, 2.25f, 0.48f));
        GameObject bedGo = AddSolidBox(colGroup.transform, "Hut_Daybed", new Vector3(3.95f, 0.55f, 6.40f), new Vector3(1.42f, 0.85f, 2.20f));
        bedGo.AddComponent<AlchemistBedInteractable>();

        float roofSlopeDeg = Mathf.Atan2(2.75f, 5.45f) * Mathf.Rad2Deg;
        float roofLen = Mathf.Sqrt(2.75f * 2.75f + 5.45f * 5.45f) + 0.40f;
        GameObject roofL = new GameObject("Hut_RoofSlopeL");
        roofL.transform.SetParent(colGroup.transform, false);
        roofL.transform.position = new Vector3(-2.72f, 5.26f, 3.75f);
        roofL.transform.rotation = Quaternion.Euler(0.0f, 0.0f, roofSlopeDeg);
        roofL.AddComponent<BoxCollider>().size = new Vector3(roofLen, 0.24f, 9.20f);

        GameObject roofR = new GameObject("Hut_RoofSlopeR");
        roofR.transform.SetParent(colGroup.transform, false);
        roofR.transform.position = new Vector3(2.72f, 5.26f, 3.75f);
        roofR.transform.rotation = Quaternion.Euler(0.0f, 0.0f, -roofSlopeDeg);
        roofR.AddComponent<BoxCollider>().size = new Vector3(roofLen, 0.24f, 9.20f);
    }

    private static GameObject AddSolidBox(Transform parent, string name, Vector3 center, Vector3 size, bool localSpace = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (localSpace)
        {
            go.transform.localPosition = center;
        }
        else
        {
            go.transform.position = center;
        }
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = size;
        return go;
    }

    private static void BuildWorldBoundary(Transform envRoot)
    {
        GameObject boundaryRoot = new GameObject("WorldBoundary");
        boundaryRoot.transform.SetParent(envRoot, false);
        float radius = 44.0f;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * (360.0f / 8.0f) * Mathf.Deg2Rad;
            GameObject wall = new GameObject("BoundaryWall_" + i);
            wall.transform.SetParent(boundaryRoot.transform, false);
            wall.transform.position = new Vector3(Mathf.Cos(ang) * radius, 5.0f, Mathf.Sin(ang) * radius);
            wall.transform.rotation = Quaternion.Euler(0.0f, -i * (360.0f / 8.0f) + 90.0f, 0.0f);
            BoxCollider bc = wall.AddComponent<BoxCollider>();
            bc.size = new Vector3(38.0f, 14.0f, 2.0f);
        }
    }

    private static Transform FindDescendantByName(Transform root, string targetName)
    {
        if (root == null || string.IsNullOrEmpty(targetName))
        {
            return null;
        }
        string altName = targetName.Replace(".", "_");
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (string.Equals(children[i].name, targetName, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(children[i].name, altName, System.StringComparison.OrdinalIgnoreCase))
            {
                return children[i];
            }
        }
        return null;
    }

    public static void BuildWindowsPlayer()
    {
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/AlchemyForest3D.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("[AlchemyForestSceneBuilder] BUILD_FAILED: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
        Debug.Log("[AlchemyForestSceneBuilder] BUILD_SUCCEEDED: " + report.summary.outputPath + " size=" + report.summary.totalSize);
    }
}
