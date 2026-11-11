using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Singleton GameManager that tracks player score, manages player lives,
/// updates UI elements, controls Start Screen, End Screen (Game Over),
/// persists high score using PlayerPrefs, and centrally handles tap/click raycasting for 100% reliable input.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game State")]
    [SerializeField] private int score = 0;
    [SerializeField] private int lives = 3;

    [Header("UI - Start Screen")]
    [Tooltip("Container holding the Start Screen elements (Logo and Play Button).")]
    [SerializeField] private GameObject startScreen;
    [SerializeField] private Button playButton;

    [Header("UI - End Screen")]
    [Tooltip("Container holding the End Screen elements (End image, Score, High Score, Play Again button).")]
    [SerializeField] private GameObject endScreen;
    [SerializeField] private TextMeshProUGUI endScoreText;
    [SerializeField] private TextMeshProUGUI endHighScoreText;
    [SerializeField] private Button playAgainButton;

    [Header("UI - Score HUD")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("UI - Hearts / Lives")]
    [Tooltip("Array of 3 UI Images representing player hearts (ordered Heart 1, Heart 2, Heart 3).")]
    [SerializeField] private Image[] heartImages = new Image[3];
    [SerializeField] private Sprite redHeartSprite;
    [SerializeField] private Sprite blackHeartSprite;

    [Header("Central Tap / Click Detection")]
    [Tooltip("Radius around the tap point to catch falling items (generous for mobile finger taps).")]
    [SerializeField] private float tapRadius = 0.8f;

    private Camera mainCamera;
    private bool isGameStarted = false;

    public int Score => score;
    public int Lives => lives;
    public bool IsGameOver => lives <= 0;
    public bool IsGameStarted => isGameStarted;

    private void Awake()
    {
        // Singleton pattern implementation
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        mainCamera = Camera.main;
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
        // Ensure standard time scale when starting/restarting game
        Time.timeScale = 1f;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Auto-link UI references if unassigned in Inspector
        AutoLinkUIReferences();

        // Initialize HUD elements
        UpdateScoreUI();
        ResetHeartSprites();

        // Make sure EndScreen is hidden at startup
        if (endScreen != null)
        {
            endScreen.SetActive(false);
        }

        // Show start screen if assigned/found; otherwise start immediately
        if (startScreen != null)
        {
            startScreen.SetActive(true);
            isGameStarted = false;
            SetHUDActive(false); // Hide hearts and score on start screen
        }
        else
        {
            StartGame();
        }
    }

    private void Update()
    {
        // 1. If game is over and end screen is displayed, listen for Play Again input
        if (IsGameOver)
        {
            if (endScreen != null && endScreen.activeSelf)
            {
                CheckEndScreenInput();
            }
            return;
        }

        // 2. If game has not started yet, listen for Play button clicks/taps
        if (!isGameStarted)
        {
            CheckStartScreenInput();
            return;
        }

        // 3. Detect taps/clicks on falling objects during active gameplay
        DetectScreenInput();
    }

    /// <summary>
    /// Fail-safe direct click/tap detector for the Start Screen.
    /// Triggers StartGame() if the player clicks/taps the Play Button or its region,
    /// completely bypassing any potential EventSystem / UI raycaster issues.
    /// </summary>
    private void CheckStartScreenInput()
    {
        bool pressed = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        // 1. New Input System: Mouse click
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        // 2. New Input System: Mobile primary touch
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        // 3. New Input System: Multi-touch fallback
        else if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
        {
            for (int i = 0; i < Touchscreen.current.touches.Count; i++)
            {
                if (Touchscreen.current.touches[i].press.wasPressedThisFrame)
                {
                    pressed = true;
                    screenPos = Touchscreen.current.touches[i].position.ReadValue();
                    break;
                }
            }
        }
        // 4. New Input System: Generic pointer fallback
        else if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Pointer.current.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        // Legacy input fallback
        if (!pressed && Input.GetMouseButtonDown(0))
        {
            pressed = true;
            screenPos = Input.mousePosition;
        }
        else if (!pressed && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == UnityEngine.TouchPhase.Began)
                {
                    pressed = true;
                    screenPos = t.position;
                    break;
                }
            }
        }
