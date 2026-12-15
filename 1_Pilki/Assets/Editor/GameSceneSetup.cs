using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Narzędzie edytora Unity (Tools -> Pilki -> Skonfiguruj Scene (Auto-Setup)),
/// które jednym kliknięciem buduje klatkę, prefab piłki, ulepsza przeszkody oraz tworzy kompletny interfejs UI i menedżery gry.
/// </summary>
public static class GameSceneSetup
{
    private const string BallPrefabPath = "Assets/Prefabs/Ball.prefab";
    private const string CageMatPath = "Assets/Materials/Material_CageBar.mat";
    private const string BallMatPath = "Assets/Materials/Material_ball.mat";
    private const string BallPhysicsPath = "Assets/Materials/Ball Physics.physicMaterial";

    private const float ArenaHalfWidth = 5f;
    private const float ArenaHalfDepth = 5f;
    private const float ArenaHeight = 7f;
    private const float WallThickness = 0.6f;

    [MenuItem("Tools/Pilki/Skonfiguruj Scene (Auto-Setup)")]
    public static void SetupScene()
    {
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Materials");

        PhysicsMaterial ballPhysics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(BallPhysicsPath);
        Material ballMaterial = AssetDatabase.LoadAssetAtPath<Material>(BallMatPath);
        Material cageMaterial = GetOrCreateCageMaterial();

        GameObject ballPrefab = CreateOrUpdateBallPrefab(ballMaterial, ballPhysics);
        SetupCageAndBoundaries(ballPhysics, cageMaterial);
        UpgradeObstacles(ballPhysics);
        CleanupStaticSpheres();
        ConfigureCamera();
        SetupManagers(ballPrefab);
        SetupEventSystem();
        SetupUI();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Konfiguracja zakończona",
            "Scena została pomyślnie skonfigurowana!\n\n" +
            "Dodano/zaktualizowano:\n" +
            "• Widoczną klatkę z prętów + grube granice kolizyjne (Ignore Raycast)\n" +
            "• Prefab piłki (Assets/Prefabs/Ball.prefab)\n" +
            "• Ruchome i obracające się przeszkody (EnemyCapsule)\n" +
            "• GameManager, RankingManager, BallSpawner i BallShooter (New Input System)\n" +
            "• Mobilny interfejs UI (Menu, HUD, Koniec gry + Ranking TOP 5)\n\n" +
            "Zapisz scenę (Ctrl+S) i uruchom Play, aby przetestować grę.",
            "OK"
        );
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string fullPath = $"{parent}/{folderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static Material GetOrCreateCageMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(CageMatPath);
        if (mat != null)
        {
            return mat;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", new Color(0.22f, 0.25f, 0.30f, 1f));
        mat.SetFloat("_Metallic", 0.75f);
        mat.SetFloat("_Smoothness", 0.6f);

        AssetDatabase.CreateAsset(mat, CageMatPath);
        return mat;
    }

    private static GameObject CreateOrUpdateBallPrefab(Material ballMaterial, PhysicsMaterial ballPhysics)
    {
        GameObject tempBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tempBall.name = "Ball";

        MeshRenderer mr = tempBall.GetComponent<MeshRenderer>();
        if (mr != null && ballMaterial != null)
        {
            mr.sharedMaterial = ballMaterial;
        }

        SphereCollider sc = tempBall.GetComponent<SphereCollider>();
        if (sc != null && ballPhysics != null)
        {
            sc.sharedMaterial = ballPhysics;
        }

        Rigidbody rb = tempBall.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        BallTarget target = tempBall.AddComponent<BallTarget>();
        target.arenaCenter = new Vector3(0f, ArenaHeight * 0.5f, 0f);
        target.arenaHalfExtents = new Vector3(ArenaHalfWidth - 0.15f, ArenaHeight * 0.5f - 0.1f, ArenaHalfDepth - 0.15f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempBall, BallPrefabPath);
        Object.DestroyImmediate(tempBall);
        return prefab;
    }

