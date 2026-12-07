using UnityEngine;

namespace AlchemyForest.Procedural
{
    public static class ProceduralPropFactory
    {
        public static ProceduralModelBlueprint Build(string assetName)
        {
            switch (assetName)
            {
                case "Prop_AblutionBasin": return BuildAblutionBasin();
                case "Prop_AlchemistStaffBlade": return BuildStaffBlade();
                case "Prop_AlchemyTable": return BuildAlchemyTable();
                case "Prop_AlembicStill": return BuildAlembicStill();
                case "Prop_BiomeSignpost": return BuildBiomeSignpost();
                case "Prop_Cauldron": return BuildCauldron();
                case "Prop_CrucibleFurnace": return BuildCrucibleFurnace();
                case "Prop_CrystallizerPress": return BuildCrystallizerPress();
                case "Prop_HutDoor": return BuildHutDoor();
                case "Prop_LanternPost": return BuildLanternPost();
                case "Prop_MacerationRack": return BuildMacerationRack();
                case "Prop_MerchantCart": return BuildMerchantCart();
                case "Prop_MineCart": return BuildMineCart();
                case "Prop_SteppingStone": return BuildSteppingStone();
                case "Prop_ThrownPotion": return BuildThrownPotion();
                default: return null;
            }
        }

        private static ProceduralModelBlueprint BuildAblutionBasin()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_AblutionBasin" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder copper = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder water = new ProceduralMeshBuilder();

