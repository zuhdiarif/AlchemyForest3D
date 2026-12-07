using UnityEngine;

namespace AlchemyForest.Procedural
{
    public static class ProceduralHerbFactory
    {
        public static ProceduralModelBlueprint Build(string assetName)
        {
            switch (assetName)
            {
                case "Herb_Emberleaf": return BuildEmberleaf();
                case "Herb_Mooncap": return BuildMooncap();
                case "Herb_Dewberry": return BuildDewberry();
                case "Herb_Sunbloom": return BuildSunbloom();
                case "Herb_Frostmint": return BuildFrostmint();
                case "Herb_Venommoss": return BuildVenommoss();
                case "Herb_Nightshade": return BuildNightshade();
                case "Herb_Cinderroot": return BuildCinderroot();
                default: return null;
            }
        }

        private static ProceduralModelBlueprint BuildEmberleaf()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Emberleaf" };
            ProceduralMeshBuilder soil = new ProceduralMeshBuilder();
            ProceduralMeshBuilder leaves = new ProceduralMeshBuilder();
            ProceduralMeshBuilder buds = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddPrism(soil, Vector3.zero, 0.24f, 0.16f, 0.10f, 7, true);

            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 40.0f + (i % 2) * 10.0f;
                float h = i < 4 ? 0.62f : 0.44f;
                float spread = i < 4 ? 0.22f : 0.34f;
                leaves.PushTransform(new Vector3(0.0f, 0.06f, 0.0f), Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    leaves,
                    Vector3.zero,
                    new Vector3(0.0f, h * 0.45f, spread * 0.35f),
                    new Vector3(0.0f, h * 0.85f, spread * 0.78f),
                    new Vector3(0.0f, h, spread),
                    0.09f,
                    0.025f,
                    6,
                    true
                );
                leaves.PopMatrix();
            }

            for (int b = 0; b < 3; b++)
            {
                float a = b * 120.0f * Mathf.Deg2Rad;
                ProceduralGeometryPrimitives.AddUvSphere(
                    buds,
                    new Vector3(Mathf.Cos(a) * 0.12f, 0.34f + b * 0.04f, Mathf.Sin(a) * 0.12f),
                    new Vector3(0.065f, 0.10f, 0.065f),
                    6,
                    5,
                    true
                );
            }

