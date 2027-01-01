using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;
using TMPro;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using System.Collections;
using Unity.VisualScripting.Antlr3.Runtime.Tree;
using UnityEngine.Rendering.PostProcessing;

[AutoStaticsCleanup]
public partial class ExperimentManager : MonoBehaviour
{
    public static ExperimentManager instance;

    public List<Recipe> allRecipes = new();

    public GameObject experimentPanel;
    public GameObject experimentWs;
    public GameObject recipeWs;

    public Button experimentTab;
    public Button recipeTab;
    public Image experimentTabImage;
    public Image recipeTabImage;
    public Sprite activeSprite;
    public Sprite inactiveSprite;
    public Button closeExperiment;

    public Transform pickerGridParent;
    public GameObject pickerSlotPrefab;

    public PlantData slotA;
    public PlantData slotB;
    public PlantData slotC;
    public Image slotAIcon;
    public Image SlotBIcon;
    public Image SlotCIcon;
    public Image slotAModIcon;
    public Image slotBModIcon;
    public Image slotCModIcon;
    public Button slotAButton;
    public Button slotBButton;
    public Button slotCButton;
    public Sprite unknownResultSprite;
    public TextMeshProUGUI feedbackText;
    public Button combineButton;
    public Sprite undiscoveredImage;
    public TextMeshProUGUI noRecipeText;
    public Transform recipeListParent;
    public GameObject recipeRowPrefab;
    public TMP_InputField searchbar;
    private HashSet<Recipe> unlockedRecipes = new();
    private Dictionary<Recipe, int> recipeAmounts = new();
    public float waterThreshold = 0.6f;
    public float growthTimeThreshokd = 0.5f;
    public float yieldThreshold = 0.01f; //If yield is different, it should always default to this
    public float moneyThreshold = 10;
    private readonly List<(GameObject row, string searchText)> searchRow = new();
    private string noRecipeDefaultText;
    private Coroutine feedbackCoroutine;
    void Awake()
    {
        instance = this;
    }
    private void OnDestroy()
    {
        InputManager.instance.ToggleExperiment -= ToggleExperiment;
    }
    void Start()
    {
        if (combineButton != null)
            combineButton.onClick.AddListener(TryCombine);

        if (closeExperiment != null)
            closeExperiment.onClick.AddListener(() => SetExperimentOpen(false));

        if (experimentTab != null)
            experimentTab.onClick.AddListener(() => SwitchSubTab(showRecipeBook: false));

        if (recipeTab != null)
            recipeTab.onClick.AddListener(() => SwitchSubTab(showRecipeBook: true));
        if (slotAButton != null)
            slotAButton.onClick.AddListener(() => ClearSlot(1));
        if (slotBButton != null)
            slotBButton.onClick.AddListener(() => ClearSlot(2));
        if (slotCButton != null)
            slotCButton.onClick.AddListener(() => ClearSlot(3));
        if (experimentPanel != null) experimentPanel.SetActive(false);

        InputManager.instance.ToggleExperiment += ToggleExperiment;
        noRecipeDefaultText = noRecipeText.text;
        searchbar.onValueChanged.AddListener(_ => OnSearchChanged());
        RefreshSlotsUI();
    }
    public void ToggleExperiment()
    {
        if (searchbar.isFocused) return;
        if (UIManager.instance.TogglePanel(UIPanel.Experiment))
        {
            SwitchSubTab(showRecipeBook: false);
            RebuildCropPicker();
            RefreshSlotsUI();
        }
        else
        {
            ClearAllSlots();
        }
    }
    public void SetExperimentOpen(bool open)
    {
        if (open)
        {
            if (!UIManager.instance.OpenPanel(UIPanel.Experiment))
                return;
            SwitchSubTab(showRecipeBook: false);
            RebuildCropPicker();
            RefreshSlotsUI();
        }
        else
        {
            ClearAllSlots();
            UIManager.instance.ClosePanel(UIPanel.Experiment);
        }
    }
    public void SwitchSubTab(bool showRecipeBook)
    {
        if (experimentWs != null)
            experimentWs.SetActive(!showRecipeBook);
        if (recipeWs != null)
            recipeWs.SetActive(showRecipeBook);
        if (experimentTabImage != null)
            experimentTabImage.sprite = showRecipeBook ? inactiveSprite : activeSprite;
        if (recipeTabImage != null)
            recipeTabImage.sprite = showRecipeBook ? activeSprite : inactiveSprite;

        if (showRecipeBook)
        {
            searchbar.SetTextWithoutNotify("");
            RebuildRecipeBook();
        }

        else
            RebuildCropPicker();
    }
    public void RebuildCropPicker()
    {
        for (int i = pickerGridParent.childCount - 1; i >= 0; i--)
        {
            GameObject oldChild = pickerGridParent.GetChild(i).gameObject;
            oldChild.SetActive(false);
            Destroy(oldChild);
        }

        Dictionary<PlantData, int> ownedPlants = Inventory.instance.GetAllPlants();
        int spawnedRows = 0;
        foreach (var kvp in ownedPlants.OrderBy(x => x.Key.basePlantData != null ? x.Key.basePlantData.plantName : x.Key.plantName))
        {
            PlantData plant = kvp.Key;
            int totalOwned = kvp.Value;
            if (plant == null || totalOwned <= 0)
                continue;

            int stagedCount = 0;
            if (slotA == plant) stagedCount++;
            if (slotB == plant) stagedCount++;

            int available = totalOwned - stagedCount;

            if (available <= 0)
                continue;
            spawnedRows += 1;
            GameObject slotrecObj = Instantiate(pickerSlotPrefab, pickerGridParent);
            InventoryItem itemUI = slotrecObj.GetComponentInChildren<InventoryItem>();
            if (itemUI != null)
            {
                itemUI.Sprite.sprite = plant.inventorySprite;
                itemUI.countText.text = available.ToString();
                itemUI.SetModifierIcon(Inventory.instance.GetModifierIcon(plant));
            }
            Button btn = slotrecObj.GetComponent<Button>();
            if (btn != null)
            {
                PlantData captureplant = plant;
                btn.onClick.AddListener(() => OnPickerCropClicked(captureplant));
            }
        }
        for (int i = spawnedRows; i < 30; i++)
        {
            GameObject slotrecObj = Instantiate(pickerSlotPrefab, pickerGridParent);
            Button btn = slotrecObj.GetComponent<Button>();
            InventoryItem itemUI = slotrecObj.GetComponentInChildren<InventoryItem>();
            if (itemUI != null)
            {
                itemUI.Sprite.color = Color.clear;
                itemUI.countText.text = "";
                itemUI.SetModifierIcon(null);
            }
        }

    }
    private void OnPickerCropClicked(PlantData plata)
    {
        if (slotA == null)
            slotA = plata;
        else if (slotB == null)
            slotB = plata;
        else
            slotB = plata;

        RefreshSlotsUI();
        RebuildCropPicker();
    }
    public void ClearSlot(int slot)
    {
        if (slot == 1)
            slotA = null;
        else if (slot == 2)
            slotB = null;
        else if (slot == 3)
            slotC = null;

        RefreshSlotsUI();
        RebuildCropPicker();
    }
    public void ClearAllSlots()
    {
        slotA = null;
        slotB = null;
        slotC = null;
        RefreshSlotsUI();
        RebuildCropPicker();
    }
    public void RefreshSlotsUI()
    {
        if (slotAIcon != null)
        {
            slotAIcon.enabled = slotA != null && slotA.inventorySprite != null;
            slotAIcon.color = slotAIcon.enabled ? Color.white : Color.clear;
            if (slotAIcon.enabled) slotAIcon.sprite = slotA.inventorySprite;
        }
        if (SlotBIcon != null)
        {
            SlotBIcon.enabled = slotB != null && slotB.inventorySprite != null;
            SlotBIcon.color = SlotBIcon.enabled ? Color.white : Color.clear;
            if (SlotBIcon.enabled) SlotBIcon.sprite = slotB.inventorySprite;
        }
        combineButton.interactable = slotA != null && slotB != null;

        //New logic, set to unknown if not discovered, set both slotcIcon and slotcModIcon corectly if in all recipes

        Sprite spriteSlot = SlotCIcon.sprite = combineButton.interactable ? unknownResultSprite : null;
        Sprite spriteMod = null;
        Color spriteColor = new Color(slotAIcon.color.r, slotAIcon.color.g, slotAIcon.color.b, 1f);
        foreach (Recipe recipe in unlockedRecipes)
        {
            if ((slotA == recipe.IngredientA && slotB == recipe.IngredientB) || (slotA == recipe.IngredientB && slotB == recipe.IngredientA))
            {
                PlantData result = recipe.resultType == ExperimentResultType.NewSpecies ? recipe.resultingSpecies : ProcCrop.instance.GetOrCreateVarient(recipe);
                if (result == null)
                    continue;
                spriteSlot = result.seeds.seedinventorySprite;
                spriteMod = Inventory.instance.GetModifierIcon(result);
                spriteColor.a = 0.8f;
                break;
            }
        }
        if (slotA == slotB && slotA != null)
        {
            PlantData result = slotA;
            if (result == null)
                return;
            spriteSlot = result.seeds.seedinventorySprite;
            spriteMod = Inventory.instance.GetModifierIcon(result);
            spriteColor.a = 0.8f;
        }
        SlotCIcon.sprite = spriteSlot;
        slotCModIcon.sprite = spriteMod;
        SlotCIcon.color = spriteColor;

        if (slotC != null) //If SlotC has plantData, always use that
        {
            SlotCIcon.sprite = slotC.seeds.seedinventorySprite;
            SlotCIcon.color = Color.white;
        }
        SlotCIcon.enabled = SlotCIcon.sprite != null;
        if (!SlotCIcon.enabled)
            SlotCIcon.color = Color.clear;
        slotCModIcon.enabled = slotCModIcon.sprite != null;
        slotCModIcon.color = slotCModIcon.enabled ? Color.white : Color.clear;
        SetSlotModifierIcon(slotAModIcon, slotA);
        SetSlotModifierIcon(slotBModIcon, slotB);
        if (slotC != null)
            SetSlotModifierIcon(slotCModIcon, slotC);
    }
    private void SetSlotModifierIcon(Image iconImage, PlantData data)
    {
        if (iconImage == null)
            return;

        Sprite icon = Inventory.instance.GetModifierIcon(data);
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.color = iconImage.enabled ? Color.white : Color.clear;
    }
    public void TryCombine()
    {
        if (slotA == null || slotB == null)
        {
            ShowFeedback("Select 2 crops to experiment :)");
            return;
        }
        int countA = Inventory.instance.TryGetPlant(slotA);
        int countB = (slotA == slotB) ? countA : Inventory.instance.TryGetPlant(slotB);

        bool hasEnough = (slotA == slotB) ? (countA >= 2) : (countA >= 1 && countB >= 1);
        if (!hasEnough)
        {
            ShowFeedback("You dont have enough in your inventory.. Get more!");
            slotA = null;
            slotB = null;
            RefreshSlotsUI();
            RebuildCropPicker();
            return;
        }
        PlantData usedA = slotA;
        PlantData usedB = slotB;
        if (usedA == usedB && TutorialManager.IsRunning)
        {
            ShowFeedback("This works in the main game, but not in the tutorial");
            return;
        }
        if (usedA == usedB)
        {
            ClearAllSlots();
            Inventory.instance.RemovePlant(usedA, 2);
            Inventory.instance.AddSeeds(usedA, 1);
            slotC = usedA;
            ShowFeedback("You got seeds of: " + slotC.plantName);
            RefreshSlotsUI();
            RebuildCropPicker();
            return;
        }
        Recipe matched = FindMatchingRecipe(usedA, usedB);

        if (matched == null)
            matched = MakeProcRecipe(usedA, usedB);

        if (matched == null)
        {
            ShowFeedback(GetHelpfulFailureFeedback(usedA, usedB));
            RefreshSlotsUI();
            RebuildCropPicker();
            return;
        }

        PlantData resultPlant = matched.resultType == ExperimentResultType.NewSpecies ? matched.resultingSpecies : ProcCrop.instance.GetOrCreateVarient(matched);

        if (resultPlant == null)
        {
            ShowFeedback("Uhh Dev f*cked up");
            RefreshSlotsUI();
            RebuildCropPicker();
            return;
        }

        ClearSlot(1);
        ClearSlot(2);
        Inventory.instance.RemovePlant(usedA, 1);
        Inventory.instance.RemovePlant(usedB, 1);
        Inventory.instance.AddSeeds(resultPlant, matched.craftOutputAmount);
        bool isNewRecipe = unlockedRecipes.Add(matched);
        if (slotC != null) ClearSlot(3);

        slotC = resultPlant;

        string Label = matched.resultType == ExperimentResultType.NewSpecies ? "New Species" : "New Type";
        ShowFeedback(isNewRecipe ? "Success! Unlocked " + Label + ": " + resultPlant.plantName : "Combined again into " + resultPlant.plantName);
        Debug.Log(resultPlant.plantName);
        RefreshSlotsUI();
        RebuildCropPicker();
        if (isNewRecipe)
        {
            GoalManager.instance.Report(GoalStat.ExperimentsCompleted);
        }
    }
    private Recipe FindMatchingRecipe(PlantData a, PlantData b)
    {
        while (a.basePlantData != null)
        {
            a = a.basePlantData;
        }
        while (b.basePlantData != null)
        {
            b = b.basePlantData;
        }
        foreach (Recipe recipe in allRecipes)
        {
            if (recipe != null && recipe.Matches(a, b))
                return recipe;
        }
        return null;
    }
    private bool CloseRecipeExists(PlantData a, PlantData b)
    {
        foreach (Recipe recipe in allRecipes)
        {
            if (recipe != null && recipe.halfMatches(a, b))
                return true;
        }
        return false;
    }
    public Recipe MakeProcRecipe(PlantData plantA, PlantData plantB)
    {
        if (plantA == plantB) return null;
        foreach (Recipe existing in unlockedRecipes)
        {
            if (existing == null || allRecipes.Contains(existing))
                continue;
            if ((existing.IngredientA == plantA && existing.IngredientB == plantB) ||
                existing.IngredientA == plantB && existing.IngredientB == plantA)
                return existing;
        }
        Recipe madeRecipe = ScriptableObject.CreateInstance<Recipe>();
        madeRecipe.resultType = ExperimentResultType.NewTypeVarient;

        madeRecipe.IngredientA = plantA;
        madeRecipe.IngredientB = plantB;

        madeRecipe.craftCropCostA = 1;
        madeRecipe.craftCostCostB = 1;
        madeRecipe.craftOutputAmount = 1;

        float waterValue = Mathf.Abs(plantA.seeds.waterCost - plantB.seeds.waterCost);
        float yieldValue = Mathf.Abs(plantA.harvestYield - plantB.harvestYield);
        float moneyValue = Mathf.Abs(plantA.sellPrice - plantB.sellPrice);
        float growValue = Mathf.Abs(plantA.seeds.growthTime - plantB.seeds.growthTime);

        waterValue /= waterThreshold;
        yieldValue /= yieldThreshold;
        moneyValue /= moneyThreshold;
        growValue /= growthTimeThreshokd;

        //Now I have 4 floats and i need to determine which one is the highest.

        string modifier;
        float highestValue = Mathf.Max(waterValue, yieldValue, moneyValue, growValue);
        if (highestValue == waterValue)
            modifier = "water";
        else if (highestValue == yieldValue)
            modifier = "yield";
        else if (highestValue == moneyValue)
            modifier = "money";
        else
            modifier = "grow";

        // switch (modifier)
        // {
        //     case "water":
        //         madeRecipe.basePlantvarient = plantA.seeds.waterCost < plantB.seeds.waterCost ? plantB : plantA;
        //         madeRecipe.recipeName = "Water rich " + madeRecipe.basePlantvarient.plantName;
        //         madeRecipe.varientModifier = VarientModifier.LessWater;
        //         madeRecipe.waterCostMultiplier = 0.75f;
        //         break;
        //     case "yield":
        //         madeRecipe.basePlantvarient = plantA.harvestYield > plantB.harvestYield ? plantB : plantA;
        //         madeRecipe.recipeName = "High yield " + madeRecipe.basePlantvarient.plantName;
        //         madeRecipe.varientModifier = VarientModifier.MoreYield;
        //         madeRecipe.bonusYield = Random.Range(0, 2) == 0 ? 1 : 2;
        //         break;
        //     case "money":
        //         madeRecipe.basePlantvarient = plantA.sellPrice > plantB.sellPrice ? plantB : plantA;
        //         madeRecipe.recipeName = "More expensive " + madeRecipe.basePlantvarient.plantName;
        //         madeRecipe.varientModifier = VarientModifier.MoreMoney;
        //         madeRecipe.sellPriceMultiplier = 1.45f;
        //         break;
        //     case "grow":
        //         madeRecipe.basePlantvarient = plantA.seeds.growthTime < plantB.seeds.growthTime ? plantB : plantA;
        //         madeRecipe.recipeName = "Fast growing " + madeRecipe.basePlantvarient.plantName;
        //         madeRecipe.varientModifier = VarientModifier.FastGrow;
        //         madeRecipe.growthMultipler = 0.75f;
        //         break;
        // }

        //Different approach, instead give the other plant the better quality
        switch (modifier)
        {
            case "water":
                madeRecipe.basePlantvarient = plantA.seeds.waterCost > plantB.seeds.waterCost ? plantB : plantA;
                madeRecipe.recipeName = "Water rich " + madeRecipe.basePlantvarient.plantName;
                madeRecipe.varientModifier = VarientModifier.LessWater;
                madeRecipe.VarientPrefix = "Efficient";
                madeRecipe.waterCostMultiplier = plantA.seeds.waterCost < plantB.seeds.waterCost
                ? plantA.seeds.waterCost / plantB.seeds.waterCost
                : plantB.seeds.waterCost / plantA.seeds.waterCost; //10, 5 should be 0.5
                break;
            case "yield":
                madeRecipe.basePlantvarient = plantA.harvestYield > plantB.harvestYield ? plantB : plantA;
                madeRecipe.recipeName = "High yield " + madeRecipe.basePlantvarient.plantName;
                madeRecipe.varientModifier = VarientModifier.MoreYield;
                madeRecipe.VarientPrefix = "Bountiful";
                madeRecipe.bonusYield = plantA.harvestYield < plantB.harvestYield
               ? plantB.harvestYield - plantA.harvestYield
               : plantA.harvestYield - plantB.harvestYield;
                break;
            case "money":
                madeRecipe.basePlantvarient = plantA.sellPrice < plantB.sellPrice ? plantB : plantA;
                madeRecipe.recipeName = "More expensive " + madeRecipe.basePlantvarient.plantName;
                madeRecipe.varientModifier = VarientModifier.MoreMoney;
                madeRecipe.VarientPrefix = "Expensive";
                float ratio = (float)Mathf.Max(plantA.sellPrice, plantB.sellPrice) / Mathf.Max(1, Mathf.Min(plantA.sellPrice, plantB.sellPrice));

                madeRecipe.sellPriceMultiplier = Mathf.Clamp(1f + (ratio - 1f) * 0.25f, 1.10f, 1.35f);
                break;
            case "grow":
                madeRecipe.basePlantvarient = plantA.seeds.growthTime > plantB.seeds.growthTime ? plantA : plantB;
                madeRecipe.recipeName = "Fast growing " + madeRecipe.basePlantvarient.plantName;
                madeRecipe.varientModifier = VarientModifier.FastGrow;
                madeRecipe.VarientPrefix = "Swift";
                madeRecipe.growthMultipler = plantA.seeds.growthTime > plantB.seeds.growthTime
                ? plantB.seeds.growthTime / plantA.seeds.growthTime
                : plantA.seeds.growthTime / plantB.seeds.growthTime; //example plant has 2 and 1, should be 1,5
                break;
        }

        return madeRecipe;
    }
    private string GetHelpfulFailureFeedback(PlantData a, PlantData b)
    {
        if (a == b)
            return "This is on my TODO, but you cannot combine the same crop!";
        return "These plants didnt combine into anything, try more!";
    }
    public bool CraftFromRecipeBook(Recipe recipe, int amount = 1)
    {
        if (recipe == null || !unlockedRecipes.Contains(recipe))
            return false;
        if (recipe.IngredientA != null && Inventory.instance.TryGetPlant(recipe.IngredientA) < recipe.craftCropCostA * amount)
            return false;
        if (recipe.IngredientB != null && Inventory.instance.TryGetPlant(recipe.IngredientB) < recipe.craftCostCostB * amount)
            return false;
        PlantData output = recipe.resultType == ExperimentResultType.NewSpecies ? recipe.resultingSpecies : ProcCrop.instance.GetOrCreateVarient(recipe);

        if (output == null) return false;

        if (recipe.IngredientA != null && recipe.craftCropCostA > 0)
            Inventory.instance.RemovePlant(recipe.IngredientA, recipe.craftCropCostA * amount);
        if (recipe.IngredientB != null && recipe.craftCostCostB > 0)
            Inventory.instance.RemovePlant(recipe.IngredientB, recipe.craftCostCostB * amount);

        Inventory.instance.AddSeeds(output, Mathf.Max(1, recipe.craftOutputAmount * amount));
        return true;
    }
    public void RebuildRecipeBook()
    {
        if (recipeListParent == null || recipeRowPrefab == null)
            return;
        ClearAllSlots();
        searchRow.Clear();
        for (int i = recipeListParent.childCount - 1; i >= 0; i--)
        {
            GameObject oldRow = recipeListParent.GetChild(i).gameObject;
            Destroy(recipeListParent.GetChild(i).gameObject);
        }
        bool hasrecipes = false;
        foreach (Recipe recipe in unlockedRecipes.OrderBy(r => r.resultType == ExperimentResultType.NewSpecies ? 0 : 1).ThenBy(recipeListParent => recipeListParent.resultingSpecies != null ? recipeListParent.resultingSpecies.plantName : recipeListParent.recipeName))
        {
            hasrecipes = true;
            GameObject rowObj = Instantiate(recipeRowPrefab, recipeListParent);
            RecipeRow row = rowObj.GetComponent<RecipeRow>();

            if (row.btn != null)
            {
                Recipe captured = recipe;
                row.btn.interactable =
                (recipe.IngredientA == null || Inventory.instance.TryGetPlant(recipe.IngredientA) >= recipe.craftCropCostA) &&
                (recipe.IngredientB == null || Inventory.instance.TryGetPlant(recipe.IngredientB) >= recipe.craftCostCostB);
                row.btn.onClick.AddListener(() =>
                {
                    recipeAmounts[captured] = row.amount;
                    CraftFromRecipeBook(captured, row.amount);
                    RebuildRecipeBook();
                });
                row.btn.enabled = true;
            }

            row.ReMakeDescription(recipe);

            if (recipeAmounts.TryGetValue(recipe, out int savedAmount))
                row.SetAmount(savedAmount);

            PlantData result = recipe.resultType == ExperimentResultType.NewSpecies ? recipe.resultingSpecies : ProcCrop.instance.GetOrCreateVarient(recipe);

            row.titleText.text = result.plantName;

            row.image.sprite = result.seeds.seedinventorySprite;
            searchRow.Add((rowObj, BuildSearchText(recipe, result)));
        }
        if (!hasrecipes)
        {
            GameObject rowObj = Instantiate(recipeRowPrefab, recipeListParent);
            RecipeRow row = rowObj.GetComponent<RecipeRow>();

            row.titleText.text = "??? (Undiscovered)";
            row.recipeText.text = "Discover a recipe in the experiment tab!";

            row.image.sprite = undiscoveredImage;
            noRecipeText.gameObject.SetActive(true);
            if (row.btn != null)
            {
                row.btn.interactable = false;
            }
        }
        else
        {
            noRecipeText.gameObject.SetActive(false);
        }

        FilterRecipeRows();
    }
    private void ShowFeedback(string message)
    {
        if (feedbackCoroutine != null)
            StopCoroutine(feedbackCoroutine);
        feedbackCoroutine = StartCoroutine(SetFeedback(message));
    }
    private IEnumerator SetFeedback(string message)
    {
        float charDelay = 0.01f;
        float displayTime = 3f;

        while (feedbackText.text.Length > 0)
        {
            feedbackText.text = feedbackText.text[..^1];
            yield return new WaitForSecondsRealtime(charDelay);
        }
        foreach (char c in message)
        {
            feedbackText.text += c;
            yield return new WaitForSecondsRealtime(charDelay);
        }

        yield return new WaitForSecondsRealtime(displayTime);

        while (feedbackText.text.Length > 0)
        {
            feedbackText.text = feedbackText.text[..^1];
            yield return new WaitForSecondsRealtime(charDelay);
        }
    }
    #region Search
    private string BuildSearchText(Recipe recipe, PlantData result)
    {
        string type = recipe.resultType == ExperimentResultType.NewSpecies ? "new species" : "new type";
        string IngredientA = recipe.IngredientA.plantName;
        string IngredientB = recipe.IngredientB.plantName;

        return string.Join(" ", result.plantName, recipe.recipeName, IngredientA, IngredientB, type).ToLowerInvariant();
    }
    private void OnSearchChanged()
    {
        FilterRecipeRows();

        ScrollRect scroll = recipeListParent.GetComponentInParent<ScrollRect>();
        scroll.verticalNormalizedPosition = 1f;
    }
    private void FilterRecipeRows()
    {
        string query = searchbar.text.Trim();
        string[] words = query.ToLowerInvariant().Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        int visible = 0;

        foreach (var (row, searchText) in searchRow)
        {
            bool match = words.All(word => searchText.Contains(word));
            row.SetActive(match);
            if (match) visible++;
        }
        if (noRecipeText != null)
        {
            noRecipeText.text = searchRow.Count > 0 && visible == 0 ? $"No recipes match \"{query}\"" : noRecipeDefaultText;
            noRecipeText.gameObject.SetActive(visible == 0);
        }
    }
    #endregion
    #region SaveSystem
    public List<string> GetUnlockedRecipeIds()
    {
        List<string> ids = new();
        foreach (Recipe recipe in unlockedRecipes)
        {
            if (recipe == null)
                continue;
            if (allRecipes.Contains(recipe))
                ids.Add(recipe.GetSaveId());
            else
            {
                ids.Add(GetPlantToken(recipe.IngredientA) + "|" + GetPlantToken(recipe.IngredientB));
            }
        }
        return ids;
    }
    public string GetPlantToken(PlantData plant)
    {
        if (plant.basePlantData == null)
            return plant.plantName;
        return "[" + GetPlantToken(plant.parentPlantA) + "|" + GetPlantToken(plant.parentPlantB) + "]";
    }
    public void LoadUnlockedRecipeIds(List<string> savedIds)
    {
        unlockedRecipes.Clear();
        if (savedIds == null) return;

        Dictionary<string, Recipe> lookup = new();
        foreach (Recipe recipe in allRecipes)
        {
            if (recipe == null) continue;
            string id = recipe.GetSaveId();
            if (!lookup.ContainsKey(id))
            {
                lookup[id] = recipe;
            }
        }
        foreach (string id in savedIds)
        {
            if (string.IsNullOrEmpty(id))
                continue;
            if (!lookup.TryGetValue(id, out Recipe recipe))
                recipe = LoadProcRecipe(id);
            if (recipe == null)
            {
                Debug.LogWarning("Could no laod recipe: " + id);
                continue;
            }
            unlockedRecipes.Add(recipe);
            if (recipe.resultType != ExperimentResultType.NewSpecies)
                ProcCrop.instance.GetOrCreateVarient(recipe);
        }
    }
    private Recipe LoadProcRecipe(string id)
    {
        int depth = 0;
        for (int i = 0; i < id.Length; i++)
        {
            if (id[i] == '[') depth++;
            else if (id[i] == ']') depth--;
            else if (id[i] == '|' && depth == 0)
            {
                PlantData a = GetPlantFromToken(id.Substring(0, i));
                PlantData b = GetPlantFromToken(id.Substring(i + 1));
                if (a == null || b == null)
                    return null;
                return FindMatchingRecipe(a, b) ?? MakeProcRecipe(a, b);
            }
        }
        return null;
    }
    public PlantData GetPlantFromToken(string token)
    {
        if (!token.StartsWith("["))
            return Inventory.instance.allPlants.FirstOrDefault(p => p.plantName == token);
        Recipe recipe = LoadProcRecipe(token.Substring(1, token.Length - 2));
        if (recipe == null) return null;
        return recipe.resultType == ExperimentResultType.NewSpecies ? recipe.resultingSpecies : ProcCrop.instance.GetOrCreateVarient(recipe);
    }
    #endregion
}