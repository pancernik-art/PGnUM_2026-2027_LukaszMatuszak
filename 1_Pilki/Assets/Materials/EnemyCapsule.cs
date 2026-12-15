using UnityEngine;

public class EnemyCapsule : MonoBehaviour
{
    [Header("Ruch przeszkody")]
    public Vector3 startPos;
    public Vector3 endPos;
    public float duration = 5f;

    [Header("Obrót przeszkody")]
    public Vector3 rotationSpeed = new Vector3(0f, 60f, 0f);

    [Header("Losowość przy starcie")]
    public bool randomizeOnStart = true;
    public float minDuration = 2.5f;
    public float maxDuration = 6f;
    public float minRotationSpeed = 35f;
    public float maxRotationSpeed = 120f;

    private float elapsedTime;
    private Rigidbody rb;
    private Vector3 activeRotationSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void Start()
    {
        if (startPos == Vector3.zero && endPos == Vector3.zero)
        {
            startPos = transform.position;
            endPos = transform.position + new Vector3(2f, 0f, 0f);
        }

        if (randomizeOnStart)
        {
            duration = Random.Range(Mathf.Max(0.5f, minDuration), Mathf.Max(minDuration + 0.5f, maxDuration));
            elapsedTime = Random.Range(0f, duration * 2f);

            float dir = Random.value < 0.5f ? -1f : 1f;
            float randomSpeed = Random.Range(minRotationSpeed, maxRotationSpeed) * dir;
            activeRotationSpeed = rotationSpeed.sqrMagnitude > 0.001f
                ? rotationSpeed.normalized * Mathf.Abs(randomSpeed) * dir
                : new Vector3(0f, randomSpeed, 0f);
        }
        else
        {
            activeRotationSpeed = rotationSpeed;
        }

        if (duration <= 0.01f)
        {
            duration = 1f;
        }
    }

    private void FixedUpdate()
    {
        if (rb != null)
        {
            StepMotion(Time.fixedDeltaTime, true);
        }
    }

    private void Update()
    {
        if (rb == null)
        {
            StepMotion(Time.deltaTime, false);
        }
    }

    private void StepMotion(float dt, bool useRigidbody)
    {
        elapsedTime += dt;
        float t = Mathf.PingPong(elapsedTime / duration, 1f);
        Vector3 nextPosition = Vector3.Lerp(startPos, endPos, t);
        Quaternion deltaRot = Quaternion.Euler(activeRotationSpeed * dt);

        if (useRigidbody)
        {
            rb.MovePosition(nextPosition);
            rb.MoveRotation(rb.rotation * deltaRot);
        }
        else
        {
            transform.position = nextPosition;
            transform.rotation *= deltaRot;
        }
    }
}
