using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using Unity.VectorGraphics;
using UnityEngine.SceneManagement;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class Coordinator : MonoBehaviour
{
    public static Coordinator instance;
    [SerializeField] private float autoSaveInterval = 30f;
    public int StartMoney = 20;
    private float autoSaveTimer;
    void Awake()
    {
        instance = this;
    }
    void Update()
    {
        if (TutorialManager.IsRunning) return;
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
            GameManager.Money = StartMoney;
            Inventory.instance.RefreshMoney();
            GoalManager.instance.SyncMoney();
            return;
        }
        GoalManager.instance.BeginLoad();
        GameManager.Money = loaded.money;
        Inventory.instance.RefreshMoney();
        ExperimentManager.instance.LoadUnlockedRecipeIds(loaded.unlockedRecipeIds);
        TileManager.instance.LoadTIleSaves(loaded.tiles);
        Journal.instance.LoadDiscoveredIds(loaded.discoveredCropIds);
        Inventory.instance.LoadSaveSlots(loaded.inventory);
        TileManager.instance.SetAllowed(loaded.allowedTiles);
        GoalManager.instance.LoadSave(loaded.goals);
    }
    public void AutoSave()
    {
        if (TutorialManager.IsRunning) return;
        SaveData data = new SaveData
        {
            money = GameManager.Money,
            inventory = Inventory.instance.ExportSaveSlots(),
            tiles = TileManager.instance.ExportTileSaves(),
            discoveredCropIds = Journal.instance.GetDiscoveredIds(),
            unlockedRecipeIds = ExperimentManager.instance.GetUnlockedRecipeIds(),
            allowedTiles = TileManager.instance.GetAllowed(),
            goals = GoalManager.instance.ExportSave(),
        };
        SaveSystem.Save(data);
    }
    public void ResetAndRestart()
    {
        autoSaveTimer = 0f;

        SaveSystem.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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