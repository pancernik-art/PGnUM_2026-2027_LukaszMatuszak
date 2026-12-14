using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Sterowanie")]
    [Tooltip("Referencja do wirtualnego joysticka na Canvasie.")]
    [SerializeField] private VirtualJoystick virtualJoystick;

    [Tooltip("Prędkość poruszania się myszy.")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Upewniamy się, że dla gry top-down grawitacja jest wyłączona, a obrót Z zablokowany.
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    private void Update()
    {
        Vector2 direction = Vector2.zero;

        if (virtualJoystick != null)
        {
            direction = virtualJoystick.Direction;
        }

        // Zapasowe sterowanie klawiaturą (WSAD / strzałki), gdy joystick nie jest używany.
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = GetKeyboardInput();
        }

        if (direction.sqrMagnitude > 1f)
        {
            direction.Normalize();
        }

        moveDirection = direction;

        // Odbicie lustrzane: grafika myszy domyślnie patrzy w prawo.
        if (moveDirection.x < -0.01f)
        {
            spriteRenderer.flipX = true;
        }
        else if (moveDirection.x > 0.01f)
        {
            spriteRenderer.flipX = false;
        }
    }

    private void OnDisable()
    {
        StopMovement();
    }

    public void SetMovementEnabled(bool isEnabled)
    {
        enabled = isEnabled;
        if (!isEnabled)
        {
            StopMovement();
        }
    }

    private void StopMovement()
    {
        moveDirection = Vector2.zero;
        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
        }
    }

    private void FixedUpdate()
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = moveDirection * moveSpeed;
#else
        rb.velocity = moveDirection * moveSpeed;
#endif
    }

    private Vector2 GetKeyboardInput()
    {
        Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");
#endif

        return input;
    }
}
