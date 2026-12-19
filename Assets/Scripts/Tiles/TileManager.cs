using System.Collections.Generic;
using System.Data.Common;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

using Unity.Scripting.LifecycleManagement;
using UnityEngine.Android;
using NUnit.Framework.Interfaces;
using UnityEngine.AI;
using NUnit.Framework.Constraints;

[AutoStaticsCleanup]
public partial class TileManager : MonoBehaviour
{
    public static TileManager instance;
    public Tilemap groundTilemap;
    public Tilemap grassTilemap;

    public Tilemap statusTileMap;

    public Tilemap fenceTilemap;
    private Dictionary<Vector3Int, TileData> tiles = new();

    //TileAssets
    public TileBase fenceTile;
    public TileBase finishedTile;
    public TileBase grassTile;
    public TileBase tilledTile;
    public TileBase wateredTile;
    private List<Vector2Int> allowed = new();
    public List<Vector2Int> start;

    public static readonly Vector2Int[] Neighbors =
    {
      Vector2Int.up,
      Vector2Int.down,
      Vector2Int.left,
      Vector2Int.right,
      new(1, 1),
      new(-1, 1),
      new(1, -1),
      new(-1, -1),
    };
    void Awake()
    {
        instance = this;
        AddStartTiles();
    }
    private void AddStartTiles()
    {
        foreach (Vector2Int position in start)
        {
            if (!allowed.Contains(position))
                allowed.Add(position);
        }
        RebuildFence();
    }
    private void AddTileToStart(Vector2Int tilePos)
    {
        if (!allowed.Contains(tilePos))
            allowed.Add(tilePos);
        RebuildFence();
    }
    private void RebuildFence()
    {
        fenceTilemap.ClearAllTiles();
        foreach (Vector2Int position in allowed)
        {
            foreach (Vector2Int offset in Neighbors)
            {
                Vector2Int neighbor = position + offset;
                if (!allowed.Contains(neighbor))
                {
                    fenceTilemap.SetTile(new Vector3Int(neighbor.x, neighbor.y, 0), fenceTile);
                }
            }
        }
    }
    public List<Vector2Int> GetAllowed()
    {
        return new List<Vector2Int>(allowed);
    }
    public void SetAllowed(List<Vector2Int> allowedList)
    {
        allowed = allowedList != null ? new List<Vector2Int>(allowedList) : new List<Vector2Int>();

        AddStartTiles();
    }
    public TileData GetorCreateTile(Vector3Int position)
    {
        if (tiles.TryGetValue(position, out TileData data))
            return data;
        if (!allowed.Contains(new Vector2Int(position.x, position.y)))
            return null;
        data = new TileData(GroundType.Grass);
        tiles.Add(position, data);

        return data;
    }

    public void TillTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || data.groundType != GroundType.Grass)
            return;

        data.groundType = GroundType.Tilled;

        grassTilemap.SetTile(position, null);
        groundTilemap.SetTile(position, tilledTile);
        SpawnSoilUnder(position);
    }
    public void WaterTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || data.groundType != GroundType.Tilled)
            return;

        data.groundType = GroundType.Watered;
        data.waterAmount = 1f;
        groundTilemap.SetTile(position, wateredTile);
        SpawnSoilUnder(position);
    }
    public void PlantTile(Vector3Int position, PlantData plantData)
    {
        TileData data = GetorCreateTile(position);

        if (data == null || data.groundType == GroundType.Grass || data.hasCrop)
            return;

        if (PlantManager.instance.SpawnPlant(position, plantData))
            data.hasCrop = true;
    }
    public void HarvestTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || !data.hasCrop)
            return;
        PlantManager.instance.HarvestPlant(position);
    }
    public void UntillTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || data.hasCrop)
            return;
        if (data.groundType != GroundType.Tilled && data.groundType != GroundType.Watered)
            return;


        data.groundType = GroundType.Grass;
        data.waterAmount = 0f;

        groundTilemap.SetTile(position, null);
        grassTilemap.SetTile(position, grassTile);
        SpawnSoilUnder(position);
    }
    public void UnWaterTile(Vector3Int position, float amount)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || data.groundType != GroundType.Watered)
            return;

        data.waterAmount = Mathf.Max(0f, data.waterAmount - amount);

        if (data.waterAmount > 0)
            return;
        data.groundType = GroundType.Tilled;
        groundTilemap.SetTile(position, tilledTile);
        SpawnSoilUnder(position);
    }
    private void SpawnSoilUnder(Vector3Int center)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                RefreshSoil(new Vector3Int(center.x + dx, center.y + dy, 0));
    }
    private void RefreshSoil(Vector3Int pos)
    {
        if (tiles.TryGetValue(pos, out TileData own) && own.groundType != GroundType.Grass)
        {
            groundTilemap.SetTile(pos, own.groundType == GroundType.Watered ? wateredTile : tilledTile);
            return;
        }
        bool sideWatered = false;
        bool sideTilled = false;
        bool diagWatered = false;
        bool diagTilled = false;
        for (int i = 0; i < Neighbors.Length; i++)
        {
            Vector3Int neighbor = new(pos.x + Neighbors[i].x, pos.y + Neighbors[i].y, 0);
            if (!tiles.TryGetValue(neighbor, out TileData data)) continue;

            bool isSide = i < 4;
            if (data.groundType == GroundType.Watered)
            {
                if (isSide)
                    sideWatered = true;
                else
                    diagWatered = true;
            }
            else if (data.groundType == GroundType.Tilled)
            {
                if (isSide)
                    sideTilled = true;
                else
                    diagTilled = true;
            }
        }
        TileBase result = null;
        if (sideWatered || sideTilled)
            result = sideTilled ? tilledTile : wateredTile;
        else if (diagWatered || diagTilled)
            result = diagWatered ? wateredTile : tilledTile;

        groundTilemap.SetTile(pos, result);
    }
    public void AlarmTile(Vector3Int position)
    {
        statusTileMap.SetTile(position, finishedTile);
    }
    public void RemoveAlarmTile(Vector3Int position)
    {
        statusTileMap.SetTile(position, null);
    }

    #region SaveSystem
    public List<FarmTileSave> ExportTileSaves()
    {
        List<FarmTileSave> result = new();

        foreach (var entry in tiles)
        {
            Vector3Int pos = entry.Key;
            TileData tile = entry.Value;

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
        foreach (Vector3Int position in groundTilemap.cellBounds.allPositionsWithin)
        {
            if (groundTilemap.GetTile(position) != null)
                grassTilemap.SetTile(position, grassTile);
        }
        groundTilemap.ClearAllTiles();
        statusTileMap.ClearAllTiles();

        PlantManager.instance.ClearAllPlants();

        if (savedTiles == null) return;

        foreach (FarmTileSave saved in savedTiles)
        {
            Vector3Int pos = new(saved.x, saved.y, 0);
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
                    grassTilemap.SetTile(pos, grassTile);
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
        foreach (Vector3Int pos in tiles.Keys)
            SpawnSoilUnder(pos);
    }
    #endregion
}