#endif

        if (!pressed) return;

        // Find PlayButton RectTransform
        RectTransform btnRect = null;
        if (playButton != null)
        {
            btnRect = playButton.GetComponent<RectTransform>();
        }
        else
        {
            var btnObj = GameObject.Find("PlayButton");
            if (btnObj != null)
            {
                btnRect = btnObj.GetComponent<RectTransform>();
            }
        }

        if (btnRect != null)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(btnRect, screenPos, null))
            {
                Debug.Log("<color=green><b>[GameManager] Play Button tapped! Starting game...</b></color>");
                StartGame();
                return;
            }
        }

        // Generous fallback: If player tapped anywhere in the central 35%-65% vertical band of the screen
        if (screenPos.y >= Screen.height * 0.35f && screenPos.y <= Screen.height * 0.65f)
        {
            Debug.Log("<color=green><b>[GameManager] Center Play area tapped! Starting game...</b></color>");
            StartGame();
            return;
        }
    }

    /// <summary>
    /// Fail-safe direct click/tap detector for the End Screen.
    /// Triggers RestartGame() if the player clicks/taps the Play Again Button or its region,
    /// working reliably even when Time.timeScale is 0.
    /// </summary>
    private void CheckEndScreenInput()
    {
        bool pressed = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        // 1. New Input System: Mouse click
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        // 2. New Input System: Mobile primary touch
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        // 3. New Input System: Multi-touch fallback
        else if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
        {
            for (int i = 0; i < Touchscreen.current.touches.Count; i++)
            {
                if (Touchscreen.current.touches[i].press.wasPressedThisFrame)
                {
                    pressed = true;
                    screenPos = Touchscreen.current.touches[i].position.ReadValue();
                    break;
                }
            }
        }
        // 4. New Input System: Generic pointer fallback
        else if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Pointer.current.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        // Legacy input fallback
        if (!pressed && Input.GetMouseButtonDown(0))
        {
            pressed = true;
            screenPos = Input.mousePosition;
        }
        else if (!pressed && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == UnityEngine.TouchPhase.Began)
                {
                    pressed = true;
                    screenPos = t.position;
                    break;
                }
            }
        }
