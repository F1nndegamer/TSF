using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using Unity.VectorGraphics;
using UnityEngine.SceneManagement;

public class Coordinator : MonoBehaviour
{
    public static Coordinator instance;

    public List<Recipe> allRecipe = new();
    private HashSet<Recipe> unlockedRecipes = new();
    [SerializeField] private float autoSaveInterval = 30f;
    private float autoSaveTimer;
    void Awake()
    {
        instance = this;
    }
    void Update()
    {
        autoSaveTimer += Time.unscaledDeltaTime;
        if (autoSaveTimer >= autoSaveInterval)
        {
            autoSaveTimer = 0f;
            AutoSave();
        }
    }
    private IEnumerator Start()
    {
        yield return null;
        LoadGameIfExists();
    }
    public void LoadGameIfExists()
    {
        if (!SaveSystem.TryLoad(out SaveData loaded))
        {
            GameManager.Money = 20;
            return;
        }
        GameManager.Money = loaded.money;

        Inventory.instance.LoadSaveSlots(loaded.inventory);
        TileManager.instance.LoadTIleSaves(loaded.tiles);
        Journal.instance.LoadDiscoveredIds(loaded.discoveredCropIds);
        LoadUnlockedRecipeIds(loaded.unlockedRecipeIds);
    }
    public List<string> GetUnlockedRecipeIds()
    {
        List<string> ids = new();
        foreach (Recipe recipe in unlockedRecipes)
        {
            if (recipe != null)
                ids.Add(recipe.GetSaveId());
        }
        return ids;
    }
    public void LoadUnlockedRecipeIds(List<string> savedIds)
    {
        unlockedRecipes.Clear();
        if (savedIds == null) return;

        Dictionary<string, Recipe> lookup = new();
        foreach (Recipe recipe in allRecipe)
        {
            if (recipe == null) continue;
            string id = recipe.GetSaveId();
            if (!lookup.ContainsKey(id))
                lookup[id] = recipe;
        }
        foreach (string id in savedIds)
        {
            if (!string.IsNullOrEmpty(id) && lookup.TryGetValue(id, out Recipe recipe))
                unlockedRecipes.Add(recipe);
        }
    }
    public void UnlockRecipe(Recipe recipe)
    {
        if (recipe != null)
            unlockedRecipes.Add(recipe);
    }
    public void AutoSave()
    {
        SaveData data = new SaveData
        {
            money = GameManager.Money,
            inventory = Inventory.instance.ExportSaveSlots(),
            tiles = TileManager.instance.ExportTileSaves(),
            discoveredCropIds = Journal.instance.GetDiscoveredIds(),
            unlockedRecipeIds = Coordinator.instance.GetUnlockedRecipeIds()
        };
        SaveSystem.Save(data);
    }
    public void ResetAndRestart()
    {
        autoSaveTimer = 0f;

        SaveSystem.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public bool IsRecipeUnlocked(Recipe recipe)
    {
        return recipe != null && unlockedRecipes.Contains(recipe);
    }
    void OnApplicationPause(bool pause)
    {
        if (pause)
            AutoSave();
    }
    void OnApplicationFocus(bool focus)
    {
        if (!focus)
            AutoSave();
    }
    void OnApplicationQuit()
    {
        AutoSave();
    }
}