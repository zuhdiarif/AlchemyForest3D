# Laporan Proyek Akhir Komputer Grafis — AlchemyForest3D (100% Pure-Code Engine)

- **Tim Penyusun:**
  1. Zuhdi Arif Azizi (`245150207111095`)
  2. Jason Manuel (`245150201111050`)
  3. Joshua Nathanael Purba (`245150201111001`)
- **Program Studi:** Teknik Informatika, Fakultas Ilmu Komputer, Universitas Brawijaya
- **Mata Kuliah:** Komputer Grafis — Semester Ganjil 2026/2027 (Dosen: Agi Putra Kharisma, S.T., M.T.)
- **Engine:** Unity 6 (`6000.3.29f1`) Universal Render Pipeline — 100% Pure C# & HLSL
- **Skala Geometri:** 42 Prefab Prosedural (`69,565` verts, `29,787` tris) + 4 Mesh Terrain/Air (`55,764` verts, `19,240` tris) = **`125,329` vertex & `49,027` segitiga**
- **Kelengkapan Pure-Code:** `0` aset Blender, `0` pemanggilan `CreatePrimitive`/`RecalculateNormals`/`RecalculateTangents`, `38` AnimationClip, `12` Custom HLSL Shaders, `3` Peta Tekstur `1024x1024 px`, `29` Ikon 3D UI, serta layar **Credits** di *Title Screen* & *Pause Menu*
- **Versi Word & PDF Resmi:** [Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.docx](./Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.docx) | [PDF](./Laporan_Proyek_Akhir_Komgraf_AlchemyForest3D.pdf)

---

## 1. Matriks Pemetaan Materi Kuliah (Modul 2 s.d. Modul 10)

