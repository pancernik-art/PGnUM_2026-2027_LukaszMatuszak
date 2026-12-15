using System;
using UnityEngine;

/// <summary>
/// Główny kontroler gry: obsługuje stan gry, dwa tryby zakończenia (czas / liczba trafień), zliczanie punktów oraz zapis do rankingu.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Referencje")]
    public BallSpawner ballSpawner;
    public RankingManager rankingManager;

    [Header("Ustawienia trybów gry")]
    public GameMode currentMode = GameMode.TimeLimit;

    [Tooltip("Czas trwania rozgrywki w trybie 'Na czas' (w sekundach).")]
    public float timeLimitSeconds = 45f;

    [Tooltip("Wymagana liczba zestrzelonych piłek w trybie 'Na trafienia'.")]
    public int targetHitCount = 15;

    public GameState CurrentState { get; private set; } = GameState.Menu;
    public bool IsPlaying => CurrentState == GameState.Playing;
    public int Hits { get; private set; }
    public float ElapsedTime { get; private set; }
    public float RemainingTime => Mathf.Max(0f, timeLimitSeconds - ElapsedTime);
    public string PlayerName { get; private set; } = "Gracz";

    public event Action<GameState> OnGameStateChanged;
    public event Action OnStatsUpdated;
    public event Action<GameMode, int, float, int> OnGameFinished;

    private const string PlayerNameKey = "PILKI_PLAYER_NAME";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (ballSpawner == null)
        {
            ballSpawner = GetComponent<BallSpawner>() ?? FindFirstObjectByType<BallSpawner>();
        }

        if (rankingManager == null)
        {
            rankingManager = GetComponent<RankingManager>() ?? FindFirstObjectByType<RankingManager>();
        }

        PlayerName = PlayerPrefs.GetString(PlayerNameKey, "Gracz");
    }

    private void Start()
    {
        ShowMenu();
    }

    private void Update()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        ElapsedTime += Time.deltaTime;

        if (currentMode == GameMode.TimeLimit && ElapsedTime >= timeLimitSeconds)
        {
            ElapsedTime = timeLimitSeconds;
            FinishGame();
            return;
        }

        OnStatsUpdated?.Invoke();
    }

    public void SetMode(GameMode mode)
    {
        currentMode = mode;
        OnStatsUpdated?.Invoke();
    }

    public void SetPlayerName(string name)
    {
        PlayerName = string.IsNullOrWhiteSpace(name) ? "Gracz" : name.Trim();
        PlayerPrefs.SetString(PlayerNameKey, PlayerName);
        PlayerPrefs.Save();
    }

    public void StartGame()
    {
        Hits = 0;
        ElapsedTime = 0f;
        CurrentState = GameState.Playing;

        if (ballSpawner != null)
        {
            ballSpawner.StartSpawning();
        }

        OnGameStateChanged?.Invoke(CurrentState);
        OnStatsUpdated?.Invoke();
    }

    public void ShowMenu()
    {
        CurrentState = GameState.Menu;

        if (ballSpawner != null)
        {
            ballSpawner.StopSpawning();
            ballSpawner.ClearAllBalls();
        }

        OnGameStateChanged?.Invoke(CurrentState);
        OnStatsUpdated?.Invoke();
    }

    public void RegisterBallHit(BallTarget ball)
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        Hits++;
        OnStatsUpdated?.Invoke();

        if (currentMode == GameMode.TargetHits && Hits >= targetHitCount)
        {
            FinishGame();
        }
    }

    private void FinishGame()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        CurrentState = GameState.GameOver;

        if (ballSpawner != null)
        {
            ballSpawner.StopSpawning();
            ballSpawner.ClearAllBalls();
        }

        int rankIndex = -1;
        if (rankingManager != null)
        {
            rankIndex = rankingManager.AddScore(currentMode, PlayerName, Hits, ElapsedTime);
        }

        OnGameStateChanged?.Invoke(CurrentState);
        OnStatsUpdated?.Invoke();
        OnGameFinished?.Invoke(currentMode, Hits, ElapsedTime, rankIndex);
    }
}
