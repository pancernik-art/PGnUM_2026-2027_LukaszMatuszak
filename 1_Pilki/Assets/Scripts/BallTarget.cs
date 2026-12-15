using UnityEngine;

/// <summary>
/// Reprezentuje pojedynczą piłkę możliwą do zestrzelenia.
/// Odpowiada za wygląd, fizykę, obsługę trafienia oraz zabezpieczenie przed opuszczeniem obszaru gry.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class BallTarget : MonoBehaviour
{
    [Header("Zabezpieczenie obszaru gry (failsafe)")]
    public Vector3 arenaCenter = new Vector3(0f, 3.5f, 0f);
    public Vector3 arenaHalfExtents = new Vector3(4.8f, 3.4f, 4.8f);
    public float maxSpeed = 14f;

    private Rigidbody rb;
    private Renderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color ballColor = Color.white;
    private bool isHit;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        meshRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();

        if (rb != null)
        {
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
    }

    public void Initialize(float diameter, Vector3 initialVelocity, Color color, Vector3 boundsCenter, Vector3 boundsHalfExtents)
    {
        transform.localScale = Vector3.one * diameter;
        ballColor = color;
        arenaCenter = boundsCenter;
        arenaHalfExtents = boundsHalfExtents;

        if (meshRenderer != null)
        {
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, ballColor);
            propertyBlock.SetColor(ColorId, ballColor);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        if (rb != null)
        {
            rb.mass = Mathf.Clamp(diameter, 0.5f, 2f);
            rb.linearVelocity = initialVelocity;
            rb.angularVelocity = Random.insideUnitSphere * Random.Range(2f, 6f);
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        // Ograniczenie maksymalnej prędkości, aby piłki przy odbiciach o bounciness=1 nie przyspieszały w nieskończoność
        if (rb.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        // Dodatkowe zabezpieczenie: gdyby piłka mimo koliderów klatki wydostała się poza obszar, wraca do środka
        Vector3 pos = rb.position;
        float radius = transform.localScale.x * 0.5f;
        float minX = arenaCenter.x - arenaHalfExtents.x + radius;
        float maxX = arenaCenter.x + arenaHalfExtents.x - radius;
        float minY = Mathf.Max(radius, arenaCenter.y - arenaHalfExtents.y + radius);
        float maxY = arenaCenter.y + arenaHalfExtents.y - radius;
        float minZ = arenaCenter.z - arenaHalfExtents.z + radius;
        float maxZ = arenaCenter.z + arenaHalfExtents.z - radius;

        bool outOfBounds = pos.x < minX - 0.5f || pos.x > maxX + 0.5f ||
                           pos.y < -0.5f || pos.y > maxY + 1.0f ||
                           pos.z < minZ - 0.5f || pos.z > maxZ + 0.5f;

        if (outOfBounds)
        {
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
            rb.position = pos;
            rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, maxSpeed * 0.5f);
        }
    }

    public void OnHit(Vector3 hitPoint)
    {
        if (isHit)
        {
            return;
        }

        isHit = true;
        HitEffect.Spawn(hitPoint, ballColor, transform.localScale.x);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterBallHit(this);
        }

        Destroy(gameObject);
    }
}
