using System.Collections.Generic;
using System.Data.Common;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class TileManager : MonoBehaviour
{
    public static TileManager instance;
    public Tilemap groundTilemap;
    public Tilemap grassTilemap;

    public Tilemap statusTileMap;
    private Dictionary<Vector3Int, TileData> tiles = new();

    //TileAssets
    public TileBase finishedTile;
    public TileBase grassTile;
    public TileBase tilledTile;
    public TileBase wateredTile;
    void Awake()
    {
        instance = this;
    }
    public TileData GetorCreateTile(Vector3Int position)
    {
        if (!tiles.TryGetValue(position, out TileData data))
        {
            data = new TileData(GroundType.Grass);
            tiles.Add(position, data);
        }
        return data;
    }
    public void TillTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);

        if (data.groundType != GroundType.Grass)
        {
            return;
        }
        data.groundType = GroundType.Tilled;

        grassTilemap.SetTile(position, null);
    }
    public void AlarmTile(Vector3Int position)
    {
        statusTileMap.SetTile(position, finishedTile);
    }
    public void RemoveAlarmTile(Vector3Int position)
    {
        statusTileMap.SetTile(position, null);
    }
    public void WaterTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);

        if (data.groundType != GroundType.Tilled)
        {
            return;
        }
        data.groundType = GroundType.Watered;

        groundTilemap.SetTile(position, wateredTile);
        data.waterAmount = 1f;
    }
    public void PlantTile(Vector3Int position, PlantData plantData)
    {
        TileData data = GetorCreateTile(position);
        if (data.groundType == GroundType.Grass)
        {
            return;
        }
        if (data.hasCrop)
            return;
        if (PlantManager.instance.SpawnPlant(position, plantData))
        {
            data.hasCrop = true;
        }
    }
    public void HarvestTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (!data.hasCrop)
            return;
        PlantManager.instance.HarvestPlant(position);
    }

    public void UntillTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data.hasCrop)
            return;
        if (data.groundType != GroundType.Tilled && data.groundType != GroundType.Watered)
            return;
        data.groundType = GroundType.Grass;
        grassTilemap.SetTile(position, grassTile);
    }
    public void UnWaterTile(Vector3Int position, float amount)
    {
        TileData data = GetorCreateTile(position);

        if (data.groundType != GroundType.Watered)
            return;

        if (data.waterAmount <= 0)
        {
            data.groundType = GroundType.Tilled;
            groundTilemap.SetTile(position, tilledTile);
            return;
        }
        data.waterAmount -= amount;

        Debug.Log(data.waterAmount + "-" + amount);

        if (data.waterAmount <= 0)
        {
            data.waterAmount = 0;
            data.groundType = GroundType.Tilled;
            groundTilemap.SetTile(position, tilledTile);
            return;
        }
    }
    #region SaveSystem
    public List<FarmTileSave> ExportTileSaves()
    {
        var result = new List<FarmTileSave>();
        foreach (var kvp in tiles)
        {
            Vector3Int pos = kvp.Key;
            TileData tile = kvp.Value;

            FarmTileSave save = new FarmTileSave
            {
                x = pos.x,
                y = pos.y,
                soilState = (int)tile.groundType,
                waterAmount = tile.waterAmount,
                cropId = "",
                growthProgress = 0f
            };

            if (tile.hasCrop)
            {
                PlantInstance plant = PlantManager.instance.GetPlant(pos);
                if (plant != null && plant.data != null)
                {
                    save.cropId = Inventory.instance.GetId(plant.data);
                    save.growthProgress = plant.growthProgress;
                }
            }
            result.Add(save);
        }
        return result;
    }
    public void LoadTIleSaves(List<FarmTileSave> savedTiles)
    {
        tiles.Clear();
        //clear all groundTilemapTiles 
        foreach (var position in groundTilemap.cellBounds.allPositionsWithin)
        {
            if (grassTilemap.GetTile(position) == null) continue;
            grassTilemap.SetTile(position, grassTile);
        }
        statusTileMap.ClearAllTiles();
        PlantManager.instance.ClearAllPlants();

        if (savedTiles == null) return;
        foreach (var saved in savedTiles)
        {
            Vector3Int pos = new Vector3Int(saved.x, saved.y, 0);
            GroundType ground = (GroundType)saved.soilState;

            TileData data = new TileData(ground)
            {
                waterAmount = saved.waterAmount,
                hasCrop = false
            };
            switch (ground)
            {
                case GroundType.Tilled:
                    grassTilemap.SetTile(pos, null);
                    groundTilemap.SetTile(pos, tilledTile);
                    break;
                case GroundType.Watered:
                    grassTilemap.SetTile(pos, null);
                    groundTilemap.SetTile(pos, wateredTile);
                    break;
                default:
                    groundTilemap.SetTile(pos, grassTile);
                    break;
            }
            if (!string.IsNullOrEmpty(saved.cropId))
            {
                PlantData plantData = Inventory.instance.GetPlantById(saved.cropId);
                if (plantData != null && PlantManager.instance.RestorePlant(pos, plantData, saved.growthProgress))
                {
                    data.hasCrop = true;
                }
            }
            tiles[pos] = data;
        }
    }
    #endregion
}