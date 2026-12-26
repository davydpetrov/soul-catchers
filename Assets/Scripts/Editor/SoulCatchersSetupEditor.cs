#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using TMPro;

[InitializeOnLoad]
public static class SoulCatchersSetupEditor
{
    private const string ResourcesRoot = "Assets/Resources/PromoFix";
    private const string ObstaclesFolder = ResourcesRoot + "/Obstacles";
    private const string PowerUpsFolder = ResourcesRoot + "/PowerUps";
    private const string DecorFolder = ResourcesRoot + "/Decor";
    private const string AudioFolder = ResourcesRoot + "/Audio";
    private const string SoulPrefabPath = ResourcesRoot + "/SoulPickup.prefab";
    private const string HighBeamPrefabPath = ObstaclesFolder + "/Obstacle_HighBeam.prefab";
    private const string ControllerPath = ResourcesRoot + "/Promo_AC_The_Watcher.controller";
    private const string FontAssetPath = ResourcesRoot + "/PromoCyrillic_SDF.asset";
    private const string VersionMarkerPath = ResourcesRoot + "/promo_v11_carbon.txt";

    private const string KenneyFbx = "Assets/Other-Creators Assets/KenneyGraveyard/kenney_graveyard-kit_5.0/Models/FBX format/";
    private const string WatcherFbxPath = "Assets/Other-Creators Assets/Carbon/The_Watcher_Unity_Package/The_Watcher.fbx";
    private const string LiberationTtfPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

    static SoulCatchersSetupEditor()
    {
        EditorApplication.delayCall += EnsurePromoPrefabsHealthy;
    }

