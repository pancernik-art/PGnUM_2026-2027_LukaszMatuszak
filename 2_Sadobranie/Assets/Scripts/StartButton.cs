using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Direct pointer click handler for the PlayButton on the Start Screen.
/// Guarantees that clicking or tapping the button triggers GameManager.StartGame() immediately.
/// </summary>
public class StartButton : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    public void OnPointerDown(PointerEventData eventData)
    {
        TriggerStart();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        TriggerStart();
    }

    public void TriggerStart()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame();
        }
        else
        {
            GameManager gm = FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.StartGame();
            }
        }
    }
}
