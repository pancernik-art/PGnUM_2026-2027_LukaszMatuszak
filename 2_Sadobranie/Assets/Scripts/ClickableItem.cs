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

    [Header("Click / Tap Sensitivity")]
    [Tooltip("Extra radius around the object to comfortably register finger taps on mobile screens.")]
    [SerializeField] private float tapRadius = 0.8f;

    [Header("Off-Screen Cleanup")]
    [Tooltip("Y position threshold below which the object is destroyed to prevent memory leaks.")]
    [SerializeField] private float destroyYThreshold = -6f;

    private Collider2D col2D;
    private Camera cachedCam;
    private bool isClicked = false;

    public ItemType Type => itemType;

    private void Awake()
    {
        col2D = GetComponent<Collider2D>();
        cachedCam = Camera.main;
    }

    private void Update()
    {
        // 1. Off-screen cleanup
        if (transform.position.y < destroyYThreshold)
        {
            Destroy(gameObject);
            return;
        }

        // 2. Direct local input polling fallback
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
