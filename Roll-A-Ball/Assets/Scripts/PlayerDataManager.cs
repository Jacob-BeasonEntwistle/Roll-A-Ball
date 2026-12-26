using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using Unity.Services.CloudCode.GeneratedBindings;
using Unity.Services.CloudCode.GeneratedBindings.RollABallCloud;
using UnityEngine;

// Provides Unity-side functions for calling server-side Cloud Code functions and handling their responses.
public class PlayerDataManager : MonoBehaviour
{
    private PlayerDataServiceBindings Bindings;
    public LoginManager LoginManager;
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private ToastManager toastManager;
    public string playerName;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        shopManager = GameObject.Find("Managers").GetComponent<ShopManager>();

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

            // Call the refresh economy function to fetch the player's economy data, and update the cached PlayerPrefs values
            await RefreshEconomy();
        }
        catch (CloudCodeException ex)
        {
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't load your cloud data. Check your connection and try again.", ToastType.Error);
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

    // Calls the PurchaseItem function from the server-side and passes the itemID
    // to allow the server to check if the item exists in the catalogue
    public async Task<string> PurchaseItem(int itemID)
    {
        // Returns a string: UnknownItem, Purchased, or InsufficientFunds
        return await Bindings.PurchaseItem(itemID);
    }

    // A function to refresh the player's economy usually after a purchase or initialisation
    public async Task RefreshEconomy()
    {
        // Retrieve the player's economy
        PlayerEconomyData economy = await Bindings.GetPlayerEconomy();

        // Copy the values into PlayerPrefs as a local cache
        PlayerPrefs.SetInt(PlayerPrefsManager.Coins, economy.Coins);
        PlayerPrefs.SetInt(PlayerPrefsManager.Magnets, economy.MagnetsOwned);
        PlayerPrefs.SetInt(PlayerPrefsManager.ExtraLives, economy.ExtraLivesOwned);

        // Update the values of the static fields in the PlayerPrefsManager
        PlayerPrefsManager.coins = economy.Coins;
        PlayerPrefsManager.magnetsOwned = economy.MagnetsOwned;
        PlayerPrefsManager.extraLivesOwned = economy.ExtraLivesOwned;
        // Save the three values
        PlayerPrefs.Save();

        shopManager.RefreshShopUI(economy.Coins, economy.MagnetsOwned, economy.ExtraLivesOwned);
    }

    private void OnDisable()
    {
        LoginManager.PlayerSignedIn -= InitialisePlayer;
    }
}
