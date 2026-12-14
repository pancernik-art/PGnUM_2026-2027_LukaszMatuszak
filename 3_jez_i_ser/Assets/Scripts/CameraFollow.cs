using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Cel kamery")]
    [Tooltip("Obiekt gracza (myszy), za którym ma podążać kamera.")]
    [SerializeField] private Transform target;

    [Header("Płynność i przesunięcie")]
    [Tooltip("Szybkość płynnego podążania za graczem.")]
    [SerializeField] private float smoothSpeed = 6f;

    [Tooltip("Opcjonalne przesunięcie kamery w osiach X i Y.")]
    [SerializeField] private Vector2 offset = Vector2.zero;

    [Header("Granice planszy")]
    [Tooltip("Lewy dolny róg planszy (minimalne X i Y).")]
    [SerializeField] private Vector2 minBounds = new Vector2(-20f, -20f);

    [Tooltip("Prawy górny róg planszy (maksymalne X i Y).")]
    [SerializeField] private Vector2 maxBounds = new Vector2(20f, 20f);

    [Tooltip("Jeśli zaznaczone, granice uwzględniają rozmiar widoku kamery (kamera nie pokaże pustego tła za planszą).")]
    [SerializeField] private bool clampToCameraView = true;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z
        );

        Vector3 smoothedPosition = Vector3.Lerp(
            transform.position,
            desiredPosition,
            Mathf.Clamp01(smoothSpeed * Time.deltaTime)
        );

        transform.position = ClampToBounds(smoothedPosition);
    }

    private Vector3 ClampToBounds(Vector3 position)
    {
        float minX = minBounds.x;
        float maxX = maxBounds.x;
        float minY = minBounds.y;
        float maxY = maxBounds.y;

        if (clampToCameraView && cam != null && cam.orthographic)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            minX += halfWidth;
            maxX -= halfWidth;
            minY += halfHeight;
            maxY -= halfHeight;
        }

        // Jeśli plansza w danej osi jest mniejsza niż widok kamery, wyśrodkuj ją.
        position.x = minX <= maxX
            ? Mathf.Clamp(position.x, minX, maxX)
            : (minBounds.x + maxBounds.x) * 0.5f;

        position.y = minY <= maxY
            ? Mathf.Clamp(position.y, minY, maxY)
            : (minBounds.y + maxBounds.y) * 0.5f;

        return position;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3(
            (minBounds.x + maxBounds.x) * 0.5f,
            (minBounds.y + maxBounds.y) * 0.5f,
            0f
        );
        Vector3 size = new Vector3(
            Mathf.Abs(maxBounds.x - minBounds.x),
            Mathf.Abs(maxBounds.y - minBounds.y),
            0f
        );
        Gizmos.DrawWireCube(center, size);
    }
}
