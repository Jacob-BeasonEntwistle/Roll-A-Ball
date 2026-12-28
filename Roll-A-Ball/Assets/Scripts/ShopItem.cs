using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ItemType
{ 
    Magnet, ExtraLife
}

public class ShopItem : MonoBehaviour
{
    public int itemID;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI quantityText;
    public GameObject shopManager;

    public ItemType currentItemType;

    public RawImage itemIcon;
    public Texture magnetIcon;
    public Texture heartIcon;

    private void Start()
    {
        if (itemIcon == null)
        {
            itemIcon = GetComponentInChildren<RawImage>();
        }

        priceText.text = $"Price: {shopManager.GetComponent<ShopManager>().shopItems[2, itemID]}";

        if (currentItemType == ItemType.Magnet)
        {
            itemIcon.texture = magnetIcon;
        }
        if (currentItemType == ItemType.ExtraLife)
        {
            itemIcon.texture = heartIcon;
        }
    }

    // Update is called once per frame
    void Update()
    {
        quantityText.text = $"{shopManager.GetComponent<ShopManager>().shopItems[3, itemID]}";
    }
}