| Modul Kuliah | Konsep Inti | Berkas C# / HLSL | Implementasi Nyata |
|---|---|---|---|
| Modul 2 Orthographic Projection, Viewing Box & World Coordinates | glOrtho viewing box, fixed world coordinate system (X,Y,Z), world-to-screen mapping | AlchemyForestSceneBuilder.cs, AlchemyUiAssetBaker.cs, EnemyWorldHudController.cs | World arena 116x116m (SampleTerrainHeight), studio render 29 ikon 3D UI off-screen, HUD HP musuh world-space, Canvas ScreenSpaceCamera. |
| Modul 3 Clipping, Color, Primitives, Curved Object, 3D & Perspective | Perspective frustum, Z-Buffer depth test, diskretisasi kurva/helix, vertex color RGB | ThirdPersonOrbitCamera.cs, ProceduralGeometryPrimitives.cs, StylizedWater.shader | Kamera perspektif FOV 52° (45.5° saat membidik), depth buffer refraction (SampleSceneDepth), vertex-color splat RGBA terrain & angin vegetasi. |
| Modul 4 Vertex Array, Vertex Buffer, Mesh & Mouse Interaction | VAO/VBO manual, indexed triangles, mouse coordinate casting & ray intersection | ProceduralMeshBuilder.cs, PlayerAlchemistController.cs, ThirdPersonOrbitCamera.cs | Buffer manual _verts/_normals/_uvs/_tangents/_colors + UInt16/UInt32 index list; mouse orbit kamera, [Alt] cursor, center-screen raycast (0.5, 0.5). |
| Modul 5 Transformation and Animation | Matrix4x4 TRS stack (M = T*R*S), Normal Matrix (M^-1)^T, keyframing & double-buffering | ProceduralMeshBuilder.cs, ProceduralAnimationFactory.cs, CharacterMotionJuice.cs | Hierarki rig bone 7 karakter, 38 AnimationClip dengan Quaternion shortest-path SLERP continuity, ground-snap & squash-stretch motion juice. |
| Modul 6 Convexity and Interpolation | Convex combination segments, linear/Hermite/Quintic lerp, barycentric & Fresnel blend | RitualTimingGauge.cs, StylizedTerrain.shader, ProceduralTextureFactory.cs | Evaluasi ping-pong ritual bar [0..1] & moving sweet spot, Quintic noise interpolation, smoothstep/Fresnel edge glow, terrain biome splat blending. |
| Modul 7 Triangulation and Orientation | Winding order (CW Left-Handed), outward cross-product check, Steiner vertices, Ear-Clipping | ProceduralMeshBuilder.cs, ProceduralGeometryPrimitives.cs | AddFlatTriangleOutward, AddSteinerDiscCap untuk penutup silinder/lathe tanpa degenerasi, EnsureCcwPolygon2D (Shoelace) + Ear-Clipping polygon non-konveks. |
| Modul 8 3D Modeling (Bézier Curves, Patches & Surface of Revolution) | Cubic Bézier B(t) & B'(t), Parallel Transport framing, Bézier Surface S(u,v) & dS/du x dS/dv, Lathe | ProceduralGeometryPrimitives.cs, BezierPotionProjectile.cs, ProceduralHerbFactory.cs | Lintasan botol Bézier kubik, pipa & tanduk Bézier (syal, Alembic, Crystallizer), patch apron & kelopak daun (Sunbloom/Emberleaf/Dewberry), 8 profil Lathe. |
| Modul 9 Color Models (RGB/HSV) & Blinn-Phong Lighting | Konversi HSV->RGB, Emissive + Ambient + Diffuse(N·L) + Blinn-Phong Specular(N·H)^f | AlchemyStylizedPhong.shader, AlchemyBrewCircle.shader, DayNightCycleController.cs | 12 URP HLSL shader dengan Halfway vector H=normalize(L+V), wrapped Lambert, cel specular, siklus iluminasi Siang/Senja/Malam, dan lingkaran sihir HSV. |
| Modul 10 Texture Mapping, Atlas, Filtering, Mipmapping & Normal Map | UV unit square [0,1]^2, 4x4 atlas + gutter bleed, operator Sobel 3x3, Gram-Schmidt TBN | ProceduralTextureFactory.cs, ProceduralMeshBuilder.cs, AlchemyStylizedPhong.shader | 3 peta 1024x1024 px Alchemist (BaseColor, Sobel Normal, MetallicSmoothness) dengan 14px margin anti-bleeding, bilinear mipmap, kalkulasi tangent manual. |

## 2. Katalog Lengkap 46 Aset Geometri Prosedural (Terukur dari Mesh Asset Unity)

