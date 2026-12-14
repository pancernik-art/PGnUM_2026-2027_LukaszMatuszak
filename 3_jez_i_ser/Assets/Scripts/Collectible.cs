using UnityEngine;

public class Collectible : MonoBehaviour
{
    private bool isCollected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected || !other.CompareTag("Player"))
        {
            return;
        }

        isCollected = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.CollectCheese();
        }
        else
        {
            Debug.LogWarning("Collectible: Nie znaleziono GameManager na scenie!");
        }

        Destroy(gameObject);
    }
}