#endif

        if (!pressed) return;

        // Check if tap hit the PlayAgainButton
        RectTransform btnRect = null;
        if (playAgainButton != null)
        {
            btnRect = playAgainButton.GetComponent<RectTransform>();
        }
        else if (endScreen != null)
        {
            Transform t = endScreen.transform.Find("PlayAgainButton");
            if (t != null) btnRect = t.GetComponent<RectTransform>();
        }

        if (btnRect != null)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(btnRect, screenPos, null))
            {
                Debug.Log("<color=green><b>[GameManager] Play Again Button tapped! Restarting game...</b></color>");
                RestartGame();
                return;
            }
        }

        // Generous fallback: If player tapped anywhere in the lower 15%-45% vertical band of the screen
        if (screenPos.y >= Screen.height * 0.15f && screenPos.y <= Screen.height * 0.45f)
        {
            Debug.Log("<color=green><b>[GameManager] Play Again region tapped! Restarting game...</b></color>");
            RestartGame();
            return;
        }
    }

    /// <summary>
    /// Starts or restarts the game: hides screens, resets score & lives, activates HUD and Spawner.
    /// </summary>
    public void StartGame()
    {
        isGameStarted = true;

        if (startScreen != null)
        {
            startScreen.SetActive(false);
        }
        else
        {
            var ss = GameObject.Find("StartScreen");
            if (ss != null) ss.SetActive(false);
        }

        if (endScreen != null)
        {
            endScreen.SetActive(false);
        }

        // Reset game state
        score = 0;
        lives = 3;

        // Show HUD (Score and Hearts) when gameplay begins
        SetHUDActive(true);
        UpdateScoreUI();
        ResetHeartSprites();

        // Restore normal time scale
        Time.timeScale = 1f;

        // Start spawning items
        Spawner spawner = FindAnyObjectByType<Spawner>();
        if (spawner != null)
        {
            spawner.StartSpawning();
        }

        Debug.Log("<color=green><b>[GameManager] Game Started! Spawner activated.</b></color>");
    }

    /// <summary>
    /// Restarts the game after a Game Over:
    /// cleans up active items on screen, hides end screen, and starts a fresh game.
    /// </summary>
    public void RestartGame()
    {
        Debug.Log("<color=green><b>[GameManager] RestartGame requested! Cleaning up screen...</b></color>");

        // Ensure timeScale is restored
        Time.timeScale = 1f;

        // Destroy any leftover falling apples or bombs
        ClickableItem[] activeItems = FindObjectsByType<ClickableItem>(FindObjectsSortMode.None);
        for (int i = 0; i < activeItems.Length; i++)
        {
            if (activeItems[i] != null)
            {
                Destroy(activeItems[i].gameObject);
            }
        }

        // Launch fresh game
        StartGame();
    }

    /// <summary>
    /// Centralized input detector that catches mouse clicks and mobile taps anywhere on screen
    /// and triggers ClickableItem via Physics2D.OverlapCircleAll.
    /// </summary>
    private void DetectScreenInput()
    {
        bool pressed = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        // 1. New Input System: Mouse click
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        // 2. New Input System: Mobile primary touch
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        // 3. New Input System: Multi-touch fallback
        else if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
        {
            for (int i = 0; i < Touchscreen.current.touches.Count; i++)
            {
                if (Touchscreen.current.touches[i].press.wasPressedThisFrame)
                {
                    pressed = true;
                    screenPos = Touchscreen.current.touches[i].position.ReadValue();
                    break;
                }
            }
        }
        // 4. New Input System: Generic pointer fallback
        else if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Pointer.current.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        // Legacy Input Manager fallback
        if (!pressed && Input.GetMouseButtonDown(0))
        {
            pressed = true;
            screenPos = Input.mousePosition;
        }
        else if (!pressed && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == UnityEngine.TouchPhase.Began)
                {
                    pressed = true;
                    screenPos = t.position;
                    break;
                }
            }
        }
