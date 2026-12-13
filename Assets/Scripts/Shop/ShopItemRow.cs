using UnityEngine;
using UnityEngine.UI;
using TMPro;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class ShopItemRow : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI priceText;
    public Button RowButton;

    public ShopData data;
    private Shop ownerShop;
    private bool isSeedRow;

    public void Setup(ShopData shopData, Shop shop, bool isSeed)
    {
        data = shopData;
        ownerShop = shop;
        isSeedRow = isSeed;
        icon.sprite = isSeedRow ? data.plantData.seeds.seedinventorySprite : data.plantData.inventorySprite;
        nameText.text = string.IsNullOrEmpty(data.itemName) ? (isSeedRow ? data.plantData.seeds.SeedName : data.plantData.plantName) : data.itemName;
        int buyPrice = data.plantData.seeds.buyPrice;
        int sellPrice = data.plantData.sellPrice;
        int price = ownerShop.IsSellingMode ? sellPrice : buyPrice;
        priceText.text = price + "G";

        RowButton.onClick.RemoveAllListeners();
        RowButton.onClick.AddListener(() => ownerShop.SelectItem(data));
    }
} 