| Nama Aset | Kategori | Parts | Vertices | Triangles | Primitif / Teknik | Material |
|---|---|---:|---:|---:|---|---|
| Alchemist | Character | 21 | 5,352 | 5,564 | BeveledBox, BezierLeafBlade, BezierPatch, BezierTube, Box, Cylinder, Lathe, Torus, UvSphere | M_Alchemist_Body, M_Alchemist_Emissive, M_Alchemist_Glass |
| Enemy_MireBeetle | Character | 13 | 1,440 | 1,740 | BezierTube, UvSphere | M_Enemy_MireBeetle, M_Enemy_BeetleEye, M_Beetle_Acid |
| Enemy_ShadowWolf | Character | 11 | 1,032 | 344 | Box, Cone, Icosphere, Prism | M_Enemy_WolfMane, M_Enemy_ShadowWolf, M_Enemy_WolfEye |
| Enemy_SporeSlime | Character | 4 | 1,134 | 378 | BeveledBox, Icosphere, Lathe | M_Enemy_SporeSlime, M_Enemy_SporeEye, M_Enemy_SporeCap |
| Enemy_StoneGolem | Character | 11 | 1,764 | 588 | BeveledBox, Box, Icosphere, Prism | M_Enemy_GolemMoss, M_Enemy_StoneGolem, M_Enemy_GolemCore |
| Env_AlchemistHut | Environment | 9 | 4,218 | 1,406 | BeveledBox, Box, ExtrudedPolygon, Prism | M_Prop_M_RoofShingle, M_Prop_M_WoodWarm, M_Prop_M_WarmPlaster, M_Prop_M_WoodDark ... |
| Env_AlchemyTree_A | Environment | 2 | 744 | 248 | Cone, Prism | M_Prop_M_PineBark, M_Foliage_PineLight |
| Env_AlchemyTree_B | Environment | 2 | 744 | 248 | Cone, Prism | M_Foliage_PineDeep, M_Prop_M_PineBark |
| Env_CrystalMineCave | Environment | 5 | 4,812 | 1,604 | Box, Cone, Cylinder, Icosphere, Prism | M_Prop_M_WoodDark, M_CaveStone, M_Prop_M_LanternGlow, M_Prop_M_CastIron ... |
| Env_FernCluster | Environment | 1 | 1,296 | 432 | BezierLeafBlade | M_Foliage_Fern |
| Env_GrassClump | Environment | 2 | 1,152 | 384 | BezierLeafBlade | M_Foliage_GrassLight, M_Foliage_GrassDark |
| Env_MineArch | Environment | 2 | 252 | 84 | Box | M_Prop_M_WoodDark, M_Prop_M_CastIron |
| Env_MossRock | Environment | 2 | 720 | 240 | Icosphere | M_Prop_M_Moss, M_Prop_M_ForestRock |
| Env_MushroomLog | Environment | 4 | 1,056 | 352 | Box, Icosphere, Lathe, Prism | M_Prop_M_Moss, M_Prop_M_PineBark, M_Prop_M_BracketFungus, M_Prop_M_WoodHeart |
| Env_SlimeSporePatch | Environment | 4 | 3,456 | 1,152 | BezierTube, Icosphere, Lathe, Prism | M_Prop_M_MushroomStem, M_Prop_M_MoonSpots, M_MireGround, M_Enemy_SporeCap |
| Env_WolfDenRocks | Environment | 3 | 1,494 | 498 | Cone, Cylinder, Icosphere | M_Prop_M_Parchment, M_CaveStone, M_Prop_M_ForestRock |
| Herb_Cinderroot | Herb | 2 | 1,632 | 544 | BezierTube, Icosphere | M_Prop_M_EmberGlow, M_Herb_Cinderroot |
| Herb_Dewberry | Herb | 2 | 2,208 | 736 | BezierLeafBlade, Icosphere | M_Prop_M_DewFruit, M_Herb_Dewberry |
| Herb_Emberleaf | Herb | 3 | 1,596 | 532 | BezierLeafBlade, Prism, UvSphere | M_Prop_M_WoodDark, M_Prop_M_EmberBud, M_Herb_Emberleaf |
| Herb_Frostmint | Herb | 2 | 1,146 | 382 | BezierLeafBlade, Cone, Prism | M_Prop_M_PrismCrystal, M_Herb_Frostmint |
| Herb_Mooncap | Herb | 5 | 1,912 | 1,864 | BezierTube, Icosphere, Lathe, Prism | M_Prop_M_MoonSpots, M_Prop_M_MushroomStem, M_Herb_Mooncap, M_Prop_M_Moss ... |
| Herb_Nightshade | Herb | 2 | 1,140 | 690 | BezierLeafBlade, BezierTube, Lathe | M_Herb_Nightshade, M_Prop_M_Herb_NightshadeLeaf |
| Herb_Sunbloom | Herb | 3 | 1,644 | 548 | BezierLeafBlade, BezierPatch, BezierTube, UvSphere | M_Prop_M_Herb_SunbloomLeaf, M_Prop_M_EmberBud, M_Herb_Sunbloom |
| Herb_Venommoss | Herb | 2 | 960 | 320 | Icosphere | M_Beetle_Acid, M_Herb_Venommoss |
| Morph_Frog | Character | 11 | 1,380 | 460 | BezierTube, Box, Icosphere, Prism | M_Prop_M_FrogBelly, M_Prop_M_FrogSkin, M_Prop_M_GoldEye |
| NPC_Merchant | Character | 13 | 1,848 | 616 | Box, Cone, Cylinder, Icosphere, Lathe, Prism, Torus | M_Prop_M_TableLeather, M_Prop_M_BrassTrim, M_Prop_M_MerchantRobe, M_Prop_M_MerchantAwning ... |
| Node_OreVein | Environment | 2 | 1,020 | 340 | Cone, Icosphere, Prism | M_Ore_Quartz, M_CaveStone |
| Prop_AblutionBasin | Prop | 5 | 1,226 | 412 | BezierTube, Box, Lathe, Torus | M_Prop_M_BrassTrim, M_Basin_Water, M_Prop_M_StoneWall, M_Prop_M_WoodDark ... |
| Prop_AlchemistStaffBlade | Prop | 5 | 1,068 | 356 | Box, Cone, Cylinder, ExtrudedPolygon, Prism | M_Prop_M_TableLeather, M_Prop_M_WoodDark, M_Prop_M_CastIron, M_Prop_M_RuneGlow ... |
| Prop_AlchemyTable | Prop | 6 | 810 | 270 | BezierPatch, Box, Lathe, Prism | M_Prop_M_WoodDark, M_Prop_M_Ceramic, M_Prop_M_WoodWarm, M_Prop_M_Parchment ... |
| Prop_AlembicStill | Prop | 6 | 2,358 | 786 | BezierTube, Box, Cylinder, Icosphere, Lathe, Torus | M_Prop_M_Copper, M_Prop_M_EmberGlow, M_Potion_Aqua, M_Prop_M_CastIron ... |
| Prop_BiomeSignpost | Prop | 4 | 480 | 160 | ExtrudedPolygon, Icosphere, Prism | M_Prop_M_BrassTrim, M_Prop_M_ForestRock, M_Prop_M_WoodDark, M_Prop_M_WoodWarm |
| Prop_Cauldron | Prop | 6 | 2,128 | 728 | Box, Cylinder, Icosphere, Lathe, Prism, Torus | M_Prop_M_WoodDark, M_Prop_M_EmberGlow, M_Prop_M_BrassTrim, M_Prop_M_CastIron ... |
| Prop_CrucibleFurnace | Prop | 5 | 1,083 | 361 | BeveledBox, Box, Lathe, Prism | M_Prop_M_Ceramic, M_Prop_M_WoodWarm, M_Prop_M_EmberGlow, M_Prop_M_CastIron ... |
| Prop_CrystallizerPress | Prop | 4 | 3,708 | 1,236 | BeveledBox, BezierTube, Box, Cone, Cylinder, Lathe, Prism, Torus | M_Prop_M_BrassTrim, M_Prop_M_PrismCrystal, M_Prop_M_Obsidian |
| Prop_HutDoor | Prop | 4 | 1,020 | 340 | Box, Torus | M_Prop_M_WoodDark, M_Prop_M_WoodWarm, M_Prop_M_BrassTrim, M_Prop_M_LanternGlow |
| Prop_LanternPost | Prop | 3 | 720 | 240 | BezierTube, Cone, Cylinder, Prism | M_Prop_M_WoodDark, M_Prop_M_LanternGlow, M_Prop_M_CastIron |
| Prop_MacerationRack | Prop | 4 | 2,700 | 900 | Box, Cylinder, Lathe, Prism | M_Prop_M_Maceration_Liquid, M_Alchemist_Glass, M_Prop_M_WoodDark, M_Prop_M_Cork |
| Prop_MerchantCart | Prop | 6 | 2,424 | 808 | BezierPatch, Box, Cylinder, Prism, Torus | M_Prop_M_CastIron, M_Prop_M_BrassTrim, M_Prop_M_WoodWarm, M_Prop_M_WoodDark ... |
| Prop_MineCart | Prop | 4 | 1,200 | 400 | Box, Cone, Cylinder, Icosphere, Prism | M_Prop_M_WoodDark, M_Prop_M_PrismCrystal, M_CaveStone, M_Prop_M_CastIron |
| Prop_SteppingStone | Prop | 2 | 156 | 52 | Icosphere, Prism | M_Prop_M_Moss, M_SteppingStone |
| Prop_ThrownPotion | Prop | 5 | 1,332 | 444 | Box, Lathe, Prism, Torus | M_Alchemist_Glass, M_Prop_M_BrassTrim, M_Prop_M_Cork, M_Prop_M_WaxSeal ... |
| ForestTerrainMesh | TerrainWater | 1 | 55,296 | 18,432 | Grid/Stream/Disc Heightfield | M_Forest_Ground / M_Creek_Water |
| MistyCreekStreamMesh | TerrainWater | 1 | 130 | 192 | Grid/Stream/Disc Heightfield | M_Forest_Ground / M_Creek_Water |
| MuddyPondSurfaceMesh | TerrainWater | 1 | 169 | 308 | Grid/Stream/Disc Heightfield | M_Forest_Ground / M_Creek_Water |
| PurePondSurfaceMesh | TerrainWater | 1 | 169 | 308 | Grid/Stream/Disc Heightfield | M_Forest_Ground / M_Creek_Water |
| TOTAL (46 Aset) | All | 216 | 125,329 | 49,027 | Pure-Code Engine | 100% Zero Blender |