    private static void SetupCageAndBoundaries(PhysicsMaterial ballPhysics, Material cageMaterial)
    {
        GameObject plane = GameObject.Find("Plane");
        if (plane == null)
        {
            plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Plane";
            plane.transform.position = Vector3.zero;
        }

        // Upewnij się, że podłoga ma sprężysty materiał fizyczny, żeby piłki nie traciły energii
        MeshCollider planeCollider = plane.GetComponent<MeshCollider>();
        if (planeCollider != null && ballPhysics != null)
        {
            planeCollider.sharedMaterial = ballPhysics;
        }

        float wallCenterY = ArenaHeight * 0.5f;
        float wallOuterOffset = WallThickness * 0.5f;
        float span = ArenaHalfWidth * 2f + WallThickness * 2f;

        ConfigureBoundaryWall(plane.transform, "Boundary Wall West",
            new Vector3(-(ArenaHalfWidth + wallOuterOffset), wallCenterY, 0f),
            new Vector3(WallThickness, ArenaHeight + WallThickness, span), ballPhysics);

        ConfigureBoundaryWall(plane.transform, "Boundary Wall East",
            new Vector3(ArenaHalfWidth + wallOuterOffset, wallCenterY, 0f),
            new Vector3(WallThickness, ArenaHeight + WallThickness, span), ballPhysics);

        ConfigureBoundaryWall(plane.transform, "Boundary Wall North",
            new Vector3(0f, wallCenterY, ArenaHalfDepth + wallOuterOffset),
            new Vector3(span, ArenaHeight + WallThickness, WallThickness), ballPhysics);

        ConfigureBoundaryWall(plane.transform, "Boundary Wall South",
            new Vector3(0f, wallCenterY, -(ArenaHalfDepth + wallOuterOffset)),
            new Vector3(span, ArenaHeight + WallThickness, WallThickness), ballPhysics);

        ConfigureBoundaryWall(plane.transform, "Boundary Ceiling",
            new Vector3(0f, ArenaHeight + wallOuterOffset, 0f),
            new Vector3(span, WallThickness, span), ballPhysics);

        // Usuń stare wizualne pręty, jeśli istnieją, i zbuduj świeżą klatkę z prętów
        Transform oldBars = plane.transform.Find("CageBars");
        if (oldBars != null)
        {
            Object.DestroyImmediate(oldBars.gameObject);
        }

        GameObject cageRoot = new GameObject("CageBars");
        cageRoot.transform.SetParent(plane.transform, false);
        cageRoot.layer = 2;
        cageRoot.AddComponent<CageBoundary>();

        float cornerRadius = 0.12f;
        float barRadius = 0.055f;

        // 4 narożne słupki
        CreateCylinderBar(cageRoot.transform, "Corner_NW", new Vector3(-ArenaHalfWidth, wallCenterY, ArenaHalfDepth), new Vector3(cornerRadius * 2f, ArenaHeight * 0.5f, cornerRadius * 2f), Quaternion.identity, cageMaterial);
        CreateCylinderBar(cageRoot.transform, "Corner_NE", new Vector3(ArenaHalfWidth, wallCenterY, ArenaHalfDepth), new Vector3(cornerRadius * 2f, ArenaHeight * 0.5f, cornerRadius * 2f), Quaternion.identity, cageMaterial);
        CreateCylinderBar(cageRoot.transform, "Corner_SW", new Vector3(-ArenaHalfWidth, wallCenterY, -ArenaHalfDepth), new Vector3(cornerRadius * 2f, ArenaHeight * 0.5f, cornerRadius * 2f), Quaternion.identity, cageMaterial);
        CreateCylinderBar(cageRoot.transform, "Corner_SE", new Vector3(ArenaHalfWidth, wallCenterY, -ArenaHalfDepth), new Vector3(cornerRadius * 2f, ArenaHeight * 0.5f, cornerRadius * 2f), Quaternion.identity, cageMaterial);

        // Dolna i górna rama wokół całej klatki
        float[] frameHeights = { 0.08f, ArenaHeight };
        foreach (float h in frameHeights)
        {
            CreateCylinderBar(cageRoot.transform, $"Frame_N_{h:0.0}", new Vector3(0f, h, ArenaHalfDepth), new Vector3(barRadius * 2.4f, ArenaHalfWidth, barRadius * 2.4f), Quaternion.Euler(0f, 0f, 90f), cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Frame_S_{h:0.0}", new Vector3(0f, h, -ArenaHalfDepth), new Vector3(barRadius * 2.4f, ArenaHalfWidth, barRadius * 2.4f), Quaternion.Euler(0f, 0f, 90f), cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Frame_W_{h:0.0}", new Vector3(-ArenaHalfWidth, h, 0f), new Vector3(barRadius * 2.4f, ArenaHalfDepth, barRadius * 2.4f), Quaternion.Euler(90f, 0f, 0f), cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Frame_E_{h:0.0}", new Vector3(ArenaHalfWidth, h, 0f), new Vector3(barRadius * 2.4f, ArenaHalfDepth, barRadius * 2.4f), Quaternion.Euler(90f, 0f, 0f), cageMaterial);
        }

        // Poziome poprzeczki na tylnej i bocznych ścianach
        float[] midHeights = { ArenaHeight * 0.35f, ArenaHeight * 0.7f };
        foreach (float h in midHeights)
        {
            CreateCylinderBar(cageRoot.transform, $"Rail_N_{h:0.0}", new Vector3(0f, h, ArenaHalfDepth), new Vector3(barRadius * 1.6f, ArenaHalfWidth, barRadius * 1.6f), Quaternion.Euler(0f, 0f, 90f), cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Rail_W_{h:0.0}", new Vector3(-ArenaHalfWidth, h, 0f), new Vector3(barRadius * 1.6f, ArenaHalfDepth, barRadius * 1.6f), Quaternion.Euler(90f, 0f, 0f), cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Rail_E_{h:0.0}", new Vector3(ArenaHalfWidth, h, 0f), new Vector3(barRadius * 1.6f, ArenaHalfDepth, barRadius * 1.6f), Quaternion.Euler(90f, 0f, 0f), cageMaterial);
        }

        // Pionowe pręty z tyłu i po bokach (przód zostaje otwarty wizualnie, żeby nie zasłaniać piłek graczowi)
        int barsPerSide = 5;
        for (int i = 1; i <= barsPerSide; i++)
        {
            float t = (float)i / (barsPerSide + 1);
            float offset = Mathf.Lerp(-ArenaHalfWidth, ArenaHalfWidth, t);

            CreateCylinderBar(cageRoot.transform, $"Bar_North_{i}", new Vector3(offset, wallCenterY, ArenaHalfDepth), new Vector3(barRadius * 2f, ArenaHeight * 0.5f, barRadius * 2f), Quaternion.identity, cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Bar_West_{i}", new Vector3(-ArenaHalfWidth, wallCenterY, offset), new Vector3(barRadius * 2f, ArenaHeight * 0.5f, barRadius * 2f), Quaternion.identity, cageMaterial);
            CreateCylinderBar(cageRoot.transform, $"Bar_East_{i}", new Vector3(ArenaHalfWidth, wallCenterY, offset), new Vector3(barRadius * 2f, ArenaHeight * 0.5f, barRadius * 2f), Quaternion.identity, cageMaterial);
        }

        // Kilka górnych prętów sufitowych (z wyraźnymi prześwitami)
        for (int i = 1; i <= 3; i++)
        {
            float t = (float)i / 4f;
            float offset = Mathf.Lerp(-ArenaHalfWidth, ArenaHalfWidth, t);
            CreateCylinderBar(cageRoot.transform, $"Bar_Top_{i}", new Vector3(offset, ArenaHeight, 0f), new Vector3(barRadius * 1.5f, ArenaHalfDepth, barRadius * 1.5f), Quaternion.Euler(90f, 0f, 0f), cageMaterial);
        }
    }

    private static void ConfigureBoundaryWall(Transform parent, string wallName, Vector3 localPos, Vector3 colliderSize, PhysicsMaterial physicsMat)
    {
        Transform existing = parent.Find(wallName);
        GameObject wallObj = existing != null ? existing.gameObject : new GameObject(wallName);
        wallObj.transform.SetParent(parent, false);
        wallObj.transform.localPosition = localPos;
        wallObj.transform.localRotation = Quaternion.identity;
        wallObj.transform.localScale = Vector3.one;
        wallObj.layer = 2; // Ignore Raycast

        BoxCollider box = wallObj.GetComponent<BoxCollider>();
        if (box == null)
        {
            box = wallObj.AddComponent<BoxCollider>();
        }
        box.size = colliderSize;
        box.center = Vector3.zero;
        if (physicsMat != null)
        {
            box.sharedMaterial = physicsMat;
        }

        if (wallObj.GetComponent<CageBoundary>() == null)
        {
            wallObj.AddComponent<CageBoundary>();
        }
    }

    private static void CreateCylinderBar(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bar.name = name;
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = localPos;
        bar.transform.localRotation = localRot;
        bar.transform.localScale = localScale;
        bar.layer = 2; // Ignore Raycast

        Collider col = bar.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        MeshRenderer mr = bar.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
        {
            mr.sharedMaterial = mat;
        }
    }

    private static void UpgradeObstacles(PhysicsMaterial ballPhysics)
    {
        EnemyCapsule[] obstacles = Object.FindObjectsByType<EnemyCapsule>(FindObjectsSortMode.None);
        Vector3[] presetRotations =
        {
            new Vector3(0f, 75f, 0f),
            new Vector3(55f, 45f, 0f),
            new Vector3(0f, 95f, 40f),
            new Vector3(35f, 0f, 80f)
        };
        float[] presetDurations = { 3.2f, 4.4f, 2.7f, 5.1f };

        for (int i = 0; i < obstacles.Length; i++)
        {
            EnemyCapsule obs = obstacles[i];
            obs.duration = presetDurations[i % presetDurations.Length];
            obs.rotationSpeed = presetRotations[i % presetRotations.Length];
            obs.randomizeOnStart = true;

            Rigidbody rb = obs.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = obs.gameObject.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;

            Collider col = obs.GetComponent<Collider>();
            if (col != null && ballPhysics != null)
            {
                col.sharedMaterial = ballPhysics;
            }
        }
    }

    private static void CleanupStaticSpheres()
    {
        Playerball[] legacyBalls = Object.FindObjectsByType<Playerball>(FindObjectsSortMode.None);
        for (int i = legacyBalls.Length - 1; i >= 0; i--)
        {
            if (legacyBalls[i] != null)
            {
                Undo.DestroyObjectImmediate(legacyBalls[i].gameObject);
            }
        }
    }

    private static void ConfigureCamera()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 7.6f, -15.2f);
            cam.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            cam.fieldOfView = 58f;
        }
    }

    private static void SetupManagers(GameObject ballPrefab)
    {
        GameObject existing = GameObject.Find("GameManager");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject gmObj = new GameObject("GameManager");
        RankingManager ranking = gmObj.AddComponent<RankingManager>();
        BallSpawner spawner = gmObj.AddComponent<BallSpawner>();
        BallShooter shooter = gmObj.AddComponent<BallShooter>();
        GameManager gm = gmObj.AddComponent<GameManager>();

        spawner.ballPrefab = ballPrefab;
        spawner.spawnCenter = new Vector3(0f, ArenaHeight - 1.3f, 0f);
        spawner.spawnSize = new Vector3(7.4f, 0.9f, 7.4f);
        spawner.arenaCenter = new Vector3(0f, ArenaHeight * 0.5f, 0f);
        spawner.arenaHalfExtents = new Vector3(ArenaHalfWidth - 0.15f, ArenaHeight * 0.5f - 0.1f, ArenaHalfDepth - 0.15f);

        shooter.targetCamera = Camera.main;

        gm.ballSpawner = spawner;
        gm.rankingManager = ranking;
        gm.currentMode = GameMode.TimeLimit;
        gm.timeLimitSeconds = 45f;
        gm.targetHitCount = 15;
    }

    private static void SetupEventSystem()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        GameObject esObj;
        if (es == null)
        {
            esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
        }
        else
        {
            esObj = es.gameObject;
        }

        StandaloneInputModule legacyModule = esObj.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Object.DestroyImmediate(legacyModule);
        }

        InputSystemUIInputModule inputModule = esObj.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = esObj.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }

    private static void SetupUI()
    {
        GameObject oldCanvas = GameObject.Find("GameCanvas");
        if (oldCanvas != null)
        {
            Object.DestroyImmediate(oldCanvas);
        }

        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
        {
            uiFont = Font.CreateDynamicFontFromOSFont("Arial", 28);
        }

        GameObject canvasObj = new GameObject("GameCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        GameUI gameUI = canvasObj.AddComponent<GameUI>();

        // ==================== 1. MENU PANEL ====================
        GameObject menuPanel = CreateFullScreenPanel(canvasObj.transform, "MenuPanel", new Color(0.05f, 0.08f, 0.14f, 0.80f));
        GameObject menuCard = CreateCenteredCard(menuPanel.transform, "MenuCard", new Vector2(740f, 740f), new Color(0.10f, 0.13f, 0.20f, 0.95f));

        CreateText(menuCard.transform, "TitleText", "ZESTRZEL PIŁKI", uiFont, 44, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0f, 318f), new Vector2(680f, 60f));

        CreateText(menuCard.transform, "SubtitleText", "Trafiaj spadające piłki w zamkniętej klatce", uiFont, 20, FontStyle.Normal, new Color(0.75f, 0.82f, 0.92f), TextAnchor.MiddleCenter,
            new Vector2(0f, 270f), new Vector2(680f, 34f));

        CreateText(menuCard.transform, "NameLabel", "Nick gracza:", uiFont, 20, FontStyle.Bold, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleLeft,
            new Vector2(0f, 225f), new Vector2(640f, 28f));

        InputField nameInput = CreateInputField(menuCard.transform, "PlayerNameInput", uiFont, "Gracz",
            new Vector2(0f, 180f), new Vector2(640f, 50f));

        CreateText(menuCard.transform, "ModeLabel", "Wybierz tryb gry:", uiFont, 20, FontStyle.Bold, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleLeft,
            new Vector2(0f, 132f), new Vector2(640f, 28f));

        Button timeBtn = CreateButton(menuCard.transform, "TimeModeButton", "NA CZAS (45s)", uiFont, 21,
            new Color(0.16f, 0.56f, 0.92f, 1f), new Vector2(-165f, 82f), new Vector2(310f, 56f), out Text timeBtnLabel);

        Button hitsBtn = CreateButton(menuCard.transform, "HitsModeButton", "TRAFIENIA (15)", uiFont, 21,
            new Color(0.24f, 0.27f, 0.34f, 1f), new Vector2(165f, 82f), new Vector2(310f, 56f), out Text hitsBtnLabel);

        Text modeDesc = CreateText(menuCard.transform, "ModeDescriptionText", "Zestrzel jak najwięcej piłek w 45 sekund!", uiFont, 18, FontStyle.Italic, new Color(0.78f, 0.88f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, 34f), new Vector2(640f, 30f));

        Button startBtn = CreateButton(menuCard.transform, "StartButton", "START GRY", uiFont, 30,
            new Color(0.16f, 0.72f, 0.36f, 1f), new Vector2(0f, -24f), new Vector2(440f, 68f), out _);

        GameObject menuRankBg = CreateBox(menuCard.transform, "MenuRankingBox", new Vector2(0f, -182f), new Vector2(640f, 215f), new Color(0.06f, 0.08f, 0.13f, 0.92f));
        Text menuRankText = CreateText(menuRankBg.transform, "MenuRankingText", "RANKING TOP 5", uiFont, 19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
            new Vector2(0f, -6f), new Vector2(600f, 190f));

        Button clearBtn = CreateButton(menuCard.transform, "ClearRankingButton", "Wyczyść ranking tego trybu", uiFont, 18,
            new Color(0.55f, 0.22f, 0.24f, 1f), new Vector2(0f, -325f), new Vector2(340f, 44f), out _);

        // ==================== 2. HUD PANEL ====================
        GameObject hudPanel = CreateFullScreenPanel(canvasObj.transform, "HudPanel", new Color(0f, 0f, 0f, 0f));
        Image hudBgImg = hudPanel.GetComponent<Image>();
        hudBgImg.raycastTarget = false;

        GameObject topBar = new GameObject("TopBar");
        topBar.transform.SetParent(hudPanel.transform, false);
        RectTransform topBarRt = topBar.AddComponent<RectTransform>();
        topBarRt.anchorMin = new Vector2(0f, 1f);
        topBarRt.anchorMax = new Vector2(1f, 1f);
        topBarRt.pivot = new Vector2(0.5f, 1f);
        topBarRt.anchoredPosition = new Vector2(0f, -14f);
        topBarRt.sizeDelta = new Vector2(-28f, 72f);
        Image topBarImg = topBar.AddComponent<Image>();
        topBarImg.color = new Color(0.08f, 0.11f, 0.18f, 0.80f);
        topBarImg.raycastTarget = false;

        Text hudHits = CreateAnchoredText(topBar.transform, "HudHitsText", "Trafienia: 0", uiFont, 26, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(0.42f, 1f), new Vector2(22f, 0f), new Vector2(0f, 0f));

        Text hudTime = CreateAnchoredText(topBar.transform, "HudTimeText", "Czas: 45.0 s", uiFont, 26, FontStyle.Bold, new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleCenter,
            new Vector2(0.42f, 0f), new Vector2(0.78f, 1f), Vector2.zero, Vector2.zero);

        Button hudMenuBtn = CreateAnchoredButton(topBar.transform, "HudMenuButton", "MENU", uiFont, 21,
            new Color(0.72f, 0.24f, 0.26f, 0.95f), new Vector2(0.80f, 0.14f), new Vector2(0.98f, 0.86f));

        // ==================== 3. GAME OVER PANEL ====================
        GameObject gameOverPanel = CreateFullScreenPanel(canvasObj.transform, "GameOverPanel", new Color(0.05f, 0.08f, 0.14f, 0.84f));
        GameObject goCard = CreateCenteredCard(gameOverPanel.transform, "GameOverCard", new Vector2(740f, 700f), new Color(0.10f, 0.13f, 0.20f, 0.96f));

        CreateText(goCard.transform, "GameOverTitle", "KONIEC GRY!", uiFont, 44, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0f, 290f), new Vector2(680f, 60f));

        Text resultSummary = CreateText(goCard.transform, "ResultSummaryText", "Zestrzelono piłek: 0", uiFont, 28, FontStyle.Bold, new Color(0.45f, 0.88f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0f, 225f), new Vector2(680f, 48f));

        Text resultBadge = CreateText(goCard.transform, "ResultRankBadgeText", "", uiFont, 22, FontStyle.Bold, new Color(1f, 0.84f, 0.2f), TextAnchor.MiddleCenter,
            new Vector2(0f, 175f), new Vector2(680f, 40f));

        GameObject goRankBg = CreateBox(goCard.transform, "GameOverRankingBox", new Vector2(0f, 10f), new Vector2(640f, 250f), new Color(0.06f, 0.08f, 0.13f, 0.92f));
        Text goRankText = CreateText(goRankBg.transform, "GameOverRankingText", "RANKING TOP 5", uiFont, 20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
            new Vector2(0f, -8f), new Vector2(600f, 224f));

        Button playAgainBtn = CreateButton(goCard.transform, "PlayAgainButton", "ZAGRAJ PONOWNIE", uiFont, 28,
            new Color(0.16f, 0.72f, 0.36f, 1f), new Vector2(0f, -180f), new Vector2(460f, 68f), out _);

        Button backMenuBtn = CreateButton(goCard.transform, "BackToMenuButton", "MENU GŁÓWNE", uiFont, 24,
            new Color(0.26f, 0.32f, 0.44f, 1f), new Vector2(0f, -265f), new Vector2(380f, 56f), out _);

        // Podpięcie referencji do GameUI
        gameUI.menuPanel = menuPanel;
        gameUI.hudPanel = hudPanel;
        gameUI.gameOverPanel = gameOverPanel;

        gameUI.playerNameInput = nameInput;
        gameUI.timeModeButton = timeBtn;
        gameUI.hitsModeButton = hitsBtn;
        gameUI.timeModeButtonLabel = timeBtnLabel;
        gameUI.hitsModeButtonLabel = hitsBtnLabel;
        gameUI.modeDescriptionText = modeDesc;
        gameUI.menuRankingText = menuRankText;
        gameUI.startButton = startBtn;
        gameUI.clearRankingButton = clearBtn;

        gameUI.hudHitsText = hudHits;
        gameUI.hudTimeText = hudTime;
        gameUI.hudMenuButton = hudMenuBtn;

        gameUI.resultSummaryText = resultSummary;
        gameUI.resultRankBadgeText = resultBadge;
        gameUI.gameOverRankingText = goRankText;
        gameUI.playAgainButton = playAgainBtn;
        gameUI.backToMenuButton = backMenuBtn;

        // Domyślnie aktywne Menu
        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    private static GameObject CreateFullScreenPanel(Transform parent, string name, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static GameObject CreateCenteredCard(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static GameObject CreateBox(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize, FontStyle style, Color color, TextAnchor alignment, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text text = obj.AddComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Text CreateAnchoredText(Transform parent, string name, string content, Font font, int fontSize, FontStyle style, Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        Text text = obj.AddComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, Vector2 pos, Vector2 size, out Text labelText)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;

        labelText = CreateAnchoredText(obj.transform, "Label", label, font, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        return btn;
    }

    private static Button CreateAnchoredButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;

        CreateAnchoredText(obj.transform, "Label", label, font, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        return btn;
    }

    private static InputField CreateInputField(Transform parent, string name, Font font, string defaultValue, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image bg = obj.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.22f, 0.30f, 1f);

        InputField input = obj.AddComponent<InputField>();
        input.targetGraphic = bg;
        input.characterLimit = 14;

        Text placeholder = CreateAnchoredText(obj.transform, "Placeholder", "Wpisz swój nick...", font, 22, FontStyle.Italic, new Color(0.6f, 0.65f, 0.75f, 0.8f), TextAnchor.MiddleLeft,
            Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));

        Text textComponent = CreateAnchoredText(obj.transform, "Text", defaultValue, font, 24, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
            Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));
        textComponent.supportRichText = false;

        input.textComponent = textComponent;
        input.placeholder = placeholder;
        input.text = defaultValue;
        return input;
    }
}
