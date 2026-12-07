using System;
using UnityEngine;

namespace AlchemyForest.Procedural
{
    public static class ProceduralCharacterFactory
    {
        public const float AlchemistHipsY = 0.36f;

        public static ProceduralModelBlueprint Build(string assetName)
        {
            switch (assetName)
            {
                case "Alchemist": return BuildAlchemist();
                case "Morph_Frog": return BuildMorphFrog();
                case "NPC_Merchant": return BuildMerchant();
                case "Enemy_SporeSlime": return BuildSporeSlime();
                case "Enemy_MireBeetle": return BuildMireBeetle();
                case "Enemy_ShadowWolf": return BuildShadowWolf();
                case "Enemy_StoneGolem": return BuildStoneGolem();
                default: return null;
            }
        }

        private static Rect Tile(AlchemistAtlasTile t)
        {
            return ProceduralTextureFactory.GetAlchemistAtlasRect(t);
        }

        private static ProceduralModelBlueprint BuildAlchemist()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Alchemist" };

            bp.AddEmptyNode("Alch_Armature", "", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Root", "Alch_Armature", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Hips", "Alch_Armature/Root", new Vector3(0.0f, AlchemistHipsY, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder hipsMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(hipsMesh, new Vector3(0.0f, -0.02f, 0.0f), 0.148f, 0.08f, 12, false, 0, Tile(AlchemistAtlasTile.TunicTeal));
            bp.AddPart("Hips_Mesh", "Alch_Armature/Root/Hips", hipsMesh.BuildMesh("Alch_Hips"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            AddAlchemistLeg(bp, "L", 0.095f);
            AddAlchemistLeg(bp, "R", -0.095f);

            string hipsPath = "Alch_Armature/Root/Hips";
            bp.AddEmptyNode("WaistVial", hipsPath, new Vector3(-0.195f, 0.02f, 0.06f), Quaternion.Euler(8.0f, 0.0f, -14.0f), Vector3.one);
            string vialPath = hipsPath + "/WaistVial";

            ProceduralMeshBuilder vialGlass = new ProceduralMeshBuilder();
            Vector2[] glassProf =
            {
                new Vector2(0.0f, -0.055f),
                new Vector2(0.044f, -0.045f),
                new Vector2(0.054f, -0.01f),
                new Vector2(0.044f, 0.032f),
                new Vector2(0.022f, 0.055f),
                new Vector2(0.022f, 0.075f),
                new Vector2(0.0f, 0.075f)
            };
            ProceduralGeometryPrimitives.AddLathe(vialGlass, glassProf, 10, false, false, false);
            bp.AddPart("Vial_Glass", vialPath, vialGlass.BuildMesh("Alch_Vial_Glass"), "alch_glass", Vector3.zero, Quaternion.identity, Vector3.one, false, false);

            ProceduralMeshBuilder vialLiq = new ProceduralMeshBuilder();
            Vector2[] liqProf =
            {
                new Vector2(0.0f, -0.044f),
                new Vector2(0.036f, -0.036f),
                new Vector2(0.042f, -0.008f),
                new Vector2(0.030f, 0.024f),
                new Vector2(0.0f, 0.024f)
            };
            ProceduralGeometryPrimitives.AddLathe(vialLiq, liqProf, 10, false, false, false);
            bp.AddPart("Vial_Emissive", vialPath, vialLiq.BuildMesh("Alch_Vial_Emissive"), "alch_emissive", Vector3.zero, Quaternion.identity, Vector3.one, false, false);

            ProceduralMeshBuilder vialHolder = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(vialHolder, new Vector3(0.0f, 0.065f, 0.0f), 0.021f, 0.028f, 8, false, 0, Tile(AlchemistAtlasTile.WoodCork));
            ProceduralGeometryPrimitives.AddTorus(vialHolder, new Vector3(0.0f, 0.048f, 0.0f), 0.030f, 0.008f, 8, 5, false, 0, Tile(AlchemistAtlasTile.GoldBuckle));
            bp.AddPart("Vial_Holder", vialPath, vialHolder.BuildMesh("Alch_Vial_Holder"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            string spinePath = hipsPath + "/Spine";
            bp.AddEmptyNode("Spine", hipsPath, new Vector3(0.0f, 0.03f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder torso = new ProceduralMeshBuilder();
            Vector2[] tunicProf =
            {
                new Vector2(0.0f, -0.10f),
                new Vector2(0.205f, -0.10f),
                new Vector2(0.215f, -0.08f),
                new Vector2(0.185f, 0.01f),
                new Vector2(0.150f, 0.12f),
                new Vector2(0.132f, 0.23f),
                new Vector2(0.075f, 0.24f),
                new Vector2(0.0f, 0.24f)
            };
            ProceduralGeometryPrimitives.AddLathe(torso, tunicProf, 14, false, false, false, 0, Tile(AlchemistAtlasTile.TunicTeal));

            Vector3[,] apronCp = new Vector3[3, 3];
            apronCp[0, 0] = new Vector3(-0.085f, -0.085f, 0.195f);
            apronCp[0, 1] = new Vector3(0.0f, -0.085f, 0.215f);
            apronCp[0, 2] = new Vector3(0.085f, -0.085f, 0.195f);
            apronCp[1, 0] = new Vector3(-0.075f, 0.03f, 0.165f);
            apronCp[1, 1] = new Vector3(0.0f, 0.03f, 0.185f);
            apronCp[1, 2] = new Vector3(0.075f, 0.03f, 0.165f);
            apronCp[2, 0] = new Vector3(-0.062f, 0.18f, 0.135f);
            apronCp[2, 1] = new Vector3(0.0f, 0.18f, 0.155f);
            apronCp[2, 2] = new Vector3(0.062f, 0.18f, 0.135f);
            ProceduralGeometryPrimitives.AddBezierPatch(torso, apronCp, 4, 4, false, true, false, 0, Tile(AlchemistAtlasTile.ApronCream));

            Vector2[] beltProf =
            {
                new Vector2(0.168f, -0.015f),
                new Vector2(0.175f, -0.010f),
                new Vector2(0.175f, 0.035f),
                new Vector2(0.162f, 0.040f)
            };
            ProceduralGeometryPrimitives.AddLathe(torso, beltProf, 14, false, false, false, 0, Tile(AlchemistAtlasTile.LeatherBrown));
            ProceduralGeometryPrimitives.AddBeveledBox(torso, new Vector3(0.0f, 0.012f, 0.176f), new Vector3(0.062f, 0.056f, 0.022f), 0.008f, 0, Tile(AlchemistAtlasTile.GoldBuckle));

            torso.PushTransform(new Vector3(0.0f, 0.225f, 0.005f), Quaternion.identity, new Vector3(1.02f, 0.85f, 1.06f));
            ProceduralGeometryPrimitives.AddTorus(torso, Vector3.zero, 0.125f, 0.055f, 16, 8, false, 0, Tile(AlchemistAtlasTile.ScarfOrange));
            torso.PopMatrix();
            bp.AddPart("Torso_Mesh", spinePath, torso.BuildMesh("Alch_Torso"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("ScarfTail", spinePath, new Vector3(0.085f, 0.21f, -0.11f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder scarfTail = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBezierTube(
                scarfTail,
                Vector3.zero,
                new Vector3(0.03f, -0.04f, -0.05f),
                new Vector3(0.06f, -0.14f, -0.11f),
                new Vector3(0.04f, -0.24f, -0.15f),
                0.042f,
                0.022f,
                6,
                7,
                false,
                true,
                true,
                0,
                Tile(AlchemistAtlasTile.ScarfOrange)
            );
            bp.AddPart("ScarfTail_Mesh", spinePath + "/ScarfTail", scarfTail.BuildMesh("Alch_ScarfTail"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Satchel", spinePath, new Vector3(-0.18f, 0.01f, -0.04f), Quaternion.Euler(0.0f, 0.0f, 10.0f), Vector3.one);
            ProceduralMeshBuilder satchel = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBeveledBox(satchel, Vector3.zero, new Vector3(0.08f, 0.14f, 0.15f), 0.016f, 0, Tile(AlchemistAtlasTile.LeatherBrown));
            ProceduralGeometryPrimitives.AddBeveledBox(satchel, new Vector3(-0.042f, 0.025f, 0.0f), new Vector3(0.02f, 0.07f, 0.145f), 0.008f, 0, Tile(AlchemistAtlasTile.LeatherBrown));
            ProceduralGeometryPrimitives.AddBox(satchel, new Vector3(-0.050f, -0.005f, 0.0f), new Vector3(0.016f, 0.028f, 0.032f), 0, Tile(AlchemistAtlasTile.GoldBuckle));
            bp.AddPart("Satchel_Mesh", spinePath + "/Satchel", satchel.BuildMesh("Alch_Satchel"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            AddAlchemistArm(bp, spinePath, "L", 1.0f);
            AddAlchemistArm(bp, spinePath, "R", -1.0f);

            string neckPath = spinePath + "/Neck";
            bp.AddEmptyNode("Neck", spinePath, new Vector3(0.0f, 0.24f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder neckMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(neckMesh, Vector3.zero, 0.054f, 0.06f, 10, false, 0, Tile(AlchemistAtlasTile.SkinCream));
            bp.AddPart("Neck_Mesh", neckPath, neckMesh.BuildMesh("Alch_Neck"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            string headPath = neckPath + "/Head";
            bp.AddEmptyNode("Head", neckPath, new Vector3(0.0f, 0.04f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder headMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(
                headMesh,
                new Vector3(0.0f, 0.165f, 0.0f),
                new Vector3(0.205f, 0.188f, 0.195f),
                28,
                20,
                false,
                0,
                Tile(AlchemistAtlasTile.Face),
                d =>
                {
                    if (d.z <= 0.02f)
                    {
                        return new Vector2(0.5f, 0.92f);
                    }
                    float u = Mathf.Clamp(0.5f - d.x * 0.56f, 0.03f, 0.97f);
                    float v = Mathf.Clamp(0.46f + d.y * 0.58f, 0.03f, 0.97f);
                    return new Vector2(u, v);
                }
            );

            headMesh.PushTransform(new Vector3(0.0f, 0.175f, -0.055f), Quaternion.identity, Vector3.one);
            ProceduralGeometryPrimitives.AddUvSphere(
                headMesh,
                Vector3.zero,
                new Vector3(0.212f, 0.196f, 0.192f),
                20,
                14,
                false,
                0,
                Tile(AlchemistAtlasTile.HairBrown)
            );
            headMesh.PopMatrix();

            for (int side = -1; side <= 1; side += 2)
            {
                ProceduralGeometryPrimitives.AddBezierTube(
                    headMesh,
                    new Vector3(side * 0.135f, 0.295f, 0.05f),
                    new Vector3(side * 0.215f, 0.210f, 0.095f),
                    new Vector3(side * 0.205f, 0.105f, 0.100f),
                    new Vector3(side * 0.165f, 0.015f, 0.085f),
                    0.058f,
                    0.034f,
                    8,
                    7,
                    false,
                    true,
                    true,
                    0,
                    Tile(AlchemistAtlasTile.HairBrown)
                );

                ProceduralGeometryPrimitives.AddBezierTube(
                    headMesh,
                    new Vector3(0.0f, 0.305f, 0.145f),
                    new Vector3(side * 0.065f, 0.285f, 0.175f),
                    new Vector3(side * 0.130f, 0.250f, 0.172f),
                    new Vector3(side * 0.172f, 0.195f, 0.125f),
                    0.044f,
                    0.026f,
                    7,
                    6,
                    false,
                    true,
                    true,
                    0,
                    Tile(AlchemistAtlasTile.HairBrown)
                );
            }
            bp.AddPart("Head_Mesh", headPath, headMesh.BuildMesh("Alch_Head"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            string hatBasePath = headPath + "/HatBase";
            bp.AddEmptyNode("HatBase", headPath, new Vector3(0.0f, 0.275f, -0.01f), Quaternion.Euler(-8.0f, 0.0f, -4.0f), Vector3.one);

            ProceduralMeshBuilder hatBaseMesh = new ProceduralMeshBuilder();
            Vector2[] brimCrownProf =
            {
                new Vector2(0.18f, 0.0f),
                new Vector2(0.32f, -0.012f),
                new Vector2(0.435f, -0.032f),
                new Vector2(0.440f, -0.015f),
                new Vector2(0.32f, 0.005f),
                new Vector2(0.215f, 0.025f),
                new Vector2(0.195f, 0.115f),
                new Vector2(0.160f, 0.175f),
                new Vector2(0.0f, 0.180f)
            };
            ProceduralGeometryPrimitives.AddLathe(hatBaseMesh, brimCrownProf, 20, false, false, false, 0, Tile(AlchemistAtlasTile.HatPurple));
            ProceduralGeometryPrimitives.AddTorus(hatBaseMesh, new Vector3(0.0f, -0.024f, 0.0f), 0.438f, 0.014f, 22, 6, false, 0, Tile(AlchemistAtlasTile.HatRimGold));

            Vector2[] bandProf =
            {
                new Vector2(0.216f, 0.024f),
                new Vector2(0.218f, 0.028f),
                new Vector2(0.204f, 0.082f),
                new Vector2(0.194f, 0.086f)
            };
            ProceduralGeometryPrimitives.AddLathe(hatBaseMesh, bandProf, 18, false, false, false, 0, Tile(AlchemistAtlasTile.LeatherBrown));

            ProceduralGeometryPrimitives.AddBeveledBox(hatBaseMesh, new Vector3(0.0f, 0.056f, 0.214f), new Vector3(0.078f, 0.068f, 0.026f), 0.010f, 0, Tile(AlchemistAtlasTile.GoldBuckle));
            ProceduralGeometryPrimitives.AddBox(hatBaseMesh, new Vector3(0.0f, 0.056f, 0.228f), new Vector3(0.026f, 0.024f, 0.012f), 0, Tile(AlchemistAtlasTile.LeatherBrown));

            hatBaseMesh.PushTransform(new Vector3(-0.20f, 0.075f, 0.05f), Quaternion.Euler(-8.0f, -15.0f, 28.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddBezierLeafBlade(
                hatBaseMesh,
                Vector3.zero,
                new Vector3(0.0f, 0.07f, 0.01f),
                new Vector3(-0.02f, 0.15f, 0.02f),
                new Vector3(-0.04f, 0.22f, 0.0f),
                0.032f,
                0.008f,
                6,
                false,
                0,
                Tile(AlchemistAtlasTile.FeatherCyan)
            );
            hatBaseMesh.PopMatrix();

            bp.AddPart("HatBase_Mesh", hatBasePath, hatBaseMesh.BuildMesh("Alch_HatBase"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            string hatTipPath = hatBasePath + "/HatTip";
            bp.AddEmptyNode("HatTip", hatBasePath, new Vector3(0.0f, 0.15f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder hatTipMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBezierTube(
                hatTipMesh,
                Vector3.zero,
                new Vector3(0.02f, 0.09f, -0.02f),
                new Vector3(0.05f, 0.19f, -0.08f),
                new Vector3(0.09f, 0.25f, -0.15f),
                0.158f,
                0.028f,
                14,
                8,
                false,
                true,
                true,
                0,
                Tile(AlchemistAtlasTile.HatPurple)
            );
            ProceduralGeometryPrimitives.AddUvSphere(
                hatTipMesh,
                new Vector3(0.09f, 0.25f, -0.15f),
                Vector3.one * 0.028f,
                8,
                6,
                false,
                0,
                Tile(AlchemistAtlasTile.HatPurple)
            );
            bp.AddPart("HatTip_Mesh", hatTipPath, hatTipMesh.BuildMesh("Alch_HatTip"), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            return bp;
        }

        private static void AddAlchemistLeg(ProceduralModelBlueprint bp, string sideTag, float hipX)
        {
            string hipsPath = "Alch_Armature/Root/Hips";
            string legName = "Leg." + sideTag;
            string footName = "Foot." + sideTag;
            string legPath = hipsPath + "/" + legName;
            string footPath = legPath + "/" + footName;

            bp.AddEmptyNode(legName, hipsPath, new Vector3(hipX, -0.02f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder legMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(legMesh, new Vector3(0.0f, -0.16f, 0.0f), 0.052f, 0.17f, 10, false, 0, Tile(AlchemistAtlasTile.BootsDark));
            bp.AddPart(legName + "_Mesh", legPath, legMesh.BuildMesh("Alch_" + legName), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode(footName, legPath, new Vector3(0.0f, -0.17f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder bootMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddPrism(bootMesh, new Vector3(0.0f, -0.13f, 0.0f), 0.062f, 0.054f, 0.12f, 10, false, true, true, 0, Tile(AlchemistAtlasTile.BootsDark));
            ProceduralGeometryPrimitives.AddBeveledBox(bootMesh, new Vector3(0.0f, -0.142f, 0.036f), new Vector3(0.115f, 0.056f, 0.165f), 0.016f, 0, Tile(AlchemistAtlasTile.BootsDark));
            ProceduralGeometryPrimitives.AddTorus(bootMesh, new Vector3(0.0f, -0.02f, 0.0f), 0.054f, 0.015f, 10, 5, false, 0, Tile(AlchemistAtlasTile.LeatherBrown));
            bp.AddPart(footName + "_Mesh", footPath, bootMesh.BuildMesh("Alch_" + footName), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private static void AddAlchemistArm(ProceduralModelBlueprint bp, string spinePath, string sideTag, float signX)
        {
            string upperName = "UpperArm." + sideTag;
            string lowerName = "LowerArm." + sideTag;
            string handName = "Hand." + sideTag;
            string upperPath = spinePath + "/" + upperName;
            string lowerPath = upperPath + "/" + lowerName;
            string handPath = lowerPath + "/" + handName;

            bp.AddEmptyNode(upperName, spinePath, new Vector3(signX * 0.165f, 0.195f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder upperMesh = new ProceduralMeshBuilder();
            upperMesh.PushTransform(Vector3.zero, Quaternion.Euler(4.0f, 0.0f, -signX * 16.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddUvSphere(upperMesh, Vector3.zero, Vector3.one * 0.056f, 10, 7, false, 0, Tile(AlchemistAtlasTile.TunicTeal));
            ProceduralGeometryPrimitives.AddPrism(upperMesh, new Vector3(0.0f, -0.115f, 0.0f), 0.048f, 0.054f, 0.115f, 10, false, true, true, 0, Tile(AlchemistAtlasTile.TunicTeal));
            upperMesh.PopMatrix();
            bp.AddPart(upperName + "_Mesh", upperPath, upperMesh.BuildMesh("Alch_" + upperName), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            Vector3 elbowOffset = Quaternion.Euler(4.0f, 0.0f, -signX * 16.0f) * new Vector3(0.0f, -0.115f, 0.0f);
            bp.AddEmptyNode(lowerName, upperPath, elbowOffset, Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder lowerMesh = new ProceduralMeshBuilder();
            lowerMesh.PushTransform(Vector3.zero, Quaternion.Euler(-14.0f, 0.0f, -signX * 8.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(lowerMesh, new Vector3(0.0f, -0.105f, 0.0f), 0.046f, 0.050f, 0.105f, 10, false, true, true, 0, Tile(AlchemistAtlasTile.TunicTeal));
            ProceduralGeometryPrimitives.AddTorus(lowerMesh, new Vector3(0.0f, -0.095f, 0.0f), 0.046f, 0.012f, 10, 5, false, 0, Tile(AlchemistAtlasTile.LeatherBrown));
            lowerMesh.PopMatrix();
            bp.AddPart(lowerName + "_Mesh", lowerPath, lowerMesh.BuildMesh("Alch_" + lowerName), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);

            Vector3 wristOffset = Quaternion.Euler(-14.0f, 0.0f, -signX * 8.0f) * new Vector3(0.0f, -0.115f, 0.0f);
            bp.AddEmptyNode(handName, lowerPath, wristOffset, Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder handMesh = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(handMesh, new Vector3(0.0f, -0.012f, 0.0f), new Vector3(0.040f, 0.044f, 0.040f), 10, 7, false, 0, Tile(AlchemistAtlasTile.SkinCream));
            bp.AddPart(handName + "_Mesh", handPath, handMesh.BuildMesh("Alch_" + handName), "alch_body", Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private static ProceduralModelBlueprint BuildMorphFrog()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Morph_Frog" };
            bp.AddEmptyNode("Frog_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Body", "Frog_Root", new Vector3(0.0f, 0.16f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder body = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(body, Vector3.zero, new Vector3(0.20f, 0.15f, 0.22f), 1, 0.05f, 3.0f, true);
            ProceduralMeshBuilder belly = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(belly, new Vector3(0.0f, -0.06f, 0.08f), new Vector3(0.15f, 0.10f, 0.16f), 0, 0.0f, 0.0f, true);

            bp.AddPart("Frog_Body", "Frog_Root/Body", body.BuildMesh("Frog_Body"), "frog_skin", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Frog_Belly", "Frog_Root/Body", belly.BuildMesh("Frog_Belly"), "frog_belly", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Head", "Frog_Root/Body", new Vector3(0.0f, 0.05f, 0.16f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder head = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(head, Vector3.zero, new Vector3(0.16f, 0.10f, 0.13f), 1, 0.04f, 7.0f, true);
            bp.AddPart("Frog_Head", "Frog_Root/Body/Head", head.BuildMesh("Frog_Head"), "frog_skin", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string eyeTag = side > 0 ? "Eye.L" : "Eye.R";
                string eyePath = "Frog_Root/Body/Head/" + eyeTag;
                bp.AddEmptyNode(eyeTag, "Frog_Root/Body/Head", new Vector3(side * 0.10f, 0.095f, 0.04f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder brow = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddIcosphere(brow, Vector3.zero, Vector3.one * 0.052f, 0, 0.0f, 0.0f, true);
                ProceduralMeshBuilder pupil = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBox(pupil, new Vector3(0.0f, 0.0f, 0.036f), Vector3.one * 0.050f);
                bp.AddPart(eyeTag + "_Lid", eyePath, brow.BuildMesh("Frog_" + eyeTag + "_Lid"), "frog_skin", Vector3.zero, Quaternion.identity, Vector3.one);
                bp.AddPart(eyeTag + "_Iris", eyePath, pupil.BuildMesh("Frog_" + eyeTag + "_Iris"), "gold_eye", Vector3.zero, Quaternion.identity, Vector3.one);

                string legF = side > 0 ? "LegFront.L" : "LegFront.R";
                bp.AddEmptyNode(legF, "Frog_Root/Body", new Vector3(side * 0.15f, -0.03f, 0.12f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder frontM = new ProceduralMeshBuilder();
                frontM.PushTransform(new Vector3(side * 0.02f, -0.06f, 0.02f), Quaternion.Euler(14.0f, 0.0f, -side * 12.0f), Vector3.one);
                ProceduralGeometryPrimitives.AddPrism(frontM, new Vector3(0.0f, -0.06f, 0.0f), 0.034f, 0.030f, 0.13f, 6, true);
                frontM.PopMatrix();
                bp.AddPart(legF + "_Mesh", "Frog_Root/Body/" + legF, frontM.BuildMesh("Frog_" + legF), "frog_skin", Vector3.zero, Quaternion.identity, Vector3.one);

                string legB = side > 0 ? "LegBack.L" : "LegBack.R";
                bp.AddEmptyNode(legB, "Frog_Root/Body", new Vector3(side * 0.15f, -0.02f, -0.08f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder backM = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBezierTube(
                    backM,
                    Vector3.zero,
                    new Vector3(side * 0.06f, 0.04f, -0.06f),
                    new Vector3(side * 0.07f, -0.06f, -0.08f),
                    new Vector3(side * 0.05f, -0.13f, 0.04f),
                    0.044f,
                    0.028f,
                    6,
                    6,
                    true
                );
                bp.AddPart(legB + "_Mesh", "Frog_Root/Body/" + legB, backM.BuildMesh("Frog_" + legB), "frog_skin", Vector3.zero, Quaternion.identity, Vector3.one);
            }
            return bp;
        }

        private static ProceduralModelBlueprint BuildMerchant()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "NPC_Merchant" };
            bp.AddEmptyNode("Merch_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Hips", "Merch_Root", new Vector3(0.0f, 0.36f, 0.0f), Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string legName = side > 0 ? "Leg.L" : "Leg.R";
                bp.AddEmptyNode(legName, "Merch_Root/Hips", new Vector3(side * 0.11f, 0.0f, 0.0f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder leg = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddPrism(leg, new Vector3(0.0f, -0.36f, 0.0f), 0.075f, 0.062f, 0.36f, 7, true);
                bp.AddPart(legName + "_Mesh", "Merch_Root/Hips/" + legName, leg.BuildMesh("Merch_" + legName), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            }

            string torsoPath = "Merch_Root/Hips/Torso";
            bp.AddEmptyNode("Torso", "Merch_Root/Hips", new Vector3(0.0f, 0.02f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder robe = new ProceduralMeshBuilder();
            Vector2[] robeProf =
            {
                new Vector2(0.0f, -0.14f),
                new Vector2(0.28f, -0.14f),
                new Vector2(0.25f, 0.08f),
                new Vector2(0.22f, 0.32f),
                new Vector2(0.18f, 0.44f),
                new Vector2(0.0f, 0.45f)
            };
            ProceduralGeometryPrimitives.AddLathe(robe, robeProf, 10, true);
            ProceduralGeometryPrimitives.AddTorus(robe, new Vector3(0.0f, 0.42f, 0.0f), 0.22f, 0.065f, 10, 5, true);
            bp.AddPart("Merch_Robe", torsoPath, robe.BuildMesh("Merch_Robe"), "merchant_robe", Vector3.zero, Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder trim = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(trim, new Vector3(0.0f, 0.02f, 0.0f), 0.255f, 0.06f, 10, true);
            ProceduralMeshBuilder buckle = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBox(buckle, new Vector3(0.0f, 0.05f, 0.26f), new Vector3(0.08f, 0.07f, 0.03f));
            bp.AddPart("Merch_Belt", torsoPath, trim.BuildMesh("Merch_Belt"), "table_leather", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Merch_Buckle", torsoPath, buckle.BuildMesh("Merch_Buckle"), "brass_trim", Vector3.zero, Quaternion.identity, Vector3.one);

            string headPath = torsoPath + "/Head";
            bp.AddEmptyNode("Head", torsoPath, new Vector3(0.0f, 0.48f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder hood = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(hood, new Vector3(0.0f, 0.16f, -0.02f), new Vector3(0.23f, 0.24f, 0.23f), 1, 0.03f, 1.0f, true);
            ProceduralGeometryPrimitives.AddCone(hood, new Vector3(0.0f, 0.26f, -0.04f), 0.18f, 0.24f, 8, true);
            ProceduralMeshBuilder face = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(face, new Vector3(0.0f, 0.15f, 0.065f), new Vector3(0.16f, 0.17f, 0.16f), 1, 0.0f, 0.0f, true);
            ProceduralMeshBuilder eyes = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(-0.065f, 0.17f, 0.205f), new Vector3(0.038f, 0.038f, 0.03f));
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(0.065f, 0.17f, 0.205f), new Vector3(0.038f, 0.038f, 0.03f));
            bp.AddPart("Merch_Hood", headPath, hood.BuildMesh("Merch_Hood"), "merchant_robe", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Merch_Face", headPath, face.BuildMesh("Merch_Face"), "cream_face", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Merch_Eyes", headPath, eyes.BuildMesh("Merch_Eyes"), "gold_eye", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Pack", torsoPath, new Vector3(0.0f, 0.18f, -0.24f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder packWood = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBox(packWood, Vector3.zero, new Vector3(0.32f, 0.36f, 0.18f));
            ProceduralMeshBuilder packCloth = new ProceduralMeshBuilder();
            packCloth.PushTransform(new Vector3(0.0f, 0.22f, 0.0f), Quaternion.Euler(0.0f, 0.0f, 90.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddCylinder(packCloth, new Vector3(0.0f, -0.17f, 0.0f), 0.07f, 0.34f, 8, true);
            packCloth.PopMatrix();
            ProceduralMeshBuilder packScroll = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddCylinder(packScroll, new Vector3(0.15f, 0.05f, -0.14f), 0.038f, 0.34f, 7, true);
            bp.AddPart("Pack_Wood", torsoPath + "/Pack", packWood.BuildMesh("Merch_PackWood"), "wood_warm", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Pack_Roll", torsoPath + "/Pack", packCloth.BuildMesh("Merch_PackRoll"), "merchant_awning", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Pack_Scroll", torsoPath + "/Pack", packScroll.BuildMesh("Merch_PackScroll"), "parchment", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string armName = side > 0 ? "Arm.L" : "Arm.R";
                bp.AddEmptyNode(armName, torsoPath, new Vector3(side * 0.23f, 0.36f, 0.0f), Quaternion.Euler(0.0f, 0.0f, -side * 16.0f), Vector3.one);
                ProceduralMeshBuilder sleeve = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddPrism(sleeve, new Vector3(0.0f, -0.28f, 0.0f), 0.085f, 0.062f, 0.29f, 7, true);
                bp.AddPart(armName + "_Mesh", torsoPath + "/" + armName, sleeve.BuildMesh("Merch_" + armName), "merchant_robe", Vector3.zero, Quaternion.identity, Vector3.one);
            }
            return bp;
        }

        private static ProceduralModelBlueprint BuildSporeSlime()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Enemy_SporeSlime" };
            bp.AddEmptyNode("Slime_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Body", "Slime_Root", Vector3.zero, Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder body = new ProceduralMeshBuilder();
            Vector2[] slimeProf =
            {
                new Vector2(0.0f, 0.02f),
                new Vector2(0.30f, 0.02f),
                new Vector2(0.39f, 0.14f),
                new Vector2(0.38f, 0.34f),
                new Vector2(0.32f, 0.50f),
                new Vector2(0.20f, 0.58f),
                new Vector2(0.0f, 0.60f)
            };
            ProceduralGeometryPrimitives.AddLathe(body, slimeProf, 12, true);
            for (int f = 0; f < 4; f++)
            {
                float ang = (45.0f + f * 90.0f) * Mathf.Deg2Rad;
                ProceduralGeometryPrimitives.AddIcosphere(body, new Vector3(Mathf.Cos(ang) * 0.32f, 0.055f, Mathf.Sin(ang) * 0.32f), new Vector3(0.09f, 0.06f, 0.09f), 0, 0.0f, 0.0f, true);
            }
            bp.AddPart("Slime_Body", "Slime_Root/Body", body.BuildMesh("Slime_Body"), "enemy_slime", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Cap", "Slime_Root/Body", new Vector3(0.0f, 0.54f, 0.0f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder cap = new ProceduralMeshBuilder();
            Vector2[] capProf =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.26f, 0.0f),
                new Vector2(0.30f, 0.06f),
                new Vector2(0.24f, 0.18f),
                new Vector2(0.11f, 0.25f),
                new Vector2(0.0f, 0.27f)
            };
            ProceduralGeometryPrimitives.AddLathe(cap, capProf, 11, true);
            bp.AddPart("Slime_Cap", "Slime_Root/Body/Cap", cap.BuildMesh("Slime_Cap"), "spore_cap", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string eyeName = side > 0 ? "Eye.L" : "Eye.R";
                bp.AddEmptyNode(eyeName, "Slime_Root/Body", new Vector3(side * 0.13f, 0.31f, 0.35f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder eye = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBeveledBox(eye, Vector3.zero, new Vector3(0.075f, 0.095f, 0.045f), 0.012f);
                bp.AddPart("Slime_" + eyeName, "Slime_Root/Body/" + eyeName, eye.BuildMesh("Slime_" + eyeName), "spore_eye", Vector3.zero, Quaternion.identity, Vector3.one);
            }
            return bp;
        }

        private static ProceduralModelBlueprint BuildMireBeetle()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Enemy_MireBeetle" };
            bp.AddEmptyNode("Beetle_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddEmptyNode("Thorax", "Beetle_Root", new Vector3(0.0f, 0.30f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder thorax = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(thorax, new Vector3(0.0f, 0.02f, 0.04f), new Vector3(0.26f, 0.17f, 0.24f), 14, 9, false);
            bp.AddPart("Beetle_Thorax", "Beetle_Root/Thorax", thorax.BuildMesh("Beetle_Thorax"), "enemy_beetle", Vector3.zero, Quaternion.identity, Vector3.one);

            string abdPath = "Beetle_Root/Thorax/Abdomen";
            bp.AddEmptyNode("Abdomen", "Beetle_Root/Thorax", new Vector3(0.0f, 0.04f, -0.18f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder abd = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(abd, new Vector3(0.0f, 0.02f, -0.10f), new Vector3(0.32f, 0.21f, 0.34f), 16, 10, false);
            ProceduralMeshBuilder acid = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(acid, new Vector3(-0.14f, 0.19f, -0.06f), new Vector3(0.11f, 0.08f, 0.12f), 10, 6, false);
            ProceduralGeometryPrimitives.AddUvSphere(acid, new Vector3(0.14f, 0.19f, -0.06f), new Vector3(0.11f, 0.08f, 0.12f), 10, 6, false);
            bp.AddPart("Beetle_Abdomen", abdPath, abd.BuildMesh("Beetle_Abdomen"), "enemy_beetle", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Beetle_AcidSacs", abdPath, acid.BuildMesh("Beetle_AcidSacs"), "beetle_acid", Vector3.zero, Quaternion.identity, Vector3.one);

            string headPath = "Beetle_Root/Thorax/Head";
            bp.AddEmptyNode("Head", "Beetle_Root/Thorax", new Vector3(0.0f, -0.02f, 0.24f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder head = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(head, new Vector3(0.0f, 0.0f, 0.04f), new Vector3(0.18f, 0.13f, 0.16f), 12, 8, false);
            ProceduralMeshBuilder eyes = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddUvSphere(eyes, new Vector3(-0.09f, 0.06f, 0.12f), Vector3.one * 0.045f, 8, 6, false);
            ProceduralGeometryPrimitives.AddUvSphere(eyes, new Vector3(0.09f, 0.06f, 0.12f), Vector3.one * 0.045f, 8, 6, false);
            bp.AddPart("Beetle_Head", headPath, head.BuildMesh("Beetle_Head"), "enemy_beetle", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Beetle_Eyes", headPath, eyes.BuildMesh("Beetle_Eyes"), "beetle_eye", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string mName = side > 0 ? "Mandible.L" : "Mandible.R";
                bp.AddEmptyNode(mName, headPath, new Vector3(side * 0.10f, -0.03f, 0.14f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder pincer = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBezierTube(
                    pincer,
                    Vector3.zero,
                    new Vector3(side * 0.08f, 0.0f, 0.10f),
                    new Vector3(side * 0.06f, 0.01f, 0.22f),
                    new Vector3(side * 0.01f, 0.02f, 0.28f),
                    0.038f,
                    0.012f,
                    6,
                    7,
                    false
                );
                bp.AddPart("Beetle_" + mName, headPath + "/" + mName, pincer.BuildMesh("Beetle_" + mName), "enemy_beetle", Vector3.zero, Quaternion.identity, Vector3.one);
            }

            float[] legZ = { 0.12f, -0.06f, -0.24f };
            for (int row = 0; row < 3; row++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    string lName = "Leg" + (row + 1) + (side > 0 ? ".L" : ".R");
                    bp.AddEmptyNode(lName, "Beetle_Root/Thorax", new Vector3(side * 0.22f, -0.05f, legZ[row]), Quaternion.identity, Vector3.one);
                    ProceduralMeshBuilder leg = new ProceduralMeshBuilder();
                    ProceduralGeometryPrimitives.AddBezierTube(
                        leg,
                        Vector3.zero,
                        new Vector3(side * 0.14f, 0.04f, -0.02f),
                        new Vector3(side * 0.19f, -0.10f, -0.04f),
                        new Vector3(side * 0.18f, -0.25f, -0.05f),
                        0.030f,
                        0.016f,
                        6,
                        6,
                        false
                    );
                    bp.AddPart("Beetle_" + lName, "Beetle_Root/Thorax/" + lName, leg.BuildMesh("Beetle_" + lName), "enemy_beetle", Vector3.zero, Quaternion.identity, Vector3.one);
                }
            }
            return bp;
        }

        private static ProceduralModelBlueprint BuildShadowWolf()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Enemy_ShadowWolf" };
            bp.AddEmptyNode("Wolf_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            string bodyPath = "Wolf_Root/Body";
            bp.AddEmptyNode("Body", "Wolf_Root", new Vector3(0.0f, 0.48f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder torso = new ProceduralMeshBuilder();
            torso.PushTransform(Vector3.zero, Quaternion.Euler(90.0f, 0.0f, 0.0f), new Vector3(1.0f, 1.0f, 0.92f));
            ProceduralGeometryPrimitives.AddPrism(torso, new Vector3(0.0f, -0.38f, 0.0f), 0.16f, 0.21f, 0.72f, 8, true);
            torso.PopMatrix();
            bp.AddPart("Wolf_Body", bodyPath, torso.BuildMesh("Wolf_Body"), "enemy_wolf", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Mane", bodyPath, new Vector3(0.0f, 0.07f, 0.16f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder mane = new ProceduralMeshBuilder();
            for (int s = 0; s < 6; s++)
            {
                float ang = (s - 2.5f) * 34.0f;
                mane.PushTransform(new Vector3(0.0f, 0.01f, -s * 0.045f), Quaternion.Euler(-24.0f, 0.0f, ang), Vector3.one);
                ProceduralGeometryPrimitives.AddCone(mane, new Vector3(0.0f, 0.05f, 0.0f), 0.085f, 0.22f, 5, true);
                mane.PopMatrix();
            }
            bp.AddPart("Wolf_Mane", bodyPath + "/Mane", mane.BuildMesh("Wolf_Mane"), "wolf_mane", Vector3.zero, Quaternion.identity, Vector3.one);

            bp.AddEmptyNode("Tail", bodyPath, new Vector3(0.0f, 0.04f, -0.36f), Quaternion.Euler(35.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralMeshBuilder tail = new ProceduralMeshBuilder();
            tail.PushTransform(Vector3.zero, Quaternion.Euler(-75.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddCone(tail, Vector3.zero, 0.085f, 0.42f, 6, true);
            tail.PopMatrix();
            bp.AddPart("Wolf_Tail", bodyPath + "/Tail", tail.BuildMesh("Wolf_Tail"), "enemy_wolf", Vector3.zero, Quaternion.identity, Vector3.one);

            string neckPath = bodyPath + "/Neck";
            bp.AddEmptyNode("Neck", bodyPath, new Vector3(0.0f, 0.08f, 0.30f), Quaternion.identity, Vector3.one);
            string headPath = neckPath + "/Head";
            bp.AddEmptyNode("Head", neckPath, new Vector3(0.0f, 0.09f, 0.12f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder head = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(head, Vector3.zero, new Vector3(0.16f, 0.15f, 0.18f), 1, 0.04f, 2.0f, true);
            head.PushTransform(new Vector3(0.0f, -0.02f, 0.15f), Quaternion.Euler(90.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(head, Vector3.zero, 0.095f, 0.048f, 0.24f, 6, true);
            head.PopMatrix();
            ProceduralMeshBuilder eyes = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(-0.075f, 0.04f, 0.135f), new Vector3(0.045f, 0.035f, 0.04f));
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(0.075f, 0.04f, 0.135f), new Vector3(0.045f, 0.035f, 0.04f));
            bp.AddPart("Wolf_Head", headPath, head.BuildMesh("Wolf_Head"), "enemy_wolf", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Wolf_Eyes", headPath, eyes.BuildMesh("Wolf_Eyes"), "wolf_eye", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string earName = side > 0 ? "Ear.L" : "Ear.R";
                bp.AddEmptyNode(earName, headPath, new Vector3(side * 0.09f, 0.12f, -0.02f), Quaternion.Euler(10.0f, 0.0f, -side * 12.0f), Vector3.one);
                ProceduralMeshBuilder ear = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddCone(ear, Vector3.zero, 0.055f, 0.18f, 4, true);
                bp.AddPart("Wolf_" + earName, headPath + "/" + earName, ear.BuildMesh("Wolf_" + earName), "enemy_wolf", Vector3.zero, Quaternion.identity, Vector3.one);
            }

            Vector3[] legAnchors =
            {
                new Vector3(0.13f, -0.04f, 0.24f),
                new Vector3(-0.13f, -0.04f, 0.24f),
                new Vector3(0.12f, -0.04f, -0.26f),
                new Vector3(-0.12f, -0.04f, -0.26f)
            };
            string[] legNames = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int l = 0; l < 4; l++)
            {
                bp.AddEmptyNode(legNames[l], bodyPath, legAnchors[l], Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder leg = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddPrism(leg, new Vector3(0.0f, -0.44f, 0.0f), 0.042f, 0.068f, 0.44f, 6, true);
                bp.AddPart("Wolf_" + legNames[l], bodyPath + "/" + legNames[l], leg.BuildMesh("Wolf_" + legNames[l]), "enemy_wolf", Vector3.zero, Quaternion.identity, Vector3.one);
            }
            return bp;
        }

        private static ProceduralModelBlueprint BuildStoneGolem()
        {
            ProceduralModelBlueprint bp = new ProceduralModelBlueprint { ModelName = "Enemy_StoneGolem" };
            bp.AddEmptyNode("Golem_Root", "", Vector3.zero, Quaternion.identity, Vector3.one);
            string torsoPath = "Golem_Root/Torso";
            bp.AddEmptyNode("Torso", "Golem_Root", new Vector3(0.0f, 0.86f, 0.0f), Quaternion.identity, Vector3.one);

            ProceduralMeshBuilder chest = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(chest, Vector3.zero, new Vector3(0.46f, 0.42f, 0.36f), 1, 0.12f, 9.0f, true);
            ProceduralMeshBuilder core = new ProceduralMeshBuilder();
            core.PushTransform(new Vector3(0.0f, 0.0f, 0.30f), Quaternion.Euler(90.0f, 0.0f, 0.0f), Vector3.one);
            ProceduralGeometryPrimitives.AddPrism(core, Vector3.zero, 0.12f, 0.05f, 0.10f, 6, true);
            core.PopMatrix();
            ProceduralMeshBuilder moss = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(-0.34f, 0.34f, 0.0f), new Vector3(0.20f, 0.08f, 0.16f), 0, 0.0f, 0.0f, true);
            ProceduralGeometryPrimitives.AddIcosphere(moss, new Vector3(0.34f, 0.34f, 0.0f), new Vector3(0.20f, 0.08f, 0.16f), 0, 0.0f, 0.0f, true);

            bp.AddPart("Golem_Chest", torsoPath, chest.BuildMesh("Golem_Chest"), "enemy_golem", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Golem_Core", torsoPath, core.BuildMesh("Golem_Core"), "golem_core", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Golem_Moss", torsoPath, moss.BuildMesh("Golem_Moss"), "golem_moss", Vector3.zero, Quaternion.identity, Vector3.one);

            string headPath = torsoPath + "/Head";
            bp.AddEmptyNode("Head", torsoPath, new Vector3(0.0f, 0.40f, 0.04f), Quaternion.identity, Vector3.one);
            ProceduralMeshBuilder head = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddIcosphere(head, new Vector3(0.0f, 0.10f, 0.0f), new Vector3(0.18f, 0.16f, 0.17f), 1, 0.08f, 4.0f, true);
            ProceduralMeshBuilder eyes = new ProceduralMeshBuilder();
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(-0.07f, 0.11f, 0.155f), new Vector3(0.06f, 0.032f, 0.03f));
            ProceduralGeometryPrimitives.AddBox(eyes, new Vector3(0.07f, 0.11f, 0.155f), new Vector3(0.06f, 0.032f, 0.03f));
            bp.AddPart("Golem_Head", headPath, head.BuildMesh("Golem_Head"), "enemy_golem", Vector3.zero, Quaternion.identity, Vector3.one);
            bp.AddPart("Golem_Eyes", headPath, eyes.BuildMesh("Golem_Eyes"), "golem_core", Vector3.zero, Quaternion.identity, Vector3.one);

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side > 0 ? ".L" : ".R";
                string shPath = torsoPath + "/Shoulder" + tag;
                string armPath = shPath + "/Arm" + tag;
                bp.AddEmptyNode("Shoulder" + tag, torsoPath, new Vector3(side * 0.56f, 0.20f, 0.0f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder sh = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddIcosphere(sh, Vector3.zero, new Vector3(0.17f, 0.19f, 0.17f), 1, 0.10f, side * 5.0f, true);
                bp.AddPart("Golem_Shoulder" + tag, shPath, sh.BuildMesh("Golem_Shoulder" + tag), "enemy_golem", Vector3.zero, Quaternion.identity, Vector3.one);

                bp.AddEmptyNode("Arm" + tag, shPath, new Vector3(0.0f, -0.22f, 0.0f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder arm = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBeveledBox(arm, new Vector3(0.0f, -0.24f, 0.0f), new Vector3(0.28f, 0.52f, 0.28f), 0.032f);
                bp.AddPart("Golem_Arm" + tag, armPath, arm.BuildMesh("Golem_Arm" + tag), "enemy_golem", Vector3.zero, Quaternion.identity, Vector3.one);

                string legName = "Leg" + tag;
                bp.AddEmptyNode(legName, torsoPath, new Vector3(side * 0.22f, -0.34f, 0.0f), Quaternion.identity, Vector3.one);
                ProceduralMeshBuilder leg = new ProceduralMeshBuilder();
                ProceduralGeometryPrimitives.AddBeveledBox(leg, new Vector3(0.0f, -0.26f, 0.0f), new Vector3(0.26f, 0.52f, 0.28f), 0.025f);
                bp.AddPart("Golem_" + legName, torsoPath + "/" + legName, leg.BuildMesh("Golem_" + legName), "enemy_golem", Vector3.zero, Quaternion.identity, Vector3.one);
            }
            return bp;
        }
    }
}
