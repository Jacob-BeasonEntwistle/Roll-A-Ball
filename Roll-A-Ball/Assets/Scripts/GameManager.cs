using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Unity.VisualScripting;

public enum Gamemode
{
    Survival, Endless
}

public class GameManager : MonoBehaviour
{
    [Header("Player variables")]
    [SerializeField] private GameObject player;
    private PlayerState playerState;
    private Rigidbody playerRb;
    private int currentHearts;

    [SerializeField] private GameObject ground;
    private GyroscopeInput gyro;

    [Header("Menu variables")]
    [SerializeField] private GameObject pauseMenu;
    public bool gamePaused;
    Scene currentScene;
    public GameObject pauseIcon;
    public GameObject playIcon;

    [Header("Camera Settings")]
    [SerializeField] private GameObject mainCam;
    [SerializeField] private GameObject normalCam;

    [Header("Start variables")]
    public TextMeshProUGUI countdownText;
    public bool gameStarted;

    [Header("Gameplay variables")]
    public static Gamemode selectedGamemode;

    public TextMeshProUGUI survivalTimerText;
    private float defaultTime;
    public float survivalTime;
    public GameObject livesUI;

    public GameObject WinScreen;
    private bool hasWon;

    public GameObject LoseScreen;
    private bool hasLost;

    public bool gameFinished;
    private float returnTimer;

    public GameObject settingsScreen;

    public int currentCoins;
    public TextMeshProUGUI coinsText;
    private bool coinsHandled;

    [SerializeField] private int difficultyLevel;
    private bool difficultyIncreased;
    [SerializeField] public GameObject nextDifficulty;
    public GameObject continueSlider;
    float continueTimer;

    [SerializeField] private GameObject laserGatePrefab;
    public GameObject[] laserSpawnPoints;
    public GameObject[] allLasers;
    public List<GameObject> spawnedLasers;


    // Unity Analytics
    private bool gameEndLogged = false;
    private bool gameplayTimerRunning = false;
    private bool pauseTimerRunning = false;

    private float gameplayStartTime;
    private float pauseStartTime;

    private float totalGameplayTime;
    private float totalPauseTime;

    [SerializeField] private int difficultyLevel;
    private bool difficultyIncreased;
    [SerializeField] public GameObject nextDifficulty;
    public GameObject continueSlider;
    float continueTimer;

    [SerializeField] private GameObject laserGatePrefab;
    public GameObject[] laserSpawnPoints;
    public GameObject[] allLasers;
    public List<GameObject> spawnedLasers;


    // Unity Analytics
    private bool gameEndLogged = false;
    private bool gameplayTimerRunning = false;
    private bool pauseTimerRunning = false;

    private float gameplayStartTime;
    private float pauseStartTime;

    private float totalGameplayTime;
    private float totalPauseTime;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        difficultyLevel = 0;
        defaultTime = 30f;

        switch (selectedGamemode)
        {
            case Gamemode.Survival:
                survivalTime = defaultTime;
                survivalTimerText.text = $"SURVIVE {survivalTime}s!";
                break;
            case Gamemode.Endless:
                survivalTime = 0f;
                survivalTimerText.text = $"CURRENT TIME: {survivalTime}";
                break;
        }

        if (mainCam == null)
        {
            mainCam = GameObject.Find("Main Camera");
        }
        if (normalCam == null)
        {
            normalCam = GameObject.Find("Normal Camera");
        }

        SetCameraMode();

        gameStarted = false;

        HideScreens();

        playerState = player.GetComponent<PlayerState>();

        currentHearts = playerState.GetCurrentHearts();

        currentCoins = playerState.GetCoins();
        coinsText.text = "Coins: 0";
        coinsHandled = false;

        currentScene = SceneManager.GetActiveScene();

        playIcon.SetActive(false);
        pauseIcon.SetActive(true);
        countdownText.text = "";

        playerRb = player.GetComponent<Rigidbody>();
        playerRb.useGravity = false;

        allLasers = GameObject.FindGameObjectsWithTag("Laser");
        spawnedLasers = new();

        difficultyIncreased = false;
        continueTimer = 0f;

        gameEndLogged = false;

        gameFinished = false;
        returnTimer = 0f;

        gyro = ground.GetComponent<GyroscopeInput>();
        Debug.Log($"Gyro component found: {gyro}");

