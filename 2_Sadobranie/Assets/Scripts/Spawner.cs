using System.Collections;
using UnityEngine;

/// <summary>
/// Spawner placed at the top of the screen.
/// Periodically instantiates random items (e.g. apple, bomb) across horizontal screen bounds.
/// </summary>
public class Spawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("Prefabs to spawn (e.g., Apple prefab, Bomb prefab).")]
    [SerializeField] private GameObject[] itemPrefabs;

    [Tooltip("Delay in seconds before the first item spawns.")]
    [SerializeField] private float initialDelay = 1.0f;

    [Tooltip("Time interval in seconds between consecutive spawns.")]
    [SerializeField] private float spawnInterval = 1.2f;

    [Tooltip("Whether to start spawning automatically on Start. If false, wait for StartSpawning() call from GameManager.")]
    [SerializeField] private bool autoStart = false;

    [Header("Horizontal Bounds")]
    [Tooltip("If enabled, calculates minX and maxX automatically using the Main Camera's orthographic bounds.")]
    [SerializeField] private bool autoDetectScreenBounds = true;

    [Tooltip("Distance in world units from the edge of the screen so items do not spawn halfway off-screen.")]
    [SerializeField] private float screenPadding = 0.5f;

    [Tooltip("Manual minimum X coordinate (used if autoDetectScreenBounds is false or Camera.main is null).")]
    [SerializeField] private float minX = -2.2f;

    [Tooltip("Manual maximum X coordinate (used if autoDetectScreenBounds is false or Camera.main is null).")]
    [SerializeField] private float maxX = 2.2f;

    private Coroutine spawnCoroutine;

    private void Start()
    {
        CalculateBounds();
        if (autoStart)
        {
            StartSpawning();
        }
    }

    /// <summary>
    /// Calculates the horizontal spawn bounds using the main camera viewport if enabled.
    /// </summary>
    private void CalculateBounds()
    {
        if (autoDetectScreenBounds && Camera.main != null)
        {
            Camera cam = Camera.main;
            float cameraHalfWidth = cam.orthographicSize * cam.aspect;
            minX = -cameraHalfWidth + screenPadding;
            maxX = cameraHalfWidth - screenPadding;
        }
    }

    /// <summary>
    /// Starts the spawning coroutine.
    /// </summary>
    public void StartSpawning()
    {
        if (spawnCoroutine == null)
        {
            spawnCoroutine = StartCoroutine(SpawnRoutine());
        }
    }

    /// <summary>
    /// Stops the spawning coroutine.
    /// </summary>
    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        yield return new WaitForSeconds(initialDelay);

        while (true)
        {
            SpawnRandomItem();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    /// <summary>
    /// Spawns a random item from the prefabs array at a random horizontal position at the Spawner's Y height.
    /// </summary>
    public void SpawnRandomItem()
    {
        if (itemPrefabs == null || itemPrefabs.Length == 0)
        {
            Debug.LogWarning("[Spawner] No item prefabs assigned in Spawner!");
            return;
        }

        int randomIndex = Random.Range(0, itemPrefabs.Length);
        GameObject selectedPrefab = itemPrefabs[randomIndex];

        if (selectedPrefab == null)
        {
            Debug.LogWarning($"[Spawner] Prefab at index {randomIndex} is null!");
            return;
        }

        float randomX = Random.Range(minX, maxX);
        Vector3 spawnPosition = new Vector3(randomX, transform.position.y, 0f);

        Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
    }

    private void OnDisable()
    {
        StopSpawning();
    }

    // Visualize spawn line in Unity Editor Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 left = new Vector3(minX, transform.position.y, 0f);
        Vector3 right = new Vector3(maxX, transform.position.y, 0f);
        Gizmos.DrawLine(left, right);
        Gizmos.DrawSphere(left, 0.1f);
        Gizmos.DrawSphere(right, 0.1f);
    }
}
