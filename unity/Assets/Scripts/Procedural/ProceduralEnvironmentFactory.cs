using UnityEngine;

namespace AlchemyForest.Procedural
{
    public static class ProceduralEnvironmentFactory
    {
        public static ProceduralModelBlueprint Build(string assetName)
        {
            switch (assetName)
            {
                case "Env_AlchemistHut": return BuildAlchemistHut();
                case "Env_AlchemyTree_A": return BuildPineTree("Env_AlchemyTree_A", false);
                case "Env_AlchemyTree_B": return BuildPineTree("Env_AlchemyTree_B", true);
                case "Env_CrystalMineCave": return BuildCrystalMineCave();
                case "Env_FernCluster": return BuildFernCluster();
                case "Env_GrassClump": return BuildGrassClump();
                case "Env_MineArch": return BuildMineArch();
                case "Env_MossRock": return BuildMossRock();
                case "Env_MushroomLog": return BuildMushroomLog();
                case "Env_SlimeSporePatch": return BuildSlimeSporePatch();
                case "Env_WolfDenRocks": return BuildWolfDenRocks();
                case "Node_OreVein": return BuildOreVein();
                default: return null;
            }
        }

        private static ProceduralModelBlueprint BuildAlchemistHut()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_AlchemistHut" };
            ProceduralMeshBuilder woodDark = new ProceduralMeshBuilder();
            ProceduralMeshBuilder woodWarm = new ProceduralMeshBuilder();
            ProceduralMeshBuilder plaster = new ProceduralMeshBuilder();
            ProceduralMeshBuilder roof = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder amber = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ember = new ProceduralMeshBuilder();
            ProceduralMeshBuilder leather = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();