            bp.AddPart("Emberleaf_Soil", "", soil.BuildMesh("Herb_Emberleaf_Soil"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Emberleaf_Blades", "", leaves.BuildMesh("Herb_Emberleaf_Blades"), "herb_emberleaf", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Emberleaf_Buds", "", buds.BuildMesh("Herb_Emberleaf_Buds"), "ember_bud", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMooncap()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Mooncap" };
            ProceduralMeshBuilder soil = new ProceduralMeshBuilder();
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stems = new ProceduralMeshBuilder();
            ProceduralMeshBuilder caps = new ProceduralMeshBuilder();
            ProceduralMeshBuilder spots = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddPrism(soil, Vector3.zero, 0.30f, 0.22f, 0.08f, 8, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(-0.12f, 0.05f, -0.08f), new Vector3(0.14f, 0.06f, 0.12f), 1, 0.14f, 2.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.14f, 0.05f, 0.10f), new Vector3(0.12f, 0.05f, 0.11f), 1, 0.14f, 5.0f, true);

            Vector2[] capProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.24f, 0.0f),
                new Vector2(0.28f, 0.06f),
                new Vector2(0.22f, 0.16f),
                new Vector2(0.10f, 0.22f),
                new Vector2(0.0f, 0.23f)
            };

            Vector3[] basePts =
            {
                new Vector3(0.0f, 0.04f, 0.0f),
                new Vector3(-0.22f, 0.03f, 0.12f),
                new Vector3(0.20f, 0.03f, -0.10f),
                new Vector3(0.06f, 0.03f, 0.22f)
            };
            Vector3[] topPts =
            {
                new Vector3(0.02f, 0.56f, 0.0f),
                new Vector3(-0.30f, 0.36f, 0.15f),
                new Vector3(0.28f, 0.30f, -0.12f),
                new Vector3(0.08f, 0.26f, 0.28f)
            };
            float[] scales = { 1.0f, 0.68f, 0.58f, 0.52f };

            for (int i = 0; i < basePts.Length; i++)
            {
                Vector3 p0 = basePts[i];
                Vector3 p3 = topPts[i];
                Vector3 p1 = Vector3.Lerp(p0, p3, 0.35f) + new Vector3(0.03f, 0.0f, -0.02f);
                Vector3 p2 = Vector3.Lerp(p0, p3, 0.70f) + new Vector3(-0.02f, 0.0f, 0.02f);
                ProceduralGeometryPrimitives.AddBezierTube(stems, p0, p1, p2, p3, 0.065f * scales[i], 0.042f * scales[i], 6, 7, false);

                caps.PushTransform(p3, Quaternion.Euler(0.0f, i * 35.0f, 0.0f), Vector3.one * scales[i]);
                ProceduralGeometryPrimitives.AddLathe(caps, capProf, 10, false);
                caps.PopMatrix();

                for (int s = 0; s < 3; s++)
                {
                    float a = (s * 120.0f + i * 40.0f) * Mathf.Deg2Rad;
                    Vector3 sp = p3 + new Vector3(Mathf.Cos(a) * 0.16f * scales[i], 0.15f * scales[i], Mathf.Sin(a) * 0.16f * scales[i]);
                    ProceduralGeometryPrimitives.AddIcosphere(spots, sp, Vector3.one * (0.032f * scales[i]), 1, 0.0f, 0.0f, false);
                }
            }

            bp.AddPart("Mooncap_Soil", "", soil.BuildMesh("Herb_Mooncap_Soil"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Mooncap_Moss", "", moss.BuildMesh("Herb_Mooncap_Moss"), "moss", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Mooncap_Stems", "", stems.BuildMesh("Herb_Mooncap_Stems"), "mushroom_stem", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Mooncap_Caps", "", caps.BuildMesh("Herb_Mooncap_Caps"), "herb_mooncap", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Mooncap_Spots", "", spots.BuildMesh("Herb_Mooncap_Spots"), "moon_spots", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildDewberry()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Dewberry" };
            ProceduralMeshBuilder leaves = new ProceduralMeshBuilder();
            ProceduralMeshBuilder fruits = new ProceduralMeshBuilder();

            for (int i = 0; i < 8; i++)
            {
                float yaw = i * 45.0f;
                float rLen = 0.42f + (i % 2) * 0.10f;
                leaves.PushTransform(new Vector3(0.0f, 0.05f, 0.0f), Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    leaves,
                    Vector3.zero,
                    new Vector3(0.0f, 0.24f, rLen * 0.30f),
                    new Vector3(0.0f, 0.28f, rLen * 0.72f),
                    new Vector3(0.0f, 0.10f, rLen),
                    0.12f,
                    0.025f,
                    5,
                    true
                );
                leaves.PopMatrix();
            }

            Vector3[] fruitPos =
            {
                new Vector3(0.0f, 0.28f, 0.0f),
                new Vector3(-0.14f, 0.22f, 0.10f),
                new Vector3(0.14f, 0.23f, 0.08f),
                new Vector3(0.04f, 0.20f, -0.15f),
                new Vector3(-0.12f, 0.18f, -0.12f),
                new Vector3(0.16f, 0.16f, -0.06f)
            };
            for (int f = 0; f < fruitPos.Length; f++)
            {
                ProceduralGeometryPrimitives.AddIcosphere(fruits, fruitPos[f], Vector3.one * (0.075f + (f == 0 ? 0.02f : 0.0f)), 1, 0.08f, f * 3.0f, true);
            }

            bp.AddPart("Dewberry_Leaves", "", leaves.BuildMesh("Herb_Dewberry_Leaves"), "herb_dewberry", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Dewberry_Fruits", "", fruits.BuildMesh("Herb_Dewberry_Fruits"), "dew_fruit", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildSunbloom()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Sunbloom" };
            ProceduralMeshBuilder stemLeaf = new ProceduralMeshBuilder();
            ProceduralMeshBuilder petals = new ProceduralMeshBuilder();
            ProceduralMeshBuilder center = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddBezierTube(
                stemLeaf,
                Vector3.zero,
                new Vector3(0.03f, 0.20f, 0.0f),
                new Vector3(-0.02f, 0.42f, 0.02f),
                new Vector3(0.0f, 0.62f, 0.0f),
                0.035f,
                0.025f,
                6,
                6,
                true
            );
            for (int l = 0; l < 5; l++)
            {
                stemLeaf.PushTransform(new Vector3(0.0f, 0.04f, 0.0f), Quaternion.Euler(0.0f, l * 72.0f, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    stemLeaf,
                    Vector3.zero,
                    new Vector3(0.0f, 0.14f, 0.12f),
                    new Vector3(0.0f, 0.16f, 0.28f),
                    new Vector3(0.0f, 0.06f, 0.40f),
                    0.10f,
                    0.02f,
                    5,
                    true
                );
                stemLeaf.PopMatrix();
            }

            Vector3 flowerCenter = new Vector3(0.0f, 0.64f, 0.0f);
            ProceduralGeometryPrimitives.AddUvSphere(center, flowerCenter, new Vector3(0.11f, 0.055f, 0.11f), 8, 5, true);

            Vector3[,] petalCp = new Vector3[3, 3];
            petalCp[0, 0] = new Vector3(-0.04f, 0.0f, 0.06f);
            petalCp[0, 1] = new Vector3(0.0f, 0.02f, 0.06f);
            petalCp[0, 2] = new Vector3(0.04f, 0.0f, 0.06f);
            petalCp[1, 0] = new Vector3(-0.08f, 0.06f, 0.18f);
            petalCp[1, 1] = new Vector3(0.0f, 0.08f, 0.19f);
            petalCp[1, 2] = new Vector3(0.08f, 0.06f, 0.18f);
            petalCp[2, 0] = new Vector3(-0.01f, 0.02f, 0.30f);
            petalCp[2, 1] = new Vector3(0.0f, 0.03f, 0.33f);
            petalCp[2, 2] = new Vector3(0.01f, 0.02f, 0.30f);

            for (int p = 0; p < 10; p++)
            {
                petals.PushTransform(flowerCenter, Quaternion.Euler(-12.0f, p * 36.0f, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierPatch(petals, petalCp, 3, 2, true, true);
                petals.PopMatrix();
            }

            bp.AddPart("Sunbloom_Stem", "", stemLeaf.BuildMesh("Herb_Sunbloom_Stem"), "herb_sunbloom_leaf", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Sunbloom_Petals", "", petals.BuildMesh("Herb_Sunbloom_Petals"), "herb_sunbloom", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Sunbloom_Core", "", center.BuildMesh("Herb_Sunbloom_Core"), "ember_bud", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildFrostmint()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Frostmint" };
            ProceduralMeshBuilder leaves = new ProceduralMeshBuilder();
            ProceduralMeshBuilder spire = new ProceduralMeshBuilder();

            for (int ring = 0; ring < 2; ring++)
            {
                int count = ring == 0 ? 6 : 5;
                float len = ring == 0 ? 0.42f : 0.28f;
                float topY = ring == 0 ? 0.32f : 0.48f;
                for (int i = 0; i < count; i++)
                {
                    float yaw = i * (360.0f / count) + ring * 28.0f;
                    leaves.PushTransform(new Vector3(0.0f, 0.03f, 0.0f), Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                    ProceduralGeometryPrimitives.AddBezierLeafBlade(
                        leaves,
                        Vector3.zero,
                        new Vector3(0.0f, topY * 0.55f, len * 0.25f),
                        new Vector3(0.0f, topY, len * 0.65f),
                        new Vector3(0.0f, topY * 0.72f, len),
                        0.095f,
                        0.030f,
                        5,
                        true
                    );
                    leaves.PopMatrix();
                }
            }

            ProceduralGeometryPrimitives.AddPrism(spire, new Vector3(0.0f, 0.06f, 0.0f), 0.07f, 0.05f, 0.38f, 6, true, true, false);
            ProceduralGeometryPrimitives.AddCone(spire, new Vector3(0.0f, 0.44f, 0.0f), 0.05f, 0.16f, 6, true);

            bp.AddPart("Frostmint_Leaves", "", leaves.BuildMesh("Herb_Frostmint_Leaves"), "herb_frostmint", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Frostmint_Crystal", "", spire.BuildMesh("Herb_Frostmint_Crystal"), "prism_crystal", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildVenommoss()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Venommoss" };
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();
            ProceduralMeshBuilder spores = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.0f, 0.14f, 0.0f), new Vector3(0.38f, 0.22f, 0.34f), 1, 0.22f, 3.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(-0.24f, 0.11f, 0.14f), new Vector3(0.24f, 0.16f, 0.22f), 1, 0.20f, 8.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.22f, 0.10f, -0.14f), new Vector3(0.24f, 0.15f, 0.20f), 1, 0.20f, 14.0f, true);

            Vector3[] spPos =
            {
                new Vector3(0.0f, 0.36f, 0.0f),
                new Vector3(-0.18f, 0.26f, 0.12f),
                new Vector3(0.18f, 0.25f, -0.10f),
                new Vector3(0.06f, 0.29f, 0.16f)
            };
            for (int i = 0; i < spPos.Length; i++)
            {
                ProceduralGeometryPrimitives.AddIcosphere(spores, spPos[i], Vector3.one * (0.065f + (i == 0 ? 0.02f : 0.0f)), 0, 0.0f, 0.0f, true);
            }

            bp.AddPart("Venommoss_Body", "", moss.BuildMesh("Herb_Venommoss_Body"), "herb_venommoss", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Venommoss_Spores", "", spores.BuildMesh("Herb_Venommoss_Spores"), "beetle_acid", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildNightshade()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Nightshade" };
            ProceduralMeshBuilder foliage = new ProceduralMeshBuilder();
            ProceduralMeshBuilder bells = new ProceduralMeshBuilder();

            Vector2[] bellProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.04f, -0.02f),
                new Vector2(0.08f, -0.10f),
                new Vector2(0.11f, -0.18f),
                new Vector2(0.07f, -0.18f),
                new Vector2(0.03f, -0.06f),
                new Vector2(0.0f, -0.04f)
            };

            for (int i = 0; i < 6; i++)
            {
                foliage.PushTransform(new Vector3(0.0f, 0.03f, 0.0f), Quaternion.Euler(0.0f, i * 60.0f, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    foliage,
                    Vector3.zero,
                    new Vector3(0.0f, 0.12f, 0.12f),
                    new Vector3(0.0f, 0.14f, 0.26f),
                    new Vector3(0.0f, 0.04f, 0.36f),
                    0.09f,
                    0.02f,
                    5,
                    true
                );
                foliage.PopMatrix();
            }

            for (int b = 0; b < 3; b++)
            {
                float yaw = b * 120.0f + 20.0f;
                Vector3 tip = new Vector3(0.0f, 0.44f, 0.24f);
                foliage.PushTransform(Vector3.zero, Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierTube(
                    foliage,
                    Vector3.zero,
                    new Vector3(0.0f, 0.32f, 0.02f),
                    new Vector3(0.0f, 0.62f, 0.16f),
                    tip,
                    0.030f,
                    0.018f,
                    7,
                    6,
                    false
                );
                foliage.PopMatrix();

                bells.PushTransform(Quaternion.Euler(0.0f, yaw, 0.0f) * tip, Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddLathe(bells, bellProf, 7, false);
                bells.PopMatrix();
            }

            bp.AddPart("Nightshade_Foliage", "", foliage.BuildMesh("Herb_Nightshade_Foliage"), "herb_nightshade_leaf", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Nightshade_Bells", "", bells.BuildMesh("Herb_Nightshade_Bells"), "herb_nightshade", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildCinderroot()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Herb_Cinderroot" };
            ProceduralMeshBuilder roots = new ProceduralMeshBuilder();
            ProceduralMeshBuilder glow = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddIcosphere(roots, new Vector3(0.0f, 0.08f, 0.0f), new Vector3(0.26f, 0.12f, 0.24f), 1, 0.18f, 4.0f, true);

            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90.0f + 15.0f;
                float h = 0.48f + (i % 2) * 0.12f;
                Vector3 p3 = new Vector3(0.14f, h, 0.16f);
                roots.PushTransform(Vector3.zero, Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierTube(
                    roots,
                    new Vector3(0.06f, 0.04f, 0.04f),
                    new Vector3(0.22f, 0.22f, -0.06f),
                    new Vector3(-0.08f, 0.38f, 0.20f),
                    p3,
                    0.065f,
                    0.025f,
                    7,
                    6,
                    true
                );
                roots.PopMatrix();

                Vector3 tipW = Quaternion.Euler(0.0f, yaw, 0.0f) * p3;
                ProceduralGeometryPrimitives.AddIcosphere(glow, tipW, Vector3.one * 0.048f, 0, 0.0f, 0.0f, true);
            }

            bp.AddPart("Cinderroot_Roots", "", roots.BuildMesh("Herb_Cinderroot_Roots"), "herb_cinderroot", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cinderroot_Embers", "", glow.BuildMesh("Herb_Cinderroot_Embers"), "ember_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }
    }
}
