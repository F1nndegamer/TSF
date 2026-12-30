using System.Collections.Generic;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class Journal : MonoBehaviour
{
    public static Journal instance;

    public List<PlantData> allCrops = new();

    public GameObject journalPanel;
    public Transform gridParent;
    public GameObject journalSlotPrefab;
    public TextMeshProUGUI progressText;
    public Button closeButton;

    public Sprite normalSlotSprite;
    public Sprite selectedSlotSprite;

    public Image previewIcon;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI descriptionText;

    public GameObject discoveryPopup;
    public Image popupIcon;
    public TextMeshProUGUI popupText;

    private HashSet<PlantData> discoveredCrops = new();
    private PlantData selectedCrop;
    private Animator PopUpanimator;
    private Coroutine current;
    private List<PlantData> queue = new List<PlantData>();
    void Awake()
    {
        instance = this;
        PopUpanimator = discoveryPopup.GetComponent<Animator>();
    }
    void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(() => SetJournalOpen(false));
        if (discoveryPopup != null)
            discoveryPopup.SetActive(false);

        InputManager.instance.ToggleJournal += ToggleJournal;
    }
    private void OnDestroy()
    {
        InputManager.instance.ToggleJournal -= ToggleJournal;
    }
    public void ToggleJournal()
    {
        if (UIManager.instance.TogglePanel(UIPanel.Journal))
        {
            if (selectedCrop == null && allCrops.Count > 0)
                selectedCrop = allCrops[0];
            RefreshJournalUI();
        }
    }
    public void SetJournalOpen(bool open)
    {
        if (open)
        {
            if (!UIManager.instance.OpenPanel(UIPanel.Journal))
                return;
            if (selectedCrop == null && allCrops.Count > 0)
                selectedCrop = allCrops[0];
            RefreshJournalUI();
        }
        else
        {
            UIManager.instance.ClosePanel(UIPanel.Journal);
        }
    }
    public bool isDiscovered(PlantData data)
    {
        while (data.basePlantData != null)
            data = data.basePlantData;
        return data != null && discoveredCrops.Contains(data);
    }
    public void DiscoverCrop(PlantData plata, bool showPopup = true)
    {
        while (plata.basePlantData != null)
            plata = plata.basePlantData;

        if (plata == null || discoveredCrops.Contains(plata))
            return;

        discoveredCrops.Add(plata);
        if (plata.plantName == "Awenbloom")
            GoalManager.instance.ReportCustoms("secret_gardener");
        GoalManager.instance.Report(GoalStat.PlantsDiscovered, 1);
        if (showPopup && discoveryPopup != null)
        {
            queue.Add(plata);
            if (current == null)
                current = StartCoroutine(ShowDiscovery());
        }
        if (UIManager.instance.IsOpen(UIPanel.Journal))
        {
            RefreshJournalUI();
        }
    }
    private System.Collections.IEnumerator ShowDiscovery()
    {
        while (queue.Count > 0)
        {
            PlantData data = queue[0];
            queue.RemoveAt(0);
            discoveryPopup.SetActive(true);
            PopUpanimator.SetBool("Pop-Down", false);
            if (popupIcon != null) popupIcon.sprite = data.inventorySprite;
            if (popupText != null) popupText.text = "New Entry: " + data.plantName;

            yield return new WaitForSeconds(3f);
            PopUpanimator.SetBool("Pop-Down", true);
            yield return new WaitForSeconds(0.5f);
            discoveryPopup.SetActive(false);
        }
        current = null;
    }
    public void RefreshJournalUI()
    {
        foreach (Transform child in gridParent)
        {
            Destroy(child.gameObject);
        }
        if (progressText != null)
            progressText.text = discoveredCrops.Count + "/" + allCrops.Count;
        foreach (PlantData crop in allCrops)
        {
            GameObject slotObj = Instantiate(journalSlotPrefab, gridParent);
            JournalSlot slot = slotObj.GetComponent<JournalSlot>();
            bool unlocked = isDiscovered(crop);
            bool isSelected = (crop == selectedCrop);

            slot.Setup(crop, unlocked, isSelected, normalSlotSprite, selectedSlotSprite, () =>
            {
                selectedCrop = crop;
                RefreshJournalUI();
            });
        }
        RefreshdetailPane();
    }
    private void RefreshdetailPane()
    {
        if (selectedCrop == null)
            return;

        bool unlocked = isDiscovered(selectedCrop);

        previewIcon.enabled = true;
        previewIcon.sprite = selectedCrop.inventorySprite;
        if (unlocked)
        {
            previewIcon.color = Color.white;
            titleText.text = selectedCrop.plantName;
            float growTime = selectedCrop.seeds != null ? selectedCrop.seeds.growthTime : 0f;
            statsText.text = "Grow: " + growTime + "s   |   Yield: x" + selectedCrop.harvestYield + "   |   Sell: " + selectedCrop.sellPrice + "g";
            descriptionText.text = selectedCrop.plantDetails;
        }
        else
        {
            previewIcon.color = new Color(0.18f, 0.11f, 0.08f, 0.85f);
            titleText.text = "???";
            statsText.text = "Grow: ??? | Yield: ???";
            descriptionText.text = selectedCrop.journalHint;
        }
        ;
    }
    public PlantData GetNextUndiscovered()
    {
        foreach(PlantData data in allCrops)
        {
            if(!isDiscovered(data))
                return data;
        }
        return null;
    }
    #region SaveSystem
    private PlantData GetCropById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (PlantData crop in allCrops)
        {
            if (crop != null && crop.name == id)
                return crop;
        }
        return null;
    }
    public List<string> GetDiscoveredIds()
    {
        List<string> ids = new();
        foreach (PlantData crop in discoveredCrops)
        {
            if (crop != null)
                ids.Add(crop.name);
        }
        return ids;
    }
    public void LoadDiscoveredIds(List<string> savedIds)
    {
        discoveredCrops.Clear();
        if (savedIds != null)
        {
            foreach (string id in savedIds)
            {
                PlantData crop = GetCropById(id);
                if (crop != null)
                    DiscoverCrop(crop, showPopup: false);
            }
        }
        if (UIManager.instance.IsOpen(UIPanel.Journal))
            RefreshJournalUI();
    }
    #endregion
}