            for (int p = 0; p < 12; p++)
            {
                float zc = -3.94f + p * (7.88f / 11.0f);
                ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 0.12f, zc), new Vector3(10.15f, 0.24f, 0.66f));
            }
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 0.08f, 4.85f), new Vector3(2.90f, 0.16f, 1.34f));
            ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 0.16f, 4.65f), new Vector3(2.74f, 0.06f, 0.88f));

            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(0.0f, 2.15f, -4.20f), new Vector3(9.70f, 3.85f, 0.34f));
            AddWindowedWallX(plaster, woodDark, amber, 4.90f, 0.24f, 3.88f, -4.15f, 4.15f, true);
            AddWindowedWallX(plaster, woodDark, amber, -4.90f, 0.24f, 3.88f, -4.15f, 4.15f, false);

            AddFrontWindowWall(plaster, woodDark, amber, 2.95f, 4.20f, 0.24f, 3.88f, 3.86f);
            AddFrontWindowWall(plaster, woodDark, amber, -2.95f, 4.20f, 0.24f, 3.88f, 3.86f);
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(0.0f, 3.44f, 4.20f), new Vector3(2.14f, 1.44f, 0.34f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-0.96f, 1.48f, 4.20f), new Vector3(0.18f, 2.52f, 0.42f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.96f, 1.48f, 4.20f), new Vector3(0.18f, 2.52f, 0.42f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 2.74f, 4.20f), new Vector3(2.14f, 0.20f, 0.44f));

            Vector2[] gableFront =
            {
                new Vector2(-4.95f, 3.88f),
                new Vector2(4.95f, 3.88f),
                new Vector2(0.0f, 6.45f)
            };
            plaster.PushTransform(new Vector3(0.0f, 0.0f, 4.20f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddExtrudedPolygon(plaster, gableFront, 0.32f);
            plaster.PopMatrix();
            plaster.PushTransform(new Vector3(0.0f, 0.0f, -4.20f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddExtrudedPolygon(plaster, gableFront, 0.32f);
            plaster.PopMatrix();

            float[] postX = { -4.90f, 4.90f, -2.50f, 2.50f };
            for (int i = 0; i < postX.Length; i++)
            {
                ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(postX[i], 2.08f, 4.22f), new Vector3(0.24f, 3.82f, 0.44f));
                ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(postX[i], 2.08f, -4.22f), new Vector3(0.24f, 3.82f, 0.44f));
            }
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-4.90f, 2.08f, 0.0f), new Vector3(0.44f, 3.82f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(4.90f, 2.08f, 0.0f), new Vector3(0.44f, 3.82f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 3.92f, 4.22f), new Vector3(10.05f, 0.22f, 0.44f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 3.92f, -4.22f), new Vector3(10.05f, 0.22f, 0.44f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-4.90f, 3.92f, 0.0f), new Vector3(0.44f, 0.22f, 8.65f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(4.90f, 3.92f, 0.0f), new Vector3(0.44f, 0.22f, 8.65f));

            float slopeDeg = Mathf.Atan2(2.75f, 5.45f) * Mathf.Rad2Deg;
            float slopeLen = Mathf.Sqrt(2.75f * 2.75f + 5.45f * 5.45f) + 0.55f;

            roof.PushTransform(new Vector3(-2.72f, 5.28f, 0.0f), Quaternion.Euler(0.0f, 0.0f, slopeDeg), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(roof, Vector3.zero, new Vector3(slopeLen, 0.22f, 9.40f));
            for (int r = 0; r < 4; r++)
            {
                ProceduralGeometryPrimitives.AddBox(roof, new Vector3(-slopeLen * 0.36f + r * (slopeLen * 0.24f), 0.12f, 0.0f), new Vector3(slopeLen * 0.25f, 0.08f, 9.52f));
            }
            roof.PopMatrix();

            roof.PushTransform(new Vector3(2.72f, 5.28f, 0.0f), Quaternion.Euler(0.0f, 0.0f, -slopeDeg), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(roof, Vector3.zero, new Vector3(slopeLen, 0.22f, 9.40f));
            for (int r = 0; r < 4; r++)
            {
                ProceduralGeometryPrimitives.AddBox(roof, new Vector3(-slopeLen * 0.36f + r * (slopeLen * 0.24f), 0.12f, 0.0f), new Vector3(slopeLen * 0.25f, 0.08f, 9.52f));
            }
            roof.PopMatrix();

            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 6.66f, 0.0f), new Vector3(0.36f, 0.28f, 9.58f));

            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-1.38f, 1.40f, 5.20f), new Vector3(0.24f, 2.58f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(1.38f, 1.40f, 5.20f), new Vector3(0.24f, 2.58f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 2.72f, 5.20f), new Vector3(3.10f, 0.18f, 0.24f));
            roof.PushTransform(new Vector3(0.0f, 3.06f, 4.82f), Quaternion.Euler(22.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(roof, Vector3.zero, new Vector3(3.30f, 0.16f, 1.65f));
            roof.PopMatrix();

            ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 2.38f, 5.28f), new Vector3(1.05f, 0.40f, 0.08f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(0.0f, 2.38f, 5.33f), new Vector3(0.26f, 0.22f, 0.04f));

            ProceduralGeometryPrimitives.AddBox(stone, new Vector3(2.90f, 1.15f, -3.78f), new Vector3(1.82f, 2.15f, 1.12f));
            ProceduralGeometryPrimitives.AddBox(stone, new Vector3(2.90f, 3.20f, -3.88f), new Vector3(1.40f, 2.10f, 0.94f));
            ProceduralGeometryPrimitives.AddPrism(stone, new Vector3(2.90f, 4.25f, -3.90f), 0.72f, 0.50f, 3.35f, 4, true);
            ProceduralGeometryPrimitives.AddBox(stone, new Vector3(2.90f, 7.56f, -3.90f), new Vector3(1.16f, 0.22f, 1.16f));
            ProceduralGeometryPrimitives.AddBox(ember, new Vector3(2.90f, 0.52f, -3.26f), new Vector3(0.72f, 0.28f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(2.90f, 2.26f, -3.24f), new Vector3(2.00f, 0.16f, 0.24f));

            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-1.65f, 1.32f, -3.82f), new Vector3(1.88f, 2.16f, 0.44f));
            for (int s = 0; s < 4; s++)
            {
                ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(-1.65f, 0.42f + s * 0.54f, -3.76f), new Vector3(1.74f, 0.06f, 0.36f));
                if (s < 3)
                {
                    ProceduralGeometryPrimitives.AddBox(leather, new Vector3(-2.15f, 0.62f + s * 0.54f, -3.62f), new Vector3(0.32f, 0.34f, 0.24f));
                    ProceduralGeometryPrimitives.AddBox(amber, new Vector3(-1.45f, 0.60f + s * 0.54f, -3.62f), new Vector3(0.24f, 0.30f, 0.22f));
                    ProceduralGeometryPrimitives.AddBox(brass, new Vector3(-1.05f, 0.58f + s * 0.54f, -3.62f), new Vector3(0.18f, 0.24f, 0.18f));
                }
            }

            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-3.95f, 0.42f, -2.65f), new Vector3(1.38f, 0.34f, 2.14f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-3.95f, 0.68f, -3.65f), new Vector3(1.40f, 0.85f, 0.12f));
            ProceduralGeometryPrimitives.AddBeveledBox(amber, new Vector3(-3.95f, 0.64f, -2.55f), new Vector3(1.24f, 0.24f, 1.88f), 0.05f);
            ProceduralGeometryPrimitives.AddBeveledBox(leather, new Vector3(-3.95f, 0.72f, -2.15f), new Vector3(1.28f, 0.18f, 1.10f), 0.04f);

            bp.AddPart("Hut_WoodDark", "", woodDark.BuildMesh("Env_AlchemistHut_WoodDark"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_WoodWarm", "", woodWarm.BuildMesh("Env_AlchemistHut_WoodWarm"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Plaster", "", plaster.BuildMesh("Env_AlchemistHut_Plaster"), "warm_plaster", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Roof", "", roof.BuildMesh("Env_AlchemistHut_Roof"), "roof_shingle", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Stone", "", stone.BuildMesh("Env_AlchemistHut_Stone"), "stone_wall", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Windows", "", amber.BuildMesh("Env_AlchemistHut_Windows"), "parchment", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_HearthEmbers", "", ember.BuildMesh("Env_AlchemistHut_Hearth"), "ember_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Leather", "", leather.BuildMesh("Env_AlchemistHut_Leather"), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Hut_Brass", "", brass.BuildMesh("Env_AlchemistHut_Brass"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static void AddWindowedWallX(
            ProceduralMeshBuilder plaster,
            ProceduralMeshBuilder woodDark,
            ProceduralMeshBuilder pane,
            float xPos,
            float yBot,
            float yTop,
            float zMin,
            float zMax,
            bool isPositiveSide
        )
        {
            float zLen = zMax - zMin;
            float midZ = (zMin + zMax) * 0.5f;
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(xPos, yBot + 0.65f, midZ), new Vector3(0.32f, 1.30f, zLen));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(xPos, yTop - 0.62f, midZ), new Vector3(0.32f, 1.24f, zLen));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(xPos, (yBot + yTop) * 0.5f, zMin + 1.45f), new Vector3(0.32f, yTop - yBot, 2.90f));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(xPos, (yBot + yTop) * 0.5f, zMax - 1.45f), new Vector3(0.32f, yTop - yBot, 2.90f));
            ProceduralGeometryPrimitives.AddBox(pane, new Vector3(xPos, 2.12f, midZ), new Vector3(0.08f, 1.15f, 1.85f));
            float off = isPositiveSide ? 0.14f : -0.14f;
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(xPos + off, 2.12f, midZ), new Vector3(0.10f, 1.15f, 0.12f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(xPos + off, 2.12f, midZ), new Vector3(0.10f, 0.12f, 1.85f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(xPos, 1.50f, midZ), new Vector3(0.42f, 0.12f, 2.05f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(xPos, 2.74f, midZ), new Vector3(0.42f, 0.12f, 2.05f));
        }

        private static void AddFrontWindowWall(
            ProceduralMeshBuilder plaster,
            ProceduralMeshBuilder woodDark,
            ProceduralMeshBuilder pane,
            float centerX,
            float zPos,
            float yBot,
            float yTop,
            float width
        )
        {
            float halfW = width * 0.5f;
            float winW = 1.40f;
            float sideW = (width - winW) * 0.5f;
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(centerX, yBot + 0.62f, zPos), new Vector3(width, 1.24f, 0.34f));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(centerX, yTop - 0.64f, zPos), new Vector3(width, 1.28f, 0.34f));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(centerX - halfW + sideW * 0.5f, (yBot + yTop) * 0.5f, zPos), new Vector3(sideW, yTop - yBot, 0.34f));
            ProceduralGeometryPrimitives.AddBox(plaster, new Vector3(centerX + halfW - sideW * 0.5f, (yBot + yTop) * 0.5f, zPos), new Vector3(sideW, yTop - yBot, 0.34f));
            ProceduralGeometryPrimitives.AddBox(pane, new Vector3(centerX, 2.08f, zPos), new Vector3(winW, 1.14f, 0.08f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(centerX, 2.08f, zPos + 0.12f), new Vector3(0.10f, 1.14f, 0.10f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(centerX, 2.08f, zPos + 0.12f), new Vector3(winW, 0.10f, 0.10f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(centerX, 1.48f, zPos), new Vector3(winW + 0.24f, 0.12f, 0.42f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(centerX, 2.68f, zPos), new Vector3(winW + 0.24f, 0.12f, 0.42f));
        }

        private static ProceduralModelBlueprint BuildPineTree(string name, bool tallSlim)
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = name };
            ProceduralMeshBuilder trunk = new ProceduralMeshBuilder();
            ProceduralMeshBuilder foliage = new ProceduralMeshBuilder();

            float trunkH = tallSlim ? 3.2f : 2.5f;
            float baseR = tallSlim ? 0.34f : 0.40f;
            float topR = tallSlim ? 0.15f : 0.18f;
            ProceduralGeometryPrimitives.AddPrism(trunk, Vector3.zero, baseR, topR, trunkH, 7, true);
            for (int r = 0; r < 4; r++)
            {
                float ang = r * 90.0f * Mathf.Deg2Rad;
                trunk.PushTransform(new Vector3(Mathf.Cos(ang) * baseR * 0.7f, 0.0f, Mathf.Sin(ang) * baseR * 0.7f), Quaternion.Euler(0.0f, -r * 90.0f, -35.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(trunk, Vector3.zero, 0.18f, 0.05f, 0.55f, 5, true);
                trunk.PopMatrix();
            }

            float startY = tallSlim ? 1.85f : 1.55f;
            float stepY = tallSlim ? 1.25f : 1.05f;
            float[] radii = tallSlim ? new[] { 1.45f, 1.18f, 0.88f, 0.56f } : new[] { 1.85f, 1.48f, 1.08f, 0.68f };
            float[] heights = tallSlim ? new[] { 1.85f, 1.65f, 1.45f, 1.35f } : new[] { 1.65f, 1.50f, 1.35f, 1.20f };

            for (int t = 0; t < radii.Length; t++)
            {
                float y = startY + t * stepY;
                foliage.PushTransform(new Vector3(0.0f, y, 0.0f), Quaternion.Euler(0.0f, t * 26.0f, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(foliage, Vector3.zero, radii[t], radii[t] * 0.18f, heights[t], 8, true);
                if (t == radii.Length - 1)
                {
                    ProceduralGeometryPrimitives.AddCone(foliage, new Vector3(0.0f, heights[t] * 0.85f, 0.0f), radii[t] * 0.22f, heights[t] * 0.45f, 6, true);
                }
                foliage.PopMatrix();
            }

            bp.AddPart("Tree_Trunk", "", trunk.BuildMesh(name + "_Trunk"), "pine_bark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Tree_Canopy", "", foliage.BuildMesh(name + "_Canopy"), tallSlim ? "foliage_pine_deep" : "foliage_pine_light", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildCrystalMineCave()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_CrystalMineCave" };
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crystal = new ProceduralMeshBuilder();
            ProceduralMeshBuilder lantern = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();

            float[] zSlices = { -5.5f, -4.6f, -3.2f, -1.6f, 0.0f, 1.6f, 3.2f, 4.9f };
            for (int zi = 0; zi < zSlices.Length - 1; zi++)
            {
                float z0 = zSlices[zi];
                float z1 = zSlices[zi + 1];
                int segs = 10;
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI;
                    Vector3 i00 = CaveArchPt(a0, z0, 3.10f, 3.65f, 0.18f, zi);
                    Vector3 i10 = CaveArchPt(a1, z0, 3.10f, 3.65f, 0.18f, zi);
                    Vector3 i01 = CaveArchPt(a0, z1, 3.10f, 3.65f, 0.18f, zi + 1);
                    Vector3 i11 = CaveArchPt(a1, z1, 3.10f, 3.65f, 0.18f, zi + 1);

                    Vector3 o00 = CaveArchPt(a0, z0, 4.75f, 5.10f, 0.35f, zi + 7);
                    Vector3 o10 = CaveArchPt(a1, z0, 4.75f, 5.10f, 0.35f, zi + 7);
                    Vector3 o01 = CaveArchPt(a0, z1, 4.75f, 5.10f, 0.35f, zi + 8);
                    Vector3 o11 = CaveArchPt(a1, z1, 4.75f, 5.10f, 0.35f, zi + 8);

                    stone.AddFlatQuadOutward(i00, i10, i11, i01, new Vector3(0.0f, 1.2f, (z0 + z1) * 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    stone.AddFlatQuadOutward(o00, o01, o11, o10, new Vector3(0.0f, 1.2f, (z0 + z1) * 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);

                    if (zi == zSlices.Length - 2)
                    {
                        stone.AddFlatQuadOutward(i01, i11, o11, o01, new Vector3(0.0f, 1.4f, z1 - 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    }
                    if (zi == 0)
                    {
                        stone.AddFlatQuadOutward(i00, o00, o10, i10, new Vector3(0.0f, 1.4f, z0 + 0.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    }
                }
            }

            ProceduralGeometryPrimitives.AddIcosphere(stone, new Vector3(0.0f, 2.0f, -5.8f), new Vector3(4.2f, 3.6f, 1.6f), 1, 0.20f, 11.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(stone, new Vector3(-3.8f, 1.5f, 4.6f), new Vector3(1.5f, 2.1f, 1.4f), 1, 0.22f, 3.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(stone, new Vector3(3.8f, 1.5f, 4.6f), new Vector3(1.5f, 2.1f, 1.4f), 1, 0.22f, 7.0f, true);

            float[] ribZ = { 4.85f, 1.55f, -1.75f };
            for (int r = 0; r < ribZ.Length; r++)
            {
                float z = ribZ[r];
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(-2.55f, 1.75f, z), new Vector3(0.36f, 3.50f, 0.36f));
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(2.55f, 1.75f, z), new Vector3(0.36f, 3.50f, 0.36f));
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 3.42f, z), new Vector3(5.60f, 0.34f, 0.38f));

                wood.PushTransform(new Vector3(-2.05f, 2.95f, z), Quaternion.Euler(0.0f, 0.0f, -45.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBox(wood, Vector3.zero, new Vector3(0.24f, 1.10f, 0.24f));
                wood.PopMatrix();
                wood.PushTransform(new Vector3(2.05f, 2.95f, z), Quaternion.Euler(0.0f, 0.0f, 45.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBox(wood, Vector3.zero, new Vector3(0.24f, 1.10f, 0.24f));
                wood.PopMatrix();

                if (r < 2)
                {
                    ProceduralGeometryPrimitives.AddCylinder(iron, new Vector3(0.0f, 3.18f, z), 0.04f, 0.28f, 6, true);
                    ProceduralGeometryPrimitives.AddPrism(lantern, new Vector3(0.0f, 2.84f, z), 0.14f, 0.16f, 0.26f, 6, true);
                    ProceduralGeometryPrimitives.AddPrism(iron, new Vector3(0.0f, 3.08f, z), 0.20f, 0.06f, 0.12f, 6, true);
                }
            }

            Vector3[] crystalAnchors =
            {
                new Vector3(0.0f, 0.3f, -4.4f),
                new Vector3(-1.9f, 1.2f, -4.1f),
                new Vector3(1.8f, 1.1f, -3.9f),
                new Vector3(-2.7f, 1.6f, -0.4f),
                new Vector3(2.7f, 1.7f, 0.8f),
                new Vector3(-2.6f, 1.4f, 3.0f)
            };
            for (int c = 0; c < crystalAnchors.Length; c++)
            {
                Vector3 a = crystalAnchors[c];
                for (int k = 0; k < 4; k++)
                {
                    crystal.PushTransform(
                        a + new Vector3((k - 1.5f) * 0.18f, 0.0f, (k % 2) * 0.14f),
                        Quaternion.Euler((k - 1.5f) * 16.0f, c * 47.0f + k * 55.0f, (c % 2 == 0 ? 1 : -1) * (12.0f + k * 7.0f)),
                        Vector3.one
                    );
                    float h = 0.72f + (k % 3) * 0.34f;
                    ProceduralGeometryPrimitives.AddPrism(crystal, Vector3.zero, 0.16f, 0.12f, h, 6, true, true, false);
                    ProceduralGeometryPrimitives.AddCone(crystal, new Vector3(0.0f, h, 0.0f), 0.12f, 0.28f, 6, true);
                    crystal.PopMatrix();
                }
            }

            bp.AddPart("Cave_Rock", "", stone.BuildMesh("Env_CrystalMineCave_Rock"), "cave_stone", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cave_Timber", "", wood.BuildMesh("Env_CrystalMineCave_Timber"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cave_Crystals", "", crystal.BuildMesh("Env_CrystalMineCave_Crystals"), "prism_crystal", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cave_Lanterns", "", lantern.BuildMesh("Env_CrystalMineCave_Lanterns"), "lantern_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cave_Iron", "", iron.BuildMesh("Env_CrystalMineCave_Iron"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static Vector3 CaveArchPt(float ang, float z, float rx, float ry, float noiseAmp, int seed)
        {
            float c = Mathf.Cos(ang);
            float s = Mathf.Sin(ang);
            float n = ProceduralGeometryPrimitives.DeterministicNoise3D(new Vector3(c * 2.1f + seed, s * 2.1f, z * 0.45f));
            float rMod = 1.0f + (n - 0.5f) * noiseAmp;
            return new Vector3(-c * rx * rMod, Mathf.Max(0.0f, s * ry * rMod), z);
        }

        private static ProceduralModelBlueprint BuildFernCluster()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_FernCluster" };
            ProceduralMeshBuilder b = new ProceduralMeshBuilder();
            int fronds = 9;
            for (int i = 0; i < fronds; i++)
            {
                float yaw = i * (360.0f / fronds) + (i % 2) * 14.0f;
                float len = 0.65f + (i % 3) * 0.16f;
                float archH = 0.42f + (i % 2) * 0.14f;
                b.PushTransform(Vector3.zero, Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    b,
                    new Vector3(0.0f, 0.02f, 0.0f),
                    new Vector3(0.0f, archH * 0.85f, len * 0.25f),
                    new Vector3(0.0f, archH, len * 0.68f),
                    new Vector3(0.0f, archH * 0.42f, len),
                    0.16f,
                    0.035f,
                    7,
                    true
                );
                b.PopMatrix();
            }
            bp.AddPart("Fern_Leaves", "", b.BuildMesh("Env_FernCluster_Mesh"), "foliage_fern", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildGrassClump()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_GrassClump" };
            ProceduralMeshBuilder light = new ProceduralMeshBuilder();
            ProceduralMeshBuilder dark = new ProceduralMeshBuilder();

            for (int i = 0; i < 12; i++)
            {
                ProceduralMeshBuilder target = (i % 2 == 0) ? light : dark;
                float ang = i * 31.0f * Mathf.Deg2Rad;
                float rad = 0.05f + (i % 4) * 0.06f;
                float h = 0.34f + (i % 3) * 0.11f;
                float lean = 0.12f + (i % 3) * 0.05f;
                target.PushTransform(
                    new Vector3(Mathf.Cos(ang) * rad, 0.0f, Mathf.Sin(ang) * rad),
                    Quaternion.Euler(0.0f, i * 47.0f, 0.0f),
                    Vector3.one
                );
                ProceduralGeometryPrimitives.AddBezierLeafBlade(
                    target,
                    Vector3.zero,
                    new Vector3(0.0f, h * 0.45f, lean * 0.25f),
                    new Vector3(0.0f, h * 0.85f, lean * 0.70f),
                    new Vector3(0.0f, h, lean),
                    0.048f,
                    0.012f,
                    5,
                    true
                );
                target.PopMatrix();
            }
            bp.AddPart("Grass_Light", "", light.BuildMesh("Env_GrassClump_Light"), "foliage_grass_light", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Grass_Dark", "", dark.BuildMesh("Env_GrassClump_Dark"), "foliage_grass_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMineArch()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_MineArch" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(-1.8f, 1.5f, 0.0f), new Vector3(0.32f, 3.0f, 0.32f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(1.8f, 1.5f, 0.0f), new Vector3(0.32f, 3.0f, 0.32f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 2.95f, 0.0f), new Vector3(4.1f, 0.32f, 0.36f));
            wood.PushTransform(new Vector3(-1.35f, 2.5f, 0.0f), Quaternion.Euler(0.0f, 0.0f, -45.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(wood, Vector3.zero, new Vector3(0.22f, 1.0f, 0.22f));
            wood.PopMatrix();
            wood.PushTransform(new Vector3(1.35f, 2.5f, 0.0f), Quaternion.Euler(0.0f, 0.0f, 45.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(wood, Vector3.zero, new Vector3(0.22f, 1.0f, 0.22f));
            wood.PopMatrix();
            ProceduralGeometryPrimitives.AddBox(iron, new Vector3(-1.8f, 2.85f, 0.0f), new Vector3(0.38f, 0.22f, 0.40f));
            ProceduralGeometryPrimitives.AddBox(iron, new Vector3(1.8f, 2.85f, 0.0f), new Vector3(0.38f, 0.22f, 0.40f));

            bp.AddPart("MineArch_Wood", "", wood.BuildMesh("Env_MineArch_Wood"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("MineArch_Iron", "", iron.BuildMesh("Env_MineArch_Iron"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMossRock()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_MossRock" };
            ProceduralMeshBuilder rock = new ProceduralMeshBuilder();
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(0.0f, 0.36f, 0.0f), new Vector3(0.84f, 0.56f, 0.72f), 1, 0.22f, 4.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(0.55f, 0.22f, 0.32f), new Vector3(0.42f, 0.30f, 0.38f), 1, 0.18f, 9.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(-0.08f, 0.78f, -0.04f), new Vector3(0.56f, 0.16f, 0.48f), 1, 0.14f, 12.0f, true);

            bp.AddPart("Rock_Body", "", rock.BuildMesh("Env_MossRock_Body"), "forest_rock", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Rock_Moss", "", moss.BuildMesh("Env_MossRock_Moss"), "moss", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMushroomLog()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_MushroomLog" };
            ProceduralMeshBuilder bark = new ProceduralMeshBuilder();
            ProceduralMeshBuilder heart = new ProceduralMeshBuilder();
            ProceduralMeshBuilder fungi = new ProceduralMeshBuilder();
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();

            bark.PushTransform(Vector3.zero, Quaternion.Euler(0.0f, 0.0f, -90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(bark, new Vector3(0.0f, -0.82f, 0.0f), 0.28f, 0.24f, 1.64f, 8, true, false, false);
            bark.PopMatrix();
            ProceduralGeometryPrimitives.AddBox(bark, new Vector3(0.0f, 0.24f, 0.0f), new Vector3(1.50f, 0.36f, 0.42f));

            heart.PushTransform(new Vector3(-0.82f, 0.24f, 0.0f), Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(heart, Vector3.zero, 0.24f, 0.24f, 0.04f, 8, true);
            heart.PopMatrix();
            heart.PushTransform(new Vector3(0.82f, 0.24f, 0.0f), Quaternion.Euler(0.0f, 0.0f, -90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(heart, Vector3.zero, 0.22f, 0.22f, 0.04f, 8, true);
            heart.PopMatrix();

            Vector3[] fungiPos =
            {
                new Vector3(-0.35f, 0.36f, 0.24f),
                new Vector3(-0.18f, 0.28f, 0.26f),
                new Vector3(0.28f, 0.38f, 0.24f),
                new Vector3(0.10f, 0.30f, -0.25f),
                new Vector3(-0.42f, 0.32f, -0.24f)
            };
            Vector2[] shelfProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.20f, 0.0f),
                new Vector2(0.22f, 0.04f),
                new Vector2(0.10f, 0.07f),
                new Vector2(0.0f, 0.07f)
            };
            for (int f = 0; f < fungiPos.Length; f++)
            {
                float sc = 0.78f + (f % 3) * 0.22f;
                float yaw = fungiPos[f].z > 0 ? 0.0f : 180.0f;
                fungi.PushTransform(fungiPos[f], Quaternion.Euler(0.0f, yaw, 0.0f), Vector3.one * sc);
                ProceduralGeometryPrimitives.AddLathe(fungi, shelfProf, 6, true, false, false, 0, null, Mathf.PI);
                fungi.PopMatrix();
            }

            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.05f, 0.45f, 0.04f), new Vector3(0.32f, 0.12f, 0.20f), 1, 0.12f, 5.0f, true);

            bp.AddPart("Log_Bark", "", bark.BuildMesh("Env_MushroomLog_Bark"), "pine_bark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Log_Heart", "", heart.BuildMesh("Env_MushroomLog_Heart"), "wood_heart", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Log_Fungi", "", fungi.BuildMesh("Env_MushroomLog_Fungi"), "bracket_fungus", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Log_Moss", "", moss.BuildMesh("Env_MushroomLog_Moss"), "moss", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildSlimeSporePatch()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_SlimeSporePatch" };
            ProceduralMeshBuilder ground = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stems = new ProceduralMeshBuilder();
            ProceduralMeshBuilder caps = new ProceduralMeshBuilder();
            ProceduralMeshBuilder spots = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddPrism(ground, new Vector3(0.0f, -0.04f, 0.0f), 2.45f, 1.95f, 0.14f, 10, true);

            Vector2[] capProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.82f, 0.0f),
                new Vector2(0.95f, 0.16f),
                new Vector2(0.70f, 0.48f),
                new Vector2(0.32f, 0.64f),
                new Vector2(0.0f, 0.68f)
            };

            Vector3[] bases =
            {
                new Vector3(0.0f, 0.06f, 0.0f),
                new Vector3(-1.15f, 0.06f, 0.65f),
                new Vector3(1.10f, 0.06f, -0.55f),
                new Vector3(-0.65f, 0.06f, -1.05f)
            };
            Vector3[] tops =
            {
                new Vector3(0.18f, 2.35f, 0.10f),
                new Vector3(-1.35f, 1.45f, 0.78f),
                new Vector3(1.26f, 1.62f, -0.68f),
                new Vector3(-0.72f, 0.92f, -1.12f)
            };
            float[] scales = { 1.15f, 0.72f, 0.80f, 0.48f };

            for (int i = 0; i < bases.Length; i++)
            {
                Vector3 p0 = bases[i];
                Vector3 p3 = tops[i];
                Vector3 p1 = Vector3.Lerp(p0, p3, 0.35f) + new Vector3(-0.18f * scales[i], 0.1f, 0.12f * scales[i]);
                Vector3 p2 = Vector3.Lerp(p0, p3, 0.72f) + new Vector3(0.14f * scales[i], 0.05f, -0.08f * scales[i]);
                ProceduralGeometryPrimitives.AddBezierTube(stems, p0, p1, p2, p3, 0.24f * scales[i], 0.13f * scales[i], 8, 7, true);

                caps.PushTransform(p3, Quaternion.Euler(0.0f, i * 42.0f, 0.0f), Vector3.one * scales[i]);
                ProceduralGeometryPrimitives.AddLathe(caps, capProf, 9, true);
                caps.PopMatrix();

                for (int sp = 0; sp < 4; sp++)
                {
                    float a = (sp * 90.0f + i * 35.0f) * Mathf.Deg2Rad;
                    Vector3 spotP = p3 + new Vector3(Mathf.Cos(a) * 0.52f * scales[i], 0.42f * scales[i], Mathf.Sin(a) * 0.52f * scales[i]);
                    ProceduralGeometryPrimitives.AddIcosphere(spots, spotP, Vector3.one * (0.10f * scales[i]), 0, 0.0f, 0.0f, true);
                }
            }

            bp.AddPart("Patch_Mound", "", ground.BuildMesh("Env_SlimeSporePatch_Mound"), "mire_ground", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Patch_Stems", "", stems.BuildMesh("Env_SlimeSporePatch_Stems"), "mushroom_stem", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Patch_Caps", "", caps.BuildMesh("Env_SlimeSporePatch_Caps"), "spore_cap", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Patch_Spots", "", spots.BuildMesh("Env_SlimeSporePatch_Spots"), "moon_spots", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildWolfDenRocks()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Env_WolfDenRocks" };
            ProceduralMeshBuilder rock = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder bone = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(0.0f, 1.35f, -2.15f), new Vector3(1.85f, 1.45f, 0.92f), 1, 0.24f, 1.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(stone, new Vector3(-2.05f, 1.05f, -0.45f), new Vector3(0.82f, 1.15f, 1.25f), 1, 0.24f, 5.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(stone, new Vector3(2.05f, 1.05f, -0.45f), new Vector3(0.82f, 1.15f, 1.25f), 1, 0.24f, 8.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(-1.35f, 0.85f, -1.65f), new Vector3(0.95f, 0.95f, 0.85f), 1, 0.22f, 13.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(1.35f, 0.85f, -1.65f), new Vector3(0.95f, 0.95f, 0.85f), 1, 0.22f, 17.0f, true);

            for (int s = 0; s < 5; s++)
            {
                float x = (s - 2) * 0.72f;
                stone.PushTransform(new Vector3(x, 1.95f, -2.05f), Quaternion.Euler(-18.0f, s * 22.0f, (s - 2) * 9.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddCone(stone, Vector3.zero, 0.42f, 1.35f + (s % 2) * 0.45f, 5, true);
                stone.PopMatrix();
            }

            bone.PushTransform(new Vector3(0.45f, 0.12f, 0.45f), Quaternion.Euler(0.0f, 38.0f, 90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddCylinder(bone, Vector3.zero, 0.05f, 0.56f, 6, true);
            bone.PopMatrix();
            bone.PushTransform(new Vector3(-0.32f, 0.10f, 0.75f), Quaternion.Euler(0.0f, -24.0f, 90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddCylinder(bone, Vector3.zero, 0.04f, 0.44f, 6, true);
            bone.PopMatrix();

            bp.AddPart("Den_RocksOuter", "", rock.BuildMesh("Env_WolfDenRocks_Outer"), "forest_rock", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Den_RocksInner", "", stone.BuildMesh("Env_WolfDenRocks_Inner"), "cave_stone", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Den_Bones", "", bone.BuildMesh("Env_WolfDenRocks_Bones"), "parchment", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildOreVein()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Node_OreVein" };
            ProceduralMeshBuilder rock = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crystals = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(0.0f, 0.34f, 0.0f), new Vector3(0.74f, 0.52f, 0.66f), 1, 0.20f, 21.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(rock, new Vector3(-0.44f, 0.18f, 0.28f), new Vector3(0.36f, 0.28f, 0.34f), 1, 0.18f, 29.0f, true);

            Vector3[] cPos =
            {
                new Vector3(0.05f, 0.56f, 0.04f),
                new Vector3(-0.24f, 0.46f, 0.22f),
                new Vector3(0.28f, 0.42f, 0.18f),
                new Vector3(0.16f, 0.48f, -0.22f),
                new Vector3(-0.18f, 0.40f, -0.20f),
                new Vector3(0.0f, 0.62f, -0.05f)
            };
            Vector3[] cRot =
            {
                new Vector3(8.0f, 15.0f, -12.0f),
                new Vector3(24.0f, 55.0f, 26.0f),
                new Vector3(18.0f, -35.0f, -28.0f),
                new Vector3(-24.0f, 25.0f, -18.0f),
                new Vector3(-20.0f, -45.0f, 22.0f),
                new Vector3(4.0f, 70.0f, 6.0f)
            };
            float[] cH = { 0.58f, 0.46f, 0.44f, 0.48f, 0.38f, 0.68f };
            float[] cR = { 0.13f, 0.11f, 0.10f, 0.11f, 0.09f, 0.14f };

            for (int i = 0; i < cPos.Length; i++)
            {
                crystals.PushTransform(cPos[i], Quaternion.Euler(cRot[i]), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(crystals, Vector3.zero, cR[i], cR[i] * 0.78f, cH[i], 6, true, true, false);
                ProceduralGeometryPrimitives.AddCone(crystals, new Vector3(0.0f, cH[i], 0.0f), cR[i] * 0.78f, cR[i] * 1.9f, 6, true);
                crystals.PopMatrix();
            }

            bp.AddPart("OreVein_Rock", "", rock.BuildMesh("Node_OreVein_Rock"), "cave_stone", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("OreVein_Crystals", "", crystals.BuildMesh("Node_OreVein_Crystals"), "ore_quartz", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }
    }
}
