using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Losowo tworzy (spawnuje) piłki spadające do zamkniętego obszaru gry.
/// Losuje pozycję, średnicę, prędkość, kierunek ruchu oraz kolor piłki.
/// </summary>
public class BallSpawner : MonoBehaviour
{
    [Header("Prefab piłki")]
    public GameObject ballPrefab;

    [Header("Obszar pojawiania się piłek (górna część klatki)")]
    public Vector3 spawnCenter = new Vector3(0f, 5.3f, 0f);
    public Vector3 spawnSize = new Vector3(7.4f, 0.9f, 7.4f);

    [Header("Granice klatki przekazywane piłkom (failsafe)")]
    public Vector3 arenaCenter = new Vector3(0f, 3.5f, 0f);
    public Vector3 arenaHalfExtents = new Vector3(4.8f, 3.4f, 4.8f);

    [Header("Liczba i tempo pojawiania się piłek")]
    public int initialBallCount = 6;
    public int minActiveBalls = 3;
    public int maxBallsInArena = 12;
    public float spawnInterval = 1.15f;

    [Header("Losowa wielkość (średnica)")]
    public float minDiameter = 0.55f;
    public float maxDiameter = 1.35f;

    [Header("Losowa prędkość i kierunek początkowy")]
    public float minHorizontalSpeed = 1.2f;
    public float maxHorizontalSpeed = 4.8f;
    public float minDownwardSpeed = 0.5f;
    public float maxDownwardSpeed = 2.8f;

    [Header("Paleta kolorów piłek")]
    public Color[] ballColors = new Color[]
    {
        new Color(0.95f, 0.78f, 0.18f), // żółty
        new Color(0.20f, 0.68f, 0.96f), // niebieski
        new Color(0.96f, 0.42f, 0.16f), // pomarańczowy
        new Color(0.76f, 0.34f, 0.94f), // fioletowy
        new Color(0.18f, 0.88f, 0.76f), // turkusowy
        new Color(0.96f, 0.32f, 0.62f)  // różowy
    };

    private readonly List<BallTarget> activeBalls = new List<BallTarget>();
    private bool isSpawning;
    private float spawnTimer;

    public int ActiveBallCount
    {
        get
        {
            CleanupDestroyedBalls();
            return activeBalls.Count;
        }
    }

    private void Update()
    {
        if (!isSpawning)
        {
            return;
        }

        CleanupDestroyedBalls();

        // Upewnij się, że na arenie zawsze jest minimalna liczba piłek do zestrzelenia
        while (activeBalls.Count < minActiveBalls && activeBalls.Count < maxBallsInArena)
        {
            SpawnBall();
        }

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            if (activeBalls.Count < maxBallsInArena)
            {
                SpawnBall();
            }
        }
    }

    public void StartSpawning()
    {
        ClearAllBalls();
        isSpawning = true;
        spawnTimer = 0f;

        int toSpawn = Mathf.Clamp(initialBallCount, 1, maxBallsInArena);
        for (int i = 0; i < toSpawn; i++)
        {
            SpawnBall();
        }
    }

    public void StopSpawning()
    {
        isSpawning = false;
    }

    public void ClearAllBalls()
    {
        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            if (activeBalls[i] != null)
            {
                Destroy(activeBalls[i].gameObject);
            }
        }
        activeBalls.Clear();
    }

    public BallTarget SpawnBall()
    {
        Vector3 spawnPos = new Vector3(
            spawnCenter.x + Random.Range(-spawnSize.x * 0.5f, spawnSize.x * 0.5f),
            spawnCenter.y + Random.Range(-spawnSize.y * 0.5f, spawnSize.y * 0.5f),
            spawnCenter.z + Random.Range(-spawnSize.z * 0.5f, spawnSize.z * 0.5f)
        );

        GameObject ballObj;
        if (ballPrefab != null)
        {
            ballObj = Instantiate(ballPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            ballObj = CreateFallbackBall(spawnPos);
        }

        BallTarget target = ballObj.GetComponent<BallTarget>();
        if (target == null)
        {
            target = ballObj.AddComponent<BallTarget>();
        }

        float diameter = Random.Range(minDiameter, maxDiameter);

        // Losowy kierunek poziomy + losowa prędkość opadania
        Vector2 randomDir = Random.insideUnitCircle;
        if (randomDir.sqrMagnitude < 0.001f)
        {
            randomDir = Vector2.right;
        }
        randomDir.Normalize();

        float horizSpeed = Random.Range(minHorizontalSpeed, maxHorizontalSpeed);
        float downSpeed = Random.Range(minDownwardSpeed, maxDownwardSpeed);
        Vector3 initialVelocity = new Vector3(randomDir.x * horizSpeed, -downSpeed, randomDir.y * horizSpeed);

        Color color = (ballColors != null && ballColors.Length > 0)
            ? ballColors[Random.Range(0, ballColors.Length)]
            : Random.ColorHSV(0f, 1f, 0.7f, 0.95f, 0.8f, 1f);

        target.Initialize(diameter, initialVelocity, color, arenaCenter, arenaHalfExtents);
        activeBalls.Add(target);
        return target;
    }

    private GameObject CreateFallbackBall(Vector3 position)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Ball";
        obj.transform.position = position;
        obj.AddComponent<Rigidbody>();
        obj.AddComponent<BallTarget>();
        return obj;
    }

    private void CleanupDestroyedBalls()
    {
        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            if (activeBalls[i] == null)
            {
                activeBalls.RemoveAt(i);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.75f);
        Gizmos.DrawWireCube(spawnCenter, spawnSize);

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
        Gizmos.DrawWireCube(arenaCenter, arenaHalfExtents * 2f);
    }
}
