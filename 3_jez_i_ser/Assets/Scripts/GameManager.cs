using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Referencje na scenie")]
    [Tooltip("Generator planszy, z którego pobierana jest docelowa liczba serów.")]
    [SerializeField] private LevelGenerator levelGenerator;

    [Tooltip("Kontroler gracza (myszy), blokowany po wygranej.")]
    [SerializeField] private PlayerController playerController;

    [Tooltip("Opcjonalnie: obiekt wirtualnego joysticka do ukrycia na ekranie wygranej.")]
    [SerializeField] private GameObject virtualJoystickObject;

    [Header("Elementy UI (TextMeshPro)")]
    [Tooltip("Tekst wyświetlający licznik serów, np. 'Ser: 3 / 10'.")]
    [SerializeField] private TMP_Text cheeseCounterText;

    [Tooltip("Tekst wyświetlający bieżący czas w formacie 00:00.00.")]
    [SerializeField] private TMP_Text timerText;

    [Header("Panel startowy")]
    [Tooltip("Panel UI z przyciskiem 'Zagraj' pokazywany przy uruchomieniu gry.")]
    [SerializeField] private GameObject startPanel;

    [Tooltip("Jeśli zaznaczone, kliknięcie 'Zagraj ponownie' od razu uruchomi nową grę bez ponownego pokazywania panelu startowego.")]
    [SerializeField] private bool skipStartPanelOnRestart = true;

    [Header("Panel wygranej")]
    [Tooltip("Panel UI pokazywany po zebraniu wszystkich serów.")]
    [SerializeField] private GameObject winPanel;

    [Tooltip("Tekst na panelu wygranej wyświetlający końcowy czas.")]
    [SerializeField] private TMP_Text finalTimeText;

    private static bool skipStartPanelOnNextLoad;

    private int collectedCheeses;
    private int totalCheeses;
    private float elapsedTime;
    private bool isGameRunning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        skipStartPanelOnNextLoad = false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (levelGenerator == null)
        {
            levelGenerator = FindFirstObjectByType<LevelGenerator>();
        }

        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }
    }

    private void OnEnable()
    {
        if (levelGenerator != null)
        {
            levelGenerator.OnLevelGenerated += HandleLevelGenerated;
        }
    }

    private void OnDisable()
    {
        if (levelGenerator != null)
        {
            levelGenerator.OnLevelGenerated -= HandleLevelGenerated;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        if (levelGenerator != null)
        {
            totalCheeses = levelGenerator.SpawnedCheeseCount > 0
                ? levelGenerator.SpawnedCheeseCount
                : levelGenerator.CheeseCount;
        }

        collectedCheeses = 0;
        elapsedTime = 0f;

        UpdateCheeseUI();
        UpdateTimerUI();

        bool shouldStartImmediately = startPanel == null || skipStartPanelOnNextLoad;
        skipStartPanelOnNextLoad = false;

        if (shouldStartImmediately)
        {
            StartGame();
        }
        else
        {
            ShowStartScreen();
        }
    }

    private void ShowStartScreen()
    {
        isGameRunning = false;

        if (playerController != null)
        {
            playerController.SetMovementEnabled(false);
        }

        if (virtualJoystickObject != null)
        {
            virtualJoystickObject.SetActive(false);
        }

        if (startPanel != null)
        {
            startPanel.SetActive(true);
        }
    }

    public void StartGame()
    {
        if (startPanel != null)
        {
            startPanel.SetActive(false);
        }

        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }

        if (virtualJoystickObject != null)
        {
            virtualJoystickObject.SetActive(true);
        }

        if (playerController != null)
        {
            playerController.SetMovementEnabled(true);
        }

        elapsedTime = 0f;
        isGameRunning = true;
        UpdateTimerUI();
    }

    private void Update()
    {
        if (!isGameRunning)
        {
            return;
        }

        elapsedTime += Time.deltaTime;
        UpdateTimerUI();
    }

    private void HandleLevelGenerated(int spawnedCheeseCount)
    {
        totalCheeses = spawnedCheeseCount;
        UpdateCheeseUI();
    }

    public void CollectCheese()
    {
        if (!isGameRunning)
        {
            return;
        }

        collectedCheeses++;
        UpdateCheeseUI();

        if (totalCheeses > 0 && collectedCheeses >= totalCheeses)
        {
            WinGame();
        }
    }

    private void WinGame()
    {
        isGameRunning = false;

        if (playerController != null)
        {
            playerController.SetMovementEnabled(false);
        }

        if (virtualJoystickObject != null)
        {
            virtualJoystickObject.SetActive(false);
        }

        UpdateTimerUI();

        if (finalTimeText != null)
        {
            finalTimeText.text = $"Czas: {FormatTime(elapsedTime)}";
        }

        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }
    }

    public void RestartGame()
    {
        skipStartPanelOnNextLoad = skipStartPanelOnRestart;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateCheeseUI()
    {
        if (cheeseCounterText != null)
        {
            cheeseCounterText.text = $"Ser: {collectedCheeses} / {totalCheeses}";
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            timerText.text = FormatTime(elapsedTime);
        }
    }

    private static string FormatTime(float timeInSeconds)
    {
        int totalCentiseconds = Mathf.FloorToInt(Mathf.Max(0f, timeInSeconds) * 100f);
        int minutes = totalCentiseconds / 6000;
        int seconds = (totalCentiseconds / 100) % 60;
        int centiseconds = totalCentiseconds % 100;
        return $"{minutes:00}:{seconds:00}.{centiseconds:00}";
    }
}
