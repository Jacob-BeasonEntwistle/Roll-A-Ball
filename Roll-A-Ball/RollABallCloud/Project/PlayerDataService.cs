using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Model;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace RollABallCloud;

/// <summary>
/// Contains server-side Unity Cloud Code functions for player data,
/// including name validation and Cloud Save operations.
/// </summary>
public class PlayerDataService
{
    private static ILogger<PlayerDataService> _logger;
    public const string playerNameKey = "PLAYER_NAME";
    public const string playerEconomyKey = "PLAYER_ECONOMY";

    public PlayerDataService(ILogger<PlayerDataService> logger)
    {
        _logger = logger;
    }

    private async Task SaveData(IExecutionContext context, IGameApiClient gameApiClient, string key, object value)
    {
        try
        {
            await gameApiClient.CloudSaveData.SetItemAsync(
                context,
                context.AccessToken,
                context.ProjectId,
                context.PlayerId,
                new SetItemBody(key, value));
        }
        catch (ApiException ex)
        {
            _logger.LogError("Failed to save data. Error: {Error}", ex.Message);
            throw new Exception($"Failed to save data for playerId {context.PlayerId}. Error: {ex.Message}");
        }
    }

    [CloudCodeFunction("SayHello")]
    public string Hello(string name)
    {
        return $"Hello, {name}!";
    }

    [CloudCodeFunction("HandleNewPlayerNameEntry")]
    public async Task<string> HandleNewPlayerNameEntry(IExecutionContext context, IGameApiClient gameApiClient, string newName)
    {
        // This is server-side validation to ensure the player enters the correct name - even if the client-side validation allows it
        if (IsPlayerNameValid(newName))
        {
            await SaveData(context, gameApiClient, playerNameKey, newName);
            return newName;
        }

        throw new ArgumentException("Name is not valid");
    }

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

    [CloudCodeFunction("AddEarnedCoins")]
    public async Task<string> AddEarnedCoins(IExecutionContext context, IGameApiClient gameApiClient, string rewardID, int coinsEarned)
    {
        // Rejects missing or blank IDs and rejects zero or negative coins
        if (string.IsNullOrWhiteSpace(rewardID) || coinsEarned <= 0)
        {
            return "InvalidReward";
        }

        // Load the player's economy record, or returns a zero-valued record if none exists
        PlayerEconomyData economy = await GetPlayerEconomy(context, gameApiClient);

        // If the list of processed coin reward IDs is null, replace it with an empty list, if not then leave it unchanged
        economy.ProcessedCoinRewardIDs ??= new List<string>();

        // If the reward ID already exists in the list of processed coin rewards, ignore it
        if (economy.ProcessedCoinRewardIDs.Contains(rewardID))
        {
            return "AlreadyProcessed";
        }

        //  Prevents the player having more than the highest possible int value
        if (economy.Coins > int.MaxValue - coinsEarned)
        {
            return "BalanceLimitExceeded";
        }

        // Add the earned coins and store the new total in the coins value of the player data economy
        economy.Coins += coinsEarned;

        // Add the ID of the earned coins to the list of processed coin rewards
        economy.ProcessedCoinRewardIDs.Add(rewardID);

        // Save the updated economy record to Cloud Save
        await SaveData(context, gameApiClient, playerEconomyKey, economy);

        // Inform the client that the coins have been added
        return "CoinsAdded";
    }

    [CloudCodeFunction("PurchaseItem")]
    public async Task<string> PurchaseItem(IExecutionContext context, IGameApiClient gameApiClient, int itemID)
    {
        try
        {
            // Check whether the requested ID is in the catalogue (and checks the product is not null)
            if (!ProductCatalogue.Products.TryGetValue(itemID, out var product) || product == null)
            {
                // If the item can't be found, return unknown item
                return "UnknownItem";
            }

            // If the product type is neither magnet nor extra life, it is an unknown item
            if (product.Type != ProductType.Magnet && product.Type != ProductType.ExtraLife)
            {
                return "UnknownItem";
            }

            // If the item exists in the server-side catalogue get cost of item
            int cost = product.Cost;

            // Load the player's economy record, or returns a zero-valued record if none exists
            PlayerEconomyData economy = await GetPlayerEconomy(context, gameApiClient);

            // Check if the player has at least the cost of the item
            if (economy.Coins >= cost)
            {
                // Determine whether to increase MagnetsOwned or ExtraLivesOwned
                if (product.Type == ProductType.Magnet)
                {
                    ++economy.MagnetsOwned;
                }
                if (product.Type == ProductType.ExtraLife)
                {
                    ++economy.ExtraLivesOwned;
                }

                // If player has enough coins and item exists, deduct the item cost from the balance
                int remainingCoins = economy.Coins - cost;

                // Set the player's coins to the remaining coins
                economy.Coins = remainingCoins;

                // Save the updated economy record to Cloud Save
                await SaveData(context, gameApiClient, playerEconomyKey, economy);

                // Tell the client that the purchase was successful
                return "Purchased";
            }
            else
            {
                // The player doesn't have enough coins
                return "InsufficientFunds";
            }
        }
        catch (ApiException ex)
        {
            _logger.LogError("Failed to get data. Error: {Error}", ex.Message);
            throw new Exception($"Failed to get data for playerId {context.PlayerId}. Error: {ex.Message}");
        }
    }

    // Read-only helper function that turns the saved value into a player economy data object
    [CloudCodeFunction("GetPlayerEconomy")]
    public async Task<PlayerEconomyData> GetPlayerEconomy(IExecutionContext context, IGameApiClient gameApiClient)
    {
        var result = await gameApiClient.CloudSaveData.GetItemsAsync(
            context,
            context.AccessToken,
            context.ProjectId,
            context.PlayerId,
            new List<string> { playerEconomyKey });

        var savedItem = result.Data.Results.FirstOrDefault();
        if (savedItem == null)
        {
            return new PlayerEconomyData();
        }

        return JObject.FromObject(savedItem.Value).ToObject<PlayerEconomyData>()
            ?? throw new InvalidOperationException("Could not read saved player economy data.");
    }

    // Initialises a player's economy data
    [CloudCodeFunction("InitialisePlayerEconomyData")]
    public async Task<string> InitialisePlayerEconomyData(
        IExecutionContext context,
        IGameApiClient gameApiClient)
    {
        // Get the result of the player economy key
        var result = await gameApiClient.CloudSaveData.GetItemsAsync(
            context,
            context.AccessToken,
            context.ProjectId,
            context.PlayerId,
            new List<string> { playerEconomyKey });

        // If the results are not empty, the economy data is already initialised
        if (result.Data.Results.FirstOrDefault() != null)
        {
            return "AlreadyInitialised";
        }

        // Create a new economy data object for the player
        var economy = new PlayerEconomyData();

        // Save the economy record to Cloud Save
        await SaveData(context, gameApiClient, playerEconomyKey, economy);
        return "Initialised";
    }


    [CloudCodeFunction("GetServerTime")]
    public string GetServerTime(IExecutionContext context)
    {
        return DateTime.UtcNow.ToString(CultureInfo.InvariantCulture);
    }
}
