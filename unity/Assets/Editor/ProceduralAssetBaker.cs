using System;
using System.Collections.Generic;
using System.IO;
using AlchemyForest.Procedural;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ProceduralAssetBaker
{
    public const string ProceduralRoot = "Assets/Art/Procedural";
    public const string MeshesDir = "Assets/Art/Procedural/Meshes";
    public const string PrefabsDir = "Assets/Art/Procedural/Prefabs";
    public const string TexturesDir = "Assets/Art/Procedural/Textures";
    public const string AnimationsDir = "Assets/Art/Procedural/Animations";
    public const string ControllersDir = "Assets/Art/Procedural/Controllers";
    public const string AlchemistBaseTexPath = TexturesDir + "/T_Proc_Alchemist_BaseColor.png";
    public const string AlchemistNormalTexPath = TexturesDir + "/T_Proc_Alchemist_Normal.png";
    public const string AlchemistMsTexPath = TexturesDir + "/T_Proc_Alchemist_MetallicSmoothness.png";

    private static readonly string[] CharacterNames =
    {
        "Alchemist",
        "Morph_Frog",
        "NPC_Merchant",
        "Enemy_SporeSlime",
        "Enemy_MireBeetle",
        "Enemy_ShadowWolf",
        "Enemy_StoneGolem"
    };

    private static readonly string[] EnvAndNodeNames =
    {
        "Env_AlchemistHut",
        "Env_AlchemyTree_A",
        "Env_AlchemyTree_B",
        "Env_CrystalMineCave",
        "Env_FernCluster",
        "Env_GrassClump",
        "Env_MineArch",
        "Env_MossRock",
        "Env_MushroomLog",
        "Env_SlimeSporePatch",
        "Env_WolfDenRocks",
        "Node_OreVein"
    };

    private static readonly string[] HerbNames =
    {
        "Herb_Emberleaf",
        "Herb_Mooncap",
        "Herb_Dewberry",
        "Herb_Sunbloom",
        "Herb_Frostmint",
        "Herb_Venommoss",
        "Herb_Nightshade",
        "Herb_Cinderroot"
    };

    private static readonly string[] PropNames =
    {
        "Prop_AblutionBasin",
        "Prop_AlchemistStaffBlade",
        "Prop_AlchemyTable",
        "Prop_AlembicStill",
        "Prop_BiomeSignpost",
        "Prop_Cauldron",
        "Prop_CrucibleFurnace",
        "Prop_CrystallizerPress",
        "Prop_HutDoor",
        "Prop_LanternPost",
        "Prop_MacerationRack",
        "Prop_MerchantCart",
        "Prop_MineCart",
        "Prop_SteppingStone",
        "Prop_ThrownPotion"
    };

    public static string GetPrefabPath(string modelName)
    {
        return PrefabsDir + "/" + modelName + ".prefab";
    }

    public static void EnsureDirectories()
    {
        string[] dirs =
        {
            "Assets/Art",
            ProceduralRoot,
            MeshesDir,
            PrefabsDir,
            TexturesDir,
            AnimationsDir,
            ControllersDir
        };
        for (int i = 0; i < dirs.Length; i++)
        {
            if (!AssetDatabase.IsValidFolder(dirs[i]))
            {
                string parent = Path.GetDirectoryName(dirs[i]).Replace("\\", "/");
                string folder = Path.GetFileName(dirs[i]);
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }

    public static void BakeEnvironmentHerbsAndProps(Dictionary<string, Material> mats)
    {
        EnsureDirectories();
        Material fallback = ResolveFallbackMaterial(mats);

        for (int i = 0; i < EnvAndNodeNames.Length; i++)
        {
            ProceduralModelBlueprint bp = ProceduralEnvironmentFactory.Build(EnvAndNodeNames[i]);
            BakeBlueprint(bp, mats, fallback);
        }
        for (int i = 0; i < HerbNames.Length; i++)
        {
            ProceduralModelBlueprint bp = ProceduralHerbFactory.Build(HerbNames[i]);
            BakeBlueprint(bp, mats, fallback);
        }
        for (int i = 0; i < PropNames.Length; i++)
        {
            ProceduralModelBlueprint bp = ProceduralPropFactory.Build(PropNames[i]);
            BakeBlueprint(bp, mats, fallback);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[ProceduralAssetBaker] Baked " + (EnvAndNodeNames.Length + HerbNames.Length + PropNames.Length) + " procedural Env/Herb/Prop prefabs.");
    }

    public static void BakeAlchemistTextures()
    {
        EnsureDirectories();
        ProceduralTextureSet set = ProceduralTextureFactory.GenerateAlchemistTextures();
        try
        {
            WritePng(AlchemistBaseTexPath, set.BaseColor);
            WritePng(AlchemistNormalTexPath, set.NormalMap);
            WritePng(AlchemistMsTexPath, set.MetallicSmoothness);
        }
        finally
        {
            if (set.BaseColor != null) UnityEngine.Object.DestroyImmediate(set.BaseColor);
            if (set.NormalMap != null) UnityEngine.Object.DestroyImmediate(set.NormalMap);
            if (set.MetallicSmoothness != null) UnityEngine.Object.DestroyImmediate(set.MetallicSmoothness);
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureProceduralTexture(AlchemistBaseTexPath, TextureImporterType.Default, true);
        ConfigureProceduralTexture(AlchemistNormalTexPath, TextureImporterType.NormalMap, false);
        ConfigureProceduralTexture(AlchemistMsTexPath, TextureImporterType.Default, false);
        Debug.Log("[ProceduralAssetBaker] Baked 3 procedural Alchemist textures (1024x1024).");
    }

    private static void WritePng(string assetPath, Texture2D tex)
    {
        if (tex == null) return;
        string absPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath.Replace('/', Path.DirectorySeparatorChar));
        byte[] png = ImageConversion.EncodeToPNG(tex);
        File.WriteAllBytes(absPath, png);
    }

    private static void ConfigureProceduralTexture(string path, TextureImporterType texType, bool isSrgb)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        bool dirty = false;
        if (importer.textureType != texType) { importer.textureType = texType; dirty = true; }
        if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
        if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
        if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
        if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
        if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
        if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
        if (dirty) importer.SaveAndReimport();
    }

    public static void BakeCharacters(Dictionary<string, Material> mats)
    {
        EnsureDirectories();
        Material fallback = ResolveFallbackMaterial(mats);

        for (int i = 0; i < CharacterNames.Length; i++)
        {
            ProceduralModelBlueprint bp = ProceduralCharacterFactory.Build(CharacterNames[i]);
            BakeBlueprint(bp, mats, fallback, attachAnimatorAndAvatar: true);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[ProceduralAssetBaker] Baked " + CharacterNames.Length + " procedural character rigs and Generic Avatars.");
    }

    public static GameObject BakeBlueprint(ProceduralModelBlueprint bp, Dictionary<string, Material> mats, Material fallback, bool attachAnimatorAndAvatar = false)
    {
        if (bp == null || string.IsNullOrEmpty(bp.ModelName))
        {
            return null;
        }

        GameObject root = new GameObject(bp.ModelName);
        try
        {
            Dictionary<string, Transform> nodesByPath = new Dictionary<string, Transform>();
            nodesByPath[""] = root.transform;

            for (int i = 0; i < bp.Parts.Count; i++)
            {
                ProceduralPartSpec spec = bp.Parts[i];
                Transform parentTr = ResolveOrCreateParent(spec.ParentPath, root.transform, nodesByPath);

                GameObject child = new GameObject(spec.Name);
                child.transform.SetParent(parentTr, false);
                child.transform.localPosition = spec.LocalPosition;
                child.transform.localRotation = spec.LocalRotation;
                child.transform.localScale = spec.LocalScale;

                string fullPath = string.IsNullOrEmpty(spec.ParentPath)
                    ? spec.Name
                    : spec.ParentPath + "/" + spec.Name;
                nodesByPath[fullPath] = child.transform;

                if (spec.Mesh != null)
                {
                    Mesh savedMesh = SaveMeshAsset(bp.ModelName, spec.Name, spec.Mesh);
                    MeshFilter mf = child.AddComponent<MeshFilter>();
                    mf.sharedMesh = savedMesh;

                    MeshRenderer mr = child.AddComponent<MeshRenderer>();
                    Material assigned = ResolveMaterial(spec.MaterialKey, bp.ModelName, spec.Name, mats, fallback);
                    mr.sharedMaterial = assigned;
                    mr.shadowCastingMode = spec.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = spec.ReceiveShadows;
                }
            }

            if (attachAnimatorAndAvatar)
            {
                Animator anim = root.AddComponent<Animator>();
                anim.applyRootMotion = false;
                Avatar avatar = AvatarBuilder.BuildGenericAvatar(root, "");
                avatar.name = bp.ModelName + "Avatar";
                string avatarPath = ControllersDir + "/" + bp.ModelName + "Avatar.asset";
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(avatarPath) != null)
                {
                    AssetDatabase.DeleteAsset(avatarPath);
                }
                AssetDatabase.CreateAsset(avatar, avatarPath);
                anim.avatar = avatar;
            }

            string prefabPath = GetPrefabPath(bp.ModelName);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Transform ResolveOrCreateParent(string parentPath, Transform root, Dictionary<string, Transform> nodesByPath)
    {
        if (string.IsNullOrEmpty(parentPath))
        {
            return root;
        }
        if (nodesByPath.TryGetValue(parentPath, out Transform found))
        {
            return found;
        }

        string[] segments = parentPath.Split('/');
        Transform current = root;
        string accum = "";
        for (int i = 0; i < segments.Length; i++)
        {
            if (string.IsNullOrEmpty(segments[i])) continue;
            accum = accum.Length == 0 ? segments[i] : accum + "/" + segments[i];
            if (!nodesByPath.TryGetValue(accum, out Transform next))
            {
                GameObject holder = new GameObject(segments[i]);
                holder.transform.SetParent(current, false);
                next = holder.transform;
                nodesByPath[accum] = next;
            }
            current = next;
        }
        return current;
    }

    private static Material ResolveFallbackMaterial(Dictionary<string, Material> mats)
    {
        if (mats != null && mats.TryGetValue("forest_rock", out Material m) && m != null)
        {
            return m;
        }
        Shader shader = Shader.Find("AlchemyForest/StylizedPhong");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        return new Material(shader);
    }

    private static Material ResolveMaterial(
        string key,
        string modelName,
        string partName,
        Dictionary<string, Material> mats,
        Material fallback
    )
    {
        if (mats != null && !string.IsNullOrEmpty(key) && mats.TryGetValue(key, out Material mat) && mat != null)
        {
            return mat;
        }
        Debug.LogWarning("[ProceduralAssetBaker] Missing material key '" + key + "' for " + modelName + "/" + partName);
        return fallback;
    }

    private static Mesh SaveMeshAsset(string modelName, string partName, Mesh src)
    {
        string safePart = partName.Replace('/', '_').Replace('\\', '_').Replace('.', '_');
        string assetName = modelName + "_" + safePart;
        string assetPath = MeshesDir + "/" + assetName + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing == null)
        {
            Mesh copy = new Mesh();
            CopyMeshData(src, copy, assetName);
            AssetDatabase.CreateAsset(copy, assetPath);
            return copy;
        }

        CopyMeshData(src, existing, assetName);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static void CopyMeshData(Mesh src, Mesh dst, string assetName)
    {
        dst.Clear(false);
        dst.name = assetName;
        dst.indexFormat = src.indexFormat;
        dst.vertices = src.vertices;
        dst.normals = src.normals;
        dst.tangents = src.tangents;
        dst.uv = src.uv;
        Color32[] cols = src.colors32;
        if (cols != null && cols.Length == src.vertexCount)
        {
            dst.colors32 = cols;
        }
        dst.subMeshCount = src.subMeshCount;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            dst.SetTriangles(src.GetTriangles(s), s, false);
        }
        dst.bounds = src.bounds;
    }
}
