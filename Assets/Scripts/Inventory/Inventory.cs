using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using Unity.VisualScripting;
using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.EventSystems;
using System.ComponentModel;
using System.Collections;
public enum Tabs
{
    All,
    Plants,
    Seeds,
    Other,
}


[AutoStaticsCleanup]
public partial class Inventory : MonoBehaviour
{
    public TextMeshProUGUI moneyText;
    public GameObject inventoryPanel;
    public TextMeshProUGUI TitleText;
    public TextMeshProUGUI DetailText;
    public Transform itemParent;
    public Transform containerParent;
    public GameObject slotPrefab;
    public Transform hotbarpParent;

    public Image dragCurorImage;

    public Button nameSort; //Sort by name, sell price, Quantity, aquireTime
    public Button sellSort;
    public Button quantitySort;
    public Button dateSort;

    public Transform tabParent;
    public Sprite activeTab;
    public Sprite inactiveTab;
    public Sprite activeContainer;
    public Sprite inactiveContainer;

    public Sprite lessWaterIcon;
    public Sprite moreYieldsIcon;
    public Sprite moreMoneyIcon;
    public Sprite fastGrowIcon;

    public Button clsoeButton;
    private Tabs currentTab = Tabs.All;
    private List<GameObject> activeSlots = new();

    private Dictionary<PlantData, int> seeds = new();
    private Dictionary<PlantData, int> plants = new();
    private Dictionary<string, PlantData> plantLookup;
    public List<PlantData> allPlants;
    public static Inventory instance;
    [HideInInspector] public bool SelectedSeeds;
    public PlantData SelectedPlantData;
    private List<(string details, Tabs category, PlantData data)?> slotData = new();
    private List<InventoryItem> slotItems = new();
    private List<InventorySlotEntry> slotOrder = new();
    private int InvSelected;

    private bool isHoldingItem;
    private PlantData heldPlantData;
    private bool heldIsSeed;
    private Sprite heldSprite;
    private int heldFromInvSlot = -1;
    private int heldFromHotbarSlot = -1;
    [HideInInspector] public int hoveredIndex = -1;

    public int sortMode = -1;
    private bool sortAscending = true;
    private int acquireCounter;
    private readonly Dictionary<(PlantData, bool), int> acquireOrder = new();

