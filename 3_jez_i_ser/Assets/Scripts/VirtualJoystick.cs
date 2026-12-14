using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Elementy UI joysticka")]
    [Tooltip("Tło joysticka (większe kółko). Jeśli puste, użyty zostanie RectTransform tego obiektu.")]
    [SerializeField] private RectTransform background;

    [Tooltip("Ruchoma gałka joysticka (mniejsze kółko wewnątrz tła).")]
    [SerializeField] private RectTransform handle;

    [Header("Ustawienia")]
    [Tooltip("Maksymalne wychylenie gałki jako ułamek promienia tła (1 = do krawędzi tła).")]
    [Range(0.1f, 1.5f)]
    [SerializeField] private float handleRange = 1f;

    [Tooltip("Martwa strefa, poniżej której kierunek wynosi (0, 0).")]
    [Range(0f, 0.5f)]
    [SerializeField] private float deadZone = 0.05f;

    /// <summary>
    /// Znormalizowany wektor kierunku (długość z przedziału 0..1).
    /// </summary>
    public Vector2 Direction { get; private set; }

    private void Awake()
    {
        if (background == null)
        {
            background = GetComponent<RectTransform>();
        }
    }

    private void OnDisable()
    {
        ResetJoystick();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        Vector2 radius = background.rect.size * 0.5f;
        if (radius.x <= 0f || radius.y <= 0f)
        {
            return;
        }

        Vector2 input = new Vector2(localPoint.x / radius.x, localPoint.y / radius.y);

        if (input.magnitude > 1f)
        {
            input = input.normalized;
        }

        if (input.magnitude < deadZone)
        {
            Direction = Vector2.zero;
        }
        else
        {
            Direction = input;
        }

        if (handle != null)
        {
            handle.anchoredPosition = new Vector2(
                input.x * radius.x * handleRange,
                input.y * radius.y * handleRange
            );
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ResetJoystick();
    }

    private void ResetJoystick()
    {
        Direction = Vector2.zero;

        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }
}
