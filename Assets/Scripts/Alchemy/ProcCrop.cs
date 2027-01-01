using System.Collections.Generic;
using UnityEngine;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class ProcCrop : MonoBehaviour
{
    public static ProcCrop instance;
    private Dictionary<string, PlantData> generatedCache = new();
    void Awake()
    {
        instance = this;
    }
    public PlantData GetOrCreateVarient(Recipe recipe)
    {
        PlantData source = recipe.basePlantvarient != null ? recipe.basePlantvarient : recipe.resultingSpecies;
        if (source == null) return null;

        string key = recipe.GetSaveId() + "_" + source.name + "_" + (int)recipe.varientModifier + "_" + recipe.IngredientA.name + "_" + recipe.IngredientB.name;
        if (generatedCache.TryGetValue(key, out PlantData cached) && cached != null)
            return cached;

        PlantData varient = ScriptableObject.Instantiate(source);
        varient.parentPlantA = recipe.IngredientA;
        varient.parentPlantB = recipe.IngredientB;
        varient.varientModifier = recipe.varientModifier;
        varient.basePlantData = source;
        varient.name = key;
        varient.HotBarSlot = -1;
        varient.location = Location.Inventory;
        if (varient.seeds != null)
        {
            SeedData seedClone = ScriptableObject.Instantiate(varient.seeds);
            seedClone.name = key + "_Seed";
            seedClone.HotBarSlot = -1;
            seedClone.location = Location.Inventory;
            varient.seeds = seedClone;
        }

        string prefix = string.IsNullOrWhiteSpace(recipe.VarientPrefix) ? "" : recipe.VarientPrefix + " ";
        Debug.Log("Proc" + prefix);
        Debug.Log("Proc" + source.plantName);
        varient.plantName = prefix + source.plantName;

        List<string> notes = new();
        var mods = recipe.varientModifier;

        if ((mods & VarientModifier.FastGrow) != 0 && varient.seeds != null)
        {
            varient.seeds.growthTime = Mathf.Max(1f, Mathf.Min(varient.seeds.growthTime - 0.2f, varient.seeds.growthTime * recipe.growthMultipler));
            notes.Add("faster growth");
        }
        if ((mods & VarientModifier.MoreYield) != 0)
        {
            int extra = Mathf.Max(1, recipe.bonusYield);
            varient.harvestYield += extra;
            notes.Add("+" + extra + " yield");
        }
        if ((mods & VarientModifier.MoreMoney) != 0)
        {
            PlantData root = source;
            while (root.basePlantData != null)
                root = root.basePlantData;
            varient.sellPrice = Mathf.Max(varient.sellPrice + 1, Mathf.CeilToInt(root.sellPrice * recipe.sellPriceMultiplier));
            notes.Add("higher value");
        }
        if ((mods & VarientModifier.LessWater) != 0 && varient.seeds != null)
        {
            varient.seeds.waterCost = Mathf.Max(0.1f, Mathf.Min(varient.seeds.waterCost - 0.4f, varient.seeds.waterCost * recipe.waterCostMultiplier));
            notes.Add("less water");
        }
        string modSummary = notes.Count > 0 ? " (" + string.Join(", ", notes) + ")" : "";
        varient.plantDetails = source.plantDetails + modSummary;
        varient.seeds.seedDetails = source.seeds.seedDetails + modSummary;

        generatedCache[key] = varient;
        return varient;
    }
}