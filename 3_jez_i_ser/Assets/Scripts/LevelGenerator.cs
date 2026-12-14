using System.Collections.Generic;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    public event System.Action<int> OnLevelGenerated;

    public int CheeseCount => cheeseCount;
    public int SpawnedCheeseCount { get; private set; }
    [Header("Rozmiar planszy (w jednostkach Unity)")]
    [Tooltip("Szerokość planszy (oś X). Plansza jest wyśrodkowana w punkcie (0, 0).")]
    [SerializeField] private float boardWidth = 30f;

    [Tooltip("Wysokość planszy (oś Y). Plansza jest wyśrodkowana w punkcie (0, 0).")]
    [SerializeField] private float boardHeight = 20f;

    [Header("Ser")]
    [Tooltip("Prefab kawałka sera do zbierania.")]
    [SerializeField] private GameObject cheesePrefab;

    [Tooltip("Liczba kawałków sera do wygenerowania.")]
    [Min(0)]
    [SerializeField] private int cheeseCount = 10;

    [Header("Przeszkody")]
    [Tooltip("Tablica prefabów przeszkód (np. kamień i drzewo).")]
    [SerializeField] private GameObject[] obstaclePrefabs;

    [Tooltip("Liczba przeszkód do wygenerowania.")]
    [Min(0)]
    [SerializeField] private int obstacleCount = 20;

    [Header("Odstępy i strefa startowa")]
    [Tooltip("Minimalny odstęp między wszystkimi wygenerowanymi obiektami.")]
    [Min(0.1f)]
    [SerializeField] private float minDistance = 2f;

    [Tooltip("Promień bezpiecznej strefy wokół (0, 0), w której nie pojawią się przeszkody.")]
    [Min(0f)]
    [SerializeField] private float safeZoneRadius = 3f;

    [Tooltip("Margines od krawędzi planszy, aby obiekty nie nachodziły na ściany.")]
    [Min(0f)]
    [SerializeField] private float edgeMargin = 1.2f;

    [Header("Ściany graniczne")]
    [Tooltip("Grubość niewidzialnych ścian (BoxCollider2D) na krawędziach planszy.")]
    [Min(0.1f)]
    [SerializeField] private float wallThickness = 1f;

    private const int MaxSpawnAttempts = 100;

    private readonly List<Vector2> occupiedPositions = new List<Vector2>();
    private GameObject generatedRoot;

    private void Start()
    {
        GenerateLevel();
    }

    public void GenerateLevel()
    {
        if (generatedRoot != null)
        {
            Destroy(generatedRoot);
        }

        occupiedPositions.Clear();

        generatedRoot = new GameObject("GeneratedLevel");
        generatedRoot.transform.position = Vector3.zero;

        CreateBoundaryWalls(generatedRoot.transform);
        SpawnObstacles(generatedRoot.transform);
        SpawnedCheeseCount = SpawnCheeses(generatedRoot.transform);

        OnLevelGenerated?.Invoke(SpawnedCheeseCount);
    }

    private void CreateBoundaryWalls(Transform parent)
    {
        Transform wallsParent = new GameObject("Walls").transform;
        wallsParent.SetParent(parent, false);

        float halfWidth = boardWidth * 0.5f;
        float halfHeight = boardHeight * 0.5f;
        float halfThickness = wallThickness * 0.5f;

        CreateWall(
            "Wall_Top",
            wallsParent,
            new Vector2(0f, halfHeight + halfThickness),
            new Vector2(boardWidth + wallThickness * 2f, wallThickness)
        );

        CreateWall(
            "Wall_Bottom",
            wallsParent,
            new Vector2(0f, -halfHeight - halfThickness),
            new Vector2(boardWidth + wallThickness * 2f, wallThickness)
        );

        CreateWall(
            "Wall_Left",
            wallsParent,
            new Vector2(-halfWidth - halfThickness, 0f),
            new Vector2(wallThickness, boardHeight + wallThickness * 2f)
        );

        CreateWall(
            "Wall_Right",
            wallsParent,
            new Vector2(halfWidth + halfThickness, 0f),
            new Vector2(wallThickness, boardHeight + wallThickness * 2f)
        );
    }

    private void CreateWall(string wallName, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector3(position.x, position.y, 0f);

        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = size;
    }

    private void SpawnObstacles(Transform parent)
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0 || obstacleCount <= 0)
        {
            return;
        }

        Transform obstaclesParent = new GameObject("Obstacles").transform;
        obstaclesParent.SetParent(parent, false);

        int spawned = 0;
        for (int i = 0; i < obstacleCount; i++)
        {
            if (!TryGetValidPosition(respectSafeZone: true, out Vector2 position))
            {
                Debug.LogWarning($"LevelGenerator: Wygenerowano tylko {spawned}/{obstacleCount} przeszkód (brak miejsca przy obecnym minDistance).");
                break;
            }

            GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
            if (prefab == null)
            {
                continue;
            }

            Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity, obstaclesParent);
            occupiedPositions.Add(position);
            spawned++;
        }
    }

    private int SpawnCheeses(Transform parent)
    {
        if (cheesePrefab == null || cheeseCount <= 0)
        {
            return 0;
        }

        Transform cheesesParent = new GameObject("Cheeses").transform;
        cheesesParent.SetParent(parent, false);

        int spawned = 0;
        for (int i = 0; i < cheeseCount; i++)
        {
            if (!TryGetValidPosition(respectSafeZone: false, out Vector2 position))
            {
                Debug.LogWarning($"LevelGenerator: Wygenerowano tylko {spawned}/{cheeseCount} serów (brak miejsca przy obecnym minDistance).");
                break;
            }

            Instantiate(cheesePrefab, new Vector3(position.x, position.y, 0f), Quaternion.identity, cheesesParent);
            occupiedPositions.Add(position);
            spawned++;
        }

        return spawned;
    }

    private bool TryGetValidPosition(bool respectSafeZone, out Vector2 result)
    {
        float halfWidth = Mathf.Max(0f, boardWidth * 0.5f - edgeMargin);
        float halfHeight = Mathf.Max(0f, boardHeight * 0.5f - edgeMargin);
        float minDistanceSqr = minDistance * minDistance;
        float safeZoneSqr = safeZoneRadius * safeZoneRadius;

        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(-halfWidth, halfWidth),
                Random.Range(-halfHeight, halfHeight)
            );

            // Przeszkody nie mogą pojawiać się w strefie startowej gracza (0, 0).
            if (respectSafeZone && candidate.sqrMagnitude < safeZoneSqr)
            {
                continue;
            }

            // Ser nie powinien pojawić się dokładnie na pozycji startowej myszy (0, 0).
            if (!respectSafeZone && candidate.sqrMagnitude < minDistanceSqr)
            {
                continue;
            }

            if (IsFarEnoughFromOthers(candidate, minDistanceSqr))
            {
                result = candidate;
                return true;
            }
        }

        result = Vector2.zero;
        return false;
    }

    private bool IsFarEnoughFromOthers(Vector2 candidate, float minDistanceSqr)
    {
        for (int i = 0; i < occupiedPositions.Count; i++)
        {
            if ((occupiedPositions[i] - candidate).sqrMagnitude < minDistanceSqr)
            {
                return false;
            }
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        // Granice planszy (zielona ramka).
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(boardWidth, boardHeight, 0f));

        // Bezpieczna strefa wokół punktu startowego (0, 0) (czerwony okrąg).
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(Vector3.zero, safeZoneRadius);
    }
}
