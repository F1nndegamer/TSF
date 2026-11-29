using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using UnityEditor.Build;
using UnityEngine;

public class Coordinator : MonoBehaviour
{
    public static Coordinator instance;

    public List<Recipe> allRecipe = new();
    private HashSet<Recipe> unlockedRecipes = new();
    void Awake()
    {
        instance = this;
    }
    private void Start() {
        LoadGameIfExists();
    }
    public void LoadGameIfExists()
    {
        if(!SaveSystem.TryLoad(out SaveData loaded))
            return;
        
        GameManager.Money = loaded.money;

        Inventory.instance.LoadSaveSlots(loaded.inventory);
        TileManager.instance.LoadTIleSaves(loaded.tiles);
        Journal.instance.LoadDiscoveredIds(loaded.discoveredCropIds);
        LoadUnlockedRecipeIds(loaded.unlockedRecipeIds);
    }
    public List<string> GetUnlockedRecipeIds()
    {
        List<string> ids = new();
        foreach(Recipe recipe in unlockedRecipes)
        {
            if(recipe != null)
                ids.Add(recipe.GetSaveId());
        }
        return ids;
    }
    public void LoadUnlockedRecipeIds(List<string> savedIds)
    {
        unlockedRecipes.Clear();
        if(savedIds == null) return;

        Dictionary<string, Recipe> lookup = new();
        foreach(Recipe recipe in allRecipe)
        {
            if(recipe == null) continue;
            string id = recipe.GetSaveId();
            if(!lookup.ContainsKey(id))
                lookup[id] = recipe;
        }
        foreach(string id in savedIds)
        {
            if(!string.IsNullOrEmpty(id) && lookup.TryGetValue(id, out Recipe recipe))
                unlockedRecipes.Add(recipe);
        }
    }
    public void UnlockRecipe(Recipe recipe)
    {
        if(recipe != null)
            unlockedRecipes.Add(recipe);
    }
    public bool IsRecipeUnlocked(Recipe recipe)
    {
        return recipe != null && unlockedRecipes.Contains(recipe);
    }
}