        StartCoroutine(Countdown());
    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerPrefsManager.changeCamMode)
        {
            SetCameraMode();
        }

        if (gameStarted && !gameFinished)
        {
            currentCoins = playerState.GetCoins();
            coinsText.text = $"Coins: {currentCoins}";

            currentHearts = playerState.GetCurrentHearts();

            switch (selectedGamemode)
            {
                case Gamemode.Survival:
                    if (currentHearts <= 0 && !hasLost)
                    {
                        // Game lost - show lost screen
                        Lost();
                    }
                    else if (survivalTime <= 0)
                    {
                        survivalTime = 0;
                        survivalTimerText.text = "SURVIVED!";

                        // Game won - show victory screen
                        if (!hasWon)
                        {
                            Won();
                        }
                        else
                        {
                            if (!difficultyIncreased)
                            {
                                continueTimer += Time.deltaTime;

                                if (continueTimer < 5f)
                                {
                                    continueSlider.GetComponent<UnityEngine.UI.Slider>().value = continueTimer / 5f;
                                }
                                else
                                {
                                    continueTimer = 0f;
                                    gameFinished = true;
                                }
                            }
                        }
                    }
                    else
                    {
                        survivalTime -= Time.deltaTime;
                        survivalTime = Mathf.Max(0, survivalTime);  // Clamps survival time to 0
                        survivalTimerText.text = $"SURVIVE: {survivalTime.ToString("0.00")}";
                    }
                    break;

                // Use for when Endless gamemode is selected
                case Gamemode.Endless:
                    if (currentHearts <= 0 && !hasLost)
                    {
                        Lost();
                    }
                    else
                    {
                        // Time counts upwards, try to survive as long as possible
                        survivalTime += Time.deltaTime;
                        survivalTimerText.text = $"CURRENT TIME: {survivalTime.ToString("0.00")}";
                    }
                    break;
            }
        }

        // Controls return to main menu once gameFinished == true
        if (gameFinished)
        {
            if (hasLost)
            {
                returnTimer += Time.deltaTime;
                if (returnTimer >= 5f)
                {
                    SaveCoins();
                    SceneManager.LoadScene("MainMenu");
                }
            }
            else
            {
                nextDifficulty.SetActive(false);
                // Log the difficulty level, current coins, and currently selected gamemode to analytics
                LogGameEnded("completed");
                SaveCoins();
                SceneManager.LoadScene("MainMenu");
            }
        }
    }

    public void TogglePause()
    {
        gamePaused = !gamePaused;

        if (gamePaused)
        {
            // Adds the gameplay time accumulated since last start or resume
            StopGameplayTimer();

            // Starts measuring how long the player remains paused
            StartPauseTimer();

            Time.timeScale = 0f;
            pauseMenu.SetActive(true);
            survivalTimerText.gameObject.SetActive(false);
            livesUI.SetActive(false);

            pauseIcon.SetActive(false);
            playIcon.SetActive(true);
        }
        else
        {
            // Adds the elapsed pause duration
            StopPauseTimer();

            // Restarts the active gameplay timer (hasWon is checked because you can still pause the game during the game won timer)
            if (gameStarted && !gameFinished && !hasWon)
            {
                StartGameplayTimer();
            }

            Time.timeScale = 1f;
            pauseMenu.SetActive(false);
            survivalTimerText.gameObject.SetActive(true);
            livesUI.SetActive(true);

            pauseIcon.SetActive(true);
            playIcon.SetActive(false);
        }
    }

    public void Settings()
    {
        settingsScreen.SetActive(true);
    }
    public void Back()
    {
        if (settingsScreen.activeSelf)
        {
            settingsScreen.SetActive(false);
        }
    }

    public void Restart()
    {
        StopGameplayTimer();
        // Log the difficulty level, current coins, and currently selected gamemode to analytics
        LogGameEnded("restarted");

        gamePaused = false;

        Time.timeScale = 1f;
        SceneManager.LoadScene(currentScene.name);
    }

    public void BackToMenu()
    {
        StopGameplayTimer();
        // Log the difficulty level, current coins, and currently selected gamemode to analytics
        LogGameEnded("quit");

        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
    
    IEnumerator Countdown()
    {
        //Debug.Log("Countdown started");

        countdownText.text = "Please hold device comfortably\nGyro initialising...";

        while (!gyro.gyroReady)
        {
            yield return null;
        }

        //Debug.Log("gyroReady detected by GameManager");

        countdownText.text = "3";
        yield return new WaitForSeconds(1f);

        countdownText.text = "2";
        yield return new WaitForSeconds(1f);

        countdownText.text = "1";
        yield return new WaitForSeconds(1f);

        countdownText.text = "GO!";
        yield return new WaitForSeconds(1f);

        countdownText.text = "";
        playerRb.useGravity = true;
        gameStarted = true;

        // Get the current time of when the gameplay begins
        StartGameplayTimer();
    }

    public void Won()
    {
        hasWon = true;

        StopGameplayTimer();

        WinScreen.SetActive(true);
        playerRb.useGravity = false;
        playerState.Respawn();

        // Continue and raise difficulty
        nextDifficulty.SetActive(true);
    }
    public void Lost()
    {
        // Prevents calling the function twice
        if (gameFinished) return;

        gameFinished = true;
        hasLost = true;

        StopGameplayTimer();

        // Log the difficulty level, current coins, and currently selected gamemode to analytics
        LogGameEnded("died");

        LoseScreen.SetActive(true);
    }

    private void SaveCoins()
    {
        if (coinsHandled) return;

        // Only continue if the number of coins collected is greater than 0
        if (currentCoins <= 0)
        {
            coinsHandled = true;
            return;
        }

        // NewGuid() - generates a new unique identifier
        // ToString("N") - formats it to a 32-character hexadecimal ID without hyphens
        PlayerPrefsManager.QueueCoinReward(System.Guid.NewGuid().ToString("N"), currentCoins);

        coinsHandled = true;
    }

    public Gamemode GetSelectedGamemode()
    {
        return selectedGamemode;
    }
    public float GetTotalTime()
    {
        if (selectedGamemode == Gamemode.Survival)
        {
            return defaultTime;
        }
        else
        {
            return defaultTime * 3;
        }
    }
    public float GetCurrentTime()
    {
        return survivalTime;
    }

    // Updates the current camera mode
    public void SetCameraMode()
    {
        // If camera follow is enabled
        if (PlayerPrefs.GetInt("CamFollowEnabled", 0) == 1)
        {
            // Set mainCam as the active camera
            mainCam.gameObject.SetActive(true);
            normalCam.gameObject.SetActive(false);
        }
        else
        {
            // Otherwise set normalCam as the active camera
            mainCam.gameObject.SetActive(false);
            normalCam.gameObject.SetActive(true);
        }

        // No longer need to change camera mode
        PlayerPrefsManager.changeCamMode = false;
    }

    public void IncreaseDifficulty()
    {
        // Increment the difficulty level
        difficultyLevel++;
        AnalyticsManager.instance.EvtIncreaseDifficulty(difficultyLevel + 1);
        difficultyIncreased = true;

        survivalTime = defaultTime + (difficultyLevel * (defaultTime / 2));
        survivalTimerText.text = $"Level {difficultyLevel + 1} - SURVIVE {survivalTime}s";

        // Reset slider values
        continueTimer = 0;
        continueSlider.GetComponent<UnityEngine.UI.Slider>().value = 0;
        
        // Reset hasWon and gameStarted
        hasWon = false;
        gameStarted = false;

        HideScreens();

        // Clear the previously spawned lasers
        for (int i = 0; i < spawnedLasers.Count(); i++)
        {
            Destroy(spawnedLasers[i]);
        }
        // Clear the list of spawned lasers (separate from the default lasers)
        spawnedLasers.Clear();

        // Create a new laser
        SpawnNewLaser();

        // Update the list of lasers
        allLasers = GameObject.FindGameObjectsWithTag("Laser");

        // For each laser, set the speed based on the difficulty
        for (int i = 0; i < allLasers.Count(); i++)
        {
            allLasers[i].GetComponent<LaserGate>().SetSpeed(difficultyLevel);
        }

        difficultyIncreased = false;
        StartCoroutine(Countdown());
    }

    // Spawns a new laser at a random point and sets it's speed
    public void SpawnNewLaser()
    {
        int spawnPoint = 0;

        if (spawnPoint == 0)
        {
            spawnPoint = Random.Range(0, laserSpawnPoints.Count());

            GameObject laser = Instantiate(laserGatePrefab, laserSpawnPoints[spawnPoint].transform);
            laser.GetComponent<LaserGate>().SetSpeed(difficultyLevel);

            spawnedLasers.Add(laser);
        }

        spawnPoint = 0;
    }

    // Hide all screen
    private void HideScreens()
    {
        WinScreen.SetActive(false);
        LoseScreen.SetActive(false);

        pauseMenu.SetActive(false);
        settingsScreen.SetActive(false);

        nextDifficulty.SetActive(false);
    }

    // Unity Analytics
    private void LogGameEnded(string reason)
    {
        if (gameEndLogged) return;

        StopGameplayTimer();
        StopPauseTimer();

        AnalyticsManager.instance.EvtGameEnded(
            difficultyLevel + 1,
            playerState.GetCoins(),
            selectedGamemode.ToString(),
            reason
        );

        LogSessionTime("gameplay", totalGameplayTime);
        LogSessionTime("pause", totalPauseTime);

        gameEndLogged = true;
    }

    private void StartGameplayTimer()
    {
        if (gameplayTimerRunning) return;

        gameplayStartTime = Time.realtimeSinceStartup;
        gameplayTimerRunning = true;
    }
    private void StopGameplayTimer()
    {
        if (!gameplayTimerRunning) return;

        totalGameplayTime += Time.realtimeSinceStartup - gameplayStartTime;
        gameplayTimerRunning = false;
    }
    private void StartPauseTimer()
    {
        if (pauseTimerRunning) return;

        pauseStartTime = Time.realtimeSinceStartup;
        pauseTimerRunning = true;
    }
    private void StopPauseTimer()
    {
        if (!pauseTimerRunning) return;

        totalPauseTime += Time.realtimeSinceStartup - pauseStartTime;
        pauseTimerRunning = false;
    }
    private void LogSessionTime(string sectionName, float duration)
    {
        AnalyticsManager.instance.EvtSessionTime(
            sectionName,
            duration
        );
    }
}
