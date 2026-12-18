using System;
using System.Runtime.InteropServices;
using Unity.Services.Analytics;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;
using UnityEngine.Rendering;

public class Coin : MonoBehaviour
{
    // Reference the player
    [SerializeField] private GameObject player;
    [SerializeField] GameManager gameManager;
    public float magneticFieldRadius;
    public float attractionSpeed;

    // References for the different rarities of materials
    [SerializeField] private Material common;
    [SerializeField] private Material uncommon;
    [SerializeField] private Material rare;
    [SerializeField] private Material epic;
    [SerializeField] private Material legendary;

    private Material currentRarity;

    // Lifetime of the coin
    private float lifetime;
    // Value of the coin
    private int value;

    private string rarity;

    private void Start()
    {
        if (player == null)
        {
            player = GameObject.FindWithTag("Player");
        }

        if (gameManager == null)
        {
            gameManager = GameObject.Find("Managers").GetComponent<GameManager>();
        }

        int coinRarity = RandomRarity();

        switch (coinRarity)
        {
            case 0:
                currentRarity = common;
                rarity = "common";
                value = 1;
                break;
            case 1:
                currentRarity = uncommon;
                rarity = "uncommon";
                value = 10;
                break;
            case 2:
                currentRarity = rare;
                rarity = "rare";
                value = 20;
                break;
            case 3:
                currentRarity = epic;
                rarity = "epic";
                value = 50;
                break;
            case 4:
                currentRarity = legendary;
                rarity = "legendary";
                value = 100;
                break;
        }

        GetComponent<Renderer>().material = currentRarity;

        magneticFieldRadius = 3f;
    }

    private void Update()
    {
        // If the player exists in the scene
        if (player != null)
        {
            // If the game has started
            if (gameManager != null && gameManager.gameStarted == true && gameManager.gameFinished == false)
            {
                // If the player has a magnet equipped
                if (PlayerPrefs.GetInt("MagnetEquipped", 0) == 1)
                {
                    // If the player is within range
                    if (Vector3.Distance(transform.position, player.transform.position) <= magneticFieldRadius)
                    {
                        // Move the coin towards the player
                        transform.position = Vector3.Lerp(transform.position, player.transform.position, attractionSpeed * Time.deltaTime);
                    }
                }
            }
        }

        lifetime += Time.deltaTime;

        if (lifetime > 10)
        {
            Destroy(this.gameObject);
        }
    }

    private int RandomRarity()
    {
        int chanceRoll = UnityEngine.Random.Range(0, 100);
        int rarity;

        // 0-59: 60% chance of common
        if (chanceRoll < 60)
        {
            rarity = 0;
        }
        // 60-84: 25% chance of uncommon
        else if (chanceRoll < 85)
        {
            rarity = 1;
        }
        // 85-94: 10% chance of rare
        else if (chanceRoll < 95)
        {
            rarity = 2;
        }
        // 95-98: 4% chance of epic
        else if (chanceRoll < 99)
        {
            rarity = 3;
        }
        // 99: 1% chance of legendary
        else
        {
            rarity = 4;
        }

        return rarity;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            AnalyticsManager.instance.EvtCoinCollected(rarity);

            other.GetComponent<PlayerState>().AddCoins(value);
            Destroy(this.gameObject);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, magneticFieldRadius);
    }
}