            float[,] legOffsets = { { -0.34f, -0.34f }, { 0.34f, -0.34f }, { -0.34f, 0.34f }, { 0.34f, 0.34f } };
            for (int i = 0; i < 4; i++)
            {
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(legOffsets[i, 0], 0.25f, legOffsets[i, 1]), new Vector3(0.09f, 0.50f, 0.09f));
            }
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.52f, 0.0f), new Vector3(0.84f, 0.07f, 0.84f));

            Vector2[] basinProf =
            {
                new Vector2(0.0f, 0.55f),
                new Vector2(0.26f, 0.55f),
                new Vector2(0.42f, 0.68f),
                new Vector2(0.48f, 0.88f),
                new Vector2(0.40f, 0.88f),
                new Vector2(0.35f, 0.72f),
                new Vector2(0.22f, 0.62f),
                new Vector2(0.0f, 0.62f)
            };
            ProceduralGeometryPrimitives.AddLathe(stone, basinProf, 10, true);

            ProceduralGeometryPrimitives.AddBezierTube(
                copper,
                new Vector3(0.0f, 0.82f, -0.42f),
                new Vector3(0.0f, 1.24f, -0.42f),
                new Vector3(0.0f, 1.32f, -0.14f),
                new Vector3(0.0f, 1.06f, -0.08f),
                0.042f,
                0.034f,
                9,
                7,
                true
            );
            brass.PushTransform(new Vector3(0.08f, 1.05f, -0.36f), Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddTorus(brass, Vector3.zero, 0.07f, 0.018f, 8, 5, true);
            brass.PopMatrix();

            Vector2[] waterProf =
            {
                new Vector2(0.0f, 0.78f),
                new Vector2(0.37f, 0.78f)
            };
            ProceduralGeometryPrimitives.AddLathe(water, waterProf, 12, false);

            bp.AddPart("Basin_Stand", "", wood.BuildMesh("Prop_AblutionBasin_Stand"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Basin_Bowl", "", stone.BuildMesh("Prop_AblutionBasin_Bowl"), "stone_wall", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Basin_Faucet", "", copper.BuildMesh("Prop_AblutionBasin_Faucet"), "copper", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Basin_Valve", "", brass.BuildMesh("Prop_AblutionBasin_Valve"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Basin_Liquid", "", water.BuildMesh("Prop_AblutionBasin_Liquid"), "basin_water", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            return bp;
        }

        private static ProceduralModelBlueprint BuildStaffBlade()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_AlchemistStaffBlade" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder leather = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crystal = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddCylinder(wood, new Vector3(0.0f, -0.02f, 0.0f), 0.026f, 0.78f, 8, true);
            for (int g = 0; g < 5; g++)
            {
                ProceduralGeometryPrimitives.AddCylinder(leather, new Vector3(0.0f, -0.10f + g * 0.055f, 0.0f), 0.032f, 0.042f, 8, true);
            }

            ProceduralGeometryPrimitives.AddPrism(brass, new Vector3(0.0f, 0.35f, 0.0f), 0.032f, 0.068f, 0.06f, 6, true);
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(0.0f, 0.42f, 0.0f), new Vector3(0.28f, 0.045f, 0.06f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(-0.14f, 0.45f, 0.0f), new Vector3(0.06f, 0.04f, 0.06f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(0.14f, 0.45f, 0.0f), new Vector3(0.06f, 0.04f, 0.06f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(-0.02f, 0.62f, 0.0f), new Vector3(0.035f, 0.36f, 0.038f));

            ProceduralGeometryPrimitives.AddPrism(brass, new Vector3(0.0f, -0.44f, 0.0f), 0.045f, 0.028f, 0.06f, 6, true);
            ProceduralGeometryPrimitives.AddCone(crystal, new Vector3(0.0f, -0.44f, 0.0f), 0.032f, -0.09f, 6, true);
            crystal.PushTransform(new Vector3(0.0f, 0.46f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(crystal, new Vector3(0.0f, -0.04f, 0.0f), 0.042f, 0.042f, 0.08f, 6, true);
            ProceduralGeometryPrimitives.AddCone(crystal, new Vector3(0.0f, 0.04f, 0.0f), 0.042f, 0.06f, 6, true);
            crystal.PopMatrix();

            Vector2[] bladePoly =
            {
                new Vector2(0.0f, 0.46f),
                new Vector2(0.055f, 0.56f),
                new Vector2(0.068f, 0.72f),
                new Vector2(0.038f, 0.84f),
                new Vector2(0.0f, 0.90f),
                new Vector2(-0.014f, 0.46f)
            };
            ProceduralGeometryPrimitives.AddExtrudedPolygon(iron, bladePoly, 0.026f);

            bp.AddPart("Staff_Wood", "", wood.BuildMesh("Prop_Staff_Wood"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Staff_Grip", "", leather.BuildMesh("Prop_Staff_Grip"), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Staff_Brass", "", brass.BuildMesh("Prop_Staff_Brass"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Staff_Blade", "", iron.BuildMesh("Prop_Staff_Blade"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Staff_Crystal", "", crystal.BuildMesh("Prop_Staff_Crystal"), "rune_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildAlchemyTable()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_AlchemyTable" };
            ProceduralMeshBuilder woodDark = new ProceduralMeshBuilder();
            ProceduralMeshBuilder woodWarm = new ProceduralMeshBuilder();
            ProceduralMeshBuilder leather = new ProceduralMeshBuilder();
            ProceduralMeshBuilder parchment = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ceramic = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();

            float[,] legs = { { -0.64f, -0.30f }, { 0.64f, -0.30f }, { -0.64f, 0.30f }, { 0.64f, 0.30f } };
            for (int i = 0; i < 4; i++)
            {
                ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(legs[i, 0], 0.38f, legs[i, 1]), new Vector3(0.09f, 0.76f, 0.09f));
            }
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 0.22f, 0.0f), new Vector3(1.26f, 0.05f, 0.56f));

            for (int p = 0; p < 3; p++)
            {
                float pz = -0.24f + p * 0.24f;
                ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 0.795f, pz), new Vector3(1.48f, 0.07f, 0.225f));
            }

            ProceduralGeometryPrimitives.AddBox(leather, new Vector3(-0.18f, 0.84f, -0.06f), new Vector3(0.56f, 0.02f, 0.42f));

            Vector3[,] pageCp = new Vector3[3, 3];
            pageCp[0, 0] = new Vector3(-0.22f, 0.02f, -0.14f);
            pageCp[0, 1] = new Vector3(-0.22f, 0.02f, 0.0f);
            pageCp[0, 2] = new Vector3(-0.22f, 0.02f, 0.14f);
            pageCp[1, 0] = new Vector3(0.0f, 0.06f, -0.14f);
            pageCp[1, 1] = new Vector3(0.0f, 0.00f, 0.0f);
            pageCp[1, 2] = new Vector3(0.0f, 0.06f, 0.14f);
            pageCp[2, 0] = new Vector3(0.22f, 0.02f, -0.14f);
            pageCp[2, 1] = new Vector3(0.22f, 0.02f, 0.0f);
            pageCp[2, 2] = new Vector3(0.22f, 0.02f, 0.14f);
            parchment.PushTransform(new Vector3(-0.18f, 0.85f, -0.06f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddBezierPatch(parchment, pageCp, 4, 3, true, true);
            parchment.PopMatrix();

            Vector2[] mortarProf =
            {
                new Vector2(0.0f, 0.83f),
                new Vector2(0.07f, 0.83f),
                new Vector2(0.12f, 0.90f),
                new Vector2(0.13f, 0.98f),
                new Vector2(0.105f, 0.98f),
                new Vector2(0.095f, 0.90f),
                new Vector2(0.0f, 0.87f)
            };
            ceramic.PushTransform(new Vector3(-0.52f, 0.0f, 0.10f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddLathe(ceramic, mortarProf, 9, true);
            ceramic.PopMatrix();

            brass.PushTransform(new Vector3(-0.49f, 0.99f, 0.10f), Quaternion.Euler(14.0f, 0.0f, -24.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(brass, new Vector3(0.0f, -0.08f, 0.0f), 0.024f, 0.016f, 0.18f, 6, true);
            brass.PopMatrix();

            bp.AddPart("Table_Legs", "", woodDark.BuildMesh("Prop_AlchemyTable_Legs"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Table_Top", "", woodWarm.BuildMesh("Prop_AlchemyTable_Top"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Table_Mat", "", leather.BuildMesh("Prop_AlchemyTable_Mat"), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Table_Book", "", parchment.BuildMesh("Prop_AlchemyTable_Book"), "parchment", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Table_Mortar", "", ceramic.BuildMesh("Prop_AlchemyTable_Mortar"), "ceramic", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Table_Pestle", "", brass.BuildMesh("Prop_AlchemyTable_Pestle"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildAlembicStill()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_AlembicStill" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder copper = new ProceduralMeshBuilder();
            ProceduralMeshBuilder glass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder liquid = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ember = new ProceduralMeshBuilder();

            float[,] legs = { { -0.48f, -0.26f }, { 0.48f, -0.26f }, { -0.48f, 0.26f }, { 0.48f, 0.26f } };
            for (int i = 0; i < 4; i++)
            {
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(legs[i, 0], 0.32f, legs[i, 1]), new Vector3(0.08f, 0.64f, 0.08f));
            }
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.65f, 0.0f), new Vector3(1.14f, 0.06f, 0.66f));

            Vector3 boilerCenter = new Vector3(-0.22f, 0.68f, 0.0f);
            for (int l = 0; l < 3; l++)
            {
                float a = l * 120.0f * Mathf.Deg2Rad;
                iron.PushTransform(boilerCenter + new Vector3(Mathf.Cos(a) * 0.14f, 0.08f, Mathf.Sin(a) * 0.14f), Quaternion.identity, Vector3.one);
                ProceduralGeometryPrimitives.AddCylinder(iron, Vector3.zero, 0.018f, 0.18f, 6, true);
                iron.PopMatrix();
            }
            iron.PushTransform(boilerCenter + new Vector3(0.0f, 0.16f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddTorus(iron, Vector3.zero, 0.15f, 0.018f, 10, 5, true);
            iron.PopMatrix();
            ProceduralGeometryPrimitives.AddIcosphere(ember, boilerCenter + new Vector3(0.0f, 0.06f, 0.0f), new Vector3(0.07f, 0.05f, 0.07f), 0, 0.0f, 0.0f, true);

            Vector2[] boilerProf =
            {
                new Vector2(0.0f, 0.16f),
                new Vector2(0.14f, 0.17f),
                new Vector2(0.22f, 0.30f),
                new Vector2(0.20f, 0.46f),
                new Vector2(0.10f, 0.56f),
                new Vector2(0.16f, 0.66f),
                new Vector2(0.12f, 0.78f),
                new Vector2(0.0f, 0.82f)
            };
            copper.PushTransform(boilerCenter, Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddLathe(copper, boilerProf, 10, true);
            copper.PopMatrix();

            ProceduralGeometryPrimitives.AddBezierTube(
                copper,
                boilerCenter + new Vector3(0.08f, 0.78f, 0.0f),
                boilerCenter + new Vector3(0.26f, 0.94f, 0.0f),
                new Vector3(0.28f, 0.66f, 0.0f),
                new Vector3(0.32f, 0.96f, 0.0f),
                0.032f,
                0.022f,
                10,
                7,
                true
            );

            Vector3 recBase = new Vector3(0.32f, 0.68f, 0.0f);
            Vector2[] flaskProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.09f, 0.0f),
                new Vector2(0.15f, 0.10f),
                new Vector2(0.14f, 0.21f),
                new Vector2(0.055f, 0.28f),
                new Vector2(0.055f, 0.34f),
                new Vector2(0.042f, 0.34f),
                new Vector2(0.042f, 0.27f),
                new Vector2(0.12f, 0.20f),
                new Vector2(0.13f, 0.10f),
                new Vector2(0.07f, 0.02f),
                new Vector2(0.0f, 0.02f)
            };
            glass.PushTransform(recBase, Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddLathe(glass, flaskProf, 10, true);
            glass.PopMatrix();

            Vector2[] liqProf =
            {
                new Vector2(0.0f, 0.03f),
                new Vector2(0.07f, 0.03f),
                new Vector2(0.12f, 0.10f),
                new Vector2(0.11f, 0.16f),
                new Vector2(0.0f, 0.16f)
            };
            liquid.PushTransform(recBase, Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddLathe(liquid, liqProf, 10, true);
            liquid.PopMatrix();

            bp.AddPart("Alembic_Desk", "", wood.BuildMesh("Prop_AlembicStill_Desk"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Alembic_Tripod", "", iron.BuildMesh("Prop_AlembicStill_Tripod"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Alembic_Copper", "", copper.BuildMesh("Prop_AlembicStill_Copper"), "copper", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Alembic_Glass", "", glass.BuildMesh("Prop_AlembicStill_Glass"), "alch_glass", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bp.AddPart("Alembic_Liquid", "", liquid.BuildMesh("Prop_AlembicStill_Liquid"), "potion_aqua", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bp.AddPart("Alembic_Burner", "", ember.BuildMesh("Prop_AlembicStill_Burner"), "ember_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildBiomeSignpost()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_BiomeSignpost" };
            ProceduralMeshBuilder post = new ProceduralMeshBuilder();
            ProceduralMeshBuilder boards = new ProceduralMeshBuilder();
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddPrism(stone, Vector3.zero, 0.24f, 0.18f, 0.18f, 7, true);
            ProceduralGeometryPrimitives.AddPrism(post, new Vector3(0.0f, 0.12f, 0.0f), 0.10f, 0.08f, 1.96f, 6, true);

            Vector2[] arrowPoly =
            {
                new Vector2(-0.42f, -0.11f),
                new Vector2(0.24f, -0.11f),
                new Vector2(0.46f, 0.0f),
                new Vector2(0.24f, 0.11f),
                new Vector2(-0.42f, 0.11f)
            };
            float[] heights = { 1.76f, 1.46f, 1.16f };
            float[] yaws = { 18.0f, -155.0f, 88.0f };
            for (int i = 0; i < 3; i++)
            {
                boards.PushTransform(new Vector3(0.0f, heights[i], 0.0f), Quaternion.Euler(0.0f, yaws[i], 0.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddExtrudedPolygon(boards, arrowPoly, 0.06f);
                boards.PopMatrix();
                ProceduralGeometryPrimitives.AddIcosphere(brass, new Vector3(0.0f, heights[i], 0.0f) + Quaternion.Euler(0.0f, yaws[i], 0.0f) * new Vector3(0.0f, 0.0f, 0.05f), Vector3.one * 0.025f, 0, 0.0f, 0.0f, true);
            }

            bp.AddPart("Sign_Stone", "", stone.BuildMesh("Prop_Signpost_Stone"), "forest_rock", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Sign_Post", "", post.BuildMesh("Prop_Signpost_Post"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Sign_Boards", "", boards.BuildMesh("Prop_Signpost_Boards"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Sign_Rivets", "", brass.BuildMesh("Prop_Signpost_Rivets"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildCauldron()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_Cauldron" };
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder rune = new ProceduralMeshBuilder();
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ember = new ProceduralMeshBuilder();
            ProceduralMeshBuilder liquid = new ProceduralMeshBuilder();

            Vector2[] potProf =
            {
                new Vector2(0.0f, 0.16f),
                new Vector2(0.32f, 0.18f),
                new Vector2(0.56f, 0.34f),
                new Vector2(0.64f, 0.56f),
                new Vector2(0.50f, 0.80f),
                new Vector2(0.58f, 0.88f),
                new Vector2(0.58f, 0.94f),
                new Vector2(0.46f, 0.94f),
                new Vector2(0.44f, 0.84f),
                new Vector2(0.54f, 0.56f),
                new Vector2(0.44f, 0.34f),
                new Vector2(0.0f, 0.24f)
            };
            ProceduralGeometryPrimitives.AddLathe(iron, potProf, 10, true);

            for (int l = 0; l < 3; l++)
            {
                float a = (l * 120.0f + 30.0f) * Mathf.Deg2Rad;
                iron.PushTransform(new Vector3(Mathf.Cos(a) * 0.42f, 0.0f, Mathf.Sin(a) * 0.42f), Quaternion.Euler(0.0f, -l * 120.0f - 30.0f, -14.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(iron, Vector3.zero, 0.055f, 0.085f, 0.28f, 6, true);
                iron.PopMatrix();
            }

            ProceduralGeometryPrimitives.AddTorus(brass, new Vector3(0.0f, 0.78f, 0.0f), 0.525f, 0.028f, 10, 6, true);
            for (int side = -1; side <= 1; side += 2)
            {
                brass.PushTransform(new Vector3(side * 0.60f, 0.68f, 0.0f), Quaternion.identity, Vector3.one);
                ProceduralGeometryPrimitives.AddBox(brass, Vector3.zero, new Vector3(0.08f, 0.10f, 0.10f));
                brass.PopMatrix();
                iron.PushTransform(new Vector3(side * 0.64f, 0.60f, 0.0f), Quaternion.Euler(0.0f, 90.0f, 18.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddTorus(iron, Vector3.zero, 0.10f, 0.024f, 8, 5, true);
                iron.PopMatrix();
            }

            rune.PushTransform(new Vector3(0.0f, 0.54f, -0.63f), Quaternion.Euler(90.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(rune, Vector3.zero, 0.10f, 0.09f, 0.06f, 6, true);
            rune.PopMatrix();

            for (int w = 0; w < 3; w++)
            {
                wood.PushTransform(new Vector3(0.0f, 0.05f, 0.0f), Quaternion.Euler(0.0f, w * 58.0f, 90.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddCylinder(wood, Vector3.zero, 0.055f, 0.68f, 6, true);
                wood.PopMatrix();
            }
            ProceduralGeometryPrimitives.AddIcosphere(ember, new Vector3(0.0f, 0.08f, 0.0f), new Vector3(0.18f, 0.09f, 0.18f), 0, 0.0f, 0.0f, true);

            Vector2[] brewProf =
            {
                new Vector2(0.0f, 0.78f),
                new Vector2(0.24f, 0.79f),
                new Vector2(0.49f, 0.78f)
            };
            ProceduralGeometryPrimitives.AddLathe(liquid, brewProf, 12, false);

            bp.AddPart("Cauldron_Body", "", iron.BuildMesh("Prop_Cauldron_Body"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cauldron_Trim", "", brass.BuildMesh("Prop_Cauldron_Trim"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cauldron_Rune", "", rune.BuildMesh("Prop_Cauldron_Rune"), "rune_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cauldron_Logs", "", wood.BuildMesh("Prop_Cauldron_Logs"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cauldron_Embers", "", ember.BuildMesh("Prop_Cauldron_Embers"), "ember_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cauldron_Liquid", "", liquid.BuildMesh("Prop_Cauldron_Liquid"), "cauldron_brew", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            return bp;
        }

        private static ProceduralModelBlueprint BuildCrucibleFurnace()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_CrucibleFurnace" };
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ceramic = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ember = new ProceduralMeshBuilder();
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder leather = new ProceduralMeshBuilder();

            Vector2[] furnProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.48f, 0.0f),
                new Vector2(0.46f, 0.45f),
                new Vector2(0.38f, 0.80f),
                new Vector2(0.42f, 0.88f),
                new Vector2(0.32f, 0.88f),
                new Vector2(0.30f, 0.70f),
                new Vector2(0.0f, 0.70f)
            };
            ProceduralGeometryPrimitives.AddLathe(iron, furnProf, 10, true);
            ProceduralGeometryPrimitives.AddPrism(iron, new Vector3(0.0f, 0.72f, -0.36f), 0.11f, 0.09f, 0.78f, 7, true);

            Vector2[] bowlProf =
            {
                new Vector2(0.0f, 0.72f),
                new Vector2(0.22f, 0.72f),
                new Vector2(0.32f, 0.96f),
                new Vector2(0.34f, 1.10f),
                new Vector2(0.28f, 1.10f),
                new Vector2(0.26f, 0.96f),
                new Vector2(0.18f, 0.78f),
                new Vector2(0.0f, 0.78f)
            };
            ProceduralGeometryPrimitives.AddLathe(ceramic, bowlProf, 10, true);

            ProceduralGeometryPrimitives.AddBeveledBox(ember, new Vector3(0.0f, 0.30f, 0.42f), new Vector3(0.26f, 0.18f, 0.12f), 0.03f);

            wood.PushTransform(new Vector3(-0.62f, 0.10f, 0.08f), Quaternion.Euler(0.0f, 15.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, -0.02f, 0.0f), new Vector3(0.34f, 0.06f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.10f, 0.0f), new Vector3(0.34f, 0.06f, 0.24f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(-0.22f, 0.09f, 0.0f), new Vector3(0.14f, 0.05f, 0.06f));
            ProceduralGeometryPrimitives.AddBox(leather, new Vector3(0.0f, 0.04f, 0.0f), new Vector3(0.28f, 0.10f, 0.20f));
            wood.PopMatrix();

            bp.AddPart("Furnace_Iron", "", iron.BuildMesh("Prop_CrucibleFurnace_Iron"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Furnace_Crucible", "", ceramic.BuildMesh("Prop_CrucibleFurnace_Bowl"), "ceramic", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Furnace_Embers", "", ember.BuildMesh("Prop_CrucibleFurnace_Embers"), "ember_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Furnace_BellowsWood", "", wood.BuildMesh("Prop_CrucibleFurnace_Wood"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Furnace_BellowsLeather", "", leather.BuildMesh("Prop_CrucibleFurnace_Leather"), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildCrystallizerPress()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_CrystallizerPress" };
            ProceduralMeshBuilder obsidian = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crystal = new ProceduralMeshBuilder();
            ProceduralMeshBuilder shards = new ProceduralMeshBuilder();

            Vector2[] pedProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.58f, 0.0f),
                new Vector2(0.58f, 0.14f),
                new Vector2(0.46f, 0.24f),
                new Vector2(0.36f, 0.34f),
                new Vector2(0.32f, 0.74f),
                new Vector2(0.48f, 0.84f),
                new Vector2(0.48f, 0.94f),
                new Vector2(0.0f, 0.94f)
            };
            ProceduralGeometryPrimitives.AddLathe(obsidian, pedProf, 8, true);

            ProceduralGeometryPrimitives.AddPrism(brass, new Vector3(0.0f, 0.94f, 0.0f), 0.44f, 0.44f, 0.055f, 8, true);
            ProceduralGeometryPrimitives.AddTorus(brass, new Vector3(0.0f, 0.16f, 0.0f), 0.50f, 0.022f, 12, 6, true);
            ProceduralGeometryPrimitives.AddTorus(brass, new Vector3(0.0f, 0.96f, 0.0f), 0.42f, 0.024f, 12, 6, true);
            for (int p = 0; p < 4; p++)
            {
                float a = (p * 90.0f + 45.0f) * Mathf.Deg2Rad;
                Vector3 prongPos = new Vector3(Mathf.Cos(a) * 0.22f, 1.06f, Mathf.Sin(a) * 0.22f);
                brass.PushTransform(prongPos, Quaternion.Euler(0.0f, -p * 90.0f - 45.0f, 22.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddBeveledBox(brass, Vector3.zero, new Vector3(0.045f, 0.22f, 0.045f), 0.01f);
                brass.PopMatrix();
            }

            ProceduralGeometryPrimitives.AddBezierTube(
                brass,
                new Vector3(-0.38f, 0.98f, 0.0f),
                new Vector3(-0.44f, 1.56f, 0.0f),
                new Vector3(-0.28f, 1.88f, 0.0f),
                new Vector3(0.0f, 1.88f, 0.0f),
                0.048f,
                0.040f,
                10,
                7,
                true
            );
            ProceduralGeometryPrimitives.AddBezierTube(
                brass,
                new Vector3(0.38f, 0.98f, 0.0f),
                new Vector3(0.44f, 1.56f, 0.0f),
                new Vector3(0.28f, 1.88f, 0.0f),
                new Vector3(0.0f, 1.88f, 0.0f),
                0.048f,
                0.040f,
                10,
                7,
                true
            );
            ProceduralGeometryPrimitives.AddCylinder(brass, new Vector3(0.0f, 1.84f, 0.0f), 0.040f, 0.44f, 10, true);
            ProceduralGeometryPrimitives.AddTorus(brass, new Vector3(0.0f, 2.08f, 0.0f), 0.26f, 0.028f, 14, 6, true);
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(0.0f, 2.08f, 0.0f), new Vector3(0.50f, 0.036f, 0.036f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(0.0f, 2.08f, 0.0f), new Vector3(0.036f, 0.036f, 0.50f));

            ProceduralGeometryPrimitives.AddCone(crystal, Vector3.zero, 0.16f, 0.34f, 6, true);
            ProceduralGeometryPrimitives.AddCone(crystal, Vector3.zero, 0.16f, -0.24f, 6, true);

            for (int s = 0; s < 3; s++)
            {
                float ang = s * 120.0f * Mathf.Deg2Rad;
                Vector3 sp = new Vector3(Mathf.Cos(ang) * 0.35f, (s - 1) * 0.06f, Mathf.Sin(ang) * 0.35f);
                shards.PushTransform(sp, Quaternion.Euler(14.0f, -s * 120.0f, 12.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddCone(shards, Vector3.zero, 0.055f, 0.14f, 5, true);
                ProceduralGeometryPrimitives.AddCone(shards, Vector3.zero, 0.055f, -0.10f, 5, true);
                shards.PopMatrix();
            }

            bp.AddPart("Press_Pedestal", "", obsidian.BuildMesh("Prop_CrystallizerPress_Pedestal"), "obsidian", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Press_Brass", "", brass.BuildMesh("Prop_CrystallizerPress_Brass"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("CrystalCorePivot", "", new Vector3(0.0f, 1.38f, 0.0f), Quaternion.identity, Vector3.one);
            bp.AddPart("Press_Crystal", "CrystalCorePivot", crystal.BuildMesh("Prop_CrystallizerPress_Crystal"), "prism_crystal", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("OrbitShardsPivot", "", new Vector3(0.0f, 1.38f, 0.0f), Quaternion.identity, Vector3.one);
            bp.AddPart("Press_OrbitShards", "OrbitShardsPivot", shards.BuildMesh("Prop_CrystallizerPress_OrbitShards"), "prism_crystal", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildHutDoor()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_HutDoor" };
            ProceduralMeshBuilder woodWarm = new ProceduralMeshBuilder();
            ProceduralMeshBuilder woodDark = new ProceduralMeshBuilder();
            ProceduralMeshBuilder pane = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();

            float cx = -0.88f;
            for (int p = 0; p < 5; p++)
            {
                float px = -0.18f - p * 0.35f;
                ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(px, 1.23f, 0.0f), new Vector3(0.33f, 2.34f, 0.10f));
            }
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(cx, 0.10f, 0.0f), new Vector3(1.76f, 0.20f, 0.13f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(cx, 2.38f, 0.0f), new Vector3(1.76f, 0.16f, 0.13f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(cx, 1.28f, 0.0f), new Vector3(1.76f, 0.14f, 0.13f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-0.07f, 1.23f, 0.0f), new Vector3(0.14f, 2.46f, 0.13f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-1.69f, 1.23f, 0.0f), new Vector3(0.14f, 2.46f, 0.13f));

            ProceduralGeometryPrimitives.AddBox(pane, new Vector3(cx, 1.84f, 0.0f), new Vector3(0.66f, 0.62f, 0.12f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(cx, 1.84f, 0.0f), new Vector3(0.08f, 0.64f, 0.14f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(cx, 1.84f, 0.0f), new Vector3(0.68f, 0.08f, 0.14f));

            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(-0.34f, 0.56f, 0.0f), new Vector3(0.62f, 0.09f, 0.14f));
            ProceduralGeometryPrimitives.AddBox(brass, new Vector3(-0.34f, 1.98f, 0.0f), new Vector3(0.62f, 0.09f, 0.14f));
            brass.PushTransform(new Vector3(-1.46f, 1.12f, 0.08f), Quaternion.Euler(90.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddTorus(brass, Vector3.zero, 0.08f, 0.02f, 8, 5, true);
            brass.PopMatrix();
            brass.PushTransform(new Vector3(-1.46f, 1.12f, -0.08f), Quaternion.Euler(90.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddTorus(brass, Vector3.zero, 0.08f, 0.02f, 8, 5, true);
            brass.PopMatrix();

            bp.AddPart("Door_Planks", "", woodWarm.BuildMesh("Prop_HutDoor_Planks"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Door_Frame", "", woodDark.BuildMesh("Prop_HutDoor_Frame"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Door_Window", "", pane.BuildMesh("Prop_HutDoor_Window"), "lantern_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Door_Hardware", "", brass.BuildMesh("Prop_HutDoor_Hardware"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildLanternPost()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_LanternPost" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder glow = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddPrism(iron, Vector3.zero, 0.22f, 0.16f, 0.20f, 6, true);
            ProceduralGeometryPrimitives.AddPrism(wood, new Vector3(0.0f, 0.16f, 0.0f), 0.11f, 0.085f, 2.26f, 6, true);
            ProceduralGeometryPrimitives.AddBezierTube(
                wood,
                new Vector3(0.0f, 2.26f, 0.0f),
                new Vector3(0.0f, 2.66f, 0.04f),
                new Vector3(0.0f, 2.72f, 0.30f),
                new Vector3(0.0f, 2.38f, 0.30f),
                0.055f,
                0.040f,
                8,
                6,
                true
            );
            ProceduralGeometryPrimitives.AddCylinder(iron, new Vector3(0.0f, 2.30f, 0.30f), 0.022f, 0.18f, 6, true);
            ProceduralGeometryPrimitives.AddCone(iron, new Vector3(0.0f, 2.18f, 0.30f), 0.20f, 0.12f, 6, true);
            ProceduralGeometryPrimitives.AddPrism(iron, new Vector3(0.0f, 1.94f, 0.30f), 0.14f, 0.16f, 0.05f, 6, true);
            ProceduralGeometryPrimitives.AddPrism(glow, new Vector3(0.0f, 1.99f, 0.30f), 0.12f, 0.14f, 0.20f, 6, true);

            bp.AddPart("Post_Wood", "", wood.BuildMesh("Prop_LanternPost_Wood"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Post_Iron", "", iron.BuildMesh("Prop_LanternPost_Iron"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Post_Glow", "", glow.BuildMesh("Prop_LanternPost_Glow"), "lantern_glow", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMacerationRack()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_MacerationRack" };
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder glass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder cork = new ProceduralMeshBuilder();
            ProceduralMeshBuilder liquid = new ProceduralMeshBuilder();

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.60f;
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(x, 0.06f, 0.0f), new Vector3(0.12f, 0.12f, 0.44f));
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(x, 0.74f, 0.0f), new Vector3(0.10f, 1.38f, 0.10f));
                ProceduralGeometryPrimitives.AddBox(wood, new Vector3(x, 1.46f, 0.0f), new Vector3(0.13f, 0.10f, 0.13f));
            }
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.22f, 0.0f), new Vector3(1.16f, 0.06f, 0.08f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.72f, 0.0f), new Vector3(1.36f, 0.06f, 0.38f));
            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 1.32f, 0.0f), new Vector3(1.36f, 0.06f, 0.34f));

            Vector2[] jarProf =
            {
                new Vector2(0.0f, 0.75f),
                new Vector2(0.14f, 0.75f),
                new Vector2(0.16f, 0.80f),
                new Vector2(0.16f, 1.12f),
                new Vector2(0.10f, 1.22f),
                new Vector2(0.10f, 1.27f),
                new Vector2(0.08f, 1.27f),
                new Vector2(0.08f, 1.21f),
                new Vector2(0.135f, 1.11f),
                new Vector2(0.135f, 0.81f),
                new Vector2(0.11f, 0.78f),
                new Vector2(0.0f, 0.78f)
            };

            float[] jarX = { -0.38f, 0.0f, 0.38f };
            for (int j = 0; j < jarX.Length; j++)
            {
                Vector3 jPos = new Vector3(jarX[j], 0.0f, 0.0f);
                glass.PushTransform(jPos, Quaternion.identity, Vector3.one);
                ProceduralGeometryPrimitives.AddLathe(glass, jarProf, 10, true);
                glass.PopMatrix();

                ProceduralGeometryPrimitives.AddCylinder(liquid, new Vector3(jarX[j], 0.96f, 0.0f), 0.125f, 0.32f, 8, true);
                ProceduralGeometryPrimitives.AddPrism(cork, new Vector3(jarX[j], 1.24f, 0.0f), 0.075f, 0.088f, 0.08f, 8, true);
            }

            bp.AddPart("Rack_Wood", "", wood.BuildMesh("Prop_MacerationRack_Wood"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Rack_Glass", "", glass.BuildMesh("Prop_MacerationRack_Glass"), "alch_glass", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bp.AddPart("Rack_Corks", "", cork.BuildMesh("Prop_MacerationRack_Corks"), "cork", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Rack_Liquid", "", liquid.BuildMesh("Prop_MacerationRack_Liquid"), "maceration_liquid", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMerchantCart()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_MerchantCart" };
            ProceduralMeshBuilder woodWarm = new ProceduralMeshBuilder();
            ProceduralMeshBuilder woodDark = new ProceduralMeshBuilder();
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder awning = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crates = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 0.56f, 0.0f), new Vector3(2.35f, 0.20f, 1.44f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 0.90f, -0.66f), new Vector3(2.35f, 0.50f, 0.10f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(-1.12f, 0.90f, 0.0f), new Vector3(0.10f, 0.50f, 1.44f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(1.12f, 0.90f, 0.0f), new Vector3(0.10f, 0.50f, 1.44f));
            ProceduralGeometryPrimitives.AddBox(woodWarm, new Vector3(0.0f, 0.88f, 0.66f), new Vector3(2.15f, 0.10f, 0.36f));

            float[,] postXZ = { { -1.10f, -0.64f }, { 1.10f, -0.64f }, { -1.10f, 0.64f }, { 1.10f, 0.64f } };
            for (int p = 0; p < 4; p++)
            {
                ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(postXZ[p, 0], 1.45f, postXZ[p, 1]), new Vector3(0.10f, 1.78f, 0.10f));
            }
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 2.34f, -0.64f), new Vector3(2.32f, 0.10f, 0.10f));
            ProceduralGeometryPrimitives.AddBox(woodDark, new Vector3(0.0f, 2.28f, 0.64f), new Vector3(2.32f, 0.10f, 0.10f));

            Vector3[,] roofCp = new Vector3[3, 3];
            for (int iu = 0; iu < 3; iu++)
            {
                float x = (iu - 1) * 1.24f;
                for (int iv = 0; iv < 3; iv++)
                {
                    float z = (iv - 1) * 0.78f;
                    float y = iv == 1 ? 2.54f : 2.18f;
                    if (iu == 1 && iv == 1) y += 0.08f;
                    roofCp[iu, iv] = new Vector3(x, y, z);
                }
            }
            ProceduralGeometryPrimitives.AddBezierPatch(awning, roofCp, 6, 6, true, true);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 wPos = new Vector3(side * 1.24f, 0.44f, 0.0f);
                iron.PushTransform(wPos, Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddTorus(iron, Vector3.zero, 0.42f, 0.045f, 12, 5, true);
                iron.PopMatrix();
                woodDark.PushTransform(wPos, Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddCylinder(woodDark, Vector3.zero, 0.09f, 0.14f, 8, true);
                for (int sp = 0; sp < 4; sp++)
                {
                    woodDark.PushTransform(Vector3.zero, Quaternion.Euler(0.0f, sp * 45.0f, 0.0f), Vector3.one);
                    ProceduralGeometryPrimitives.AddBox(woodDark, Vector3.zero, new Vector3(0.80f, 0.05f, 0.05f));
                    woodDark.PopMatrix();
                }
                woodDark.PopMatrix();
            }

            ProceduralGeometryPrimitives.AddBox(crates, new Vector3(-0.62f, 0.90f, -0.22f), new Vector3(0.56f, 0.46f, 0.46f));
            ProceduralGeometryPrimitives.AddBox(crates, new Vector3(0.45f, 0.88f, -0.26f), new Vector3(0.48f, 0.42f, 0.42f));

            Vector3 scalePos = new Vector3(0.56f, 0.93f, 0.66f);
            ProceduralGeometryPrimitives.AddPrism(brass, scalePos, 0.08f, 0.06f, 0.04f, 6, true);
            ProceduralGeometryPrimitives.AddCylinder(brass, scalePos + new Vector3(0.0f, 0.18f, 0.0f), 0.016f, 0.30f, 6, true);
            ProceduralGeometryPrimitives.AddBox(brass, scalePos + new Vector3(0.0f, 0.32f, 0.0f), new Vector3(0.26f, 0.02f, 0.02f));
            ProceduralGeometryPrimitives.AddPrism(brass, scalePos + new Vector3(-0.12f, 0.22f, 0.0f), 0.07f, 0.05f, 0.02f, 6, true);
            ProceduralGeometryPrimitives.AddPrism(brass, scalePos + new Vector3(0.12f, 0.22f, 0.0f), 0.07f, 0.05f, 0.02f, 6, true);

            bp.AddPart("Cart_Deck", "", woodWarm.BuildMesh("Prop_MerchantCart_Deck"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cart_Frame", "", woodDark.BuildMesh("Prop_MerchantCart_Frame"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cart_Iron", "", iron.BuildMesh("Prop_MerchantCart_Iron"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cart_Awning", "", awning.BuildMesh("Prop_MerchantCart_Awning"), "merchant_awning", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cart_Scales", "", brass.BuildMesh("Prop_MerchantCart_Scales"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Cart_Crates", "", crates.BuildMesh("Prop_MerchantCart_Crates"), "wood_heart", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildMineCart()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_MineCart" };
            ProceduralMeshBuilder iron = new ProceduralMeshBuilder();
            ProceduralMeshBuilder wood = new ProceduralMeshBuilder();
            ProceduralMeshBuilder ore = new ProceduralMeshBuilder();
            ProceduralMeshBuilder crystal = new ProceduralMeshBuilder();

            ProceduralGeometryPrimitives.AddBox(wood, new Vector3(0.0f, 0.24f, 0.0f), new Vector3(0.84f, 0.08f, 1.30f));

            ProceduralGeometryPrimitives.AddBox(iron, new Vector3(0.0f, 0.34f, 0.0f), new Vector3(0.76f, 0.06f, 1.18f));
            iron.PushTransform(new Vector3(-0.41f, 0.56f, 0.0f), Quaternion.Euler(0.0f, 0.0f, 12.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(iron, Vector3.zero, new Vector3(0.06f, 0.48f, 1.24f));
            iron.PopMatrix();
            iron.PushTransform(new Vector3(0.41f, 0.56f, 0.0f), Quaternion.Euler(0.0f, 0.0f, -12.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(iron, Vector3.zero, new Vector3(0.06f, 0.48f, 1.24f));
            iron.PopMatrix();
            iron.PushTransform(new Vector3(0.0f, 0.56f, 0.60f), Quaternion.Euler(10.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(iron, Vector3.zero, new Vector3(0.88f, 0.48f, 0.06f));
            iron.PopMatrix();
            iron.PushTransform(new Vector3(0.0f, 0.56f, -0.60f), Quaternion.Euler(-10.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBox(iron, Vector3.zero, new Vector3(0.88f, 0.48f, 0.06f));
            iron.PopMatrix();

            float[,] wheels = { { -0.40f, -0.44f }, { 0.40f, -0.44f }, { -0.40f, 0.44f }, { 0.40f, 0.44f } };
            for (int w = 0; w < 4; w++)
            {
                iron.PushTransform(new Vector3(wheels[w, 0], 0.14f, wheels[w, 1]), Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddCylinder(iron, Vector3.zero, 0.14f, 0.06f, 8, true);
                iron.PopMatrix();
            }

            ProceduralGeometryPrimitives.AddIcosphere(ore, new Vector3(0.0f, 0.54f, 0.0f), new Vector3(0.38f, 0.22f, 0.48f), 1, 0.16f, 6.0f, true);
            for (int c = 0; c < 4; c++)
            {
                crystal.PushTransform(new Vector3((c - 1.5f) * 0.14f, 0.68f, (c % 2 == 0 ? 0.14f : -0.14f)), Quaternion.Euler(16.0f, c * 62.0f, (c - 1.5f) * 14.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(crystal, Vector3.zero, 0.07f, 0.05f, 0.24f, 6, true, true, false);
                ProceduralGeometryPrimitives.AddCone(crystal, new Vector3(0.0f, 0.24f, 0.0f), 0.05f, 0.12f, 6, true);
                crystal.PopMatrix();
            }

            bp.AddPart("MineCart_Chassis", "", wood.BuildMesh("Prop_MineCart_Chassis"), "wood_dark", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("MineCart_Body", "", iron.BuildMesh("Prop_MineCart_Body"), "cast_iron", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("MineCart_Ore", "", ore.BuildMesh("Prop_MineCart_Ore"), "cave_stone", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("MineCart_Crystals", "", crystal.BuildMesh("Prop_MineCart_Crystals"), "prism_crystal", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildSteppingStone()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_SteppingStone" };
            ProceduralMeshBuilder stone = new ProceduralMeshBuilder();
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();

            stone.PushTransform(Vector3.zero, Quaternion.identity, new Vector3(1.12f, 1.0f, 0.86f));
            ProceduralGeometryPrimitives.AddPrism(stone, new Vector3(0.0f, -0.02f, 0.0f), 0.36f, 0.32f, 0.08f, 8, true);
            stone.PopMatrix();
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.16f, 0.06f, 0.12f), new Vector3(0.14f, 0.03f, 0.11f), 0, 0.0f, 0.0f, true);

            bp.AddPart("SteppingStone_Slab", "", stone.BuildMesh("Prop_SteppingStone_Slab"), "stepping_stone", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("SteppingStone_Moss", "", moss.BuildMesh("Prop_SteppingStone_Moss"), "moss", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }

        private static ProceduralModelBlueprint BuildThrownPotion()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Prop_ThrownPotion" };
            ProceduralMeshBuilder glass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder liquid = new ProceduralMeshBuilder();
            ProceduralMeshBuilder cork = new ProceduralMeshBuilder();
            ProceduralMeshBuilder brass = new ProceduralMeshBuilder();
            ProceduralMeshBuilder wax = new ProceduralMeshBuilder();

            Vector2[] bottleProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.08f, 0.0f),
                new Vector2(0.14f, 0.07f),
                new Vector2(0.14f, 0.16f),
                new Vector2(0.052f, 0.23f),
                new Vector2(0.052f, 0.29f),
                new Vector2(0.070f, 0.31f),
                new Vector2(0.055f, 0.31f),
                new Vector2(0.040f, 0.29f),
                new Vector2(0.040f, 0.22f),
                new Vector2(0.12f, 0.15f),
                new Vector2(0.12f, 0.07f),
                new Vector2(0.06f, 0.02f),
                new Vector2(0.0f, 0.02f)
            };
            ProceduralGeometryPrimitives.AddLathe(glass, bottleProf, 10, true);

            Vector2[] liqProf =
            {
                new Vector2(0.0f, 0.025f),
                new Vector2(0.06f, 0.025f),
                new Vector2(0.115f, 0.07f),
                new Vector2(0.115f, 0.14f),
                new Vector2(0.085f, 0.18f),
                new Vector2(0.0f, 0.18f)
            };
            ProceduralGeometryPrimitives.AddLathe(liquid, liqProf, 10, true);

            ProceduralGeometryPrimitives.AddPrism(cork, new Vector3(0.0f, 0.27f, 0.0f), 0.038f, 0.052f, 0.09f, 8, true);
            ProceduralGeometryPrimitives.AddTorus(brass, new Vector3(0.0f, 0.24f, 0.0f), 0.056f, 0.013f, 8, 5, true);
            ProceduralGeometryPrimitives.AddBox(wax, new Vector3(0.0f, 0.21f, 0.058f), new Vector3(0.04f, 0.05f, 0.02f));

            bp.AddPart("Potion_Glass", "", glass.BuildMesh("Prop_ThrownPotion_Glass"), "alch_glass", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bp.AddPart("Potion_Liquid", "", liquid.BuildMesh("Prop_ThrownPotion_Liquid"), "potion_aqua", Vector3.zero, Quaternion.identity, Vector3.one, false, false);
            bp.AddPart("Potion_Cork", "", cork.BuildMesh("Prop_ThrownPotion_Cork"), "cork", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Potion_Ring", "", brass.BuildMesh("Prop_ThrownPotion_Ring"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Potion_Seal", "", wax.BuildMesh("Prop_ThrownPotion_Seal"), "wax_seal", Vector3.zero, Quaternion.identity, Vector3.one);
            return bp;
        }
    }
}
