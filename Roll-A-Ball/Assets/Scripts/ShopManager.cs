using JetBrains.Annotations;
using TMPro;
using Unity.Services.CloudCode.GeneratedBindings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.WSA;
using System.Collections;
using Unity.Services.CloudCode;
using System;
using UnityEngine.UI;
using System.Linq;
using UnityEngine.Splines.Interpolators;

public class ShopManager : MonoBehaviour
{
    // A reference to the player data manager
    [SerializeField] private PlayerDataManager playerDataManager;
    [SerializeField] private GameObject shopItemsParent;
    [SerializeField] private Button[] buttons;

    public int[,] shopItems = new int[5, 5];
    public int coins;
    public TextMeshProUGUI coinsText;

    [SerializeField] private ToastManager toastManager;
    private bool purchaseInProgress;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerDataManager = GameObject.Find("PlayerDataManager").GetComponent<PlayerDataManager>();
        buttons = shopItemsParent.GetComponentsInChildren<Button>(true);

        coins = PlayerPrefs.GetInt("Coins");
        coinsText.text = $"Coins: {coins}";

        // Setting up item ID's
        shopItems[1, 1] = 1;
        shopItems[1, 2] = 2;
        //shopItems[1, 3] = 3;
        //shopItems[1, 4] = 4;

        // Price
        shopItems[2, 1] = 150;
        shopItems[2, 2] = 200;
        //shopItems[2, 3] = 300;
        //shopItems[2, 4] = 400;

        // Quantity
        shopItems[3, 1] = PlayerPrefs.GetInt("MagnetsOwned", 0);        // Magnet
        shopItems[3, 2] = PlayerPrefs.GetInt("ExtraLivesOwned", 0);     // Extra lives
        //shopItems[3, 3] = 0;
        //shopItems[3, 4] = 0;

        purchaseInProgress = false;
    }

    public async void Buy()
    {
        // If a purchase is currently being made, skip the rest of the buy function
        if (purchaseInProgress) return;

        // Get the selected item's reference
        GameObject itemRef = GameObject.FindGameObjectWithTag("Event").GetComponent<EventSystem>().currentSelectedGameObject;
        // Create a new selected item variable; get the component when itemRef is non-null, otherwise selectedItem is null
        ShopItem selectedItem = itemRef != null ? itemRef.GetComponent<ShopItem>() : null;

        // If the selected item is null
        if (selectedItem == null)
        {
            // Tell the player to select a shop item before buying something
            toastManager.ShowToast("Select a shop item first.", ToastType.Info);
            return;
        }

        // Get the ID of the selected item
        int itemID = selectedItem.itemID;

        purchaseInProgress = true;
        foreach (Button button in buttons)
        {
            button.interactable = false;
        }

        // Create a string to store the result of the item purchase request
        string result;
        try
        {
            // Try to purchase the item
            result = await playerDataManager.PurchaseItem(itemID);

            // Change actions depending on the response from the server
            switch (result)
            {
                // If the item ID does not match a recognised item
                case ("UnknownItem"):
                    // Inform the player that the item could not be found, no money is deducted
                    toastManager.ShowToast("Item not found", ToastType.Warning);
                    break;

                // If the server accepts the transaction (item is valid and player has enough coins)
                case ("Purchased"):
                    try
                    {
                        // Call refresh economy to update the player's economy after the purchase
                        await playerDataManager.RefreshEconomy();

                        // Inform the player that the purchase was successful
                        toastManager.ShowToast("Item purchased", ToastType.Success);

                        // Send an event to the Analytics Manager
                        AnalyticsManager.instance.EvtItemPurchased(
                            selectedItem.currentItemType.ToString(),
                            shopItems[2, itemID],
                            shopItems[3, itemID]
                        );
                    }
                    catch (CloudCodeException ex)
                    {
                        Debug.LogException(ex);
                        toastManager.ShowToast("Purchase succeeded but could not refresh shop. Please refresh.", ToastType.Warning);
                    }
                    break;

                // If the server says the item is valid but player does not have enough coins
                case ("InsufficientFunds"):
                    // Tell user "You don't have enough coins"
                    toastManager.ShowToast("Not enough coins", ToastType.Warning);
                    break;

                // Logs any unexpected results
                default:
                    Debug.LogWarning($"Unexpected purchase response: {result}");
                    toastManager.ShowToast("Unexpected response. Check your balance before retrying.", ToastType.Error);
                    break;
            }
        }
        // If the request fails
        catch (CloudCodeException ex)
        {
            Debug.LogException(ex);

            try
            {
                // Try to refresh the economy again before prompting the player to retry item purchase
                await playerDataManager.RefreshEconomy();
                toastManager.ShowToast("Account refreshed. Check your balance and items before retrying.", ToastType.Info);
            }
            catch (CloudCodeException refreshException)
            {
                Debug.LogException(refreshException);
                toastManager.ShowToast("Purchase status couldn't be confirmed. Check your connection before retrying.", ToastType.Warning);
            }
        }

        // After the tries and catches
        finally
        {
            // Enable each button
            foreach (Button button in buttons)
            {
                button.interactable = true;
            }
            // Set the bool to false - purchase attempt complete
            purchaseInProgress = false;
        }
    }

    public void RefreshShopUI(int _coins, int _magnets, int _extraLives)
    {
        // Update the coins and quantities
        coins = _coins;
        coinsText.text = $"Coins: {_coins}";

        shopItems[3, 1] = _magnets;
        shopItems[3, 2] = _extraLives;
    }
}
