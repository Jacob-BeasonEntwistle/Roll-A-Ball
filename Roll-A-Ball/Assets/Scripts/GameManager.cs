using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.UIElements;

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
    private bool coinsAdded;

    [SerializeField] private int difficultyLevel;
    private bool difficultyIncreased;
    [SerializeField] public GameObject nextDifficulty;
    public GameObject continueSlider;
    float continueTimer;

    [SerializeField] private GameObject laserGatePrefab;
    public GameObject[] laserSpawnPoints;
    public GameObject[] allLasers;
    public List<GameObject> spawnedLasers;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        difficultyLevel = 0;
        //defaultTime = 30f;
        defaultTime = 10f;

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
        coinsAdded = false;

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
            Time.timeScale = 0f;
            pauseMenu.SetActive(true);
            survivalTimerText.gameObject.SetActive(false);
            livesUI.SetActive(false);

            pauseIcon.SetActive(false);
            playIcon.SetActive(true);
        }
        else
        {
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
        gamePaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(currentScene.name);
    }

    public void BackToMenu()
    {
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
    }

    public void Won()
    {
        hasWon = true;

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

        LoseScreen.SetActive(true);
    }

    private void SaveCoins()
    {
        if (coinsAdded) return;

        // Send the number of coins collected this game to the PlayerPrefsManager
        PlayerPrefsManager.CoinsToAdd(currentCoins);
        //Debug.Log("Coins added...");

        // Call the UpdateCoins() function within PlayerPrefsManager
        PlayerPrefsManager.UpdateCoins();
        //Debug.Log("PlayerPref coins updated...");

        coinsAdded = true;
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
}
