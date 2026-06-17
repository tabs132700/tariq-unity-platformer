using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class GameFlowManager : MonoBehaviour
{
    static GameFlowManager instance;
    const string LevelOneSceneName = "SampleScene";
    const string LevelTwoSceneName = "Level2Scene";
    const string LevelThreeSceneName = "Level3Scene";

    PlayerController player;
    Camera mainCamera;
    Transform levelTemplateRoot;
    Heart heartTemplate;
    FinishPoint finishTemplate;
    Vector3 levelOneSpawnPoint;
    int currentLevel = 0;
    int groundLayer;

    readonly List<GameObject> runtimeLevelObjects = new List<GameObject>();

    Canvas canvas;
    GameObject dimmer;
    GameObject card;
    Text titleText;
    Text bodyText;
    Button primaryButton;
    Text primaryButtonText;
    Button secondaryButton;
    Text secondaryButtonText;
    GameObject levelBadge;
    Text levelBadgeText;

    Enemy enemyTemplate;
    EnemyShooter enemyShooterTemplate;
    Grid sourceGrid;
    Tilemap sourceTilemap;
    Grid runtimeGrid;
    Tilemap runtimeTilemap;
    Sprite cachedPlatformSprite;
    Sprite cachedGlowSprite;
    TilePlatformPalette tilePalette;
    Font cachedUiFont;

    sealed class TilePlatformPalette
    {
        public Vector3 cellSize;
        public TileBase topLeft;
        public TileBase top;
        public TileBase topRight;
        public TileBase middleLeft;
        public TileBase middle;
        public TileBase middleRight;
        public TileBase bottomLeft;
        public TileBase bottom;
        public TileBase bottomRight;

        public bool IsValid =>
            topLeft != null && top != null && topRight != null
            && middleLeft != null && middle != null && middleRight != null
            && bottomLeft != null && bottom != null && bottomRight != null;
    }

    public static GameFlowManager Instance => instance;
    public static bool HasInstance => instance != null;
    public int CurrentLevel => currentLevel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null)
            return;

        var root = new GameObject("GameFlowManager");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameFlowManager>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupScene(scene);
    }

    void SetupScene(Scene scene)
    {
        Time.timeScale = 1f;
        ClearRuntimeLevel();

        player = FindObjectOfType<PlayerController>();
        mainCamera = Camera.main;
        if (player == null || mainCamera == null)
            return;

        levelOneSpawnPoint = player.transform.position;
        groundLayer = FindGroundLayer();

        CacheTemplates();
        SetupEventSystem();
        SetupCanvas();
        SetupBackground();
        DisableLegacyBackground();

        currentLevel = GetLevelForScene(scene.name);
        ConfigureSceneForLevel(currentLevel);
        player.ResetForLevel(levelOneSpawnPoint, true);
        StartLevel(currentLevel);
    }

    public void HandleLose()
    {
        PauseGameplay();
        string body = currentLevel == 1
            ? "You fell short on level 1.\nTry again or restart the whole run."
            : "That run ended early.\nRetry the current level or restart the whole run.";

        ShowOverlay(
            "You Lost",
            body,
            currentLevel == 1 ? "Retry Level 1" : $"Retry Level {currentLevel}",
            RetryCurrentLevel,
            "Restart Run",
            RestartRun);
    }

    public void HandleLevelComplete()
    {
        PauseGameplay();

        if (currentLevel < 3)
        {
            LoadLevelScene(currentLevel + 1);
            return;
        }

        ShowOverlay(
            "You Win",
            "You cleared all 3 levels.\nRun it again from the start.",
            "Play Again",
            RestartRun,
            "Restart Run",
            RestartRun);
    }

    void ShowHomeScreen()
    {
        currentLevel = 0;
        PauseGameplay();
        player.ResetForLevel(levelOneSpawnPoint, true);
        SetLevelBadgeVisible(false);
        ShowOverlay(
            "Skyline Sprint",
            "Clear 3 levels, dodge hazards, and reach each portal.\n\nSpace: jump\nLeft click: shoot",
            "Start Game",
            () => StartLevel(1),
            "Restart Scene",
            ReloadToHome);
    }

    void StartLevel(int level)
    {
        currentLevel = level;
        HideOverlay();
        ClearRuntimeLevel();
        DestroyProjectiles();
        ConfigureSceneForLevel(level);

        if (level == 1)
        {
            player.ResetForLevel(levelOneSpawnPoint, true);
            SnapCameraToPlayer();
        }
        else if (level == 2)
        {
            BuildLevelTwo();
        }
        else
        {
            BuildLevelThree();
        }

        player.SetControlsEnabled(true);
        Time.timeScale = 1f;
        UpdateLevelBadge();
    }

    void RetryCurrentLevel()
    {
        LoadLevelScene(currentLevel);
    }

    void RestartRun()
    {
        LoadLevelScene(1);
    }

    void ReturnHome()
    {
        ReloadToHome();
    }

    void ReloadToHome()
    {
        LoadLevelScene(1);
    }

    void PauseGameplay()
    {
        if (player != null)
            player.SetControlsEnabled(false);

        Time.timeScale = 0f;
    }

    void ConfigureSceneForLevel(int level)
    {
        bool useSceneGameplay = level == 1;
        ToggleSceneComponents(useSceneGameplay);
    }

    void ToggleSceneComponents(bool enabled)
    {
        if (sourceTilemap != null)
        {
            TilemapRenderer tilemapRenderer = sourceTilemap.GetComponent<TilemapRenderer>();
            if (tilemapRenderer != null)
                tilemapRenderer.enabled = enabled;

            TilemapCollider2D tilemapCollider = sourceTilemap.GetComponent<TilemapCollider2D>();
            if (tilemapCollider != null)
                tilemapCollider.enabled = enabled;

            CompositeCollider2D compositeCollider = sourceTilemap.GetComponent<CompositeCollider2D>();
            if (compositeCollider != null)
                compositeCollider.enabled = enabled;

            Rigidbody2D tilemapBody = sourceTilemap.GetComponent<Rigidbody2D>();
            if (tilemapBody != null)
                tilemapBody.simulated = enabled;
        }

        ToggleSceneObjects(FindObjectsOfType<Heart>(true), enabled);
        ToggleSceneObjects(FindObjectsOfType<Enemy>(true), enabled);
        ToggleSceneObjects(FindObjectsOfType<EnemyShooter>(true), enabled);
        ToggleSceneObjects(FindObjectsOfType<FinishPoint>(true), enabled);
    }

    void ToggleSceneObjects<T>(T[] objects, bool enabled) where T : MonoBehaviour
    {
        Scene activeScene = SceneManager.GetActiveScene();
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] == null)
                continue;

            if (objects[i].gameObject.scene != activeScene)
                continue;

            objects[i].gameObject.SetActive(enabled);
        }
    }

    void SnapCameraToPlayer()
    {
        if (CameraController.Instance != null)
            CameraController.Instance.SnapToTarget();
    }

    void LoadLevelScene(int level)
    {
        Time.timeScale = 1f;
        HideOverlay();
        SceneManager.LoadScene(GetSceneNameForLevel(level));
    }

    int GetLevelForScene(string sceneName)
    {
        switch (sceneName)
        {
            case LevelTwoSceneName:
                return 2;
            case LevelThreeSceneName:
                return 3;
            case LevelOneSceneName:
            default:
                return 1;
        }
    }

    string GetSceneNameForLevel(int level)
    {
        switch (level)
        {
            case 2:
                return LevelTwoSceneName;
            case 3:
                return LevelThreeSceneName;
            case 1:
            default:
                return LevelOneSceneName;
        }
    }

    void BuildLevelTwo()
    {
        float baseX = 0f;
        player.ResetForLevel(new Vector3(baseX + 0.25f, -2.2f, 0f), true);
        SnapCameraToPlayer();

        CreateBackdropAura(new Vector2(baseX + 20f, -0.8f), new Vector2(26f, 14f), new Color(1f, 0.48f, 0.28f, 0.14f));
        CreateBackdropAura(new Vector2(baseX + 64f, 1.6f), new Vector2(34f, 18f), new Color(1f, 0.68f, 0.32f, 0.17f));
        CreateBackdropAura(new Vector2(baseX + 108f, 4.8f), new Vector2(30f, 18f), new Color(0.98f, 0.54f, 0.22f, 0.14f));
        CreateBackdropAura(new Vector2(baseX + 142f, 6.1f), new Vector2(22f, 14f), new Color(1f, 0.78f, 0.34f, 0.11f));

        CreatePlatform(new Vector2(baseX + 4f, -4.4f), new Vector2(16.15f, 2.85f), Color.white);
        CreatePlatform(new Vector2(baseX + 19f, -1.55f), new Vector2(7.6f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 31.5f, 1.3f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 44f, 4.15f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 57.5f, 1.3f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 71f, -1.55f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 84.5f, 2.25f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 98f, 5.1f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 111.5f, 2.25f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 125f, 5.1f), new Vector2(6.65f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 139.5f, 3.2f), new Vector2(10.45f, 1.9f), Color.white);

        SpawnPatrolEnemy(new Vector3(baseX + 1f, -2.35f, 0f), new Vector3(baseX + 8f, -2.35f, 0f), 2.05f);
        SpawnPatrolShooter(new Vector3(baseX + 29.5f, 2.25f, 0f), new Vector3(baseX + 33.5f, 2.25f, 0f), 1.9f);
        SpawnPatrolEnemy(new Vector3(baseX + 55.5f, 2.25f, 0f), new Vector3(baseX + 59.5f, 2.25f, 0f), 1.65f);
        SpawnPatrolShooter(new Vector3(baseX + 82.5f, 3.2f, 0f), new Vector3(baseX + 86.5f, 3.2f, 0f), 1.95f);
        SpawnPatrolEnemy(new Vector3(baseX + 109.5f, 3.2f, 0f), new Vector3(baseX + 113.5f, 3.2f, 0f), 1.55f);
        SpawnPatrolShooter(new Vector3(baseX + 123f, 6.05f, 0f), new Vector3(baseX + 127f, 6.05f, 0f), 2.15f);
        CreateHazard(new Vector2(baseX + 38f, 3f), Vector2.up, 0.85f, 2.15f, 1.18f, new Color(1f, 0.46f, 0.24f, 0.8f));
        CreateHazard(new Vector2(baseX + 64f, 0.1f), Vector2.right, 1.7f, 1.85f, 1.22f, new Color(1f, 0.62f, 0.28f, 0.8f));
        CreateHazard(new Vector2(baseX + 91f, 4.15f), new Vector2(0.88f, 0.3f), 1.18f, 2.2f, 1.1f, new Color(1f, 0.8f, 0.34f, 0.72f));
        CreateHazard(new Vector2(baseX + 117.5f, 4.05f), Vector2.up, 1.05f, 2.4f, 1.14f, new Color(1f, 0.56f, 0.26f, 0.76f));

        SpawnHeart(new Vector3(baseX + 98f, 6.85f, 0f));
        SpawnFinish(new Vector3(baseX + 139.5f, 5.7f, 0f));
    }

    void BuildLevelThree()
    {
        float baseX = 0f;
        player.ResetForLevel(new Vector3(baseX - 0.5f, -2.2f, 0f), true);
        SnapCameraToPlayer();

        CreateBackdropAura(new Vector2(baseX + 18f, -0.5f), new Vector2(24f, 15f), new Color(0.36f, 0.72f, 1f, 0.12f));
        CreateBackdropAura(new Vector2(baseX + 58f, 2.6f), new Vector2(28f, 17f), new Color(0.5f, 0.52f, 1f, 0.13f));
        CreateBackdropAura(new Vector2(baseX + 102f, 7.1f), new Vector2(30f, 19f), new Color(0.66f, 0.48f, 1f, 0.12f));
        CreateBackdropAura(new Vector2(baseX + 144f, 11.4f), new Vector2(24f, 16f), new Color(0.96f, 0.58f, 0.36f, 0.1f));

        CreatePlatform(new Vector2(baseX + 2f, -4.4f), new Vector2(12.35f, 2.85f), Color.white);
        CreatePlatform(new Vector2(baseX + 15f, -1.55f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 27f, 1.3f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 39f, 4.15f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 52f, 0.35f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 65f, 6.05f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 78f, 2.25f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 91f, 7.95f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 104f, 4.15f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 117f, 9.85f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 130f, 6.05f), new Vector2(5.7f, 1.9f), Color.white);
        CreatePlatform(new Vector2(baseX + 143f, 11.75f), new Vector2(11.4f, 1.9f), Color.white);

        SpawnPatrolEnemy(new Vector3(baseX - 0.5f, -2.35f, 0f), new Vector3(baseX + 4.5f, -2.35f, 0f), 1.7f);
        SpawnPatrolShooter(new Vector3(baseX + 25f, 2.25f, 0f), new Vector3(baseX + 29f, 2.25f, 0f), 1.75f);
        SpawnPatrolEnemy(new Vector3(baseX + 37.5f, 5.1f, 0f), new Vector3(baseX + 40.5f, 5.1f, 0f), 1.3f);
        SpawnPatrolShooter(new Vector3(baseX + 50.5f, 1.3f, 0f), new Vector3(baseX + 53.5f, 1.3f, 0f), 1.65f);
        SpawnPatrolShooter(new Vector3(baseX + 76.5f, 3.2f, 0f), new Vector3(baseX + 79.5f, 3.2f, 0f), 1.55f);
        SpawnPatrolEnemy(new Vector3(baseX + 89.5f, 8.9f, 0f), new Vector3(baseX + 92.5f, 8.9f, 0f), 1.15f);
        SpawnPatrolShooter(new Vector3(baseX + 102.5f, 5.1f, 0f), new Vector3(baseX + 105.5f, 5.1f, 0f), 1.45f);
        SpawnPatrolEnemy(new Vector3(baseX + 128.5f, 7f, 0f), new Vector3(baseX + 131.5f, 7f, 0f), 1.1f);
        SpawnPatrolShooter(new Vector3(baseX + 139.5f, 12.7f, 0f), new Vector3(baseX + 145.5f, 12.7f, 0f), 1.55f);
        CreateHazard(new Vector2(baseX + 21f, 0.1f), Vector2.up, 1f, 2.05f, 1.16f, new Color(0.58f, 0.78f, 1f, 0.72f));
        CreateHazard(new Vector2(baseX + 45f, 2.35f), new Vector2(0.9f, -0.25f), 1.15f, 2.35f, 1.08f, new Color(0.72f, 0.56f, 1f, 0.78f));
        CreateHazard(new Vector2(baseX + 58.5f, 3.75f), Vector2.right, 1.9f, 1.95f, 1.18f, new Color(0.54f, 0.78f, 1f, 0.74f));
        CreateHazard(new Vector2(baseX + 84f, 5.3f), Vector2.up, 1.15f, 2.4f, 1.12f, new Color(0.76f, 0.58f, 1f, 0.76f));
        CreateHazard(new Vector2(baseX + 111f, 7f), new Vector2(0.8f, -0.35f), 1.4f, 2.5f, 1.18f, new Color(1f, 0.58f, 0.34f, 0.7f));
        CreateHazard(new Vector2(baseX + 136f, 9.7f), Vector2.right, 1.4f, 2.15f, 1.14f, new Color(0.82f, 0.7f, 1f, 0.76f));

        SpawnHeart(new Vector3(baseX + 117f, 11.6f, 0f));
        SpawnFinish(new Vector3(baseX + 143f, 13.35f, 0f));
    }

    void CreatePlatform(Vector2 position, Vector2 size, Color color)
    {
        CacheTilePalette();
        EnsureRuntimeTilemap();
        if (runtimeTilemap != null && tilePalette != null && tilePalette.IsValid)
        {
            int widthCells = Mathf.Max(3, Mathf.RoundToInt(size.x / tilePalette.cellSize.x));
            int heightCells = Mathf.Max(2, Mathf.RoundToInt(size.y / tilePalette.cellSize.y));
            CreateTilePlatform(position, widthCells, heightCells);
            return;
        }

        CreateGeneratedPlatform(position, size, color);
    }

    void CreateGeneratedPlatform(Vector2 position, Vector2 size, Color color)
    {
        GameObject platform = CreateRuntimeSpriteObject(
            "RuntimePlatform",
            GetPlatformSprite(),
            new Vector3(position.x, position.y, 0f),
            new Vector3(size.x, size.y, 1f),
            color,
            2,
            groundLayer);
        var collider = platform.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
        DecoratePlatform(position, size, color);
    }

    void CreateTilePlatform(Vector2 center, int widthCells, int heightCells)
    {
        if (runtimeTilemap == null || tilePalette == null)
            return;

        Vector3Int originCell = GetBottomLeftCell(center, widthCells, heightCells);
        for (int x = 0; x < widthCells; x++)
        {
            for (int y = 0; y < heightCells; y++)
            {
                runtimeTilemap.SetTile(
                    new Vector3Int(originCell.x + x, originCell.y + y, 0),
                    GetPlatformTile(x, y, widthCells, heightCells));
            }
        }
    }

    void SpawnPatrolEnemy(Vector3 firstPoint, Vector3 secondPoint, float duration)
    {
        if (enemyTemplate == null)
            return;

        GameObject clone = Instantiate(enemyTemplate.gameObject, firstPoint, Quaternion.identity);
        clone.name = "RuntimeEnemy";
        Enemy enemy = clone.GetComponent<Enemy>();
        enemy.ConfigurePatrol(firstPoint, secondPoint, duration);
        clone.SetActive(true);
        runtimeLevelObjects.Add(clone);
    }

    void SpawnPatrolShooter(Vector3 firstPoint, Vector3 secondPoint, float duration)
    {
        if (enemyShooterTemplate == null)
            return;

        GameObject clone = Instantiate(enemyShooterTemplate.gameObject, firstPoint, Quaternion.identity);
        clone.name = "RuntimeEnemyShooter";
        EnemyShooter shooter = clone.GetComponent<EnemyShooter>();
        shooter.ConfigurePatrol(firstPoint, secondPoint, duration);
        clone.SetActive(true);
        runtimeLevelObjects.Add(clone);
    }

    Vector3Int GetBottomLeftCell(Vector2 center, int widthCells, int heightCells)
    {
        Vector3 cellSize = tilePalette != null ? tilePalette.cellSize : sourceGrid.cellSize;
        Vector3 bottomLeftWorld = new Vector3(
            center.x - (widthCells - 1) * cellSize.x * 0.5f,
            center.y - (heightCells - 1) * cellSize.y * 0.5f,
            0f);
        return sourceGrid.WorldToCell(bottomLeftWorld);
    }

    TileBase GetPlatformTile(int x, int y, int widthCells, int heightCells)
    {
        bool leftEdge = x == 0;
        bool rightEdge = x == widthCells - 1;
        bool bottomEdge = y == 0;
        bool topEdge = y == heightCells - 1;

        if (topEdge)
        {
            if (leftEdge)
                return tilePalette.topLeft;
            if (rightEdge)
                return tilePalette.topRight;
            return tilePalette.top;
        }

        if (bottomEdge)
        {
            if (leftEdge)
                return tilePalette.bottomLeft;
            if (rightEdge)
                return tilePalette.bottomRight;
            return tilePalette.bottom;
        }

        if (leftEdge)
            return tilePalette.middleLeft;
        if (rightEdge)
            return tilePalette.middleRight;
        return tilePalette.middle;
    }

    void CreateHazard(Vector2 position, Vector2 axis, float distance, float speed, float radius, Color color)
    {
        GameObject hazard = new GameObject("RuntimeHazard");
        var renderer = hazard.AddComponent<SpriteRenderer>();
        renderer.sprite = GetGlowSprite();
        renderer.color = color;
        renderer.sortingOrder = 5;

        var collider = hazard.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.45f;

        hazard.transform.position = new Vector3(position.x, position.y, 0f);
        hazard.transform.localScale = Vector3.one * radius;

        GameObject core = new GameObject("Core");
        core.transform.SetParent(hazard.transform, false);
        var coreRenderer = core.AddComponent<SpriteRenderer>();
        coreRenderer.sprite = GetGlowSprite();
        coreRenderer.color = Color.Lerp(color, Color.white, 0.45f);
        coreRenderer.sortingOrder = 6;
        core.transform.localScale = Vector3.one * 0.42f;

        var orbHazard = hazard.AddComponent<OrbHazard>();
        orbHazard.Configure(axis, distance, speed);

        runtimeLevelObjects.Add(hazard);
    }

    void DecoratePlatform(Vector2 position, Vector2 size, Color color)
    {
        Color glowColor = Color.Lerp(color, new Color(1f, 0.75f, 0.48f, 1f), 0.3f);
        glowColor.a = 0.16f;
        CreateRuntimeSpriteObject(
            "RuntimePlatformGlow",
            GetGlowSprite(),
            new Vector3(position.x, position.y + size.y * 0.08f, 0f),
            new Vector3(size.x * 1.12f, size.y * 2.2f, 1f),
            glowColor,
            1);

        Color trimColor = Color.Lerp(color, Color.white, 0.42f);
        trimColor.a = 0.95f;
        CreateRuntimeSpriteObject(
            "RuntimePlatformTrim",
            GetPlatformSprite(),
            new Vector3(position.x, position.y + size.y * 0.58f, 0f),
            new Vector3(size.x * 0.94f, 0.22f, 1f),
            trimColor,
            3);

        if (size.x < 6f)
            return;

        float pillarHeight = Mathf.Clamp(1.8f + (position.y + 5f) * 0.24f, 1.8f, 4.6f);
        float pillarY = position.y - size.y * 0.5f - pillarHeight * 0.5f;
        Color pillarColor = Color.Lerp(color, Color.black, 0.45f);
        CreateRuntimeSpriteObject(
            "RuntimePlatformSupport",
            GetPlatformSprite(),
            new Vector3(position.x - size.x * 0.28f, pillarY, 0f),
            new Vector3(0.5f, pillarHeight, 1f),
            pillarColor,
            1);
        CreateRuntimeSpriteObject(
            "RuntimePlatformSupport",
            GetPlatformSprite(),
            new Vector3(position.x + size.x * 0.28f, pillarY, 0f),
            new Vector3(0.5f, pillarHeight, 1f),
            pillarColor,
            1);
    }

    void CreateBackdropAura(Vector2 position, Vector2 size, Color color)
    {
        CreateRuntimeSpriteObject(
            "RuntimeBackdropAura",
            GetGlowSprite(),
            new Vector3(position.x, position.y, 0f),
            new Vector3(size.x, size.y, 1f),
            color,
            -95);
    }

    GameObject CreateRuntimeSpriteObject(string name, Sprite sprite, Vector3 position, Vector3 scale, Color color, int sortingOrder, int layer = 0)
    {
        GameObject runtimeObject = new GameObject(name);
        runtimeObject.layer = layer;
        var spriteRenderer = runtimeObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = sortingOrder;
        runtimeObject.transform.position = position;
        runtimeObject.transform.localScale = scale;
        runtimeLevelObjects.Add(runtimeObject);
        return runtimeObject;
    }

    void SpawnHeart(Vector3 position)
    {
        if (heartTemplate == null)
            return;

        GameObject clone = Instantiate(heartTemplate.gameObject, position, Quaternion.identity);
        clone.name = "RuntimeHeart";
        clone.SetActive(true);
        runtimeLevelObjects.Add(clone);
    }

    void SpawnFinish(Vector3 position)
    {
        if (finishTemplate == null)
            return;

        GameObject clone = Instantiate(finishTemplate.gameObject, position, Quaternion.identity);
        clone.name = "RuntimeFinish";
        clone.SetActive(true);
        runtimeLevelObjects.Add(clone);
    }

    void ClearRuntimeLevel()
    {
        for (int i = 0; i < runtimeLevelObjects.Count; i++)
        {
            if (runtimeLevelObjects[i] != null)
                Destroy(runtimeLevelObjects[i]);
        }

        runtimeLevelObjects.Clear();
        runtimeGrid = null;
        runtimeTilemap = null;
        DestroyProjectiles();
    }

    void DestroyProjectiles()
    {
        Projectile[] playerProjectiles = FindObjectsOfType<Projectile>(true);
        for (int i = 0; i < playerProjectiles.Length; i++)
            Destroy(playerProjectiles[i].gameObject);

        ProjectileEnemy[] enemyProjectiles = FindObjectsOfType<ProjectileEnemy>(true);
        for (int i = 0; i < enemyProjectiles.Length; i++)
            Destroy(enemyProjectiles[i].gameObject);
    }

    void CacheTemplates()
    {
        if (levelTemplateRoot == null)
        {
            levelTemplateRoot = new GameObject("LevelTemplates").transform;
            levelTemplateRoot.SetParent(transform, false);
        }

        if (heartTemplate == null)
        {
            Heart heart = FindObjectOfType<Heart>();
            if (heart != null)
            {
                GameObject clone = Instantiate(heart.gameObject, levelTemplateRoot);
                clone.SetActive(false);
                heartTemplate = clone.GetComponent<Heart>();
            }
        }

        if (finishTemplate == null)
        {
            FinishPoint finish = FindObjectOfType<FinishPoint>();
            if (finish != null)
            {
                GameObject clone = Instantiate(finish.gameObject, levelTemplateRoot);
                clone.SetActive(false);
                finishTemplate = clone.GetComponent<FinishPoint>();
            }
        }

        if (enemyTemplate == null)
        {
            Enemy enemy = FindObjectOfType<Enemy>();
            if (enemy != null)
            {
                GameObject clone = Instantiate(enemy.gameObject, levelTemplateRoot);
                clone.SetActive(false);
                enemyTemplate = clone.GetComponent<Enemy>();
            }
        }

        if (enemyShooterTemplate == null)
        {
            EnemyShooter shooter = FindObjectOfType<EnemyShooter>();
            if (shooter != null)
            {
                GameObject clone = Instantiate(shooter.gameObject, levelTemplateRoot);
                clone.SetActive(false);
                enemyShooterTemplate = clone.GetComponent<EnemyShooter>();
            }
        }

        if (sourceGrid == null)
        {
            GameObject gridObject = GameObject.Find("Grid");
            if (gridObject != null)
                sourceGrid = gridObject.GetComponent<Grid>();
        }

        if (sourceTilemap == null)
        {
            GameObject tilemapObject = GameObject.Find("Tilemap");
            if (tilemapObject != null)
                sourceTilemap = tilemapObject.GetComponent<Tilemap>();
        }

        CacheTilePalette();
    }

    void CacheTilePalette()
    {
        if (tilePalette != null && tilePalette.IsValid)
            return;

        if (sourceGrid == null)
        {
            GameObject gridObject = GameObject.Find("Grid");
            if (gridObject != null)
                sourceGrid = gridObject.GetComponent<Grid>();
        }

        if (sourceTilemap == null)
        {
            GameObject tilemapObject = GameObject.Find("Tilemap");
            if (tilemapObject != null)
                sourceTilemap = tilemapObject.GetComponent<Tilemap>();
        }

        if (sourceGrid == null || sourceTilemap == null)
            return;

        tilePalette = BuildTilePalette();
    }

    TilePlatformPalette BuildTilePalette()
    {
        TilePlatformPalette palette = new TilePlatformPalette
        {
            cellSize = sourceGrid.cellSize
        };

        foreach (Vector3Int cell in sourceTilemap.cellBounds.allPositionsWithin)
        {
            if (!sourceTilemap.HasTile(cell))
                continue;

            TileBase tile = sourceTilemap.GetTile(cell);
            bool hasLeft = sourceTilemap.HasTile(cell + Vector3Int.left);
            bool hasRight = sourceTilemap.HasTile(cell + Vector3Int.right);
            bool hasTop = sourceTilemap.HasTile(cell + Vector3Int.up);
            bool hasBottom = sourceTilemap.HasTile(cell + Vector3Int.down);

            if (!hasTop)
            {
                if (!hasLeft)
                    AssignTile(ref palette.topLeft, tile);
                if (!hasRight)
                    AssignTile(ref palette.topRight, tile);
                if (hasLeft && hasRight)
                    AssignTile(ref palette.top, tile);
            }

            if (!hasBottom)
            {
                if (!hasLeft)
                    AssignTile(ref palette.bottomLeft, tile);
                if (!hasRight)
                    AssignTile(ref palette.bottomRight, tile);
                if (hasLeft && hasRight)
                    AssignTile(ref palette.bottom, tile);
            }

            if (hasTop && hasBottom)
            {
                if (!hasLeft)
                    AssignTile(ref palette.middleLeft, tile);
                if (!hasRight)
                    AssignTile(ref palette.middleRight, tile);
                if (hasLeft && hasRight)
                    AssignTile(ref palette.middle, tile);
            }
        }

        FillMissingPaletteTiles(palette);
        return palette;
    }

    void AssignTile(ref TileBase target, TileBase tile)
    {
        if (target == null)
            target = tile;
    }

    void FillMissingPaletteTiles(TilePlatformPalette palette)
    {
        palette.top = FirstAvailableTile(palette.top, palette.middle, palette.bottom, palette.topLeft, palette.topRight);
        palette.middle = FirstAvailableTile(palette.middle, palette.top, palette.bottom, palette.middleLeft, palette.middleRight);
        palette.bottom = FirstAvailableTile(palette.bottom, palette.middle, palette.top, palette.bottomLeft, palette.bottomRight);

        palette.topLeft = FirstAvailableTile(palette.topLeft, palette.top, palette.middleLeft, palette.middle, palette.bottomLeft);
        palette.topRight = FirstAvailableTile(palette.topRight, palette.top, palette.middleRight, palette.middle, palette.bottomRight);
        palette.middleLeft = FirstAvailableTile(palette.middleLeft, palette.middle, palette.topLeft, palette.bottomLeft, palette.top);
        palette.middleRight = FirstAvailableTile(palette.middleRight, palette.middle, palette.topRight, palette.bottomRight, palette.top);
        palette.bottomLeft = FirstAvailableTile(palette.bottomLeft, palette.bottom, palette.middleLeft, palette.middle, palette.topLeft);
        palette.bottomRight = FirstAvailableTile(palette.bottomRight, palette.bottom, palette.middleRight, palette.middle, palette.topRight);
    }

    TileBase FirstAvailableTile(params TileBase[] options)
    {
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] != null)
                return options[i];
        }

        return null;
    }

    void EnsureRuntimeTilemap()
    {
        if (runtimeTilemap != null)
            return;

        if (sourceGrid == null || sourceTilemap == null || tilePalette == null || !tilePalette.IsValid)
            return;

        GameObject gridObject = new GameObject("RuntimeGrid");
        gridObject.transform.position = sourceGrid.transform.position;
        runtimeGrid = gridObject.AddComponent<Grid>();
        runtimeGrid.cellSize = sourceGrid.cellSize;
        runtimeGrid.cellGap = sourceGrid.cellGap;

        GameObject tilemapObject = new GameObject("RuntimeTilemap");
        tilemapObject.transform.SetParent(gridObject.transform, false);
        tilemapObject.layer = groundLayer;

        runtimeTilemap = tilemapObject.AddComponent<Tilemap>();
        runtimeTilemap.color = sourceTilemap.color;
        runtimeTilemap.tileAnchor = sourceTilemap.tileAnchor;

        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        TilemapRenderer sourceRenderer = sourceTilemap.GetComponent<TilemapRenderer>();
        if (sourceRenderer != null)
        {
            renderer.sortingLayerID = sourceRenderer.sortingLayerID;
            renderer.sortingOrder = sourceRenderer.sortingOrder;
            renderer.sortOrder = sourceRenderer.sortOrder;
        }

        Rigidbody2D rigidbody2D = tilemapObject.AddComponent<Rigidbody2D>();
        rigidbody2D.bodyType = RigidbodyType2D.Static;

        TilemapCollider2D collider = tilemapObject.AddComponent<TilemapCollider2D>();
        collider.usedByComposite = true;
        tilemapObject.AddComponent<CompositeCollider2D>();

        runtimeLevelObjects.Add(gridObject);
    }

    void SetupBackground()
    {
        if (!mainCamera.TryGetComponent<RuntimeBackground>(out _))
            mainCamera.gameObject.AddComponent<RuntimeBackground>();
    }

    void DisableLegacyBackground()
    {
        GameObject oldBackground = GameObject.Find("Backgound");
        if (oldBackground != null)
            oldBackground.SetActive(false);
    }

    int FindGroundLayer()
    {
        GameObject tilemap = GameObject.Find("Tilemap");
        if (tilemap != null)
            return tilemap.layer;

        return 0;
    }

    void SetupEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    void SetupCanvas()
    {
        if (canvas != null)
            return;

        GameObject canvasObject = new GameObject("FlowCanvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        dimmer = CreateImage("Dimmer", canvas.transform, new Color(0.03f, 0.05f, 0.09f, 0.72f));
        StretchRect(dimmer.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        card = CreateImage("Card", canvas.transform, new Color(0.06f, 0.1f, 0.16f, 0.95f));
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(860f, 500f);
        cardRect.anchoredPosition = Vector2.zero;

        GameObject accent = CreateImage("Accent", card.transform, new Color(0.95f, 0.52f, 0.28f, 1f));
        StretchRect(accent.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(0f, 0f));

        titleText = CreateText("Title", card.transform, 62, FontStyle.Bold, TextAnchor.UpperCenter);
        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.62f);
        titleRect.anchorMax = new Vector2(0.9f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        titleText.color = new Color(0.97f, 0.98f, 1f, 1f);

        bodyText = CreateText("Body", card.transform, 28, FontStyle.Normal, TextAnchor.MiddleCenter);
        RectTransform bodyRect = bodyText.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0.12f, 0.24f);
        bodyRect.anchorMax = new Vector2(0.88f, 0.64f);
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = Vector2.zero;
        bodyText.color = new Color(0.77f, 0.84f, 0.92f, 1f);

        primaryButton = CreateButton("PrimaryButton", card.transform, out primaryButtonText, new Color(0.93f, 0.5f, 0.25f, 1f));
        RectTransform primaryRect = primaryButton.GetComponent<RectTransform>();
        primaryRect.anchorMin = new Vector2(0.13f, 0.08f);
        primaryRect.anchorMax = new Vector2(0.46f, 0.2f);
        primaryRect.offsetMin = Vector2.zero;
        primaryRect.offsetMax = Vector2.zero;

        secondaryButton = CreateButton("SecondaryButton", card.transform, out secondaryButtonText, new Color(0.21f, 0.3f, 0.42f, 1f));
        RectTransform secondaryRect = secondaryButton.GetComponent<RectTransform>();
        secondaryRect.anchorMin = new Vector2(0.54f, 0.08f);
        secondaryRect.anchorMax = new Vector2(0.87f, 0.2f);
        secondaryRect.offsetMin = Vector2.zero;
        secondaryRect.offsetMax = Vector2.zero;

        levelBadge = CreateImage("LevelBadge", canvas.transform, new Color(0.06f, 0.11f, 0.18f, 0.92f));
        RectTransform badgeRect = levelBadge.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0f, 1f);
        badgeRect.anchorMax = new Vector2(0f, 1f);
        badgeRect.pivot = new Vector2(0f, 1f);
        badgeRect.sizeDelta = new Vector2(260f, 72f);
        badgeRect.anchoredPosition = new Vector2(28f, -28f);

        levelBadgeText = CreateText("LevelText", levelBadge.transform, 30, FontStyle.Bold, TextAnchor.MiddleCenter);
        StretchRect(levelBadgeText.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));
        levelBadgeText.color = new Color(0.96f, 0.98f, 1f, 1f);

        HideOverlay();
        SetLevelBadgeVisible(false);
    }

    void ShowOverlay(string title, string body, string primaryLabel, UnityEngine.Events.UnityAction primaryAction, string secondaryLabel, UnityEngine.Events.UnityAction secondaryAction)
    {
        titleText.text = title;
        bodyText.text = body;
        ConfigureButton(primaryButton, primaryButtonText, primaryLabel, primaryAction);
        ConfigureButton(secondaryButton, secondaryButtonText, secondaryLabel, secondaryAction);

        dimmer.SetActive(true);
        card.SetActive(true);
    }

    void HideOverlay()
    {
        dimmer.SetActive(false);
        card.SetActive(false);
    }

    void UpdateLevelBadge()
    {
        levelBadgeText.text = $"Level {currentLevel} / 3";
        SetLevelBadgeVisible(true);
    }

    void SetLevelBadgeVisible(bool visible)
    {
        if (levelBadge != null)
            levelBadge.SetActive(visible);
    }

    void ConfigureButton(Button button, Text label, string text, UnityEngine.Events.UnityAction action)
    {
        button.onClick.RemoveAllListeners();
        label.text = text;
        if (action != null)
            button.onClick.AddListener(action);
    }

    GameObject CreateImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        return imageObject;
    }

    Text CreateText(string name, Transform parent, int fontSize, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.font = GetUiFont();
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Font GetUiFont()
    {
        if (cachedUiFont != null)
            return cachedUiFont;

        cachedUiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (cachedUiFont != null)
            return cachedUiFont;

        cachedUiFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Tahoma" }, 32);
        return cachedUiFont;
    }

    Button CreateButton(string name, Transform parent, out Text label, Color color)
    {
        GameObject buttonObject = CreateImage(name, parent, color);
        Button button = buttonObject.AddComponent<Button>();

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.1f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        label = CreateText("Label", buttonObject.transform, 28, FontStyle.Bold, TextAnchor.MiddleCenter);
        StretchRect(label.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        label.color = Color.white;
        return button;
    }

    void StretchRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    Sprite GetPlatformSprite()
    {
        if (cachedPlatformSprite != null)
            return cachedPlatformSprite;

        int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color baseColor = new Color(0.82f, 0.91f, 1f, 1f);
        Color darkColor = new Color(0.32f, 0.45f, 0.57f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x == 0 || x == size - 1 || y == 0 || y == size - 1;
                bool stripe = (x + y) % 4 == 0;
                Color pixel = border ? darkColor : baseColor;
                if (!border && stripe)
                    pixel = Color.Lerp(baseColor, darkColor, 0.22f);

                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        cachedPlatformSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedPlatformSprite;
    }

    Sprite GetGlowSprite()
    {
        if (cachedGlowSprite != null)
            return cachedGlowSprite;

        int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDistance = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / maxDistance;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha *= alpha;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        cachedGlowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedGlowSprite;
    }
}
