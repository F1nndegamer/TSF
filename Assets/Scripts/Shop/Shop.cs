using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Data;
public class Shop : MonoBehaviour
{
    public static Shop instance;

    public GameObject shopPanel;
    public Transform listContentParent;
    public GameObject shopRowPrefab;
    public List<ShopData> shopitems = new();

    public TextMeshProUGUI moneyText;
    public Button closeButton;
    public Button buyTabButton;
    public Button sellTabButton;

    public Image previewIcon;
    public TextMeshProUGUI ShopText;
    public TextMeshProUGUI detailTitleText;
    public TextMeshProUGUI detailCatagoryText;
    public TextMeshProUGUI detailDescriptionText;
    public TextMeshProUGUI detailUnitPriceText;
    public TextMeshProUGUI totalPriceText;
    public Button minusButton;
    public Button plusButton;
    public Button maxButton;
    public Button confirmButton;
    public TMP_InputField amountinput;

    public TextMeshProUGUI confirmButtonLabel;
    public bool IsSellingMode { get; private set; } = false;

    private ShopData SelectedItem;
    private int Quantity = 1;
    void Awake()
    {
        instance = this;
    }
    void Start()
    {
        GameManager.Money = 1000;
        RefreshMoneyUI();
        Inventory.instance.RefreshMoney();
        if (closeButton != null)
            closeButton.onClick.AddListener(() => SetShopOpen(false));
        if (buyTabButton != null)
            buyTabButton.onClick.AddListener(() => SetMode(false));
        if (sellTabButton != null)
            sellTabButton.onClick.AddListener(() => SetMode(true));
        if (minusButton != null)
            minusButton.onClick.AddListener(() => ChangeQuantity(-1));
        if (plusButton != null)
            plusButton.onClick.AddListener(() => ChangeQuantity(1));
        if (amountinput != null)
            amountinput.onEndEdit.AddListener((text) => SetQuantity(text));
        if (maxButton != null)
            maxButton.onClick.AddListener(() => MaxQuantity());
        if (confirmButton != null)
            confirmButton.onClick.AddListener(ConfirmTransaction);
        if (shopPanel != null)
            shopPanel.SetActive(false);

        InputManager.instance.ToggleShop += ToggleShop;
    }
    private void OnDestroy()
    {

        InputManager.instance.ToggleShop -= ToggleShop;
    }
    public void ToggleShop()
    {
        if (UIManager.instance.TogglePanel(UIPanel.Shop))
            RefreshShop();
    }
    public void SetShopOpen(bool open)
    {
        if (open)
        {
            if (!UIManager.instance.OpenPanel(UIPanel.Shop))
                return;
            RefreshShop();
        }
        else
        {
            UIManager.instance.ClosePanel(UIPanel.Shop);
        }
    }
    private void RefreshShop()
    {
        Quantity = 1;
        RefreshMoneyUI();
        RebuildList();

        if (listContentParent.childCount > 0)
        {
            ShopItemRow firstRow = listContentParent.GetChild(0).GetComponent<ShopItemRow>();
            if (firstRow != null)
                SelectItem(firstRow.data);
            else
                ClearDetails();
        }
        else
            ClearDetails();
    }
    public void SetMode(bool sellMode)
    {
        IsSellingMode = sellMode;
        Quantity = 1;
        SelectedItem = null;
        RebuildList();
        if (listContentParent.childCount > 0)
        {
            ShopItemRow firstRow = listContentParent.GetChild(0).GetComponent<ShopItemRow>();
            if (firstRow != null)
            {
                firstRow.RowButton.onClick.Invoke();
                return;
            }
        }
        ClearDetails();
    }
    public void RebuildList()
    {
        ShopText.text = IsSellingMode ? "Sell" : "Buy";
        foreach (Transform child in listContentParent)
        {
            Destroy(child.gameObject);
        }
        foreach (ShopData item in shopitems)
        {
            if (item == null || item.plantData == null)
                continue;
            bool isValidForMode = IsSellingMode ? !item.sellsSeeds : item.sellsSeeds;
            if (!isValidForMode)
                continue;

            GameObject rowObj = Instantiate(shopRowPrefab, listContentParent);
            ShopItemRow row = rowObj.GetComponent<ShopItemRow>();
            if (row != null)
            {
                row.Setup(item, this);
            }
        }
    }
    public void SelectItem(ShopData item)
    {
        SelectedItem = item;
        Quantity = Mathf.Clamp(Quantity, 1, GetMaxAffordableorOwned());
        RefreshDetails();
    }
    public void MaxQuantity()
    {
        if (SelectedItem == null)
            return;
        Quantity = GetMaxAffordableorOwned();
        RefreshDetails();
    }
    public void ChangeQuantity(int delta)
    {
        if (SelectedItem == null)
            return;
        int maxAllowed = Mathf.Max(1, GetMaxAffordableorOwned());
        Quantity = Mathf.Clamp(Quantity + delta, 1, maxAllowed);
        RefreshDetails();
    }
    public void SetQuantity(string value)
    {
        string numbers = new string(value.Where(char.IsDigit).ToArray());
        if (SelectedItem == null)
            return;
        if(!int.TryParse(numbers, out int val))
        {
            val =1;
        }
        int maxAllowed = Mathf.Max(1, GetMaxAffordableorOwned());
        Quantity = Mathf.Clamp(val, 1, maxAllowed);
        RefreshDetails();
    }
    private int GetMaxAffordableorOwned()
    {
        if (SelectedItem == null || SelectedItem.plantData == null)
            return 1;
        if (!IsSellingMode)
        {
            int buyPrice = SelectedItem.plantData.seeds.buyPrice;
            if (buyPrice <= 0) return 99;
            return Mathf.Max(1, GameManager.Money / buyPrice);
        }
        else
        {
            int owned = SelectedItem.sellsSeeds ? Inventory.instance.TryGetSeeds(SelectedItem.plantData) : Inventory.instance.TryGetPlant(SelectedItem.plantData);
            return Mathf.Max(1, owned);
        }
    }
    private void RefreshDetails()
    {
        if (SelectedItem == null || SelectedItem.plantData == null)
        {
            ClearDetails();
            return;
        }
        PlantData pData = SelectedItem.plantData;
        bool isSeed = SelectedItem.sellsSeeds;

        previewIcon.enabled = true;
        previewIcon.sprite = isSeed ? pData.seeds.seedinventorySprite : pData.inventorySprite;

        detailTitleText.text = string.IsNullOrEmpty(SelectedItem.itemName) ? (isSeed ? pData.seeds.SeedName : pData.plantName) : SelectedItem.itemName;

        detailCatagoryText.text = isSeed ? "Seed" : "Crop";

        if (!string.IsNullOrEmpty(SelectedItem.customDescripton))
            detailDescriptionText.text = SelectedItem.customDescripton;
        else
            detailDescriptionText.text = isSeed ? pData.seeds.seedDetails : pData.plantDetails;

        int SellPrice = SelectedItem.plantData.sellPrice;
        int BuyPrice = SelectedItem.plantData.seeds.buyPrice;

        int unitPrice = IsSellingMode ? SellPrice : BuyPrice;
        int totalPrice = unitPrice * Quantity;

        detailUnitPriceText.text = unitPrice + "g each";
        amountinput.text = Quantity.ToString();
        totalPriceText.text = "Total: " + totalPrice + "g";
        confirmButtonLabel.text = IsSellingMode ? "SELL" : "BUY";
        if (!IsSellingMode)
        {
            confirmButton.interactable = GameManager.Money >= totalPrice && unitPrice >= 0;
        }
        else
        {
            int owned = isSeed ? Inventory.instance.TryGetSeeds(pData) : Inventory.instance.TryGetPlant(pData);
            confirmButton.interactable = owned >= Quantity && Quantity > 0;
        }
    }
    private void ClearDetails()
    {
        previewIcon.enabled = false;
        detailCatagoryText.text = "";
        detailTitleText.text = "";
        detailDescriptionText.text = "";
        detailUnitPriceText.text = "";
        amountinput.text = "0";
        totalPriceText.text = "";
        confirmButton.interactable = false;
    }
    public void ConfirmTransaction()
    {
        if (SelectedItem == null || SelectedItem.plantData == null)
            return;

        PlantData pData = SelectedItem.plantData;
        bool isSeed = SelectedItem.sellsSeeds;
        if (!IsSellingMode)
        {
            int BuyPrice = SelectedItem.plantData.seeds.buyPrice;
            int cost = BuyPrice * Quantity;
            if (GameManager.Money < cost)
                return;
            GameManager.Money -= cost;
            if (isSeed)
                Inventory.instance.AddSeeds(pData, Quantity);
            else
                Inventory.instance.AddPlant(pData, Quantity);
        }
        else
        {
            int owned = isSeed ? Inventory.instance.TryGetSeeds(pData) : Inventory.instance.TryGetPlant(pData);
            if (owned < Quantity)
                return;
            if (isSeed)
                Inventory.instance.RemoveSeeds(pData, Quantity);
            else
                Inventory.instance.RemovePlant(pData, Quantity);
            int SellPrice = SelectedItem.plantData.sellPrice;
            GameManager.Money += SellPrice * Quantity;
        }
        RefreshMoneyUI();
        RefreshDetails();
        if (UIManager.instance.IsOpen(UIPanel.Inventory))
        {
            Inventory.instance.InitialiseInv();
        }
    }
    public void RefreshMoneyUI()
    {
        string formatted = GameManager.Money.ToString("D3") + "g";
        if (moneyText != null)
            moneyText.text = formatted;

        Inventory.instance.RefreshMoney();
    }
}