## 3. Katalog 12 Custom URP HLSL Shaders

| File Shader | Nama Shader URP | Baris | Teknik & Fungsi |
|---|---|---:|---|
| AlchemyStylizedPhong.shader | AlchemyForest/StylizedPhong | 494 | Halfway Blinn-Phong + wrapped cel diffuse + normal TBN + Fresnel rim + macro noise. |
| StylizedTerrain.shader | AlchemyForest/StylizedTerrain | 448 | Splat blending 4-kanal RGBA (Meadow/Dirt/Mire/Den/Quarry) + cel terrain cliff shadow. |
| StylizedFoliage.shader | AlchemyForest/StylizedFoliage | 452 | Vertex displacement ayunan angin berbobot tinggi + subsurface backlit translucency. |
| MutatedHerbPulse.shader | AlchemyForest/MutatedHerbPulse | 413 | Pergeseran hue, denyut emisi sinusoidal, & Fresnel glow herba mutasi nokturnal. |
| PotionLiquidWobble.shader | AlchemyForest/PotionLiquidWobble | 385 | Simulasi goyangan fluida 3D, pola pusaran warna swirl internal, & Fresnel meniscus kaca. |
| EnemyDissolve.shader | AlchemyForest/EnemyDissolve | 361 | Dissolve noise 3D bercahaya tepi saat musuh kalah + lapisan efek es beku (_FrostAmount). |
| StylizedWater.shader | AlchemyForest/StylizedWater | 306 | Gelombang dual-axis, riak Quintic C2, pembiasan SceneColor, & Cellular Voronoi foam tepi. |
| SunlitGradientSky.shader | AlchemyForest/SunlitGradientSky | 215 | Langit prosedural Siang/Senja/Malam dengan disk matahari, halo, awan noise, & bintang. |
| GroundRingAura.shader | AlchemyForest/GroundRingAura | 114 | Cincin/mandala SDF berdenyut & segmen putus untuk Crystallizer, area lempar, & aura zona. |
| AlchemyBrewCircle.shader | AlchemyForest/BrewCircleVfx | 112 | Lingkaran alkimia polar-SDF berotasi + mode Paradox/Chaos & konversi warna HSV->RGB. |
| SlashArcVfx.shader | AlchemyForest/SlashArcVfx | 111 | Jejak tebasan pedang-tongkat dinamis dengan dukungan pembalikan sumbu arah tebas (_Flip). |
| ParticleSoftGlow.shader | AlchemyForest/ParticleSoftGlow | 108 | Partikel aditif/alpha dengan radial mask matematis serta material Contact Shadow lantai. |

