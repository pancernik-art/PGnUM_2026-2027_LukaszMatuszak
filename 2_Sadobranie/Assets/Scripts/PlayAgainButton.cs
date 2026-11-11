using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Direct pointer click handler for the PlayAgainButton on the End Screen.
/// Guarantees that clicking or tapping the button triggers GameManager.RestartGame() immediately.
/// </summary>
public class PlayAgainButton : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    public void OnPointerDown(PointerEventData eventData)
    {
        TriggerRestart();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        TriggerRestart();
    }

    public void TriggerRestart()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            GameManager gm = FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.RestartGame();
            }
        }
    }
}
