using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using AlchemyForest.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class AlchemyVisualVerifier
{
    [MenuItem("AlchemyForest/Run Visual Audit")]
    public static void RunVisualAudit()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/AlchemyForest.unity", OpenSceneMode.Single);

        List<string> issues = new List<string>();

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (Renderer r in renderers)
        {
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || m.name == "Default-Material")
                {
                    issues.Add("Default-Material on " + r.gameObject.name);
                }
            }
        }

        if (RenderSettings.skybox == null || RenderSettings.skybox.shader == null || RenderSettings.skybox.shader.name != "AlchemyForest/SunlitGradientSky")
        {
            issues.Add("Skybox not using AlchemyForest/SunlitGradientSky");
        }

        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            issues.Add("Missing Main Camera");
        }
        else
        {
            UniversalAdditionalCameraData ucd = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (ucd == null || !ucd.renderPostProcessing)
            {
                issues.Add("Main Camera post-processing disabled");
            }
        }

        string[] ctrlPaths =
        {
            ProceduralAssetBaker.ControllersDir + "/AlchemistController.controller",
            ProceduralAssetBaker.ControllersDir + "/SlimeController.controller",
            ProceduralAssetBaker.ControllersDir + "/WolfController.controller",
            ProceduralAssetBaker.ControllersDir + "/GolemController.controller",
            ProceduralAssetBaker.ControllersDir + "/MerchantController.controller",
            ProceduralAssetBaker.ControllersDir + "/FrogController.controller",
            ProceduralAssetBaker.ControllersDir + "/BeetleController.controller"
        };
        foreach (string cp in ctrlPaths)
        {
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
            if (ac == null)
            {
                issues.Add("Missing controller " + cp);
                continue;
            }
            foreach (ChildAnimatorState st in ac.layers[0].stateMachine.states)
            {
                if (st.state.motion == null)
                {
                    issues.Add("Null motion in " + cp + " state " + st.state.name);
                }
            }
        }

        GameObject beetleGo = GameObject.Find("Enemy_MireBeetle_01");
        EnemyCreatureAI beetleAi = beetleGo != null ? beetleGo.GetComponent<EnemyCreatureAI>() : null;
        if (beetleAi == null)
        {
            issues.Add("Missing Enemy_MireBeetle_01 EnemyCreatureAI");
        }
        else if (beetleAi.CreatureAnimator == null)
        {
            issues.Add("Enemy_MireBeetle_01 has null CreatureAnimator");
        }

        GameObject hutCols = GameObject.Find("HutColliders");
        if (hutCols == null || hutCols.GetComponentsInChildren<Collider>(true).Length < 12)
        {
            issues.Add("Missing compound HutColliders (<12)");
        }
        if (Object.FindFirstObjectByType<CottageDoorInteractable>() == null)
        {
            issues.Add("Missing CottageDoorInteractable");
        }
        GameObject moondewGo = GameObject.Find("Herb_Moondew_01");
        GameObject mossRock3Go = GameObject.Find("Env_MossRock_03");
        if (moondewGo == null)
        {
            issues.Add("Missing Herb_Moondew_01");
        }
        else if (mossRock3Go != null)
        {
            Vector3 mp = moondewGo.transform.position;
            Vector3 rp = mossRock3Go.transform.position;
            float flatDist = Vector2.Distance(new Vector2(mp.x, mp.z), new Vector2(rp.x, rp.z));
            if (flatDist < 1.5f)
            {
                issues.Add("Herb_Moondew_01 overlaps Env_MossRock_03 collider (dist=" + flatDist.ToString("0.00") + "m)");
            }
        }
        GameObject boundary = GameObject.Find("WorldBoundary");
        if (boundary == null || boundary.GetComponentsInChildren<Collider>(true).Length < 8)
        {
            issues.Add("Missing 8-wall WorldBoundary");
        }

        Collider[] allColliders = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
        int solidCount = 0;
        foreach (Collider c in allColliders)
        {
            if (!c.isTrigger && c.enabled) solidCount++;
        }
        if (solidCount < 55)
        {
            issues.Add("Insufficient solid environment colliders: " + solidCount);
        }

        string[] fontPaths = { "UI/Fonts/AlchemyDisplaySDF", "UI/Fonts/AlchemyBodySDF", "UI/Fonts/AlchemyBodyBoldSDF" };
        foreach (string fp in fontPaths)
        {
            TMP_FontAsset fa = Resources.Load<TMP_FontAsset>(fp);
            if (fa == null)
            {
                issues.Add("Missing SDF font " + fp);
            }
            else if (fa.material == null || fa.material.shader == null || !fa.material.shader.name.Contains("SSD"))
            {
                issues.Add("Font not using SSD shader: " + fp);
            }
        }

        if (Resources.Load<Sprite>("UI/Art/ui_book_spread") == null) issues.Add("Missing ui_book_spread");
        if (Resources.Load<Sprite>("UI/Art/ui_bag") == null) issues.Add("Missing ui_bag");

        VerifyRendered3DIcons(issues);

        string logsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
        Directory.CreateDirectory(logsDir);

        if (mainCam != null)
        {
            Vector3 savedPos = mainCam.transform.position;
            Quaternion savedRot = mainCam.transform.rotation;

            GameStateHub hub = Object.FindFirstObjectByType<GameStateHub>();
            AlchemyQuestController questCtrl = Object.FindFirstObjectByType<AlchemyQuestController>();
            DayNightCycleController dayNight = Object.FindFirstObjectByType<DayNightCycleController>();
            AlchemySaveSystem saveSys = Object.FindFirstObjectByType<AlchemySaveSystem>();
            GameShellUi shellUi = Object.FindFirstObjectByType<GameShellUi>();
            AlchemyHudPresenter hud = Object.FindFirstObjectByType<AlchemyHudPresenter>();
            EnemyWorldHudController enemyHud = Object.FindFirstObjectByType<EnemyWorldHudController>();
            InventoryUi inventoryUi = Object.FindFirstObjectByType<InventoryUi>();
            GrimoireAndMerchantUi grimoire = Object.FindFirstObjectByType<GrimoireAndMerchantUi>();
            WorkstationAndCauldronUi cauldron = Object.FindFirstObjectByType<WorkstationAndCauldronUi>();
            BrewCutsceneController cutscene = Object.FindFirstObjectByType<BrewCutsceneController>();

            InvokeNonPublic(cutscene, "Awake");
            InvokeNonPublic(grimoire, "Awake");
            InvokeNonPublic(cauldron, "Awake");
            InvokeNonPublic(inventoryUi, "Awake");
            InvokeNonPublic(enemyHud, "Awake");
            InvokeNonPublic(hud, "Awake");
            InvokeNonPublic(shellUi, "Awake");
            InvokeNonPublic(saveSys, "Awake");
            InvokeNonPublic(dayNight, "Awake");
            InvokeNonPublic(questCtrl, "Awake");
            InvokeNonPublic(hub, "Awake");

            if (hub != null && hub.Inventory.Reagents.Count >= 2 && hub.Inventory.BrewedPotions.Count == 0)
            {
                CauldronSession s1 = new CauldronSession { Heat = HeatLevel.Boil };
                s1.Reagents.Add(hub.Inventory.Reagents[0]);
                s1.Reagents.Add(hub.Inventory.Reagents[1]);
                hub.Inventory.AddPotion(hub.BrewResolver.Resolve(s1, hub.GetExtraRules()));
                SubstanceOperationResult processed = hub.Operators.Execute(ProcessStationType.Calcination, hub.Inventory.Reagents[0], new OperatorContext { Duration = 0.62f });
                hub.Inventory.AddReagent(processed.PrimaryOutput);
            }

            Transform mainTf = hud != null ? hud.transform.Find("AlchemyCanvas") : null;
            Canvas uiCanvas = mainTf != null ? mainTf.GetComponent<Canvas>() : null;
            if (uiCanvas == null)
            {
                issues.Add("Missing AlchemyCanvas");
            }
            else
            {
                if (!uiCanvas.gameObject.activeSelf) issues.Add("AlchemyCanvas is inactive");
                if (cutscene != null && cutscene.CutsceneCanvas == uiCanvas) issues.Add("EnsureMainCanvas hijacked BrewCutsceneCanvas!");
                if (uiCanvas.transform.Find("TitleOverlay") == null) issues.Add("TitleOverlay missing from AlchemyCanvas");
                if (uiCanvas.transform.Find("GameplayHudRoot") == null) issues.Add("GameplayHudRoot missing from AlchemyCanvas");
                if (uiCanvas.transform.Find("InventoryBackdrop") == null) issues.Add("InventoryBackdrop missing from AlchemyCanvas");
                if (uiCanvas.transform.Find("GrimoireBackdrop") == null) issues.Add("GrimoireBackdrop missing from AlchemyCanvas");
                if (uiCanvas.transform.Find("CreditsScrim") == null) issues.Add("CreditsScrim missing from AlchemyCanvas");

                uiCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                uiCanvas.worldCamera = mainCam;
                uiCanvas.planeDistance = 0.55f;
            }

            Vector3 behindPos = new Vector3(0.24f, 2.00f, -7.25f);
            Vector3 behindLook = new Vector3(0.24f, 1.00f, -3.50f);

            if (hud != null) hud.SetPreviewVisible(false);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, new Vector3(3.45f, 3.85f, -7.85f), new Vector3(0.0f, 1.90f, 2.80f), Path.Combine(logsDir, "verify_title_screen.png"));

            Transform titleOverlay = uiCanvas != null ? uiCanvas.transform.Find("TitleOverlay") : null;
            if (titleOverlay != null) titleOverlay.gameObject.SetActive(false);

            mainCam.transform.position = behindPos;
            mainCam.transform.LookAt(behindLook);
            if (hud != null) hud.SetPreviewVisible(true);
            ForceUiAndTmpUpdate(uiCanvas);
            VerifyHudIntegrity(uiCanvas, issues);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_cottage_exterior.png"));

            if (enemyHud != null)
            {
                mainCam.transform.position = new Vector3(7.4f, 2.35f, 1.4f);
                mainCam.transform.LookAt(new Vector3(11.4f, 0.85f, 3.8f));
                enemyHud.ForceRefreshForCamera(mainCam, true);
                ForceUiAndTmpUpdate(uiCanvas);
                RenderCapture(mainCam, mainCam.transform.position, new Vector3(11.4f, 0.85f, 3.8f), Path.Combine(logsDir, "verify_combat_hud.png"));
                enemyHud.ForceRefreshForCamera(mainCam, false);
            }

            if (hud != null) hud.SetPreviewVisible(false);
            CottageDoorInteractable door = Object.FindFirstObjectByType<CottageDoorInteractable>();
            if (door != null)
            {
                door.transform.localRotation = Quaternion.Euler(0.0f, 180.0f - 96.0f, 0.0f);
            }
            if (uiCanvas != null) uiCanvas.gameObject.SetActive(false);
            RenderCapture(mainCam, new Vector3(1.35f, 2.35f, 0.25f), new Vector3(0.0f, 1.35f, 5.20f), Path.Combine(logsDir, "verify_cottage_interior.png"));
            if (uiCanvas != null) uiCanvas.gameObject.SetActive(true);

            if (inventoryUi != null) inventoryUi.ShowInventoryForPreview();
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_inventory_bag.png"));

            if (inventoryUi != null) inventoryUi.ShowInventoryToolsForPreview();
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_inventory_tools.png"));

            InvokeNonPublic(inventoryUi, "ClosePanel");
            if (grimoire != null) grimoire.ShowGrimoireTabForPreview(0);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_grimoire_recipes.png"));

            if (grimoire != null) grimoire.ShowGrimoireTabForPreview(1);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_grimoire_hd.png"));

            if (grimoire != null) grimoire.ShowGrimoireTabForPreview(2);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_grimoire_stations.png"));

            if (grimoire != null) grimoire.ShowGrimoireTabForPreview(3);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_grimoire_fieldguide.png"));

            if (grimoire != null) grimoire.ShowMerchantForPreview(0);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, new Vector3(-7.9f, 1.55f, -3.5f), new Vector3(-11.0f, 1.15f, -2.0f), Path.Combine(logsDir, "verify_merchant_shop.png"));

            if (grimoire != null) grimoire.ShowMerchantForPreview(1);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderCapture(mainCam, new Vector3(-7.9f, 1.55f, -3.5f), new Vector3(-11.0f, 1.15f, -2.0f), Path.Combine(logsDir, "verify_merchant_reagents.png"));

            InvokeNonPublic(grimoire, "CloseAll");
            if (uiCanvas != null) uiCanvas.gameObject.SetActive(false);
            RenderCapture(mainCam, new Vector3(13.8f, 2.5f, 10.3f), new Vector3(21.5f, 1.4f, 18.0f), Path.Combine(logsDir, "verify_mine_cavern.png"));
            RenderCapture(mainCam, new Vector3(10.2f, 3.0f, -8.2f), new Vector3(15.5f, 0.8f, -13.5f), Path.Combine(logsDir, "verify_slime_mire.png"));
            RenderCapture(mainCam, new Vector3(-10.8f, 2.8f, 8.8f), new Vector3(-16.5f, 1.0f, 14.0f), Path.Combine(logsDir, "verify_shadow_den.png"));
            RenderCapture(mainCam, new Vector3(5.8f, 3.6f, -1.6f), new Vector3(10.8f, 0.25f, -6.2f), Path.Combine(logsDir, "verify_misty_creek.png"));
            RenderCapture(mainCam, new Vector3(1.5f, 2.15f, -7.1f), new Vector3(1.9f, 0.72f, -2.55f), Path.Combine(logsDir, "verify_crystallizer_courtyard.png"));
            if (uiCanvas != null) uiCanvas.gameObject.SetActive(true);
            CaptureStationPreview(mainCam, cauldron, uiCanvas, ProcessStationType.Ablution, Path.Combine(logsDir, "verify_station_preview.png"));
            CaptureStationPreview(mainCam, cauldron, uiCanvas, ProcessStationType.Maceration, Path.Combine(logsDir, "verify_station_maceration.png"));
            CaptureStationPreview(mainCam, cauldron, uiCanvas, ProcessStationType.Crystallization, Path.Combine(logsDir, "verify_station_crystallizer.png"));

            CauldronInteractable ci = Object.FindFirstObjectByType<CauldronInteractable>();
            Vector3 cPos = ci != null && ci.CameraFocusPoint != null ? ci.CameraFocusPoint.position : new Vector3(0.35f, 1.68f, 1.15f);
            Vector3 cTarget = ci != null ? ci.transform.position + Vector3.up * 0.75f : new Vector3(0.0f, 1.03f, 3.40f);
            if (cauldron != null) cauldron.ShowCauldronForPreview();
            VerifyCauldronAndBookRoundTrip(uiCanvas, hub, cauldron, grimoire, issues);
            ForceUiAndTmpUpdate(uiCanvas);
            RenderFramedFocusCapture(mainCam, cPos, cTarget, Path.Combine(logsDir, "verify_cauldron_hd.png"));

            InvokeNonPublic(cauldron, "ClosePanels");
            if (cutscene != null && hub != null && hub.Inventory.BrewedPotions.Count > 0)
            {
                PlayerAlchemistController player = Object.FindFirstObjectByType<PlayerAlchemistController>();
                AlchemistWeaponController weapon = Object.FindFirstObjectByType<AlchemistWeaponController>();
                Vector3 savedPlayerPos = player != null ? player.transform.position : Vector3.zero;
                Quaternion savedPlayerRot = player != null ? player.transform.rotation : Quaternion.identity;
                if (player != null)
                {
                    Vector3 cw = ci != null ? ci.transform.position : new Vector3(0.0f, 0.28f, 3.40f);
                    player.transform.position = cw + new Vector3(-0.98f, 0.0f, -0.78f);
                    Vector3 lookC = cw - player.transform.position;
                    lookC.y = 0.0f;
                    if (lookC.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(lookC.normalized, Vector3.up);
                }
                if (weapon != null) weapon.CacheSocketPose();
                if (uiCanvas != null) uiCanvas.gameObject.SetActive(false);

                cutscene.ShowCutsceneForPreview(hub.Inventory.BrewedPotions[0], true);
                Canvas cutsceneCanvas = cutscene.CutsceneCanvas;
                if (cutsceneCanvas != null)
                {
                    cutsceneCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    cutsceneCanvas.worldCamera = mainCam;
                    cutsceneCanvas.planeDistance = 0.48f;
                }
                ForceUiAndTmpUpdate(cutsceneCanvas);
                RenderCapture(mainCam, cutscene.GetPreviewCameraPos(), cutscene.GetPreviewCameraLookTarget(), Path.Combine(logsDir, "verify_brew_cutscene.png"));
                cutscene.EndCutsceneImmediate();

                if (uiCanvas != null) uiCanvas.gameObject.SetActive(true);
                if (player != null)
                {
                    player.transform.position = savedPlayerPos;
                    player.transform.rotation = savedPlayerRot;
                }
            }

            if (shellUi != null)
            {
                shellUi.ShowVictoryPreview(true);
                ForceUiAndTmpUpdate(uiCanvas);
                RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_ending_victory.png"));
                shellUi.ShowVictoryPreview(false);

                shellUi.ShowPausePreview(true);
                ForceUiAndTmpUpdate(uiCanvas);
                RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_pause_menu.png"));
                shellUi.ShowPausePreview(false);

                shellUi.ShowCreditsPreview(true);
                ForceUiAndTmpUpdate(uiCanvas);
                RenderCapture(mainCam, behindPos, behindLook, Path.Combine(logsDir, "verify_credits_screen.png"));
                shellUi.ShowCreditsPreview(false);
            }

            if (dayNight != null && hud != null)
            {
                hud.SetPreviewVisible(true);
                dayNight.PreviewTimeOfDay(2, 0.92f);
                hud.RefreshDayClock();
                mainCam.transform.position = new Vector3(3.45f, 3.85f, -7.85f);
                mainCam.transform.LookAt(new Vector3(0.0f, 1.90f, 2.80f));
                hud.ForceRefreshCompass(mainCam);
                ForceUiAndTmpUpdate(uiCanvas);
                RenderCapture(mainCam, mainCam.transform.position, new Vector3(0.0f, 1.90f, 2.80f), Path.Combine(logsDir, "verify_night_forest.png"));
                dayNight.SetTimeState(1, 0.36f);
                hud.SetPreviewVisible(false);
            }

            mainCam.transform.position = savedPos;
            mainCam.transform.rotation = savedRot;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/AlchemyForest.unity", OpenSceneMode.Single);

        VerifyZeroBlenderAndPureCodeGate(issues);

        if (issues.Count > 0)
        {
            foreach (string issue in issues)
            {
                Debug.LogError("[AlchemyVisualVerifier] FAIL: " + issue);
            }
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
        else
        {
            Debug.Log("[AlchemyVisualVerifier] AUDIT_PASS: renderers=" + renderers.Length + " solidColliders=" + solidCount);
        }
    }

    private static void VerifyZeroBlenderAndPureCodeGate(List<string> issues)
    {
        string[] allFiles = Directory.GetFiles(Application.dataPath, "*.*", SearchOption.AllDirectories);
        string[] bannedExts = { ".fbx", ".blend", ".obj", ".glb", ".gltf", ".dae" };
        for (int i = 0; i < allFiles.Length; i++)
        {
            string file = allFiles[i];
            string ext = Path.GetExtension(file);
            for (int e = 0; e < bannedExts.Length; e++)
            {
                if (string.Equals(ext, bannedExts[e], System.StringComparison.OrdinalIgnoreCase))
                {
                    issues.Add("Banned 3D model asset remains: " + file);
                }
            }
            string name = Path.GetFileName(file);
            if (name.StartsWith("T_Alchemist_", System.StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ext, ".png", System.StringComparison.OrdinalIgnoreCase))
            {
                issues.Add("Legacy Blender texture remains: " + file);
            }
        }

        string[] codeDirs =
        {
            Path.Combine(Application.dataPath, "Scripts"),
            Path.Combine(Application.dataPath, "Editor")
        };
        string tokPrim = "Create" + "Primitive";
        string tokNorm = "Recalculate" + "Normals";
        string tokTan = "Recalculate" + "Tangents";
        for (int d = 0; d < codeDirs.Length; d++)
        {
            if (!Directory.Exists(codeDirs[d])) continue;
            string[] csFiles = Directory.GetFiles(codeDirs[d], "*.cs", SearchOption.AllDirectories);
            for (int f = 0; f < csFiles.Length; f++)
            {
                string text = File.ReadAllText(csFiles[f]);
                if (text.IndexOf(tokPrim, System.StringComparison.Ordinal) >= 0)
                {
                    issues.Add("Forbidden primitive call in: " + csFiles[f]);
                }
                if (text.IndexOf(tokNorm, System.StringComparison.Ordinal) >= 0 || text.IndexOf(tokTan, System.StringComparison.Ordinal) >= 0)
                {
                    issues.Add("Forbidden Unity normal/tangent helper in: " + csFiles[f]);
                }
            }
        }
    }

    private static void VerifyRendered3DIcons(List<string> issues)
    {
        string iconsDir = Path.Combine(Application.dataPath, "Resources", "UI", "Icons");
        if (!Directory.Exists(iconsDir))
        {
            issues.Add("Missing Icons directory: " + iconsDir);
            return;
        }

        string[] pngFiles = Directory.GetFiles(iconsDir, "*.png");
        if (pngFiles.Length < 29)
        {
            issues.Add("Expected 29 rendered 3D icons, found " + pngFiles.Length);
        }

        foreach (string file in pngFiles)
        {
            byte[] bytes = File.ReadAllBytes(file);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, bytes) || tex.width < 128 || tex.height < 128)
            {
                issues.Add("Invalid icon texture dimensions: " + Path.GetFileName(file));
                Object.DestroyImmediate(tex);
                continue;
            }

            Color[] px = tex.GetPixels();
            Color corner = px[0];
            int opaqueCount = 0;
            float minL = 1.0f;
            float maxL = 0.0f;
            for (int i = 0; i < px.Length; i++)
            {
                if (px[i].a > 0.25f)
                {
                    opaqueCount++;
                    float lum = px[i].r * 0.30f + px[i].g * 0.59f + px[i].b * 0.11f;
                    if (lum < minL) minL = lum;
                    if (lum > maxL) maxL = lum;
                }
            }

            float opaqueRatio = opaqueCount / (float)px.Length;
            float lumaRange = maxL - minL;
            if (corner.a > 0.10f || opaqueRatio < 0.04f || lumaRange < 0.12f)
            {
                issues.Add(string.Format("Blank or solid-gray icon {0}: cornerA={1:0.00} opaque={2:0.00} range={3:0.00}", Path.GetFileName(file), corner.a, opaqueRatio, lumaRange));
            }
            Object.DestroyImmediate(tex);
        }
    }

    private static void CaptureStationPreview(Camera cam, WorkstationAndCauldronUi ui, Canvas uiCanvas, ProcessStationType stType, string outPath)
    {
        AlchemyStationInteractable match = null;
        foreach (AlchemyStationInteractable st in Object.FindObjectsByType<AlchemyStationInteractable>(FindObjectsSortMode.None))
        {
            if (st.StationType == stType)
            {
                match = st;
                break;
            }
        }
        Vector3 anchorPos = match != null && match.CameraFocusPoint != null ? match.CameraFocusPoint.position : new Vector3(1.45f, 1.65f, 2.75f);
        Vector3 lookPos = match != null ? match.transform.position + Vector3.up * 0.70f : new Vector3(3.35f, 0.95f, 1.80f);
        if (ui != null) ui.ShowStationForPreview(stType);
        ForceUiAndTmpUpdate(uiCanvas);
        RenderFramedFocusCapture(cam, anchorPos, lookPos, outPath);
    }

    private static void RenderFramedFocusCapture(Camera cam, Vector3 camPos, Vector3 lookTarget, string outPath)
    {
        Vector3 baseFwd = (lookTarget - camPos).normalized;
        Vector3 baseRight = Vector3.Cross(Vector3.up, baseFwd).normalized;
        RenderCapture(cam, camPos, lookTarget + baseRight * 0.62f, outPath);
    }

    private static void InvokeNonPublic(object target, string methodName)
    {
        if (target == null) return;
        MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (mi != null && mi.GetParameters().Length == 0)
        {
            mi.Invoke(target, null);
        }
    }

    private static void ForceUiAndTmpUpdate(Canvas canvas)
    {
        Canvas.ForceUpdateCanvases();
        if (canvas == null) return;
        TMP_Text[] texts = canvas.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text t in texts)
        {
            if (t.gameObject.activeInHierarchy)
            {
                t.ForceMeshUpdate(true, true);
            }
        }
        Canvas.ForceUpdateCanvases();
    }

    private static void VerifyHudIntegrity(Canvas uiCanvas, List<string> issues)
    {
        if (uiCanvas == null) return;

        Transform hudRoot = uiCanvas.transform.Find("GameplayHudRoot");
        if (hudRoot == null)
        {
            issues.Add("Missing GameplayHudRoot under AlchemyCanvas");
            return;
        }

        Transform heldCard = hudRoot.Find("HudHeldItemCard");
        if (heldCard == null)
        {
            issues.Add("Missing HudHeldItemCard under GameplayHudRoot");
        }
        else
        {
            if (!heldCard.gameObject.activeInHierarchy)
            {
                issues.Add("HudHeldItemCard is inactive in hierarchy");
            }
            Transform titleTf = FindDescendantTransform(heldCard, "HeldTitleTxt");
            TMP_Text titleTxt = titleTf != null ? titleTf.GetComponent<TMP_Text>() : null;
            if (titleTxt == null || string.IsNullOrWhiteSpace(titleTxt.text))
            {
                issues.Add("HudHeldItemCard HeldTitleTxt missing or empty");
            }
            Transform descTf = FindDescendantTransform(heldCard, "HeldDescTxt");
            TMP_Text descTxt = descTf != null ? descTf.GetComponent<TMP_Text>() : null;
            if (descTxt == null || string.IsNullOrWhiteSpace(descTxt.text))
            {
                issues.Add("HudHeldItemCard HeldDescTxt missing or empty");
            }
        }

        string[] nonInteractivePanels =
        {
            "HudStatsCard",
            "HudBuffsCard",
            "HudQuestCard",
            "HudHeldItemCard",
            "HudCompassBar",
            "HudNextStepCard",
            "HudHintsCard",
            "HudDayClockCard",
            "ToastPanel",
            "PromptPanel",
            "HudWeaponBadge",
            "MilestoneBanner",
            "EnemyWorldHudLayer"
        };
        for (int p = 0; p < nonInteractivePanels.Length; p++)
        {
            string panelName = nonInteractivePanels[p];
            Transform panelTf = FindDescendantTransform(uiCanvas.transform, panelName);
            if (panelTf == null)
            {
                issues.Add("Missing HUD panel " + panelName);
                continue;
            }
            UnityEngine.UI.Graphic[] graphics = panelTf.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            for (int g = 0; g < graphics.Length; g++)
            {
                if (graphics[g] != null && graphics[g].raycastTarget)
                {
                    issues.Add("HUD graphic has raycastTarget=true: " + panelName + "/" + graphics[g].gameObject.name);
                }
            }
        }

        Transform beltPanel = hudRoot.Find("PotionBeltPanel");
        if (beltPanel == null)
        {
            issues.Add("Missing PotionBeltPanel under GameplayHudRoot");
        }
        else
        {
            for (int i = 0; i < 6; i++)
            {
                string slotName = "BeltSlot_" + i;
                Transform slotTf = beltPanel.Find(slotName);
                if (slotTf == null)
                {
                    issues.Add("Missing " + slotName + " under PotionBeltPanel");
                    continue;
                }
                UnityEngine.UI.Image slotImg = slotTf.GetComponent<UnityEngine.UI.Image>();
                if (slotImg == null || !slotImg.raycastTarget)
                {
                    issues.Add(slotName + " missing root Image or raycastTarget is false");
                }
            }
        }

        string[] hudButtons = { "HudBagBtn", "HudGrimoireBtn" };
        for (int b = 0; b < hudButtons.Length; b++)
        {
            string btnName = hudButtons[b];
            Transform btnTf = hudRoot.Find(btnName);
            if (btnTf == null)
            {
                issues.Add("Missing " + btnName + " under GameplayHudRoot");
                continue;
            }
            UnityEngine.UI.Image btnImg = btnTf.GetComponent<UnityEngine.UI.Image>();
            if (btnImg == null || !btnImg.raycastTarget)
            {
                issues.Add(btnName + " missing root Image or raycastTarget is false");
            }
        }
    }

    private static void VerifyCauldronAndBookRoundTrip(Canvas uiCanvas, GameStateHub hub, WorkstationAndCauldronUi cauldron, GrimoireAndMerchantUi grimoire, List<string> issues)
    {
        int maxCauldronReagents = WorkstationAndCauldronUi.MaxCauldronReagents;
        if (maxCauldronReagents != 6)
        {
            issues.Add("Expected WorkstationAndCauldronUi.MaxCauldronReagents == 6, got " + maxCauldronReagents);
        }

        Transform cauldronDock = uiCanvas != null ? uiCanvas.transform.Find("CauldronDock") : null;
        if (cauldronDock == null)
        {
            issues.Add("Missing CauldronDock under AlchemyCanvas");
            return;
        }

        CountCauldronSlotTransforms(cauldronDock, out int initialRemoveCount, out int initialEmptyCount);
        int initialTotalSlots = initialRemoveCount + initialEmptyCount;
        if (initialTotalSlots != 6)
        {
            issues.Add("Expected 6 CauldronDock slots (SlotRemove_ + SlotEmpty_), found " + initialTotalSlots);
        }

        if (hub != null && grimoire != null && cauldron != null)
        {
            bool initialCauldronActive = cauldronDock.gameObject.activeSelf;
            if (!initialCauldronActive)
            {
                issues.Add("CauldronDock should be active before Book round-trip");
            }

            Transform grimoireBackdrop = uiCanvas != null ? uiCanvas.transform.Find("GrimoireBackdrop") : null;
            if (grimoireBackdrop == null)
            {
                issues.Add("Missing GrimoireBackdrop under AlchemyCanvas");
                return;
            }

            InvokeNonPublic(cauldron, "OnDisable");
            InvokeNonPublic(cauldron, "OnEnable");
            InvokeNonPublic(grimoire, "OnDisable");
            InvokeNonPublic(grimoire, "OnEnable");

            GameShellState savedShellState = hub.ShellState;
            bool savedCutscene = hub.IsCutsceneActive;
            try
            {
                hub.ShellState = GameShellState.Playing;
                hub.IsCutsceneActive = false;

                InvokeNonPublic(grimoire, "ToggleGrimoire");
                if (!hub.IsModalOpen("Grimoire"))
                {
                    issues.Add("Book round-trip: Grimoire modal not open after first ToggleGrimoire");
                }
                if (!hub.IsModalUiOpen)
                {
                    issues.Add("Book round-trip: IsModalUiOpen false after first ToggleGrimoire");
                }
                if (!hub.PendingReturnToCauldron)
                {
                    issues.Add("Book round-trip: PendingReturnToCauldron false after first ToggleGrimoire");
                }
                if (!grimoireBackdrop.gameObject.activeSelf)
                {
                    issues.Add("Book round-trip: GrimoireBackdrop inactive after first ToggleGrimoire");
                }

                InvokeNonPublic(grimoire, "ToggleGrimoire");
                if (!hub.IsModalOpen("Cauldron"))
                {
                    issues.Add("Book round-trip: Cauldron modal not open after second ToggleGrimoire");
                }
                if (!hub.IsModalUiOpen)
                {
                    issues.Add("Book round-trip: IsModalUiOpen false after second ToggleGrimoire");
                }
                if (hub.PendingReturnToCauldron)
                {
                    issues.Add("Book round-trip: PendingReturnToCauldron still true after second ToggleGrimoire");
                }
                if (cauldronDock.gameObject.activeSelf != initialCauldronActive || !cauldronDock.gameObject.activeSelf)
                {
                    issues.Add("Book round-trip: CauldronDock inactive after second ToggleGrimoire");
                }

                CountCauldronSlotTransforms(cauldronDock, out int restoredRemoveCount, out int restoredEmptyCount);
                if (restoredRemoveCount != initialRemoveCount)
                {
                    issues.Add("Book round-trip: SlotRemove_ count mismatch (expected " + initialRemoveCount + ", got " + restoredRemoveCount + ")");
                }
                if (restoredRemoveCount + restoredEmptyCount != 6)
                {
                    issues.Add("Book round-trip: expected 6 CauldronDock slots after restore, got " + (restoredRemoveCount + restoredEmptyCount));
                }
            }
            finally
            {
                hub.ShellState = savedShellState;
                hub.IsCutsceneActive = savedCutscene;
                cauldron.ShowCauldronForPreview();
            }
        }
    }

    private static Transform FindDescendantTransform(Transform root, string targetName)
    {
        if (root == null || string.IsNullOrEmpty(targetName)) return null;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == targetName)
            {
                return all[i];
            }
        }
        return null;
    }

    private static void CountCauldronSlotTransforms(Transform cauldronDock, out int removeCount, out int emptyCount)
    {
        removeCount = 0;
        emptyCount = 0;
        if (cauldronDock == null) return;
        Transform[] all = cauldronDock.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            string n = all[i].name;
            if (n.StartsWith("SlotRemove_")) removeCount++;
            else if (n.StartsWith("SlotEmpty_")) emptyCount++;
        }
    }

    private static void RenderCapture(Camera cam, Vector3 pos, Vector3 lookTarget, string outPath)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(lookTarget);

        int w = 1920;
        int h = 1080;
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture = rt;
        cam.Render();
        cam.Render();
        RenderTexture.active = rt;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();

        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("[AlchemyVisualVerifier] Captured " + outPath);
    }
}
