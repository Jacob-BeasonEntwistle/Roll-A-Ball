using Unity.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerPrefsManager : MonoBehaviour
{
    [Header("Coins")]
    public const string Coins = "Coins";                            // Key to store coins in PlayerPrefs
    public static int coins = 0;

    [Header("Power-Ups")]
    public const string Magnets = "MagnetsOwned";                   // Key to store number of owned magnets in PlayerPrefs
    public static int magnetsOwned;
    public const string MagnetEquippedKey = "MagnetEquipped";       // Key to store whether a magnet is equipped in PlayerPrefs
    public static bool magnetEquipped;

    public const string ExtraLives = "ExtraLivesOwned";             // Key to store number of owned extra lives in PlayerPrefs
    public static int extraLivesOwned;
    public const string ExtraLifeEquippedKey = "ExtraLifeEquipped"; // Key to store whether an extra life is equipped in PlayerPrefs
    public static bool extraLifeEquipped;

    [Header("Settings")]
    public const string CamFollowEnabledKey = "CamFollowEnabled";   // Key to store whether the camera follow is enabled or not in PlayerPrefs
    public static bool camFollowEnabled;
    public static bool changeCamMode;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Initialises all cached values in PlayerPrefs into their variables
        // (PlayerDataManager updates them again later once the player economy is retrieved)
        coins = PlayerPrefs.GetInt(Coins, 0);
        Debug.Log($"Total coins: {coins}");

        magnetsOwned = PlayerPrefs.GetInt(Magnets, 0);
        magnetEquipped = PlayerPrefs.GetInt(MagnetEquippedKey, 0) == 1;
        Debug.Log($"Magnets owned: {magnetsOwned}");

        extraLivesOwned = PlayerPrefs.GetInt(ExtraLives, 0);
        extraLifeEquipped = PlayerPrefs.GetInt(ExtraLifeEquippedKey, 0) == 1;
        Debug.Log($"Extra lives owned: {extraLivesOwned}");

        camFollowEnabled = PlayerPrefs.GetInt(CamFollowEnabledKey, 0) == 1;
        changeCamMode = false;
    }

    // [COINS]
    // Adds the collected coins to the total coins
    public static void CoinsToAdd(int collectedCoins)
    {
        coins += collectedCoins;
    }
    // Sets the new total of coins
    public static void UpdateCoins()
    {
        PlayerPrefs.SetInt(Coins, coins);
        PlayerPrefs.Save();

        Debug.Log($"Total coins: {coins}");
    }



    // [POWER-UPS]
    // Gets the number of magnets owned
    public static int GetMagnetsOwned()
    {
        return PlayerPrefs.GetInt(Magnets);
    }
    // Consumes a magnet item
    public static void ConsumeMagnet()
    {
        // If the player has any magnets
        if (magnetsOwned > 0)
        {
            // "Spend" 1 magnet item
            magnetsOwned--;
            // Update player prefs
            PlayerPrefs.SetInt(Magnets, magnetsOwned);
            PlayerPrefs.Save();
        }
    }
    // Updates the number of magnets owned
    public static void UpdateMagnetsOwned()
    {
        PlayerPrefs.SetInt(Magnets, magnetsOwned);
        PlayerPrefs.Save();

        Debug.Log($"Magnets owned: {magnetsOwned}");
    }
    // Adds the purchased magnet items to the total magnets
    public static void AddMagnetsOwned(int purchasedMagnets)
    {
        magnetsOwned += purchasedMagnets;
    }
    // Sets whether a magnet item is equipped
    public static void SetMagnetEquipped(bool equipped)
    {
        magnetEquipped = equipped;

        PlayerPrefs.SetInt(MagnetEquippedKey, equipped ? 1 : 0);
        PlayerPrefs.Save();
    }
    // Gets the number of extra lives owned
    public static int GetExtraLivesOwned()
    {
        return PlayerPrefs.GetInt(ExtraLives, extraLivesOwned);
    }
    // Consumes an extra life item
    public static void ConsumeExtraLife()
    {
        // If the player has any extra lives
        if (extraLivesOwned > 0)
        {
            // "Spend" 1 extra life item
            extraLivesOwned--;
            // Update player prefs
            PlayerPrefs.SetInt(ExtraLives, extraLivesOwned);
            PlayerPrefs.Save();
        }
    }
    // Updates the number of extra lives owned
    public static void UpdateExtraLivesOwned()
    {
        PlayerPrefs.SetInt(ExtraLives, extraLivesOwned);
        PlayerPrefs.Save();

        Debug.Log($"Extra lives owned: {extraLivesOwned}");
    }
    // Adds the purchased extra life items to the total extra lives
    public static void AddExtraLivesOwned(int purchasedExtraLives)
    {
        extraLivesOwned += purchasedExtraLives;
    }
    // Sets whether an extra life item is equipped
    public static void SetExtraLifeEquipped(bool equipped)
    {
        extraLifeEquipped = equipped;

        PlayerPrefs.SetInt(ExtraLifeEquippedKey, equipped ? 1 : 0);
        PlayerPrefs.Save();
    }



    // [SETTINGS]
    // Sets whether the camera follow is enabled
    public static void SetCamFollowEnabled(bool enabled)
    {
        camFollowEnabled = enabled;

        // Update player prefs
        PlayerPrefs.SetInt(CamFollowEnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
    // Function to toggle camera mode and update camera follow
    public static void ToggleCamFollow()
    {
        // Toggle the camera follow bool
        camFollowEnabled = !camFollowEnabled;

        // Camera needs to change in the scene
        changeCamMode = true;

        // Update player prefs
        PlayerPrefs.SetInt(CamFollowEnabledKey, camFollowEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Deletes all coin & item data from player prefs
    public static void DeleteData()
    {
        coins = 0;
        magnetsOwned = 0;
        extraLivesOwned = 0;
        magnetEquipped = false;
        extraLifeEquipped = false;

        PlayerPrefs.DeleteKey(Coins);
        PlayerPrefs.DeleteKey(Magnets);
        PlayerPrefs.DeleteKey(ExtraLives);
        PlayerPrefs.DeleteKey(MagnetEquippedKey);
        PlayerPrefs.DeleteKey(ExtraLifeEquippedKey);
        PlayerPrefs.Save();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