    private void Start()
    {
        if (tabParent != null && tabParent.childCount >= 4)
        {
            Tabs[] order = { Tabs.All, Tabs.Seeds, Tabs.Plants, Tabs.Other };
            for (int i = 0; i < order.Length; i++)
            {
                Tabs tab = order[i];
                Button b = tabParent.GetChild(i).GetComponent<Button>();
                if (b != null)
                    b.onClick.AddListener(() => SwitchTabs(tab));
            }
        }
        if (nameSort != null)
            nameSort.onClick.AddListener(() => SortInventory(0));
        if (sellSort != null)
            sellSort.onClick.AddListener(() => SortInventory(1));
        if (quantitySort != null)
            quantitySort.onClick.AddListener(() => SortInventory(2));
        if (dateSort != null)
            dateSort.onClick.AddListener(() => SortInventory(3));

        for (int i = 0; i < containerParent.childCount; i++)
        {
            int index = i;
            containerParent.GetChild(i).GetComponent<Button>()?.onClick.AddListener(() => OnInventorySlotClicked(index));
        }
        for (int i = 0; i < hotbarpParent.childCount; i++)
        {
            int index = i;
            hotbarpParent.GetChild(i).GetComponent<Button>()?.onClick.AddListener(() => OnHotbarSlotClicked(index));
        }
        dragCurorImage.raycastTarget = false;
        dragCurorImage.gameObject.SetActive(false);
        InputManager.instance.ToggleInventory += SwitchInventory;

        clsoeButton.onClick.AddListener(() => SetInventory(false));
    }
    void Awake()
    {
        instance = this;
        ResetAllItemLocationsToInventory();
    }
    private void ResetAllItemLocationsToInventory()
    {
        if (allPlants == null) return;

        foreach (PlantData data in allPlants)
        {
            if (data == null)
                continue;

            data.location = Location.Inventory;
            data.HotBarSlot = -1;

            if (data.seeds != null)
            {
                data.seeds.location = Location.Inventory;
                data.seeds.HotBarSlot = -1;
            }

        }
    }
    private void OnDestroy()
    {
        InputManager.instance.ToggleInventory -= SwitchInventory;
        clsoeButton.onClick.RemoveAllListeners();
    }
    void Update()
    {
        if (isHoldingItem)
        {
            MoveDragCursor();
        }
    }
    private void MoveDragCursor()
    {
        if (dragCurorImage == null || Pointer.current == null)
            return;

        Vector2 screenPos = Pointer.current.position.ReadValue();
        RectTransform cursorRect = dragCurorImage.rectTransform;
        RectTransform parentRect = cursorRect.parent as RectTransform;
        Canvas canvas = dragCurorImage.canvas;
        if (parentRect == null || canvas == null)
        {
            cursorRect.position = screenPos;
            return;
        }

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPos, cam, out Vector2 localPoint))
        {
            cursorRect.localPosition = localPoint;
        }
    }
    private void SetDragCursorModIcon(PlantData data)
    {
        Image iconImage = dragCurorImage.transform.GetChild(0)?.GetComponent<Image>();

        Sprite icon = GetModifierIcon(data);
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.raycastTarget = false;
    }
    public Dictionary<PlantData, int> GetAllPlants()
    {
        return plants;
    }
    public void MoveToHotbar()
    {
        if (SelectedPlantData == null)
            return;
        if (SelectedSeeds)
        {
            MoveSeedToHotBar(SelectedPlantData);
        }
        else
        {
            MovePlantToHotBar(SelectedPlantData);
        }
    }
    public void SwitchInventory()
    {
        if (UIManager.instance.TogglePanel(UIPanel.Inventory))
            InitialiseInv();
        else
            CancelItemHeld();
    }
    public void SetInventory(bool open)
    {
        if (open)
        {
            if (UIManager.instance.OpenPanel(UIPanel.Inventory))
                InitialiseInv();
        }
        else
        {
            CancelItemHeld();
            UIManager.instance.ClosePanel(UIPanel.Inventory);
        }

    }
    public void RefreshMoney(bool refreshshop = true)
    {
        string formatted = GameManager.Money.ToString("D3");
        moneyText.text = formatted + "G";
        if (UIManager.instance.IsOpen(UIPanel.Shop) && refreshshop)
            Shop.instance.RefreshMoneyUI();
    }
    private struct InventorySlotEntry
    {
        public PlantData data;
        public bool isSeed;
        public InventorySlotEntry(PlantData data, bool isSeed)
        {
            this.data = data;
            this.isSeed = isSeed;
        }
    }
    private int GetItemCount(InventorySlotEntry entry)
    {
        if (entry.data == null) return 0;
        return entry.isSeed ? TryGetSeeds(entry.data) : TryGetPlant(entry.data);
    }
    private bool IsEntryAllowed(InventorySlotEntry entry)
    {
        if (entry.data == null || GetItemCount(entry) <= 0)
            return false;

        if (entry.isSeed)
        {
            if (currentTab != Tabs.All && currentTab != Tabs.Seeds)
                return false;
            return entry.data.seeds != null && entry.data.seeds.location == Location.Inventory;
        }
        else
        {
            if (currentTab != Tabs.All && currentTab != Tabs.Plants)
                return false;
            return entry.data.location == Location.Inventory;
        }
    }

    private void SyncOrder()
    {
        int maxSlots = containerParent != null ? containerParent.childCount : 0;
        if (maxSlots <= 0) return;

        if (slotOrder.Count != maxSlots)
        {
            var resized = new List<InventorySlotEntry>(maxSlots);
            for (int i = 0; i < maxSlots; i++)
                resized.Add(i < slotOrder.Count ? slotOrder[i] : default);
            slotOrder = resized;
        }
        for (int i = 0; i < slotOrder.Count; i++)
        {
            if (!IsEntryAllowed(slotOrder[i]))
                slotOrder[i] = default;
        }

        HashSet<(PlantData, bool)> present = new();
        for (int i = 0; i < slotOrder.Count; i++)
        {
            if (slotOrder[i].data != null)
                present.Add((slotOrder[i].data, slotOrder[i].isSeed));
        }
        void AppendMissing<T>(Dictionary<T, int> dict, bool isSeed) where T : PlantData
        {
            foreach (var kvp in dict)
            {
                if (kvp.Key == null || kvp.Value <= 0) continue;
                var candidate = new InventorySlotEntry(kvp.Key, isSeed);
                if (!IsEntryAllowed(candidate)) continue;
                if (present.Contains((kvp.Key, isSeed))) continue;

                int emptyId = slotOrder.FindIndex(e => e.data == null);
                if (emptyId >= 0)
                {
                    slotOrder[emptyId] = candidate;
                    present.Add((kvp.Key, isSeed));
                }
            }
        }
        if (currentTab == Tabs.All || currentTab == Tabs.Seeds)
            AppendMissing(seeds, true);
        if (currentTab == Tabs.All || currentTab == Tabs.Plants)
            AppendMissing(plants, false);
    }
    public void UpdateHover(InventoryItem item, bool isEnter)
    {
        Debug.Log(item.name + isEnter);
        if (isEnter)
        {
            int index = -1;
            for (int i = 0; i < slotItems.Count; i++)
            {
                if (item == slotItems[i])
                {
                    index = i;
                }
            }
            Debug.Log("HoverIndex = " + index + " Old was " + hoveredIndex);
            hoveredIndex = index;
        }
        else
        {
            int index = -1;
            for (int i = 0; i < slotItems.Count; i++)
            {
                if (item == slotItems[i])
                {
                    index = i;
                }
            }
            if (hoveredIndex == index)
                hoveredIndex = -1;

        }
    }
    public void InitialiseInv()
    {
        for (int i = activeSlots.Count - 1; i >= 0; i--)
        {
            if (activeSlots[i] != null)
            {
                activeSlots[i].SetActive(false);
                Destroy(activeSlots[i]);
            }
        }
        activeSlots.Clear();
        slotData.Clear();
        slotItems.Clear();

        SyncOrder();

        for (int i = 0; i < containerParent.childCount; i++)
        {
            Transform slotContainer = containerParent.GetChild(i);
            InventorySlotEntry entry = i < slotOrder.Count ? slotOrder[i] : default;

            if (entry.data != null)
            {
                int count = GetItemCount(entry);
                string details = entry.isSeed ? entry.data.seeds.seedDetails : entry.data.plantDetails;

                Sprite sprite = entry.isSeed ? entry.data.seeds.seedinventorySprite : entry.data.inventorySprite;

                GameObject slotObj = Instantiate(slotPrefab, slotContainer);

                activeSlots.Add(slotObj);
                slotData.Add((details, entry.isSeed ? Tabs.Seeds : Tabs.Plants, entry.data));

                InventoryItem item = slotObj.GetComponent<InventoryItem>();
                item.countText.text = count.ToString();
                item.Sprite.sprite = sprite;
                item.Sprite.gameObject.SetActive(true);
                item.SetModifierIcon(GetModifierIcon(entry.data));
                slotItems.Add(item);
            }
            else
            {
                slotData.Add(null);
                slotItems.Add(null);
            }
        }
        TileUpdater.instance.DrawHotBar();
        SelectSlot(Mathf.Clamp(InvSelected, 0, Mathf.Max(0, containerParent.childCount - 1)));
    }
    public void OnHotbarSlotClicked(int index)
    {
        if (!UIManager.instance.IsOpen(UIPanel.Inventory))
            return;
        if (index < 0 || index >= TileUpdater.instance.barslots.Count)
            return;
        bool shiftPressed = Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        if (shiftPressed)
        {
            if (isHoldingItem)
                CancelItemHeld();

            var slot = TileUpdater.instance.barslots[index];
            if (slot != null && slot.data != null)
            {
                if (slot.function == Function.Seeds)
                    MoveSeedToInv(slot.data);
                else if (slot.function == Function.Plant)
                    MovePlantToInv(slot.data);
            }
            return;
        }
        if (!isHoldingItem)
            TileUpdater.instance.SelectTool(index + 1);

        if (isHoldingItem)
        {
            PlaceHeldItemInHotbar(index);
            return;
        }

        var barslots = TileUpdater.instance.barslots[index];
        if (barslots == null || barslots.data == null)
            return;

        bool isSeed = barslots.function == Function.Seeds;
        Sprite sprite = barslots.sprite != null
            ? barslots.sprite
            : (isSeed ? barslots.data.seeds.seedinventorySprite : barslots.data.inventorySprite);
        if (sprite == null)
            return;

        isHoldingItem = true;
        heldPlantData = barslots.data;
        heldIsSeed = isSeed;
        heldSprite = sprite;
        heldFromInvSlot = -1;
        heldFromHotbarSlot = index;
        TileUpdater.instance.SetHotbarSlotHidden(index, true);
        TileUpdater.instance.DrawHotBar();
        if (dragCurorImage != null)
        {
            RectTransform cursorRect = dragCurorImage.rectTransform;
            if (hotbarpParent != null && index < hotbarpParent.childCount)
            {
                RectTransform sourceRect = hotbarpParent.GetChild(index) as RectTransform;
                if (sourceRect != null)
                {
                    Vector3[] corners = new Vector3[4];
                    sourceRect.GetWorldCorners(corners);
                    float width = Vector3.Distance(corners[0], corners[3]);
                    float height = Vector3.Distance(corners[0], corners[1]);
                    cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                    cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                }
            }
            dragCurorImage.sprite = heldSprite;
            dragCurorImage.gameObject.SetActive(true);
            SetDragCursorModIcon(heldPlantData);
            MoveDragCursor();
        }
    }
    public void OnInventorySlotClicked(int index)
    {
        SelectSlot(index);

        if (index < 0 || index >= slotData.Count)
            return;
        bool shiftPressed = Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        if (shiftPressed)
        {
            if (!slotData[index].HasValue)
                return;

            if (isHoldingItem)
                CancelItemHeld();

            var clicked = slotData[index].Value;
            bool isSeed = clicked.category == Tabs.Seeds;
            PlantData data = clicked.data;

            if (isSeed)
            {
                if (data.seeds.location == Location.hotBar)
                    MoveSeedToInv(data);
                else
                    MoveSeedToHotBar(data);
            }
            else
            {
                if (data.location == Location.hotBar)
                    MovePlantToInv(data);
                else
                    MovePlantToHotBar(data);
            }
            return;
        }
        if (isHoldingItem)
        {
            PlaceHeldItemInInventorySlot(index);
            return;
        }
        if (!slotData[index].HasValue)
            return;
        var picked = slotData[index].Value;

        isHoldingItem = true;
        heldPlantData = picked.data;
        heldIsSeed = picked.category == Tabs.Seeds;
        heldFromInvSlot = index;

        InventoryItem itemView = slotItems[index];
        heldSprite = itemView != null ? itemView.Sprite.sprite : null;

        if (itemView != null && itemView.Sprite != null)
        {
            itemView.Sprite.gameObject.SetActive(false);
        }
        if (dragCurorImage != null && itemView != null && itemView.Sprite != null)
        {
            RectTransform sourceRect = itemView.Sprite.rectTransform;
            RectTransform cursorRect = dragCurorImage.rectTransform;

            Vector3[] corners = new Vector3[4];
            sourceRect.GetWorldCorners(corners);

            float width = Vector3.Distance(corners[0], corners[3]);
            float height = Vector3.Distance(corners[0], corners[1]);

            cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            dragCurorImage.sprite = heldSprite;
            SetDragCursorModIcon(heldPlantData);
            dragCurorImage.gameObject.SetActive(heldSprite != null);
            if (Pointer.current != null)
            {
                MoveDragCursor();
            }
        }
    }
    private int GeHoveredSlotIndex()
    {
        if (Pointer.current == null || containerParent == null)
            return hoveredIndex;
        Vector2 p = Pointer.current.position.ReadValue();
        Canvas canvas = containerParent.GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        for (int i = 0; i < containerParent.childCount; i++)
        {
            RectTransform rt = containerParent.GetChild(i) as RectTransform;
            if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, p, cam))
                return i;
        }
        return -1;
    }

    public void MoveToSlot(int Toindex)
    {
        int index = GeHoveredSlotIndex();

        if (index < 0 || index >= slotData.Count)
            return;

        var bars = TileUpdater.instance.barslots;
        if (Toindex < 0 || Toindex >= bars.Count || bars[Toindex] == null)
            return;

        HotBarSlot target = bars[Toindex];

        if (target.function != Function.Nothing && target.function != Function.Plant && target.function != Function.Seeds)
            return;
        InventorySlotEntry invEntry = slotOrder[index];
        bool hasInv = invEntry.data != null;
        bool hasHotBar = target.data != null && (target.function == Function.Plant || target.function == Function.Seeds);
        PlantData hotbarData = target.data;
        bool hotBarisSeed = target.function == Function.Seeds;
        if (!hasInv && !hasHotBar)
            return;
        if (isHoldingItem)
            CancelItemHeld();
        if (hasHotBar)
            ReleaseHotbarSlotItem(Toindex);
        if (hasInv)
        {
            PlantData data = invEntry.data;
            if (invEntry.isSeed)
            {
                data.seeds.location = Location.hotBar;
                data.seeds.HotBarSlot = Toindex;
                target.function = Function.Seeds;
                target.data = data;
                target.sprite = data.seeds.seedinventorySprite;
            }
            else
            {
                data.location = Location.hotBar;
                data.HotBarSlot = Toindex;
                target.function = Function.Plant;
                target.data = data;
                target.sprite = data.inventorySprite;
            }
        }
        slotOrder[index] = hasHotBar ? new InventorySlotEntry(hotbarData, hotBarisSeed) : default;
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    private void PlaceHeldItemInInventorySlot(int targetindex)
    {
        if (heldPlantData == null)
        {
            CancelItemHeld();
            return;
        }
        if (heldFromInvSlot < 0)
        {
            if (heldIsSeed)
            {
                int oldHotbar = heldFromHotbarSlot >= 0 ? heldFromHotbarSlot : heldPlantData.seeds.HotBarSlot;
                heldPlantData.seeds.location = Location.Inventory;
                heldPlantData.seeds.HotBarSlot = -1;
                if (oldHotbar >= 0 && oldHotbar < TileUpdater.instance.barslots.Count)
                {
                    TileUpdater.instance.barslots[oldHotbar].ClearSlot();
                }
            }
            else
            {
                int oldHotbar = heldFromHotbarSlot >= 0 ? heldFromHotbarSlot : heldPlantData.HotBarSlot;
                heldPlantData.location = Location.Inventory;
                heldPlantData.HotBarSlot = -1;
                if (oldHotbar >= 0 && oldHotbar < TileUpdater.instance.barslots.Count)
                    TileUpdater.instance.barslots[oldHotbar].ClearSlot();
            }
        }
        if (targetindex >= 0 && targetindex < slotOrder.Count)
        {
            InventorySlotEntry movedEntry = new InventorySlotEntry(heldPlantData, heldIsSeed);
            InventorySlotEntry previousAtTarget = slotOrder[targetindex];

            slotOrder[targetindex] = movedEntry;

            if (heldFromInvSlot >= 0 && heldFromInvSlot < slotOrder.Count && heldFromInvSlot != targetindex)
            {
                slotOrder[heldFromInvSlot] = previousAtTarget;
            }
        }

        ClearHeldState();
        RefreshHotbarModifierIcons();
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    public void PlaceHeldItemInHotbar(int hotbarIndex)
    {
        Function targetFn = TileUpdater.instance.barslots[hotbarIndex].function;
        if (targetFn != Function.Nothing && targetFn != Function.Plant && targetFn != Function.Seeds)
        {
            CancelItemHeld();
            return;
        }
        if (!isHoldingItem || heldPlantData == null)
            return;
        if (TileUpdater.instance == null || hotbarIndex < 0 || hotbarIndex >= TileUpdater.instance.barslots.Count)
            return;

        bool isSameSlot = heldFromHotbarSlot == hotbarIndex;

        int previousSlot = heldIsSeed
            ? (heldFromHotbarSlot >= 0 ? heldFromHotbarSlot : (heldPlantData.seeds.location == Location.hotBar ? heldPlantData.seeds.HotBarSlot : -1))
            : (heldFromHotbarSlot >= 0 ? heldFromHotbarSlot : (heldPlantData.location == Location.hotBar ? heldPlantData.HotBarSlot : -1));

        if (previousSlot >= 0 && previousSlot < TileUpdater.instance.barslots.Count && previousSlot != hotbarIndex)
        {
            TileUpdater.instance.barslots[previousSlot].ClearSlot();
        }
        if (!isSameSlot && TileUpdater.instance.barslots[hotbarIndex].data != heldPlantData)
        {
            ReleaseHotbarSlotItem(hotbarIndex);
        }

        if (heldIsSeed)
        {
            heldPlantData.seeds.location = Location.hotBar;
            heldPlantData.seeds.HotBarSlot = hotbarIndex;
            TileUpdater.instance.barslots[hotbarIndex].function = Function.Seeds;
            TileUpdater.instance.barslots[hotbarIndex].data = heldPlantData;
            TileUpdater.instance.barslots[hotbarIndex].sprite = heldPlantData.seeds.seedinventorySprite;
        }
        else
        {
            heldPlantData.location = Location.hotBar;
            heldPlantData.HotBarSlot = hotbarIndex;
            TileUpdater.instance.barslots[hotbarIndex].function = Function.Plant;
            TileUpdater.instance.barslots[hotbarIndex].data = heldPlantData;
            TileUpdater.instance.barslots[hotbarIndex].sprite = heldPlantData.inventorySprite;
        }
        TileUpdater.instance.SetHotbarSlotHidden(hotbarIndex, false);
        ClearHeldState();
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    private void ReleaseHotbarSlotItem(int hotbarIndex)
    {
        if (TileUpdater.instance == null || hotbarIndex < 0 || hotbarIndex >= TileUpdater.instance.barslots.Count)
            return;
        var targetSlot = TileUpdater.instance.barslots[hotbarIndex];
        if (targetSlot == null || targetSlot.data == null)
            return;

        if (targetSlot.function == Function.Seeds && targetSlot.data.seeds.HotBarSlot == hotbarIndex)
        {
            targetSlot.data.seeds.location = Location.Inventory;
            targetSlot.data.seeds.HotBarSlot = -1;
        }
        else if (targetSlot.function == Function.Plant && targetSlot.data.HotBarSlot == hotbarIndex)
        {
            targetSlot.data.location = Location.Inventory;
            targetSlot.data.HotBarSlot = -1;
        }
        targetSlot.ClearSlot();

    }
    public void CancelItemHeld()
    {
        if (!isHoldingItem)
            return;
        if (heldFromInvSlot >= 0 && heldFromInvSlot < slotItems.Count && slotItems[heldFromInvSlot] != null)
            slotItems[heldFromInvSlot].Sprite.gameObject.SetActive(true);
        if (heldFromHotbarSlot >= 0 && TileUpdater.instance != null && heldFromHotbarSlot < TileUpdater.instance.barslots.Count)
        {
            TileUpdater.instance.SetHotbarSlotHidden(heldFromHotbarSlot, false);
            TileUpdater.instance.DrawHotBar();
        }
        ClearHeldState();
        RefreshHotbarModifierIcons();
    }
    private void ClearHeldState()
    {
        if (heldFromHotbarSlot >= 0)
            TileUpdater.instance.SetHotbarSlotHidden(heldFromHotbarSlot, false);
        isHoldingItem = false;
        heldPlantData = null;
        heldIsSeed = false;
        heldSprite = null;
        heldFromInvSlot = -1;
        heldFromHotbarSlot = -1;
        if (dragCurorImage != null)
        {
            dragCurorImage.sprite = null;
            dragCurorImage.gameObject.SetActive(false);
        }
        TileUpdater.instance.ClearHiddenHotbarSlots();
    }
    public void SelectSlot(int index)
    {
        if (containerParent == null || containerParent.childCount == 0)
            return;
        foreach (Transform child in containerParent)
        {
            Image img = child.GetComponent<Image>();
            if (img != null)
                child.GetComponent<Image>().sprite = inactiveContainer;
        }
        index = Mathf.Clamp(index, 0, containerParent.childCount - 1);
        InvSelected = index;

        containerParent.GetChild(index).GetComponent<Image>().sprite = activeContainer;

        if (index >= slotData.Count || !slotData[index].HasValue)
        {
            DetailText.text = "";
            TitleText.text = "";
            SelectedPlantData = null;
            SelectedSeeds = false;
            return;
        }
        var selected = slotData[index].Value;
        SelectedSeeds = selected.category == Tabs.Seeds;
        SelectedPlantData = selected.data;
        DetailText.text = selected.details;
        TitleText.text = selected.data.plantName + " " + (SelectedSeeds ? "Seeds" : "Plants");
    }
    public void SwitchTabs(Tabs tab)
    {
        if (tabParent == null)
            return;
        CancelItemHeld();
        currentTab = tab;
        List<GameObject> tabObject = new();
        foreach (Transform child in tabParent)
        {
            tabObject.Add(child.gameObject);
            child.GetComponent<Image>().sprite = inactiveTab;
        }
        switch (tab)
        {
            case Tabs.All:
                tabParent.transform.GetChild(0).GetComponent<Image>().sprite = activeTab;
                break;
            case Tabs.Seeds:
                tabParent.transform.GetChild(1).GetComponent<Image>().sprite = activeTab;
                break;
            case Tabs.Plants:
                tabParent.transform.GetChild(2).GetComponent<Image>().sprite = activeTab;
                break;
            case Tabs.Other:
                tabParent.transform.GetChild(3).GetComponent<Image>().sprite = activeTab;
                break;
        }
        if (UIManager.instance.IsOpen(UIPanel.Inventory))
            InitialiseInv();
    }
    private void MarkAcquired(PlantData data, bool isSeed)
    {
        acquireOrder[(data, isSeed)] = ++acquireCounter;
    }
    private int GetSellPrice(InventorySlotEntry e)
    {
        return e.data.sellPrice;
    }
    private void SortInventory(int mode)
    {
        nameSort.image.sprite = inactiveTab;
        sellSort.image.sprite = inactiveTab;
        quantitySort.image.sprite = inactiveTab;
        dateSort.image.sprite = inactiveTab;
        switch (mode)
        {
            case 0:
                nameSort.image.sprite = activeTab;
                break;
            case 1:
                sellSort.image.sprite = activeTab;
                break;
            case 2:
                quantitySort.image.sprite = activeTab;
                break;
            case 3:
                dateSort.image.sprite = activeTab;
                break;
        }
        if (sortMode == mode)
            sortAscending = !sortAscending;
        else
        {
            sortMode = mode;
            sortAscending = true;
        }
        CancelItemHeld();
        SyncOrder();
        var entries = slotOrder.Where(e => e.data != null).ToList();
        IOrderedEnumerable<InventorySlotEntry> ordered = mode switch
        {
            0 => entries.OrderBy(e => e.data.plantName ?? e.data.name, StringComparer.OrdinalIgnoreCase)
              .ThenBy(e => e.isSeed),
            1 => entries.OrderBy(e => GetSellPrice(e))
           .ThenBy(e => e.data.plantName ?? e.data.name, StringComparer.OrdinalIgnoreCase),
            2 => entries.OrderBy(e => GetItemCount(e))
           .ThenBy(e => e.data.plantName ?? e.data.name, StringComparer.OrdinalIgnoreCase),
            _ => entries.OrderBy(e => acquireOrder.TryGetValue((e.data, e.isSeed), out int v) ? v : int.MaxValue)
        };

        entries = ordered.ToList();
        if (!sortAscending) entries.Reverse();

        for (int i = 0; i < slotOrder.Count; i++)
            slotOrder[i] = i < entries.Count ? entries[i] : default;

        if (UIManager.instance.IsOpen(UIPanel.Inventory))
            InitialiseInv();
    }
    public Sprite GetModifierIcon(PlantData data)
    {
        if (data == null || data.basePlantData == null)
            return null;

        return data.varientModifier switch
        {
            VarientModifier.LessWater => lessWaterIcon,
            VarientModifier.MoreYield => moreYieldsIcon,
            VarientModifier.MoreMoney => moreMoneyIcon,
            VarientModifier.FastGrow => fastGrowIcon,
            _ => null
        };
    }
    public void RefreshHotbarModifierIcons()
    {
        var bars = TileUpdater.instance.barslots;
        Transform parent = TileUpdater.instance.hotBaritemParent;
        for (int i = 0; i < parent.childCount && i < bars.Count; i++)
        {
            Image iconImage = parent.GetChild(i).Find("Mod")?.GetComponent<Image>();
            Debug.Log(iconImage == null);
            if (iconImage == null)
                continue;
            var bar = bars[i];

            bool isItem = bar != null && (bar.function == Function.Plant || bar.function == Function.Seeds);
            Sprite Icon = isItem && i != heldFromHotbarSlot ? GetModifierIcon(bar.data) : null;

            iconImage.sprite = Icon;
            iconImage.enabled = Icon != null;
        }
    }
    #region PlantInv
    public void SetActiveSeed(PlantData data)
    {
        TileUpdater.instance.selectedPlant = data;
    }
    public void AddPlant(PlantData data, int amount)
    {
        plants.TryGetValue(data, out int current);
        plants[data] = current + amount;
        if (plants[data] >= 999)
            GoalManager.instance.ReportCustoms("hoarder");
        if (current <= 0)
        {
            data.location = Location.Inventory;
            MarkAcquired(data, false);
        }
        Journal.instance.DiscoverCrop(data);
        TileUpdater.instance.DrawHotBar();
    }
    public void RemovePlant(PlantData data, int amount)
    {
        int current = TryGetPlant(data);
        plants[data] = current - amount;
        TileUpdater.instance.DrawHotBar();
    }

    public void SetPlant(PlantData data, int amount)
    {
        plants[data] = Mathf.Max(0, amount);
    }

    public int TryGetPlant(PlantData data)
    {
        if (!plants.TryGetValue(data, out int amount))
        {
            plants.Add(data, 0);
            amount = 0;
        }
        return amount;
    }

    public void AddSeeds(PlantData data, int amount)
    {
        seeds.TryGetValue(data, out int current);
        if (current <= 0)
        {
            data.seeds.location = Location.Inventory;
            MarkAcquired(data, true);
        }
        seeds[data] = current + amount;
        if (seeds[data] >= 999)
            GoalManager.instance.ReportCustoms("hoarder");
        TileUpdater.instance.DrawHotBar();
    }
    public void RemoveSeeds(PlantData data, int amount)
    {
        int current = TryGetSeeds(data);
        seeds[data] = current - amount;
        TileUpdater.instance.DrawHotBar();
    }
    public void SetSeed(PlantData data, int amount)
    {
        seeds[data] = Mathf.Max(0, amount);
    }
    public int TryGetSeeds(PlantData data)
    {
        if (!seeds.TryGetValue(data, out int amount))
        {
            seeds.Add(data, 0);
            amount = 0;
        }
        return amount;
    }
    #endregion
    public int GetNextHotBarSlot()
    {
        HashSet<int> occupied = new();
        foreach (PlantData data in plants.Keys)
        {
            if (data.location == Location.hotBar)
                occupied.Add(data.HotBarSlot);
        }
        foreach (PlantData data in seeds.Keys)
        {
            if (data.seeds.location == Location.hotBar)
                occupied.Add(data.seeds.HotBarSlot);
        }
        List<int> empties = TileUpdater.instance.GetEmptySlots();
        foreach (int noTool in empties)
        {
            if (!occupied.Contains(noTool))
            {
                return noTool;
            }
        }
        return -1;
    }
    public bool EmptyInv()
    {
        foreach (var kvp in plants)
        {
            if (kvp.Value != 0)
                return false;
        }
        foreach (var kvp in seeds)
        {
            if (kvp.Value != 0)
                return false;
        }
        return true;
    }
    #region Movement
    public void MoveSeedToHotBar(PlantData data)
    {
        if (data.seeds.location == Location.hotBar)
            return;
        int position = GetNextHotBarSlot();
        if (position == -1)
            return;
        data.seeds.location = Location.hotBar;
        data.seeds.HotBarSlot = position;
        TileUpdater.instance.barslots[position].function = Function.Seeds;
        TileUpdater.instance.barslots[position].data = data;
        TileUpdater.instance.barslots[position].sprite = data.seeds.seedinventorySprite;
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    public void MovePlantToHotBar(PlantData data)
    {
        if (data.location == Location.hotBar)
            return;
        int position = data.HotBarSlot;
        if (data.HotBarSlot == -1)
            position = GetNextHotBarSlot();
        if (position == -1)
            return;
        data.location = Location.hotBar;
        data.HotBarSlot = position;
        TileUpdater.instance.barslots[position].function = Function.Plant;
        TileUpdater.instance.barslots[position].data = data;
        TileUpdater.instance.barslots[position].sprite = data.inventorySprite;
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    public void MoveSeedToInv(PlantData data)
    {
        int slotIndex = data.seeds.HotBarSlot;
        data.seeds.location = Location.Inventory;
        data.seeds.HotBarSlot = -1;
        if (slotIndex >= 0 && slotIndex < TileUpdater.instance.barslots.Count)
            TileUpdater.instance.barslots[slotIndex].ClearSlot();
        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }

    public void MovePlantToInv(PlantData data)
    {
        int slotIndex = data.HotBarSlot;
        data.location = Location.Inventory;
        data.HotBarSlot = -1;

        if (slotIndex >= 0 && slotIndex < TileUpdater.instance.barslots.Count)
            TileUpdater.instance.barslots[slotIndex].ClearSlot();

        TileUpdater.instance.DrawHotBar();
        InitialiseInv();
    }
    #endregion
    #region SaveSystem
    public PlantData GetPlantById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (plantLookup == null)
        {
            plantLookup = new Dictionary<string, PlantData>();
            foreach (var plant in allPlants)
            {
                if (plant != null && !plantLookup.ContainsKey(plant.name))
                    plantLookup[plant.name] = plant;
            }
        }
        if (plantLookup.TryGetValue(id, out PlantData found))
            return found;
        if (id.StartsWith("["))
            return ExperimentManager.instance.GetPlantFromToken(id);
        string[] plantsSplit = id.Split("|");
        if (plantsSplit.Length == 2)
        {
            List<PlantData> plantDatas = new List<PlantData>();
            foreach (PlantData plant in allPlants)
            {
                if (plantsSplit.Contains(plant.plantName))
                    plantDatas.Add(plant);
            }
            if (plantDatas.Count == 2)
            {
                Recipe foundRecipe = ExperimentManager.instance.MakeProcRecipe(plantDatas[0], plantDatas[1]);
                if (foundRecipe != null)
                {
                    PlantData varient = ProcCrop.instance.GetOrCreateVarient(foundRecipe);
                    if (varient != null && !plantLookup.ContainsKey(id))
                        plantLookup[id] = varient;
                    return varient;
                }
            }
        }
        return null;
    }
    public string GetId(PlantData data)
    {
        foreach (PlantData plant in allPlants)
        {
            if (plant == data)
                return plant.name;
        }
        if (data.parentPlantA != null && data.parentPlantB != null)
            return ExperimentManager.instance.GetPlantToken(data);
        return data.name;
    }
    public List<InventorySlotSave> ExportSaveSlots()
    {
        var list = new List<InventorySlotSave>();
        HashSet<(PlantData, bool)> exported = new();

        for (int i = 0; i < slotOrder.Count; i++)
        {
            var entry = slotOrder[i];
            if (entry.data == null) continue;

            int count = GetItemCount(entry);
            if (count <= 0) continue;

            int hbSlot = entry.isSeed
            ? (entry.data.seeds.location == Location.hotBar ? entry.data.seeds.HotBarSlot : -1)
            : (entry.data.location == Location.hotBar ? entry.data.HotBarSlot : -1);

            string itemKey = GetId(entry.data);
            list.Add(new InventorySlotSave
            {
                itemId = (entry.isSeed ? "seed:" : "plant:") + itemKey,
                count = count,
                slotIndex = i,
                hotbarSlot = hbSlot
            });
            exported.Add((entry.data, entry.isSeed));
        }
        foreach (var kvp in seeds)
        {   // check if it exists, if you have atleast one and not exported yet
            if (kvp.Key != null && kvp.Value > 0 && !exported.Contains((kvp.Key, true)))
            {
                int hbSlot = (kvp.Key.seeds.location == Location.hotBar) ? kvp.Key.seeds.HotBarSlot : -1;
                string itemKey = GetId(kvp.Key);
                list.Add(new InventorySlotSave
                {
                    itemId = "seed:" + itemKey,
                    count = kvp.Value,
                    slotIndex = -1,
                    hotbarSlot = hbSlot
                });
            }
        }
        foreach (var kvp in plants)
        {
            if (kvp.Key != null && kvp.Value > 0 && !exported.Contains((kvp.Key, false)))
            {
                int hbSlot = kvp.Key.location == Location.hotBar ? kvp.Key.HotBarSlot : -1;
                string itemKey = GetId(kvp.Key);
                list.Add(new InventorySlotSave
                {
                    itemId = "plant:" + itemKey,
                    count = kvp.Value,
                    slotIndex = -1,
                    hotbarSlot = hbSlot
                });
            }
        }
        return list;
    }
    public void LoadSaveSlots(List<InventorySlotSave> savedSlots)
    {
        seeds.Clear();
        plants.Clear();
        slotOrder.Clear();
        acquireOrder.Clear();
        acquireCounter = 0;
        ResetAllItemLocationsToInventory();

        int maxSlots = containerParent != null ? containerParent.childCount : 0;
        if (maxSlots > 0)
        {
            for (int i = 0; i < maxSlots; i++)
                slotOrder.Add(default);
        }
        if (savedSlots != null)
        {
            foreach (var slot in savedSlots)
            {
                if (string.IsNullOrEmpty(slot.itemId) || slot.count <= 0) continue;
                if (slot.itemId.StartsWith("seed:"))
                {
                    PlantData data = GetPlantById(slot.itemId.Substring(5));
                    if (data == null) continue;
                    seeds[data] = slot.count;
                    MarkAcquired(data, true);
                    if (data.seeds != null)
                    {
                        var barSlot = (slot.hotbarSlot >= 0 && slot.hotbarSlot < TileUpdater.instance.barslots.Count)
                        ? TileUpdater.instance.barslots[slot.hotbarSlot]
                        : null;

                        if (barSlot != null)
                        {
                            data.seeds.location = Location.hotBar;
                            data.seeds.HotBarSlot = slot.hotbarSlot;
                            barSlot.function = Function.Seeds;
                            barSlot.data = data;
                            barSlot.sprite = data.seeds.seedinventorySprite;
                        }
                        else
                        {
                            data.seeds.location = Location.Inventory;
                            data.seeds.HotBarSlot = -1;
                        }
                    }
                    if (slot.slotIndex >= 0 && slot.slotIndex < slotOrder.Count && slotOrder[slot.slotIndex].data == null)
                    {
                        slotOrder[slot.slotIndex] = new InventorySlotEntry(data, true);
                    }
                }
                else if (slot.itemId.StartsWith("plant:"))
                {
                    PlantData data = GetPlantById(slot.itemId.Substring(6));
                    if (data == null) continue;
                    plants[data] = slot.count;
                    MarkAcquired(data, false);
                    var barSlot = (slot.hotbarSlot >= 0 && slot.hotbarSlot < TileUpdater.instance.barslots.Count)
                        ? TileUpdater.instance.barslots[slot.hotbarSlot]
                        : null;

                    if (barSlot != null)
                    {
                        data.location = Location.hotBar;
                        data.HotBarSlot = slot.hotbarSlot;
                        barSlot.function = Function.Plant;
                        barSlot.data = data;
                        barSlot.sprite = data.inventorySprite;
                    }
                    else
                    {
                        data.location = Location.Inventory;
                        data.HotBarSlot = -1;
                    }
                    if (slot.slotIndex >= 0 && slot.slotIndex < slotOrder.Count && slotOrder[slot.slotIndex].data == null)
                    {
                        slotOrder[slot.slotIndex] = new InventorySlotEntry(data, false);
                    }

                }
            }
        }
        RefreshMoney();
        if (UIManager.instance.IsOpen(UIPanel.Inventory))
            InitialiseInv();
        else
        {
            SyncOrder();
            TileUpdater.instance.DrawHotBar();
        }
    }
    #endregion
}