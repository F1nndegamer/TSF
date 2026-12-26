using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Data;
using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class Shop : MonoBehaviour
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

    public Button sellAllButton;
    public TMP_InputField amountinput;

    public TextMeshProUGUI confirmButtonLabel;
    public bool IsSellingMode { get; private set; } = false;
    private readonly List<ShopItemRow> activeRows = new();
    private ShopData SelectedItem;
    private bool SelectedIsSeed;
    private int Quantity = 1;
    void Awake()
    {
        instance = this;
    }
    void Start()
    {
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
        if (sellAllButton != null)
            sellAllButton.onClick.AddListener(SellAll);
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

        if (activeRows.Count > 0)
            SelectItem(activeRows[0].data);
        else
            ClearDetails();
    }
    public void SetMode(bool sellMode)
    {
        IsSellingMode = sellMode;
        Quantity = 1;
        SelectedItem = null;
        RebuildList();

        if (activeRows.Count > 0 && activeRows[0] != null && activeRows[0].RowButton != null)
        {
            activeRows[0].RowButton.onClick.Invoke();
            return;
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
        activeRows.Clear();
        if (!IsSellingMode)
        {
            foreach (ShopData item in shopitems)
            {
                if (item == null || item.plantData == null)
                    continue;
                GameObject rowObj = Instantiate(shopRowPrefab, listContentParent);
                ShopItemRow row = rowObj.GetComponent<ShopItemRow>();
                if (row != null)
                {
                    row.Setup(item, this, true);
                    activeRows.Add(row);
                }
            }
        }
        else
        {
            foreach (var kvp in Inventory.instance.GetAllPlants())
            {
                PlantData data = kvp.Key;
                int count = kvp.Value;
                if (data == null || count <= 0)
                    continue;
                ShopData item = new ShopData
                {
                    plantData = data,
                    itemName = data.plantName
                };

                GameObject rowObj = Instantiate(shopRowPrefab, listContentParent);
                ShopItemRow row = rowObj.GetComponent<ShopItemRow>();
                if (row != null)
                {
                    row.Setup(item, this, false);
                    activeRows.Add(row);
                }
            }
            if (activeRows.Count > 0)
                SelectItem(activeRows[0].data);
        }
    }
    public void SelectItem(ShopData item)
    {
        SelectedItem = item;
        SelectedIsSeed = !IsSellingMode;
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
        if (!int.TryParse(numbers, out int val))
        {
            val = 1;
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
            int owned = SelectedIsSeed ? Inventory.instance.TryGetSeeds(SelectedItem.plantData) : Inventory.instance.TryGetPlant(SelectedItem.plantData);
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
        int owned = SelectedIsSeed ? Inventory.instance.TryGetSeeds(pData)
                                    : Inventory.instance.TryGetPlant(pData);
        if (IsSellingMode && owned <= 0)
        {
            SelectedItem = null;
            ClearDetails();
            return;
        }
        previewIcon.enabled = true;
        previewIcon.sprite = SelectedIsSeed ? pData.seeds.seedinventorySprite : pData.inventorySprite;

        detailTitleText.text = string.IsNullOrEmpty(SelectedItem.itemName) ? (SelectedIsSeed ? pData.seeds.SeedName : pData.plantName) : SelectedItem.itemName;

        detailCatagoryText.text = SelectedIsSeed ? "Seed" : "Crop";

        if (!string.IsNullOrEmpty(SelectedItem.customDescripton))
            detailDescriptionText.text = SelectedItem.customDescripton;
        else
            detailDescriptionText.text = SelectedIsSeed ? pData.seeds.seedDetails : pData.plantDetails;

        int unitPrice = IsSellingMode ? pData.sellPrice : pData.seeds.buyPrice;
        int totalPrice = unitPrice * Quantity;

        detailUnitPriceText.text = unitPrice + "g each";
        amountinput.text = Quantity.ToString();
        totalPriceText.text = "Total: " + totalPrice + "G";
        confirmButtonLabel.text = IsSellingMode ? "SELL" : "BUY";
        if (!IsSellingMode)
        {
            confirmButton.interactable = GameManager.Money >= totalPrice && unitPrice >= 0;
        }
        else
        {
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

        if (!IsSellingMode)
        {
            int BuyPrice = SelectedItem.plantData.seeds.buyPrice;
            int cost = BuyPrice * Quantity;
            if (GameManager.Money < cost)
                return;
            GameManager.Money -= cost;
            GoalManager.instance.ReportCustoms("spender", cost);
            if (SelectedIsSeed)
                Inventory.instance.AddSeeds(pData, Quantity);
            else
                Inventory.instance.AddPlant(pData, Quantity);
        }
        else
        {
            int owned = SelectedIsSeed ? Inventory.instance.TryGetSeeds(pData) : Inventory.instance.TryGetPlant(pData);
            if (owned < Quantity)
                return;
            bool same = owned == Quantity;
            if (SelectedIsSeed)
                Inventory.instance.RemoveSeeds(pData, Quantity);
            else
                Inventory.instance.RemovePlant(pData, Quantity);
            int SellPrice = SelectedItem.plantData.sellPrice;

            GameManager.Money += SellPrice * Quantity;
            if (same)
                RebuildList();
        }
        RefreshMoneyUI();
        RefreshDetails();
        if (UIManager.instance.IsOpen(UIPanel.Inventory))
        {
            Inventory.instance.InitialiseInv();
        }
    }
    public void SellAll()
    {
        int total = 0;
        foreach (var kvp in Inventory.instance.GetAllPlants().ToList())
        {
            PlantData data = kvp.Key;
            int count = kvp.Value;
            if (data == null || count <= 0)
                continue;

            Inventory.instance.RemovePlant(data, count);
            total += data.sellPrice * count;
        }
        if (total <= 0)
            total = 0;

        GameManager.Money += total;

        Quantity = 1;

        if (IsSellingMode && activeRows.Count > 0)
            RebuildList();
        RefreshMoneyUI();
        RefreshDetails();

        if (UIManager.instance.IsOpen(UIPanel.Inventory))
            Inventory.instance.InitialiseInv();
    }
    public void RefreshMoneyUI()
    {
        string formatted = GameManager.Money.ToString("D3") + "G";
        if (moneyText != null)
            moneyText.text = formatted;

        Inventory.instance.RefreshMoney(false);
    }
}
