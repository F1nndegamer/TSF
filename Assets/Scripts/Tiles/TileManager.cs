using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Unity.Scripting.LifecycleManagement;
using System.Collections;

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

    public float fenceDelay = 0.08f;
    public Action<Vector3Int> OnFencePlaced;
    private Coroutine fenceRoutine;
    public bool IsTileAllowed(Vector2Int tile)
    {
        return allowed.Contains(tile);
    }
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
    public void AddAllowedTiles(IEnumerable<Vector2Int> tiles, bool animate = true)
    {
        if (fenceRoutine != null)
        {
            StopCoroutine(fenceRoutine);
            fenceRoutine = null;
            RebuildFence();
        }
        List<Vector2Int> newTiles = new();
        foreach (Vector2Int tile in tiles)
        {
            if (!allowed.Contains(tile) && !newTiles.Contains(tile))
                newTiles.Add(tile);
        }
        if (newTiles.Count == 0)
            return;

        if (!animate || fenceDelay <= 0 || !Application.isPlaying)
        {
            allowed.AddRange(newTiles);
            RebuildFence();
            return;
        }
        HashSet<Vector2Int> oldFence = ComputeFence(allowed);
        allowed.AddRange(newTiles);
        HashSet<Vector2Int> newFence = ComputeFence(allowed);

        foreach (Vector2Int pos in oldFence)
            if (!newFence.Contains(pos))
                fenceTilemap.SetTile(new Vector3Int(pos.x, pos.y, 0), null);
        Vector2 center = Vector2.zero;
        foreach (Vector2Int tile in newTiles)
            center += (Vector2)tile;
        center /= newTiles.Count;

        List<Vector2Int> added = new();
        foreach (Vector2Int pos in newFence)
            if (fenceTilemap.GetTile(new Vector3Int(pos.x, pos.y, 0)) == null)
                added.Add(pos);
        added.Sort((a, b) => AngleAround(a, center).CompareTo(AngleAround(b, center)));
        fenceRoutine = StartCoroutine(PlaceFencePosts(added));
    }
    private static float AngleAround(Vector2Int pos, Vector2 center)
    {
        return Mathf.Atan2(pos.y - center.y, pos.x - center.x);
    }
    private HashSet<Vector2Int> ComputeFence(List<Vector2Int> tiles)
    {
        HashSet<Vector2Int> set = new(tiles);
        HashSet<Vector2Int> fence = new();
        foreach (Vector2Int position in set)
        {
            foreach (Vector2Int offset in Neighbors)
            {
                Vector2Int neighbor = position + offset;
                if (!set.Contains(neighbor))
                    fence.Add(neighbor);
            }
        }
        return fence;
    }
    private IEnumerator PlaceFencePosts(List<Vector2Int> positions)
    {
        WaitForSeconds wait = new(fenceDelay);
        foreach (Vector2Int position in positions)
        {
            Vector3Int cell = new(position.x, position.y, 0);
            fenceTilemap.SetTile(cell, fenceTile);
            OnFencePlaced?.Invoke(cell);
            yield return wait;
        }
        RebuildFence();
        fenceRoutine = null;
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
        CheckMidnight();
    }
    public void WaterTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || data.groundType != GroundType.Tilled && data.groundType != GroundType.Watered)
            return;

        PlantInstance plant = PlantManager.instance.GetPlant(position);
        if (data.groundType == GroundType.Watered && plant != null && plant.IsFullyGrown())
            GoalManager.instance.ReportCustoms("dry");
        data.groundType = GroundType.Watered;
        data.waterAmount = 1f;
        groundTilemap.SetTile(position, wateredTile);
        SpawnSoilUnder(position);
        CheckMidnight();
    }
    public void PlantTile(Vector3Int position, PlantData plantData)
    {
        TileData data = GetorCreateTile(position);

        if (data == null || data.groundType == GroundType.Grass || data.hasCrop)
            return;

        if (PlantManager.instance.SpawnPlant(position, plantData))
            data.hasCrop = true;
        CheckMidnight();
    }
    public void HarvestTile(Vector3Int position)
    {
        TileData data = GetorCreateTile(position);
        if (data == null || !data.hasCrop)
            return;
        PlantManager.instance.HarvestPlant(position);
        CheckMidnight();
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
        CheckMidnight();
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
    public Vector2 GetMiddle()
    {
        if (allowed.Count == 0)
            return Vector2.zero;
        Vector2Int min = allowed[0];
        Vector2Int max = allowed[0];

        foreach (Vector2Int tile in allowed)
        {
            min = Vector2Int.Min(min, tile);
            max = Vector2Int.Max(max, tile);
        }

        Vector3 minWorld = groundTilemap.GetCellCenterWorld((Vector3Int)min);
        Vector3 maxWorld = groundTilemap.GetCellCenterWorld((Vector3Int)max);
        
        return (minWorld + maxWorld) / 2f;

    }
    public void CheckMidnight()
    {
        if (DateTime.Now.Hour >= 0 && DateTime.Now.Hour < 5)
        {
            GoalManager.instance.ReportCustoms("midnight");
        }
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