#endif

        if (!pressed) return;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        // Convert screen pixel position to 2D world coordinates
        float distanceToPlane = -mainCamera.transform.position.z;
        Vector3 worldPoint3D = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceToPlane));
        Vector2 worldPos = new Vector2(worldPoint3D.x, worldPoint3D.y);

        // Check for any 2D colliders around tap point
        Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, tapRadius);

        if (hits != null && hits.Length > 0)
        {
            for (int i = 0; i < hits.Length; i++)
            {
                ClickableItem item = hits[i].GetComponentInParent<ClickableItem>();
                if (item != null)
                {
                    Debug.Log($"<color=cyan>[GameManager] Tap at {worldPos:F2} HIT '{hits[i].gameObject.name}'!</color>");
                    item.HandleClick();
                    return; // Popped target item
                }
            }
        }
    }

    private void AutoLinkUIReferences()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();

        // 1. Link StartScreen if unassigned
        if (startScreen == null && canvas != null)
        {
            Transform t = canvas.transform.Find("StartScreen");
            if (t != null) startScreen = t.gameObject;
        }
        if (startScreen == null)
        {
            startScreen = GameObject.Find("StartScreen");
        }

        // 2. Link PlayButton if unassigned
        if (playButton == null && startScreen != null)
        {
            playButton = startScreen.GetComponentInChildren<Button>(true);
        }
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(StartGame);
            playButton.onClick.AddListener(StartGame);
        }

        // 3. Link EndScreen if unassigned
        if (endScreen == null && canvas != null)
        {
            Transform t = canvas.transform.Find("EndScreen");
            if (t != null) endScreen = t.gameObject;
        }

        // 4. Link EndScreen children if unassigned
        if (endScreen != null)
        {
            if (endScoreText == null)
            {
                Transform t = endScreen.transform.Find("EndScoreText");
                if (t != null) endScoreText = t.GetComponent<TextMeshProUGUI>();
            }
            if (endHighScoreText == null)
            {
                Transform t = endScreen.transform.Find("EndHighScoreText");
                if (t != null) endHighScoreText = t.GetComponent<TextMeshProUGUI>();
            }
            if (playAgainButton == null)
            {
                Transform t = endScreen.transform.Find("PlayAgainButton");
                if (t != null) playAgainButton = t.GetComponent<Button>();
            }
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveListener(RestartGame);
            playAgainButton.onClick.AddListener(RestartGame);
        }

        // 5. Link ScoreText
        if (scoreText == null && canvas != null)
        {
            Transform t = canvas.transform.Find("ScoreText");
            if (t != null) scoreText = t.GetComponent<TextMeshProUGUI>();
        }

        // 6. Link Hearts
        bool heartsNeedLinking = heartImages == null || heartImages.Length < 3 || heartImages[0] == null;
        if (heartsNeedLinking && canvas != null)
        {
            var h1 = canvas.transform.Find("Heart1")?.GetComponent<Image>();
            var h2 = canvas.transform.Find("Heart2")?.GetComponent<Image>();
            var h3 = canvas.transform.Find("Heart3")?.GetComponent<Image>();
            if (h1 != null && h2 != null && h3 != null)
            {
                heartImages = new Image[] { h1, h2, h3 };
            }
        }
    }

    /// <summary>
    /// Adds score points and refreshes the score UI text.
    /// </summary>
    public void AddScore(int amount)
    {
        if (!isGameStarted || IsGameOver) return;

        score += amount;
        UpdateScoreUI();
        Debug.Log($"<color=green>[GameManager] Score +{amount} -> Total: {score}</color>");
    }

    /// <summary>
    /// Decrements life by 1, updates the corresponding heart image to black,
    /// and triggers Game Over (Time.timeScale = 0) if lives reach 0.
    /// </summary>
    public void LoseLife()
    {
        if (!isGameStarted || IsGameOver) return;

        lives--;
        Debug.Log($"<color=orange>[GameManager] Lost life! Remaining lives: {lives}</color>");

        // Change the corresponding heart from red to black
        if (heartImages != null && lives >= 0 && lives < heartImages.Length)
        {
            if (heartImages[lives] != null && blackHeartSprite != null)
            {
                heartImages[lives].sprite = blackHeartSprite;
            }
        }

        if (lives <= 0)
        {
            GameOver();
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Wynik: " + score;
        }
    }

    private void ResetHeartSprites()
    {
        if (heartImages == null || redHeartSprite == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
            {
                heartImages[i].sprite = redHeartSprite;
            }
        }
    }

    /// <summary>
    /// Shows or hides the in-game HUD (Score and Hearts).
    /// </summary>
    private void SetHUDActive(bool active)
    {
        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(active);
        }

        if (heartImages != null)
        {
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] != null)
                {
                    heartImages[i].gameObject.SetActive(active);
                }
            }
        }
    }

    /// <summary>
    /// Triggers Game Over: calculates and saves high score, displays End Screen, stops spawner, and freezes game time.
    /// </summary>
    private void GameOver()
    {
        // 1. Calculate and persist High Score in PlayerPrefs
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        // 2. Refresh End Screen text components
        if (endScoreText != null)
        {
            endScoreText.text = "Wynik: " + score;
        }
        if (endHighScoreText != null)
        {
            endHighScoreText.text = "Najlepszy wynik: " + highScore;
        }

        // 3. Stop Spawner from creating more items
        Spawner spawner = FindAnyObjectByType<Spawner>();
        if (spawner != null)
        {
            spawner.StopSpawning();
        }

        // 4. Hide in-game HUD (score & hearts)
        SetHUDActive(false);

        // 5. Activate End Screen
        if (endScreen != null)
        {
            endScreen.SetActive(true);
        }

        // 6. Freeze game time
        Time.timeScale = 0f;

        Debug.Log($"<color=red><b>[GameManager] Game Over! Final Score: {score}, High Score: {highScore}</b></color>");
    }
}
