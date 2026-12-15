using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Steruje interfejsem użytkownika: Menu startowym, HUD podczas gry oraz ekranem zakończenia z rankingiem.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Panele")]
    public GameObject menuPanel;
    public GameObject hudPanel;
    public GameObject gameOverPanel;

    [Header("Menu startowe")]
    public InputField playerNameInput;
    public Button timeModeButton;
    public Button hitsModeButton;
    public Text timeModeButtonLabel;
    public Text hitsModeButtonLabel;
    public Text modeDescriptionText;
    public Text menuRankingText;
    public Button startButton;
    public Button clearRankingButton;

    [Header("HUD w trakcie gry")]
    public Text hudHitsText;
    public Text hudTimeText;
    public Button hudMenuButton;

    [Header("Ekran końca gry")]
    public Text resultSummaryText;
    public Text resultRankBadgeText;
    public Text gameOverRankingText;
    public Button playAgainButton;
    public Button backToMenuButton;

    private static readonly Color ActiveModeColor = new Color(0.16f, 0.56f, 0.92f, 1f);
    private static readonly Color InactiveModeColor = new Color(0.24f, 0.27f, 0.34f, 1f);

    private void Start()
    {
        BindButtons();
        SubscribeToGameManager();
        SyncInitialUI();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnStatsUpdated -= HandleStatsUpdated;
            GameManager.Instance.OnGameFinished -= HandleGameFinished;
        }
    }

    private void BindButtons()
    {
        if (timeModeButton != null)
        {
            timeModeButton.onClick.AddListener(() => SelectMode(GameMode.TimeLimit));
        }

        if (hitsModeButton != null)
        {
            hitsModeButton.onClick.AddListener(() => SelectMode(GameMode.TargetHits));
        }

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartClicked);
        }

        if (clearRankingButton != null)
        {
            clearRankingButton.onClick.AddListener(OnClearRankingClicked);
        }

        if (hudMenuButton != null)
        {
            hudMenuButton.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ShowMenu();
                }
            });
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(OnStartClicked);
        }

        if (backToMenuButton != null)
        {
            backToMenuButton.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ShowMenu();
                }
            });
        }

        if (playerNameInput != null)
        {
            playerNameInput.onEndEdit.AddListener(value =>
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetPlayerName(value);
                }
            });
        }
    }

    private void SubscribeToGameManager()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
        GameManager.Instance.OnStatsUpdated += HandleStatsUpdated;
        GameManager.Instance.OnGameFinished += HandleGameFinished;
    }

    private void SyncInitialUI()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        if (playerNameInput != null)
        {
            playerNameInput.text = GameManager.Instance.PlayerName;
        }

        RefreshModeSelectionUI();
        HandleGameStateChanged(GameManager.Instance.CurrentState);
        HandleStatsUpdated();
    }

    private void SelectMode(GameMode mode)
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.SetMode(mode);
        RefreshModeSelectionUI();
    }

    private void OnStartClicked()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        if (playerNameInput != null)
        {
            GameManager.Instance.SetPlayerName(playerNameInput.text);
        }

        GameManager.Instance.StartGame();
    }

    private void OnClearRankingClicked()
    {
        if (GameManager.Instance == null || RankingManager.Instance == null)
        {
            return;
        }

        RankingManager.Instance.ClearRanking(GameManager.Instance.currentMode);
        RefreshRankingTexts();
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (menuPanel != null) menuPanel.SetActive(state == GameState.Menu);
        if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
        if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

        RefreshModeSelectionUI();
        RefreshRankingTexts();
    }

    private void HandleStatsUpdated()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        GameManager gm = GameManager.Instance;

        if (hudHitsText != null)
        {
            hudHitsText.text = gm.currentMode == GameMode.TargetHits
                ? $"Trafienia: {gm.Hits} / {gm.targetHitCount}"
                : $"Trafienia: {gm.Hits}";
        }

        if (hudTimeText != null)
        {
            float displayTime = gm.currentMode == GameMode.TimeLimit ? gm.RemainingTime : gm.ElapsedTime;
            hudTimeText.text = string.Format(CultureInfo.InvariantCulture, "Czas: {0:0.0} s", displayTime);
        }
    }

    private void HandleGameFinished(GameMode mode, int hits, float elapsedTime, int rankIndex)
    {
        if (resultSummaryText != null)
        {
            if (mode == GameMode.TimeLimit)
            {
                resultSummaryText.text = $"Zestrzelono piłek: {hits}";
            }
            else
            {
                resultSummaryText.text = string.Format(CultureInfo.InvariantCulture, "Zestrzelono {0} piłek w czasie: {1:0.00} s", hits, elapsedTime);
            }
        }

        if (resultRankBadgeText != null)
        {
            if (rankIndex == 0)
            {
                resultRankBadgeText.text = "NOWY REKORD! 1. MIEJSCE W RANKINGU!";
                resultRankBadgeText.color = new Color(1f, 0.84f, 0.2f, 1f);
            }
            else if (rankIndex > 0)
            {
                resultRankBadgeText.text = $"Świetny wynik! Miejsce w rankingu: #{rankIndex + 1}";
                resultRankBadgeText.color = new Color(0.45f, 0.95f, 0.55f, 1f);
            }
            else
            {
                resultRankBadgeText.text = "Wynik poza TOP 5 — spróbuj jeszcze raz!";
                resultRankBadgeText.color = new Color(0.85f, 0.85f, 0.85f, 1f);
            }
        }

        RefreshRankingTexts();
    }

    private void RefreshModeSelectionUI()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        GameManager gm = GameManager.Instance;
        bool isTimeMode = gm.currentMode == GameMode.TimeLimit;

        if (timeModeButtonLabel != null)
        {
            timeModeButtonLabel.text = $"NA CZAS ({Mathf.RoundToInt(gm.timeLimitSeconds)}s)";
        }

        if (hitsModeButtonLabel != null)
        {
            hitsModeButtonLabel.text = $"TRAFIENIA ({gm.targetHitCount})";
        }

        if (timeModeButton != null && timeModeButton.image != null)
        {
            timeModeButton.image.color = isTimeMode ? ActiveModeColor : InactiveModeColor;
        }

        if (hitsModeButton != null && hitsModeButton.image != null)
        {
            hitsModeButton.image.color = !isTimeMode ? ActiveModeColor : InactiveModeColor;
        }

        if (modeDescriptionText != null)
        {
            modeDescriptionText.text = isTimeMode
                ? $"Zestrzel jak najwięcej piłek w {Mathf.RoundToInt(gm.timeLimitSeconds)} sekund!"
                : $"Zestrzel {gm.targetHitCount} piłek w jak najkrótszym czasie!";
        }

        RefreshRankingTexts();
    }

    private void RefreshRankingTexts()
    {
        if (GameManager.Instance == null || RankingManager.Instance == null)
        {
            return;
        }

        string formatted = RankingManager.Instance.FormatLeaderboard(GameManager.Instance.currentMode);

        if (menuRankingText != null)
        {
            menuRankingText.text = formatted;
        }

        if (gameOverRankingText != null)
        {
            gameOverRankingText.text = formatted;
        }
    }
}