## 4. Katalog 7 Rig Karakter & 38 Animation Clips

| Karakter | Hierarki Bone | Jumlah | Klip Animasi |
|---|---|---:|---|
| Alchemist (Hero) | 21 Part / Spine-Neck-Head-Arms-Legs-Satchel-Scarf-HatTip | 18 Klip | Idle, Walk, Run, Jump, Fall, Dash, Gather, MineStrike, Brew, Drink, CoatBlade, AimThrow, Throw, Attack1, Attack2, Attack3, Hurt, Knockout |
| Enemy_MireBeetle | 13 Part / Karapas + Tanduk Bézier + 6 Kaki + Kantung Asam | 4 Klip | Idle, Crawl, Attack, Hit |
| Enemy_ShadowWolf | 11 Part / Torso-Kepala-Rahang-Ekor-4 Kaki Articulated | 4 Klip | Idle, Run, Attack, Hit |
| Enemy_SporeSlime | 4 Part / Badan Lathe Kenyal + Inti Mata + Tudung Jamur | 4 Klip | Idle, Hop, Attack, Hit |
| Enemy_StoneGolem | 11 Part / Bahu Batu-Inti Kristal-Lengan/Kaki Engsel | 4 Klip | Idle, Walk, Slam, Hit |
| NPC_Merchant | 13 Part / Pedagang Berjubah + Kacamata + Lentera Tangan | 2 Klip | Idle, Greet |
| Morph_Frog | 11 Part / Katak Misty Creek & Hasil Polymorph Potion | 2 Klip | Idle, Hop |

