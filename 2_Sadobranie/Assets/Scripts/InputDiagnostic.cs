using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Diagnostic script to identify exactly why clicks/touches are failing on 2D prefabs.
/// Attach this script directly to the Apple and Bomb prefabs or game objects.
/// </summary>
public class InputDiagnostic : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    private Collider2D col2D;
    private Camera mainCam;

    private void Start()
    {
        col2D = GetComponent<Collider2D>();
        mainCam = Camera.main;

        Debug.Log($"<color=cyan><b>[InputDiagnostic on '{gameObject.name}']</b> Initializing diagnostics...</color>");

        // 1. Check Collider2D
        if (col2D == null)
        {
            Debug.LogError($"[InputDiagnostic] '{gameObject.name}' is MISSING a Collider2D component! Clicks cannot be detected without a collider.");
        }
        else
        {
            Debug.Log($"[InputDiagnostic] '{gameObject.name}' Collider2D found: Type={col2D.GetType().Name}, isTrigger={col2D.isTrigger}, enabled={col2D.enabled}, bounds={col2D.bounds}");
        }

        // 2. Check Rigidbody2D
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        Debug.Log($"[InputDiagnostic] '{gameObject.name}' Rigidbody2D: {(rb != null ? $"Found (Type={rb.bodyType}, Sim={rb.simulated})" : "None")}");

        // 3. Check Layer
        Debug.Log($"[InputDiagnostic] '{gameObject.name}' Layer: {LayerMask.LayerToName(gameObject.layer)} (ID: {gameObject.layer})");
        if (gameObject.layer == LayerMask.NameToLayer("Ignore Raycast"))
        {
            Debug.LogError($"[InputDiagnostic] '{gameObject.name}' is on the 'Ignore Raycast' layer! Raycasts will ignore this object.");
        }

        // 4. Check Camera and Physics2DRaycaster
        if (mainCam == null)
        {
            Debug.LogError("[InputDiagnostic] Camera.main is NULL! Ensure your camera has the 'MainCamera' tag.");
        }
        else
        {
            Physics2DRaycaster raycaster = mainCam.GetComponent<Physics2DRaycaster>();
            if (raycaster == null)
            {
                Debug.LogWarning("[InputDiagnostic] Main Camera does NOT have a 'Physics 2D Raycaster' component! If you are using the New Input System with EventSystem (IPointerDownHandler), 2D clicks will NOT work until you add 'Physics 2D Raycaster' to Main Camera.");
            }
            else
            {
                Debug.Log($"[InputDiagnostic] Main Camera has Physics2DRaycaster: enabled={raycaster.enabled}, eventMask={raycaster.eventMask.value}");
            }
        }

        // 5. Check Active Input System Defines
#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
        Debug.Log("<color=green>[InputDiagnostic] Input Mode: BOTH (New Input System + Legacy Input Manager are active).</color>");
#elif ENABLE_INPUT_SYSTEM
        Debug.Log("<color=yellow>[InputDiagnostic] Input Mode: NEW INPUT SYSTEM ONLY. ClickableItem now handles direct New Input System polling (Mouse + Touch).</color>");
#elif ENABLE_LEGACY_INPUT_MANAGER
        Debug.Log("<color=green>[InputDiagnostic] Input Mode: LEGACY INPUT MANAGER ONLY.</color>");
#endif
    }

    /// <summary>
    /// Test Method 1: Legacy Unity MonoBehaviour callback
    /// Only works if Active Input Handling is 'Both' or 'Input Manager (Old)'.
    /// </summary>
    private void OnMouseDown()
    {
        Debug.Log($"<color=lime><b>[InputDiagnostic - OnMouseDown] SUCCESS!</b> '{gameObject.name}' received OnMouseDown()!</color>");
    }

    /// <summary>
    /// Test Method 2: Unity EventSystem callback
    /// Requires EventSystem in scene AND Physics 2D Raycaster on Main Camera.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log($"<color=lime><b>[InputDiagnostic - IPointerDownHandler] SUCCESS!</b> '{gameObject.name}' received OnPointerDown()! ScreenPos: {eventData.position}</color>");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log($"<color=lime><b>[InputDiagnostic - IPointerClickHandler] SUCCESS!</b> '{gameObject.name}' received OnPointerClick()!</color>");
    }

    private void Update()
    {
        bool pointerDown = false;
        Vector2 screenPos = Vector2.zero;
        string inputSource = "";

        // Check New Input System
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerDown = true;
            screenPos = Mouse.current.position.ReadValue();
            inputSource = "New Input System (Mouse.current)";
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerDown = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            inputSource = "New Input System (Touchscreen.current)";
        }
        else if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            pointerDown = true;
            screenPos = Pointer.current.position.ReadValue();
            inputSource = "New Input System (Pointer.current)";
        }
#endif

        // Check Legacy Input System
#if ENABLE_LEGACY_INPUT_MANAGER
        if (!pointerDown && Input.GetMouseButtonDown(0))
        {
            pointerDown = true;
            screenPos = Input.mousePosition;
            inputSource = "Legacy Input (Input.GetMouseButtonDown)";
        }
#endif

        if (pointerDown)
        {
            RunClickDiagnostics(screenPos, inputSource);
        }
    }

    private void RunClickDiagnostics(Vector2 screenPos, string inputSource)
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return;
        }

        float distanceToPlane = transform.position.z - mainCam.transform.position.z;
        Vector3 worldPoint3D = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceToPlane));
        Vector2 worldPoint2D = new Vector2(worldPoint3D.x, worldPoint3D.y);

        Collider2D[] hitColliders = Physics2D.OverlapPointAll(worldPoint2D);
        bool hitThisObject = false;

        for (int i = 0; i < hitColliders.Length; i++)
        {
            if (hitColliders[i].gameObject == gameObject)
            {
                hitThisObject = true;
                break;
            }
        }

        if (hitThisObject)
        {
            Debug.Log($"<color=lime><b>[InputDiagnostic] Hit '{gameObject.name}' via {inputSource}!</b></color>");
        }
    }
}
