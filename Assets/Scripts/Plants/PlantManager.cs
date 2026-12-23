using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Tilemaps;

using Unity.Scripting.LifecycleManagement;
using System.Data.Common;

[AutoStaticsCleanup]
public partial class PlantManager : MonoBehaviour
{
    public static PlantManager instance;
    public Tilemap plantTileMap;
    private Dictionary<Vector3Int, PlantInstance> plants = new();
    public bool debugPlants;

    void Awake()
    {
        instance = this;
    }
    private void Update()
    {
        UpdateGrowth();
    }
    public void HarvestPlant(Vector3Int position)
    {
        if (!plants.TryGetValue(position, out PlantInstance plant))
            return;
        if (!plant.IsFullyGrown())
            return;

        //Add Plants to inventor
        Inventory.instance.AddPlant(plant.data, plant.data.harvestYield);
        GoalManager.instance.Report(GoalStat.PlantsHarvested, 1);
        TileData tiledata = TileManager.instance.GetorCreateTile(position);
        if (tiledata != null)
            tiledata.hasCrop = false;
        plants.Remove(position);
        plantTileMap.SetTile(position, null);
        TileManager.instance.RemoveAlarmTile(position);
    }
    public bool SpawnPlant(Vector3Int position, PlantData data)
    {
        //So I have position, PlantData and TileData. tileData is important for the tile being watered etc, and that will go into the Plant.cs script.

        if (plants.ContainsKey(position))
            return false;
        if (data == null || data.seeds.growStages.Length == 0 || data.seeds.growStages == null)
            return false;
        if (data.seeds.growthTime <= 0)
            return false;
        if (UIManager.instance.HasOpenPanel())
            return false;
        if (Inventory.instance.TryGetSeeds(data) > 0)
        {
            Inventory.instance.RemoveSeeds(data, 1);
        }
        else
        {
            return false;
        }
        PlantInstance plant = new PlantInstance(data);
        plants.Add(position, plant);
        plantTileMap.SetTile(position, data.seeds.growStages[0]);
        return true;
    }

    private void UpdateGrowth()
    {
        foreach (var pair in plants)
        {
            Vector3Int position = pair.Key;
            PlantInstance plant = pair.Value;
            if (plant.IsFullyGrown())
                continue;

            TileData tileData = TileManager.instance.GetorCreateTile(position);
            if (tileData == null)
                return;
            if (tileData.groundType != GroundType.Watered)
                continue;

            plant.growthProgress += Time.deltaTime;

            float growthTime = debugPlants ? 0.0001f : plant.data.seeds.growthTime;
            int newstage = Mathf.Clamp(Mathf.FloorToInt(plant.growthProgress / growthTime * plant.data.seeds.growStages.Length - 1), 0, plant.data.seeds.growStages.Length - 1);
            if (newstage != plant.currentStage)
            {
                float water = plant.data.seeds.waterCost / plant.data.seeds.growStages.Length; ;
                TileManager.instance.UnWaterTile(position, water);
                plant.currentStage = newstage;
                plantTileMap.SetTile(position, plant.data.seeds.growStages[newstage]);
            }
            if (plant.IsFullyGrown())
            {
                TileManager.instance.AlarmTile(position);
            }
        }
    }

    public PlantInstance GetPlant(Vector3Int position)
    {
        plants.TryGetValue(position, out PlantInstance plant);
        return plant;
    }
    #region SaveSystem
    public void ClearAllPlants()
    {
        foreach (var pos in plants.Keys)
        {
            plantTileMap.SetTile(pos, TileManager.instance.grassTile);
            TileManager.instance.RemoveAlarmTile(pos);
        }
        plants.Clear();
    }
    public bool RestorePlant(Vector3Int position, PlantData data, float savedProgress)
    {
        if (data == null || data.seeds == null || data.seeds.growStages == null || data.seeds.growStages.Length == 0)
            return false;
        PlantInstance plant = new PlantInstance(data)
        {
            growthProgress = Mathf.Max(0f, savedProgress)
        };

        int stageCount = data.seeds.growStages.Length;
        int stage = data.seeds.growthTime > 0f
            ? Mathf.Clamp(Mathf.FloorToInt((plant.growthProgress / data.seeds.growthTime) * stageCount), 0, stageCount - 1)
            : 0;

        plant.currentStage = stage;
        plants[position] = plant;
        plantTileMap.SetTile(position, data.seeds.growStages[stage]);

        if (plant.IsFullyGrown())
            TileManager.instance.AlarmTile(position);

        return true;
    }
    #endregion
}
