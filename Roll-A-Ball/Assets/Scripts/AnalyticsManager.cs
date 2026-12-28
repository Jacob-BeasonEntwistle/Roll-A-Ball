using System.Runtime.CompilerServices;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;
using WebSocketSharp;
using static UnityEngine.Rendering.DebugUI.Table;

public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager instance;
    private bool isInitialised = false;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            instance = this;
        }
    }

    private async void Start()
    {
        await UnityServices.InitializeAsync();

        EndUserConsent.SetConsentState(new ConsentState
        {
            AnalyticsIntent = ConsentStatus.Granted,
            AdsIntent = ConsentStatus.Denied
        });

        isInitialised = true;
    }

    // Evt reason: Allows you to identify the most commonly collected coin rarities and analyse their collection frequency.
    public void EvtCoinCollected(string rarity)
    {
        if (!isInitialised) return;

        // Create a custom event that logs that a coin was collected and its rarity
        CustomEvent evt = new CustomEvent("coin_collected")
        {
            // Adds a custom parameter to log the rarity of the coin collected
            { "rarity", rarity }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }

    // Evt reason: Allows you to track player progression and identify which difficulty levels players are willing to attempt.
    public void EvtIncreaseDifficulty(int currentDifficulty)
    {
        if (!isInitialised) return;

        // Create a custom event that logs that the level was increased and the current level
        CustomEvent evt = new CustomEvent("difficulty_increased")
        {
            { "difficultyLevel", currentDifficulty }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }

    // Evt reason: Allows you to analyse player performance, identify common reasons for ending games, and evaluate difficulty balancing.
    public void EvtGameEnded(int currentDifficulty, int coinsCollected, string gamemode, string endReason)
    {
        if (!isInitialised) return;

        CustomEvent evt = new CustomEvent("game_ended")
        {
            { "difficultyLevel", currentDifficulty },
            { "coinsCollected", coinsCollected },
            { "gamemode", gamemode },
            { "endReason", endReason }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }

    // Evt reason: Allows you to analyse shop engagement and determine how many coins players have when visiting the shop.
    public void EvtShopOpened(int coins)
    {
        if (!isInitialised) return;

        CustomEvent evt = new CustomEvent("shop_opened")
        {
            { "currentCoins", coins }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }

    // Evt reason: Allows you to identify the most popular shop items, analyse coin spending, and track repeat purchases.
    public void EvtItemPurchased(string item, int coinsSpent, int itemQuantity)
    {
        if (!isInitialised) return;

        CustomEvent evt = new CustomEvent("item_purchased")
        {
            { "shopItemType", item },
            { "shopItemCost", coinsSpent },
            { "shopItemQuantity", itemQuantity }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }

    // Evt reason: Allows you to analyse how long players spend in different game sections, measure player engagement, and identify areas for improvement.
    public void EvtSessionTime(string sectionName, float duration)
    {
        if (!isInitialised) return;

        CustomEvent evt = new CustomEvent("session_time")
        {
            { "sectionName", sectionName },
            { "duration", duration }
        };

        AnalyticsService.Instance.RecordEvent(evt);
    }
}
