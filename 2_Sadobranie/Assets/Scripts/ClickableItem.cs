using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Attached to clickable falling objects (Apples, Bombs).
/// Provides redundant click/tap detection via:
/// 1. Centralized GameManager Physics2D.OverlapCircleAll
/// 2. Local Update() New Input System polling (Mouse + Touch)
/// 3. Legacy MonoBehaviour OnMouseDown()
/// 4. EventSystem IPointerDownHandler
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ClickableItem : MonoBehaviour, IPointerDownHandler
{
    public enum ItemType
    {
        Apple,
        Bomb
    }

    [Header("Item Configuration")]
    [SerializeField] private ItemType itemType = ItemType.Apple;

    [Header("Rotation Settings")]
    [Tooltip("Whether the item should gently rotate while falling.")]
    [SerializeField] private bool enableRotation = true;

    [Tooltip("Minimum rotation speed in degrees per second.")]
    [SerializeField] private float minRotationSpeed = 30f;

    [Tooltip("Maximum rotation speed in degrees per second.")]
    [SerializeField] private float maxRotationSpeed = 80f;

    [Header("Click / Tap Sensitivity")]
    [Tooltip("Extra radius around the object to comfortably register finger taps on mobile screens.")]
    [SerializeField] private float tapRadius = 0.8f;

    [Header("Off-Screen Cleanup")]
    [Tooltip("Y position threshold below which the object is destroyed to prevent memory leaks.")]
    [SerializeField] private float destroyYThreshold = -6f;

    private Collider2D col2D;
    private Rigidbody2D rb2D;
    private Camera cachedCam;
    private bool isClicked = false;
    private float currentRotationSpeed = 0f;
    private bool useTransformRotation = false;

    public ItemType Type => itemType;

    private void Awake()
    {
        col2D = GetComponent<Collider2D>();
        rb2D = GetComponent<Rigidbody2D>();
        cachedCam = Camera.main;
    }

    private void Start()
    {
        InitializeRotation();
    }

    private void InitializeRotation()
    {
        if (!enableRotation) return;

        // Random rotation speed within configured range
        float speed = Random.Range(minRotationSpeed, maxRotationSpeed);
        // Random direction: 50% left (counter-clockwise, positive Z), 50% right (clockwise, negative Z)
        float direction = Random.value < 0.5f ? -1f : 1f;
        currentRotationSpeed = speed * direction;

        bool hasFrozenRotation = rb2D != null && (rb2D.constraints & RigidbodyConstraints2D.FreezeRotation) != 0;

        if (rb2D != null && rb2D.bodyType == RigidbodyType2D.Dynamic && !hasFrozenRotation)
        {
            rb2D.angularDamping = 0f;
            rb2D.angularVelocity = currentRotationSpeed;
            useTransformRotation = false;
        }
        else
        {
            useTransformRotation = true;
        }
    }

    private void Update()
    {
        // 1. Off-screen cleanup
        if (transform.position.y < destroyYThreshold)
        {
            Destroy(gameObject);
            return;
        }

        // 2. Rotation fallback when not driven directly by dynamic physics
        if (enableRotation && useTransformRotation)
        {
            transform.Rotate(0f, 0f, currentRotationSpeed * Time.deltaTime);
        }

        // 3. Direct local input polling fallback
        CheckLocalInput();
    }

    private void CheckLocalInput()
    {
        if (isClicked) return;

        bool pointerPressed = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerPressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerPressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (!pointerPressed && Input.GetMouseButtonDown(0))
        {
            pointerPressed = true;
            screenPos = Input.mousePosition;
        }
        else if (!pointerPressed && Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
        {
            pointerPressed = true;
            screenPos = Input.GetTouch(0).position;
        }
#endif

        if (!pointerPressed) return;

        if (cachedCam == null)
        {
            cachedCam = Camera.main;
            if (cachedCam == null) return;
        }

        float distanceToPlane = -cachedCam.transform.position.z;
        Vector3 worldPoint3D = cachedCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceToPlane));
        Vector2 worldPos = new Vector2(worldPoint3D.x, worldPoint3D.y);

        bool isHit = false;
        if (col2D != null && col2D.OverlapPoint(worldPos))
        {
            isHit = true;
        }
        else if (Vector2.Distance(worldPos, (Vector2)transform.position) <= tapRadius)
        {
            isHit = true;
        }

        if (isHit)
        {
            HandleClick();
        }
    }

    /// <summary>
    /// Legacy Unity callback
    /// </summary>
    private void OnMouseDown()
    {
        HandleClick();
    }

    /// <summary>
    /// EventSystem pointer callback
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        HandleClick();
    }

    /// <summary>
    /// Triggers the click effect for this item, updates GameManager, and destroys the GameObject.
    /// </summary>
    public void HandleClick()
    {
        if (isClicked) return;
        isClicked = true;

        Debug.Log($"<color=lime><b>[ClickableItem] POPPED {itemType} ({gameObject.name})!</b></color>");

        if (GameManager.Instance != null)
        {
            switch (itemType)
            {
                case ItemType.Apple:
                    GameManager.Instance.AddScore(1);
                    break;

                case ItemType.Bomb:
                    GameManager.Instance.LoseLife();
                    break;
            }
        }
        else
        {
            Debug.LogWarning("[ClickableItem] GameManager.Instance is null! Searching in scene...");
            GameManager gm = FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                if (itemType == ItemType.Apple) gm.AddScore(1);
                else gm.LoseLife();
            }
        }

        Destroy(gameObject);
    }
}
