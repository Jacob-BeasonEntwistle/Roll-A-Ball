using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using Unity.Services.CloudCode.GeneratedBindings;
using UnityEngine;

// Provides Unity-side functions for calling server-side Cloud Code functions and handling their responses.
public class PlayerDataManager : MonoBehaviour
{
    private PlayerDataServiceBindings Bindings;
    public LoginManager LoginManager;
    public string playerName;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Bindings = new PlayerDataServiceBindings(CloudCodeService.Instance);

        LoginManager.PlayerSignedIn += InitialisePlayer;
    }

    private async void InitialisePlayer()
    {
        try
        {
            // Initialise (if not already) the player's economy data
            var result = await Bindings.InitialisePlayerEconomyData(
                PlayerPrefs.GetInt(PlayerPrefsManager.Coins, 0),
                PlayerPrefs.GetInt(PlayerPrefsManager.Magnets, 0),
                PlayerPrefs.GetInt(PlayerPrefsManager.ExtraLives, 0));

            Debug.Log($"Economy initialisation: {result}");
        }
        catch (CloudCodeException ex)
        {
            Debug.LogException(ex);
        }
    }

    public async void SaveNewPlayerName()
    {
        // Client-side validation
        if (!IsPlayerNameValid(playerName))
        {
            Debug.LogWarning("Player name must be 4-16 characters and contain only letters and numbers");
            return;
        }

        try
        {
            playerName = await Bindings.HandleNewPlayerNameEntry(playerName);
            Debug.Log($"Saved new player name in the cloud: {playerName}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Player name invalid");
            Debug.LogException(ex);
        }
    }

    // This is a client-side validation check to make sure the player name is valid
    private bool IsPlayerNameValid(string name)
    {
        if (name.Length is < 4 or > 16)
        {
            return false;
        }

        // Check for special characters using LINQ
        if (!name.All(c => char.IsLetterOrDigit(c)))
        {
            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        LoginManager.PlayerSignedIn -= InitialisePlayer;
    }
}