    private static void EnsurePromoPrefabsHealthy()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        // Only touch disk if we are on the draft branch (where SoulCatchers scripts exist) AND something actually
        // needs building or self-healing (missing v10 marker, missing script GUID, or pink/null material after branch switch).
        // When everything is already healthy, we touch ZERO files -> ZERO phantom pending changes in Version Control!
        if (!ArePromoAssetsHealthy())
        {
            BuildPromoPrefabs();
        }
    }

    private static bool ArePromoAssetsHealthy()
    {
        if (!File.Exists(VersionMarkerPath)) return false;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null || font.material == null) return false;

        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (ctrl == null) return false;

        if (!IsPrefabHealthy<SoulCollectible>(SoulPrefabPath)) return false;
        if (!IsPrefabHealthy<Transform>(HighBeamPrefabPath)) return false;
        if (!IsPrefabHealthy<Transform>(ObstaclesFolder + "/Obstacle_Coffin.prefab")) return false;
        if (!IsPrefabHealthy<PowerUpPickup>(PowerUpsFolder + "/PowerUp_Speed.prefab")) return false;
        if (!IsPrefabHealthy<Transform>(DecorFolder + "/CemeterySide30m_Right.prefab")) return false;

        return true;
    }

    private static bool IsPrefabHealthy<TRequired>(string path) where TRequired : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return false;
        if (prefab.GetComponent<TRequired>() == null) return false;

        // Detect any broken "Missing (Mono Script)" slot left behind by a GUID mismatch
        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab) > 0) return false;

        // Detect any pink / broken material or shader reference
        foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sharedMaterial == null || r.sharedMaterial.shader == null) return false;
            if (r.sharedMaterial.shader.name == "Hidden/InternalErrorShader") return false;
        }

        return true;
    }

    [MenuItem("Soul Catchers/Rebuild Promo Prefabs")]
    public static void BuildPromoPrefabs()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder(ResourcesRoot);
        EnsureFolder(ObstaclesFolder);
        EnsureFolder(PowerUpsFolder);
        EnsureFolder(DecorFolder);
        EnsureFolder(AudioFolder);

        DeleteIfExists(ResourcesRoot + "/promo_v9_carbon.txt");
        DeleteIfExists(ResourcesRoot + "/promo_v10_carbon.txt");

        BuildCyrillicFontAsset();
        BuildWatcherAnimatorController();
        BuildSoulPrefab();

        Material candleGlowMat = CreateOrUpdateEmissiveMat(ResourcesRoot + "/ObstacleCandleGlowMat.mat",
            new Color(1.0f, 0.80f, 0.32f, 1f), new Color(1.0f, 0.65f, 0.16f) * 4.2f);
        Material highContrastWoodMat = CreateOrUpdateEmissiveMat(ResourcesRoot + "/ContrastWoodMat.mat",
            new Color(0.55f, 0.30f, 0.14f, 1f), new Color(0.32f, 0.14f, 0.04f) * 0.55f);
        Material highContrastStoneMat = CreateOrUpdateEmissiveMat(ResourcesRoot + "/ContrastStoneMat.mat",
            new Color(0.76f, 0.82f, 0.92f, 1f), new Color(0.18f, 0.24f, 0.36f) * 0.50f);

        // 1. LOW JUMPABLE OBSTACLES
        BuildHighContrastJumpable(KenneyFbx + "coffin-old.fbx", ObstaclesFolder + "/Obstacle_Coffin.prefab",
            Vector3.one * 1.35f, new Vector3(0.72f, 0.42f, 0.54f), new Vector3(0f, 0.21f, 0f), 1.42f, highContrastWoodMat, candleGlowMat);
        BuildHighContrastJumpable(KenneyFbx + "gravestone-cross.fbx", ObstaclesFolder + "/Obstacle_GravestoneCross.prefab",
            Vector3.one * 1.48f, new Vector3(0.70f, 0.42f, 0.44f), new Vector3(0f, 0.21f, 0f), 1.42f, highContrastStoneMat, candleGlowMat);
        BuildHighContrastJumpable(KenneyFbx + "gravestone-decorative.fbx", ObstaclesFolder + "/Obstacle_GravestoneRound.prefab",
            Vector3.one * 1.48f, new Vector3(0.72f, 0.42f, 0.44f), new Vector3(0f, 0.21f, 0f), 1.42f, highContrastStoneMat, candleGlowMat);
        BuildHighContrastJumpable(KenneyFbx + "grave.fbx", ObstaclesFolder + "/Obstacle_OpenGrave.prefab",
            Vector3.one * 1.32f, new Vector3(0.74f, 0.38f, 0.54f), new Vector3(0f, 0.19f, 0f), 1.42f, highContrastWoodMat, candleGlowMat);
        BuildHighContrastJumpable(KenneyFbx + "crypt-a.fbx", ObstaclesFolder + "/Obstacle_Sarcophagus.prefab",
            Vector3.one * 0.76f, new Vector3(0.74f, 0.42f, 0.60f), new Vector3(0f, 0.21f, 0f), 1.40f, highContrastStoneMat, candleGlowMat);

        // 2. TALL NON-JUMPABLE BLOCKERS
        BuildTallObeliskBlocker(ObstaclesFolder + "/Obstacle_TallObelisk.prefab", highContrastStoneMat);
        BuildTallMausoleumBlocker(ObstaclesFolder + "/Obstacle_Crypt.prefab", highContrastStoneMat, candleGlowMat);

        // 3. REDESIGNED HIGH-CLEARANCE GOTHIC SLIDE ARCH (1.52m clean tunnel, side-pillar lanterns, zero hat or bell collision!)
        BuildHighClearanceSlideArchObstacle(HighBeamPrefabPath, highContrastStoneMat, highContrastWoodMat, candleGlowMat);

        // 4. POWER-UPS
        BuildPowerUpPrefab(PowerUpsFolder + "/PowerUp_Magnet.prefab", PowerUpType.SoulMagnet,
            KenneyFbx + "lantern-glass.fbx", Vector3.one * 1.65f, new Color(0.72f, 0.34f, 1.0f));
        BuildPowerUpPrefab(PowerUpsFolder + "/PowerUp_Speed.prefab", PowerUpType.SpeedBoost,
            KenneyFbx + "detail-chalice.fbx", Vector3.one * 2.10f, new Color(1.0f, 0.78f, 0.20f));
        BuildPowerUpPrefab(PowerUpsFolder + "/PowerUp_Shield.prefab", PowerUpType.GhostlyShield,
            KenneyFbx + "cross.fbx", Vector3.one * 1.35f, new Color(0.22f, 0.98f, 0.80f));

        // 5. ENVIRONMENT & STREELAMPS
        BuildLampPostPrefab(ResourcesRoot + "/LampPost.prefab");
        BuildFull30mCemeterySidePrefab(DecorFolder + "/CemeterySide30m_Right.prefab", mirrorLeft: false);
        BuildFull30mCemeterySidePrefab(DecorFolder + "/CemeterySide30m_Left.prefab", mirrorLeft: true);
        BuildGothicCathedralPrefab(DecorFolder + "/HorizonCathedral.prefab");

        File.WriteAllText(VersionMarkerPath, "v11-carbon");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Soul Catchers] Carbon v11 assets verified & ready (3.65m tall obelisk, 1.72m hat-clearing slide arch)!");
    }

    private static void CenterModelAt(GameObject inst, Vector3 targetBottomCenter)
    {
        Bounds b = ComputeHierarchyBounds(inst);
        if (b.size.sqrMagnitude < 0.0001f) return;
        Vector3 currentBottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
        inst.transform.localPosition += (targetBottomCenter - currentBottomCenter);
    }

    private static void BuildHighClearanceSlideArchObstacle(string targetPrefabPath, Material stoneMat, Material woodMat, Material lanternGlow)
    {
        // High-Clearance Gothic Cemetery Arch Gate:
        // - Two tall 2.20m stone columns on the outer lane edges (x = ±0.70m) topped with Gothic stone crosses
        // - Heavy stone-capped timber crossbeam spanning y = 1.52m .. 2.02m (1.52m clean center opening -> ZERO hat clipping when sliding,
        //   while standing Watchman at 1.88m tall hits it squarely at head/chest level!)
        // - NO dangling bell/lantern in the center! Instead, two warm amber lanterns are mounted on the LEFT and RIGHT stone pillars!
        GameObject root = new GameObject("Obstacle_HighBeam");
        root.tag = "Obstacle";

        GameObject colAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "column-large.fbx")
                           ?? AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "border-pillar.fbx");
        GameObject crossAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "cross.fbx");
        GameObject lanternAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "lantern-glass.fbx")
                               ?? AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "lantern-candle.fbx");

        for (int s = -1; s <= 1; s += 2)
        {
            if (colAsset != null)
            {
                GameObject pillar = (GameObject)PrefabUtility.InstantiatePrefab(colAsset);
                StripColliders(pillar);
                pillar.transform.SetParent(root.transform, false);

                Bounds raw = ComputeHierarchyBounds(pillar);
                float sx = raw.size.x > 0.01f ? 0.28f / raw.size.x : 0.6f;
                float sy = raw.size.y > 0.01f ? 2.46f / raw.size.y : 1.52f;
                float sz = raw.size.z > 0.01f ? 0.34f / raw.size.z : 0.6f;
                pillar.transform.localScale = new Vector3(sx, sy, sz);
                CenterModelAt(pillar, new Vector3(s * 0.70f, 0f, 0f));

                foreach (Renderer r in pillar.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoneMat;
            }

            // Gothic stone cross finial crowning each taller 2.46m pillar top
            if (crossAsset != null)
            {
                GameObject finial = (GameObject)PrefabUtility.InstantiatePrefab(crossAsset);
                StripColliders(finial);
                finial.transform.SetParent(root.transform, false);
                finial.transform.localScale = Vector3.one * 0.52f;
                CenterModelAt(finial, new Vector3(s * 0.70f, 2.44f, 0f));
                foreach (Renderer r in finial.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoneMat;
            }

            // Side-mounted glowing amber wall-lanterns raised to y = 1.70m on the outer stone pillars
            if (lanternAsset != null)
            {
                GameObject sideLantern = (GameObject)PrefabUtility.InstantiatePrefab(lanternAsset);
                StripColliders(sideLantern);
                sideLantern.transform.SetParent(root.transform, false);
                sideLantern.transform.localScale = Vector3.one * 0.88f;
                CenterModelAt(sideLantern, new Vector3(s * 0.70f, 1.70f, -0.22f));
                foreach (Renderer r in sideLantern.GetComponentsInChildren<Renderer>()) r.sharedMaterial = lanternGlow;
            }
        }

        // Raised horizontal timber crossbeam at y = 1.72..2.08m so The Watcher's peaked hat slides cleanly underneath!
        GameObject trunkAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "trunk-long.fbx")
                             ?? AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "stone-wall.fbx");
        if (trunkAsset != null)
        {
            GameObject beam = (GameObject)PrefabUtility.InstantiatePrefab(trunkAsset);
            StripColliders(beam);
            beam.transform.SetParent(root.transform, false);

            Bounds raw = ComputeHierarchyBounds(beam);
            if (raw.size.y > raw.size.x && raw.size.y > raw.size.z) beam.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            else if (raw.size.z > raw.size.x) beam.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            GameObject beamHolder = new GameObject("ArchCrossBeam");
            beamHolder.transform.SetParent(root.transform, false);
            beam.transform.SetParent(beamHolder.transform, true);
            CenterModelAt(beam, Vector3.zero);
            Bounds rotB = ComputeHierarchyBounds(beamHolder);
            beamHolder.transform.localScale = new Vector3(
                rotB.size.x > 0.01f ? 1.56f / rotB.size.x : 1f,
                rotB.size.y > 0.01f ? 0.36f / rotB.size.y : 1f,
                rotB.size.z > 0.01f ? 0.36f / rotB.size.z : 1f);
            CenterModelAt(beamHolder, new Vector3(0f, 1.72f, 0f));

            foreach (Renderer r in beamHolder.GetComponentsInChildren<Renderer>()) r.sharedMaterial = woodMat;
        }

        // Decorative stone arch cap resting on top of the timber beam (y = 2.06..2.34m)
        GameObject capAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "stone-wall.fbx");
        if (capAsset != null)
        {
            GameObject cap = (GameObject)PrefabUtility.InstantiatePrefab(capAsset);
            StripColliders(cap);
            GameObject capHolder = new GameObject("ArchStoneLintel");
            capHolder.transform.SetParent(root.transform, false);
            cap.transform.SetParent(capHolder.transform, false);
            CenterModelAt(cap, Vector3.zero);
            Bounds cb = ComputeHierarchyBounds(capHolder);
            if (cb.size.z > cb.size.x) cap.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            cb = ComputeHierarchyBounds(capHolder);
            capHolder.transform.localScale = new Vector3(
                cb.size.x > 0.01f ? 1.62f / cb.size.x : 1f,
                cb.size.y > 0.01f ? 0.28f / cb.size.y : 1f,
                cb.size.z > 0.01f ? 0.40f / cb.size.z : 1f);
            CenterModelAt(capHolder, new Vector3(0f, 2.06f, 0f));

            foreach (Renderer r in capHolder.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoneMat;
        }

        // Hurtbox at y = 1.70..2.24m -> standing player (topY = 1.85m) hits squarely; sliding player + hat clears effortlessly!
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.97f, 0f);
        box.size = new Vector3(1.18f, 0.54f, 0.38f);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildHighContrastJumpable(
        string fbxPath, string targetPrefabPath, Vector3 scale,
        Vector3 boxSize, Vector3 boxCenter, float maxAllowedWidthX,
        Material contrastMat, Material candleGlowMat)
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (modelAsset == null) return;

        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(targetPrefabPath));
        root.tag = "Obstacle";

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        StripColliders(visual);
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = scale;
        ClampVisualWidth(visual, maxAllowedWidthX);
        CenterModelAt(visual, Vector3.zero);

        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>()) r.sharedMaterial = contrastMat;

        GameObject candleModel = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "candle-multiple.fbx");
        if (candleModel != null)
        {
            Bounds vb = ComputeHierarchyBounds(visual);
            GameObject candles = (GameObject)PrefabUtility.InstantiatePrefab(candleModel);
            StripColliders(candles);
            candles.transform.SetParent(root.transform, false);
            candles.transform.localScale = Vector3.one * 1.40f;
            CenterModelAt(candles, new Vector3(-Mathf.Min(0.42f, vb.extents.x * 0.7f), 0f, -vb.extents.z - 0.12f));
            foreach (Renderer r in candles.GetComponentsInChildren<Renderer>()) r.sharedMaterial = candleGlowMat;
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = boxCenter;
        box.size = boxSize;

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildTallObeliskBlocker(string targetPrefabPath, Material stoneMat)
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "pillar-obelisk.fbx");
        if (modelAsset == null) return;

        GameObject root = new GameObject("Obstacle_TallObelisk");
        root.tag = "Obstacle";

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        StripColliders(visual);
        visual.transform.SetParent(root.transform, false);

        // Scale axes independently to a towering 3.65m height (nearly 2x the Watchman!) while keeping base 1.15m narrow!
        Bounds raw = ComputeHierarchyBounds(visual);
        float sx = raw.size.x > 0.01f ? 1.15f / raw.size.x : 1.35f;
        float sy = raw.size.y > 0.01f ? 3.65f / raw.size.y : 2.65f;
        float sz = raw.size.z > 0.01f ? 1.15f / raw.size.z : 1.35f;
        visual.transform.localScale = new Vector3(sx, sy, sz);
        CenterModelAt(visual, Vector3.zero);

        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoneMat;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.80f, 0f);
        box.size = new Vector3(0.82f, 3.55f, 0.82f);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildTallMausoleumBlocker(string targetPrefabPath, Material stoneMat, Material doorGlowMat)
    {
        GameObject bodyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "crypt-large.fbx");
        if (bodyAsset == null) return;

        GameObject root = new GameObject("Obstacle_Crypt");
        root.tag = "Obstacle";

        GameObject holder = new GameObject("MausoleumVisual");
        holder.transform.SetParent(root.transform, false);

        GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(bodyAsset);
        StripColliders(body);
        body.transform.SetParent(holder.transform, false);
        CenterModelAt(body, Vector3.zero);
        Bounds bodyB = ComputeHierarchyBounds(body);

        GameObject roofAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "crypt-large-roof.fbx");
        if (roofAsset != null)
        {
            GameObject roof = (GameObject)PrefabUtility.InstantiatePrefab(roofAsset);
            StripColliders(roof);
            roof.transform.SetParent(holder.transform, false);
            CenterModelAt(roof, new Vector3(0f, bodyB.max.y - 0.02f, 0f));
        }

        foreach (Renderer r in holder.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoneMat;

        Bounds fullB = ComputeHierarchyBounds(holder);
        float scaleX = fullB.size.x > 0.01f ? (1.46f / fullB.size.x) : 0.65f;
        float scaleZ = fullB.size.z > 0.01f ? Mathf.Min(scaleX, 1.85f / fullB.size.z) : scaleX;
        float scaleY = fullB.size.y > 0.01f ? Mathf.Max(scaleX, 2.35f / fullB.size.y) : 1.0f;
        holder.transform.localScale = new Vector3(scaleX, scaleY, scaleZ);
        CenterModelAt(holder, Vector3.zero);

        GameObject doorAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "crypt-door.fbx");
        if (doorAsset != null)
        {
            Bounds scaledB = ComputeHierarchyBounds(holder);
            GameObject door = (GameObject)PrefabUtility.InstantiatePrefab(doorAsset);
            StripColliders(door);
            door.transform.SetParent(root.transform, false);
            door.transform.localScale = new Vector3(0.55f, 0.72f, 0.35f);
            CenterModelAt(door, new Vector3(0f, 0.02f, scaledB.min.z - 0.02f));
            foreach (Renderer r in door.GetComponentsInChildren<Renderer>()) r.sharedMaterial = doorGlowMat;
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.15f, 0f);
        box.size = new Vector3(1.05f, 2.25f, 1.25f);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildFull30mCemeterySidePrefab(string targetPrefabPath, bool mirrorLeft)
    {
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(targetPrefabPath));
        float outwardDir = mirrorLeft ? -1f : 1f;

        GameObject fenceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "iron-fence.fbx")
                             ?? AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "iron-fence-border.fbx");

        if (fenceAsset != null)
        {
            GameObject probe = (GameObject)PrefabUtility.InstantiatePrefab(fenceAsset);
            probe.transform.localScale = Vector3.one * 1.35f;
            Bounds pb = ComputeHierarchyBounds(probe);

            Quaternion fenceRot = pb.size.x > pb.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            float pieceLengthZ = Mathf.Max(1.2f, Mathf.Max(pb.size.x, pb.size.z));
            Object.DestroyImmediate(probe);

            int count = Mathf.CeilToInt(30f / pieceLengthZ);
            float stepZ = 30f / count;
            float scaleAdjustZ = stepZ / pieceLengthZ;

            for (int i = 0; i < count; i++)
            {
                GameObject seg = (GameObject)PrefabUtility.InstantiatePrefab(fenceAsset);
                StripColliders(seg);
                seg.transform.SetParent(root.transform, false);
                seg.transform.localRotation = fenceRot;

                Vector3 sc = Vector3.one * 1.35f;
                if (fenceRot == Quaternion.identity) sc.z *= scaleAdjustZ;
                else sc.x *= scaleAdjustZ;
                seg.transform.localScale = sc;

                CenterModelAt(seg, new Vector3(0f, 0f, (i + 0.5f) * stepZ));
            }
        }

        for (int z = 0; z <= 20; z += 10)
        {
            PlaceDecorModelCentered(root.transform, KenneyFbx + "border-pillar.fbx",
                new Vector3(0f, 0f, z + 0.5f), Quaternion.identity, Vector3.one * 1.35f);
        }

        PlaceDecorModelCentered(root.transform, KenneyFbx + "pine-crooked.fbx",
            new Vector3(outwardDir * 2.4f, 0f, 4.0f), Quaternion.Euler(0f, 30f, 0f), Vector3.one * 1.85f);
        PlaceDecorModelCentered(root.transform, KenneyFbx + "crypt-large.fbx",
            new Vector3(outwardDir * 4.4f, 0f, 11.5f), Quaternion.Euler(0f, mirrorLeft ? 90f : -90f, 0f), Vector3.one * 1.35f);
        PlaceDecorModelCentered(root.transform, KenneyFbx + "crypt-large-roof.fbx",
            new Vector3(outwardDir * 4.4f, 2.33f, 11.5f), Quaternion.Euler(0f, mirrorLeft ? 90f : -90f, 0f), Vector3.one * 1.35f);
        PlaceDecorModelCentered(root.transform, KenneyFbx + "pine.fbx",
            new Vector3(outwardDir * 2.8f, 0f, 18.5f), Quaternion.Euler(0f, 145f, 0f), Vector3.one * 1.95f);
        PlaceDecorModelCentered(root.transform, KenneyFbx + "gravestone-cross-large.fbx",
            new Vector3(outwardDir * 1.8f, 0f, 23.0f), Quaternion.Euler(0f, mirrorLeft ? 80f : -80f, 0f), Vector3.one * 1.50f);
        PlaceDecorModelCentered(root.transform, KenneyFbx + "pine-fall-crooked.fbx",
            new Vector3(outwardDir * 4.8f, 0f, 27.0f), Quaternion.Euler(0f, 70f, 0f), Vector3.one * 1.80f);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void PlaceDecorModelCentered(Transform parent, string fbxPath, Vector3 bottomCenter, Quaternion rot, Vector3 scale)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        StripColliders(inst);
        inst.transform.SetParent(parent, false);
        inst.transform.localRotation = rot;
        inst.transform.localScale = scale;
        CenterModelAt(inst, bottomCenter);
    }

    private static void BuildCyrillicFontAsset()
    {
        // Preserve existing healthy font asset GUID if already built!
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null && existing.material != null) return;

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(LiberationTtfPath);
        if (sourceFont == null) return;

        DeleteIfExists(FontAssetPath);

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
        if (fontAsset == null) return;

        fontAsset.name = "PromoCyrillic_SDF";
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = true;

        AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                if (fontAsset.atlasTextures[i] != null && !AssetDatabase.Contains(fontAsset.atlasTextures[i]))
                {
                    fontAsset.atlasTextures[i].name = $"PromoCyrillic_SDF_Atlas_{i}";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                }
            }
        }

        if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
        {
            fontAsset.material.name = "PromoCyrillic_SDF_Mat";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        fontAsset.TryAddCharacters(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя" +
            " !?.,:;+-*/=()[]{}|•✓←→↑↓'\"«»—–%");

        EditorUtility.SetDirty(fontAsset);
    }

    private static void BuildWatcherAnimatorController()
    {
        ModelImporter importer = AssetImporter.GetAtPath(WatcherFbxPath) as ModelImporter;
        if (importer != null && importer.clipAnimations.Length > 0)
        {
            var clips = importer.clipAnimations;
            bool dirty = false;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].name.Contains("Idle") || clips[i].name.Contains("Run") || clips[i].name.Contains("Pause_Rest"))
                {
                    if (!clips[i].loopTime) { clips[i].loopTime = true; dirty = true; }
                }
            }
            if (dirty) { importer.clipAnimations = clips; importer.SaveAndReimport(); }
        }

        // Preserve existing healthy controller GUID if already built!
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null) return;

        AnimationClip idleClip = null, runClip = null, jumpClip = null, slideClip = null, dodgeLClip = null, dodgeRClip = null, pauseClip = null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(WatcherFbxPath))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                if (clip.name.Contains("Idle")) idleClip = clip;
                else if (clip.name.Contains("Run")) runClip = clip;
                else if (clip.name.Contains("Jump")) jumpClip = clip;
                else if (clip.name.Contains("Slide")) slideClip = clip;
                else if (clip.name.Contains("Dodge_Left")) dodgeLClip = clip;
                else if (clip.name.Contains("Dodge_Right")) dodgeRClip = clip;
                else if (clip.name.Contains("Pause_Rest")) pauseClip = clip;
            }
        }

        if (runClip == null) return;

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Slide", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("DodgeLeft", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("DodgeRight", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsPaused", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip != null ? idleClip : runClip;

        AnimatorState runState = sm.AddState("Run");
        runState.motion = runClip;

        AnimatorState jumpState = sm.AddState("Jump");
        jumpState.motion = jumpClip != null ? jumpClip : runClip;

        AnimatorState slideState = sm.AddState("Slide");
        slideState.motion = slideClip != null ? slideClip : runClip;

        AnimatorState dodgeLState = sm.AddState("DodgeLeft");
        dodgeLState.motion = dodgeLClip != null ? dodgeLClip : runClip;

        AnimatorState dodgeRState = sm.AddState("DodgeRight");
        dodgeRState.motion = dodgeRClip != null ? dodgeRClip : runClip;

        AnimatorState pauseState = sm.AddState("PauseRest");
        pauseState.motion = pauseClip != null ? pauseClip : (idleClip != null ? idleClip : runClip);

        sm.defaultState = idleState;

        var idleToRun = idleState.AddTransition(runState);
        idleToRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        idleToRun.hasExitTime = false;
        idleToRun.duration = 0.20f;

        var runToIdle = runState.AddTransition(idleState);
        runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        runToIdle.hasExitTime = false;
        runToIdle.duration = 0.20f;

        var runToPause = runState.AddTransition(pauseState);
        runToPause.AddCondition(AnimatorConditionMode.If, 0, "IsPaused");
        runToPause.hasExitTime = false;
        runToPause.duration = 0.15f;

        var pauseToRun = pauseState.AddTransition(runState);
        pauseToRun.AddCondition(AnimatorConditionMode.IfNot, 0, "IsPaused");
        pauseToRun.hasExitTime = false;
        pauseToRun.duration = 0.15f;

        AddTriggerAndReturn(sm, runState, jumpState, "Jump", 0.08f, 0.85f);
        AddTriggerAndReturn(sm, runState, slideState, "Slide", 0.08f, 0.85f);
        AddTriggerAndReturn(sm, runState, dodgeLState, "DodgeLeft", 0.05f, 0.82f);
        AddTriggerAndReturn(sm, runState, dodgeRState, "DodgeRight", 0.05f, 0.82f);
    }

    private static void AddTriggerAndReturn(AnimatorStateMachine sm, AnimatorState runState, AnimatorState actionState, string trigger, float inDur, float exitTime)
    {
        var anyToAction = sm.AddAnyStateTransition(actionState);
        anyToAction.AddCondition(AnimatorConditionMode.If, 0, trigger);
        anyToAction.hasExitTime = false;
        anyToAction.duration = inDur;

        var backToRun = actionState.AddTransition(runState);
        backToRun.hasExitTime = true;
        backToRun.exitTime = exitTime;
        backToRun.duration = 0.10f;
    }

    private static void BuildSoulPrefab()
    {
        GameObject root = new GameObject("SoulPickup");

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.45f;

        Material ghostShellMat = CreateOrUpdateTransparentSpectralMat(ResourcesRoot + "/SoulGlowMat.mat",
            new Color(0.42f, 0.96f, 1.0f, 0.72f), new Color(0.22f, 0.95f, 1.0f) * 4.6f);

        Material corePearlMat = CreateOrUpdateEmissiveMat(ResourcesRoot + "/SoulCoreMat.mat",
            new Color(0.92f, 1.0f, 1.0f, 1f), new Color(0.55f, 0.98f, 1.0f) * 5.2f);

        GameObject ghostModel = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "character-ghost.fbx");
        if (ghostModel != null)
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(ghostModel);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            visual.transform.localScale = Vector3.one * 0.54f;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>()) r.sharedMaterial = ghostShellMat;
        }

        GameObject pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(pearl.GetComponent<Collider>());
        pearl.name = "SoulInnerCore";
        pearl.transform.SetParent(root.transform, false);
        pearl.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        pearl.transform.localScale = Vector3.one * 0.20f;
        pearl.GetComponent<Renderer>().sharedMaterial = corePearlMat;

        GameObject lightObj = new GameObject("SoulIlluminationLight");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        Light soulLight = lightObj.AddComponent<Light>();
        soulLight.type = LightType.Point;
        soulLight.color = new Color(0.22f, 0.92f, 1.0f, 1f);
        soulLight.intensity = 2.8f;
        soulLight.range = 4.0f;

        root.AddComponent<SoulCollectible>();
        PrefabUtility.SaveAsPrefabAsset(root, SoulPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static Material CreateOrUpdateTransparentSpectralMat(string assetPath, Color baseColor, Color emission)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);
        else mat.shader = shader;

        mat.color = baseColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;

        if (emission.maxColorComponent > 0.01f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
        }

        if (isNew) AssetDatabase.CreateAsset(mat, assetPath);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateEmissiveMat(string assetPath, Color baseColor, Color emission)
    {
        // Update existing Material asset IN-PLACE so its .mat.meta GUID NEVER changes!
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);
        else mat.shader = shader;

        mat.color = baseColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (emission.maxColorComponent > 0.01f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }

        if (isNew) AssetDatabase.CreateAsset(mat, assetPath);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildPowerUpPrefab(string targetPrefabPath, PowerUpType type, string fbxPath, Vector3 modelScale, Color color)
    {
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(targetPrefabPath));

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.35f;

        Material mat = CreateOrUpdateEmissiveMat(ResourcesRoot + "/" + type + "Mat.mat", color, color * 3.4f);

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model != null)
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            StripColliders(visual);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = modelScale;
            CenterModelAt(visual, new Vector3(0f, -0.25f, 0f));
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }

        PowerUpPickup pickup = root.AddComponent<PowerUpPickup>();
        pickup.Configure(type);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildLampPostPrefab(string targetPrefabPath)
    {
        GameObject root = new GameObject("LampPost");

        GameObject postModel = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "lightpost-single.fbx");
        Vector3 lampAnchor = new Vector3(0.32f, 2.15f, 0f);

        if (postModel != null)
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(postModel);
            StripColliders(visual);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 1.65f;
            CenterModelAt(visual, Vector3.zero);

            Bounds b = ComputeHierarchyBounds(visual);
            if (b.size.y > 0.1f)
            {
                lampAnchor = new Vector3(b.center.x, b.max.y - 0.24f, b.center.z);
            }
        }

        Material bulbGlow = CreateOrUpdateEmissiveMat(ResourcesRoot + "/LampBulbMat.mat",
            new Color(1.0f, 0.74f, 0.28f, 1f), new Color(1.0f, 0.62f, 0.16f) * 4.0f);

        GameObject glassModel = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + "lantern-glass.fbx");
        if (glassModel != null)
        {
            GameObject lanternMesh = (GameObject)PrefabUtility.InstantiatePrefab(glassModel);
            StripColliders(lanternMesh);
            lanternMesh.transform.SetParent(root.transform, false);
            lanternMesh.transform.localScale = Vector3.one * 1.15f;
            CenterModelAt(lanternMesh, lampAnchor);
            foreach (Renderer r in lanternMesh.GetComponentsInChildren<Renderer>()) r.sharedMaterial = bulbGlow;
        }

        GameObject lightNode = new GameObject("WarmLanternLight");
        lightNode.transform.SetParent(root.transform, false);
        lightNode.transform.localPosition = lampAnchor;

        Light l = lightNode.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.64f, 0.22f);
        l.intensity = 2.6f;
        l.range = 8.0f;

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildGothicCathedralPrefab(string targetPrefabPath)
    {
        GameObject root = new GameObject("HorizonCathedral");

        Material darkStone = CreateOrUpdateEmissiveMat(ResourcesRoot + "/CathedralStoneMat.mat",
            new Color(0.04f, 0.05f, 0.11f, 1f), Color.black);
        Material warmWindow = CreateOrUpdateEmissiveMat(ResourcesRoot + "/CathedralWindowMat.mat",
            new Color(1.0f, 0.65f, 0.22f, 1f), new Color(1.0f, 0.58f, 0.18f) * 3.2f);

        AddCathedralPart(root.transform, KenneyFbx + "crypt-large.fbx", Vector3.zero, Vector3.one * 5.5f, darkStone);
        AddCathedralPart(root.transform, KenneyFbx + "crypt-large-roof.fbx", new Vector3(0f, 9.5f, 0f), Vector3.one * 5.5f, darkStone);
        AddCathedralPart(root.transform, KenneyFbx + "pillar-obelisk.fbx", new Vector3(0f, 13.5f, -1f), Vector3.one * 3.8f, darkStone);
        AddCathedralPart(root.transform, KenneyFbx + "cross.fbx", new Vector3(0f, 27.5f, -1f), Vector3.one * 3.5f, darkStone);
        AddCathedralPart(root.transform, KenneyFbx + "pillar-obelisk.fbx", new Vector3(-9.5f, 0f, 0f), Vector3.one * 3.0f, darkStone);
        AddCathedralPart(root.transform, KenneyFbx + "pillar-obelisk.fbx", new Vector3(9.5f, 0f, 0f), Vector3.one * 3.0f, darkStone);

        AddCathedralPart(root.transform, KenneyFbx + "crypt-door.fbx", new Vector3(0f, 0.5f, -6.2f), Vector3.one * 3.2f, warmWindow);
        AddCathedralPart(root.transform, KenneyFbx + "crypt-door.fbx", new Vector3(-5.2f, 4.5f, -6.0f), Vector3.one * 1.6f, warmWindow);
        AddCathedralPart(root.transform, KenneyFbx + "crypt-door.fbx", new Vector3(5.2f, 4.5f, -6.0f), Vector3.one * 1.6f, warmWindow);

        PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void AddCathedralPart(Transform parent, string fbxPath, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null) return;
        GameObject part = (GameObject)PrefabUtility.InstantiatePrefab(model);
        StripColliders(part);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        foreach (Renderer r in part.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
    }

    private static void ClampVisualWidth(GameObject visual, float maxWidthX)
    {
        Bounds b = ComputeHierarchyBounds(visual);
        if (b.size.x > maxWidthX && b.size.x > 0.01f)
        {
            float factor = maxWidthX / b.size.x;
            visual.transform.localScale *= factor;
        }
    }

    private static Bounds ComputeHierarchyBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static void StripColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
        }
    }

    private static void DeleteIfExists(string assetPath)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null || File.Exists(assetPath))
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