## 5. Hasil Verifikasi & Paket Distribusi

| Pemeriksaan | Hasil | Status |
|---|---|---|
| Pemindaian Aturan Statis (tools/scan_rules.py) (79 file .cs / .shader / .py dipindai) | COMMENT_HITS = 0, TMP_BAD_CHARS = 0, BLENDER_ASSETS_REMAINING = 0 | **LULUS** |
| Build Scene & Baking Aset Prosedural (BuildInitialScene) (Baking tekstur, 35 prop/env/herb, 7 rig karakter, font SDF 2048px, & 29 ikon) | 3 tekstur Alchemist 1024px, 42 prefab, 38 klip animasi, 0 Console error/warning | **LULUS** |
| EditMode Unit Tests (HarmonicAlchemyEngineTests) (63 test otomatis: kimia HPAE, validasi topologi 42 mesh & 7 rig, teks/save/audio, 5 fitur baru, & verifikasi panel Credits) | TOTAL = 63, Passed = 63, Failed = 0, Skipped = 0 | **LULUS** |
| Visual & Integrity Audit (AlchemyVisualVerifier.cs -> RunVisualAudit) (Validasi UI raycast/panel (termasuk CreditsScrim), zero CreatePrimitive/RecalculateNormals, & 26 tangkapan layar 1920x1080) | AUDIT_PASS: renderers=661, solidColliders=114, 26/26 screenshot sukses dirender | **LULUS** |
| Standalone Build Windows 64-bit (BuildWindowsPlayer) (Kompilasi player Win64 x86_64 D3D12 + pengemasan ZIP distributable bersih) | WIN64_BUILD_EXIT = 0; BUILD_SUCCEEDED; AlchemyForest3D_Win64.zip = 44.51 MB (183 file) | **LULUS** |

- **Distribusi Main:** Ekstrak `D:\projectKomgraf\Builds\AlchemyForest3D_Win64.zip` (`44.51 MB`, `183` file termasuk `README_CARA_MAIN.txt`), jalankan `AlchemyForest3D.exe`. Layar **Credits** dapat dibuka langsung dari *Title Screen* maupun *Pause Menu*. Upload `.zip` ke **itch.io** atau **GitHub Releases**.
- **Repositori GitHub:** `.gitignore` tersedia di `D:\projectKomgraf\.gitignore` untuk mengecualikan `Library/`, `Temp/`, `Logs/`, `Builds/`, dan file proyek IDE.
