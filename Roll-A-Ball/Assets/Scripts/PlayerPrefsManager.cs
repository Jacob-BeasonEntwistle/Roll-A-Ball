using Unity.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;

public class PlayerPrefsManager : MonoBehaviour
{
    // Stores rewards locally until they are confirmed in Cloud Save
    private const string PendingCoinRewardsKey = "PendingCoinRewards";

    // One run's reward; the ID lets the server safely recognise retries
    [Serializable]
    public class PendingCoinReward
    {
        public string rewardID;
        public int coinsEarned;
    }

    // JsonUtility serializes lists through a wrapper object
    [Serializable]
    private class PendingCoinRewardsList
    {
        public List<PendingCoinReward> rewards = new();
    }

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
    // Returns the list of pending coin rewards to be sent to the server
    public static List<PendingCoinReward> GetPendingCoinRewards()
    {
        // Get the JSON string of the pending coin rewards stored in PlayerPrefs
        var result = PlayerPrefs.GetString(PendingCoinRewardsKey);

        // Check that the result is not null or empty
        if (string.IsNullOrEmpty(result))
        {
            return new List<PendingCoinReward>();
        }

        // Convert the saved JSON into the wrapper that contains the pending rewards
        var pendingCoinRewardsList = JsonUtility.FromJson<PendingCoinRewardsList>(result);

        // Check whether the pending coins rewards list or its list of rewards is null
        if (pendingCoinRewardsList == null || pendingCoinRewardsList.rewards == null)
        {
            throw new InvalidOperationException("Pending coin reward data is invalid.");
        }

        // Return the rewards so they can be submitted to Cloud Code
        return pendingCoinRewardsList.rewards;
    }
    // Persists pending coin rewards locally so they can be retried until Cloud Save confirms them
    private static void SavePendingCoinRewards(List<PendingCoinReward> _rewards)
    {
        // Wrap the rewards list because JsonUtility serializes objects, not a list
        string json = JsonUtility.ToJson(new PendingCoinRewardsList { rewards = _rewards });

        // Save the serialized queue in PlayerPrefs using the key
        PlayerPrefs.SetString(PendingCoinRewardsKey, json);
        PlayerPrefs.Save();

        Debug.Log($"Magnets owned: {magnetsOwned}");
    }
    public static void QueueCoinReward(string rewardID, int coinsEarned )
    {
        // Rejects missing or blank IDs and rejects zero or negative coins
        if (string.IsNullOrWhiteSpace(rewardID) || coinsEarned <= 0)
        {
            throw new ArgumentException("Reward ID must be non-empty and coins earned must be greater than zero.");
        }

        // Load the current pending coin rewards
        List<PendingCoinReward> pendingRewards = GetPendingCoinRewards();

        foreach (PendingCoinReward pendingCoinReward in pendingRewards)
        {
            // If this reward ID is already queued, don’t add it again
            if (pendingCoinReward.rewardID == rewardID)
            {
                return;
            }
        }

        // Create a new reward using the reward ID and coins earned
        PendingCoinReward newReward = new()
        {
            rewardID = rewardID,
            coinsEarned = coinsEarned
        };

        // Add the new reward to the list of pending rewards
        pendingRewards.Add(newReward);

        // Then save the new list of pending rewards to the PlayerPrefs
        SavePendingCoinRewards(pendingRewards);
    }
    public static void RemovePendingCoinReward(string rewardID)
    {
        if (string.IsNullOrWhiteSpace(rewardID))
        {
            throw new ArgumentException("Reward ID cannot be empty.", nameof(rewardID));
        }

        // Load the current pending coin rewards
        List<PendingCoinReward> pendingRewards = GetPendingCoinRewards();

        // Remove the pending coin reward where the reward's ID matches rewardID
        pendingRewards.RemoveAll(reward => reward.rewardID == rewardID);

        // Then save the new list of pending rewards to the PlayerPrefs
        SavePendingCoinRewards(pendingRewards);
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
        PlayerPrefs.DeleteKey(PendingCoinRewardsKey);
        PlayerPrefs.Save();
    }
}
