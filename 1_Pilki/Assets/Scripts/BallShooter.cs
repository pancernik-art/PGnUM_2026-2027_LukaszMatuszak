using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Obsługuje zestrzeliwanie piłek przez dotknięcie ekranu (Android / urządzenia mobilne) lub kliknięcie myszą (Edytor / PC).
/// Wykorzystuje nowy Unity Input System.
/// </summary>
public class BallShooter : MonoBehaviour
{
    [Header("Konfiguracja strzelania")]
    public Camera targetCamera;
    public float maxRayDistance = 100f;

    [Tooltip("Czy przeszkody (np. czerwone kapsuły) mogą zasłonić piłkę i zablokować strzał.")]
    public bool obstaclesBlockShots = true;

    [Tooltip("Niewielki margines wspomagający trafianie małych piłek palcem na ekranie dotykowym.")]
    public float touchAssistRadius = 0.14f;

    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();
    private static readonly Comparison<RaycastHit> DistanceComparer = (a, b) => a.distance.CompareTo(b.distance);

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
            {
                return;
            }
        }

        bool handledTouchThisFrame = false;

        // 1. Obsługa dotyku (Android / iOS / Device Simulator) — wspiera wielodotyk
        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (touch.press.wasPressedThisFrame)
                {
                    handledTouchThisFrame = true;
                    Vector2 touchPos = touch.position.ReadValue();
                    TryShootAtScreenPosition(touchPos);
                }
            }
        }

        // 2. Obsługa myszy (testowanie w Edytorze Unity / PC)
        if (!handledTouchThisFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            TryShootAtScreenPosition(mousePos);
        }
    }

    private void TryShootAtScreenPosition(Vector2 screenPosition)
    {
        if (IsOverUI(screenPosition))
        {
            return;
        }

        Ray ray = targetCamera.ScreenPointToRay(screenPosition);

        // Najpierw dokładny Raycast
        if (TryHitAlongRay(Physics.RaycastAll(ray, maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)))
        {
            return;
        }

        // Jeśli minimalnie obok (ułatwienie dla ekranów dotykowych), lekki SphereCast
        if (touchAssistRadius > 0.001f)
        {
            TryHitAlongRay(Physics.SphereCastAll(ray, touchAssistRadius, maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
        }
    }

    private bool TryHitAlongRay(RaycastHit[] hits)
    {
        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        Array.Sort(hits, DistanceComparer);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null)
            {
                continue;
            }

            // Ignoruj ściany/klatkę ograniczającą obszar gry
            if (col.gameObject.layer == 2 || col.GetComponent<CageBoundary>() != null || col.GetComponentInParent<CageBoundary>() != null)
            {
                continue;
            }

            BallTarget ball = col.GetComponent<BallTarget>();
            if (ball == null)
            {
                ball = col.GetComponentInParent<BallTarget>();
            }

            if (ball != null)
            {
                ball.OnHit(hits[i].point);
                return true;
            }

            // Jeśli strzał trafił w ruchomą przeszkodę zasłaniającą piłkę, przerwij
            if (obstaclesBlockShots && (col.GetComponent<EnemyCapsule>() != null || col.GetComponentInParent<EnemyCapsule>() != null))
            {
                return false;
            }
        }

        return false;
    }

    private bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, uiRaycastResults);
        return uiRaycastResults.Count > 0;
    }
}
