using System.Collections.Generic;
using UnityEngine;

public static class TutorialFarm
{
    public static IEnumerable<Vector3Int> allowedCells()
    {
        foreach (Vector2Int cell in TileManager.instance.GetAllowed())
            yield return new Vector3Int(cell.x, cell.y, 0);
    }
    public static TileData TileAt(Vector3Int pos)
    {
        return TileManager.instance.GetorCreateTile(pos);
    }
    public static PlantInstance PlantAt(Vector3Int pos)
    {
        return PlantManager.instance.GetPlant(pos);
    }
    public static bool AnySoilPrepared()
    {
        foreach (Vector3Int pos in allowedCells())
        {
            TileData data = TileAt(pos);
            if (data != null && data.groundType != GroundType.Grass)
                return true;
        }
        return false;
    }

    public static bool AnyTileWatered()
    {
        foreach (Vector3Int pos in allowedCells())
        {
            TileData data = TileAt(pos);
            if (data != null && data.groundType == GroundType.Watered)
                return true;
        }
        return false;
    }
    public static bool FindCrop(PlantData data, out Vector3Int found)
    {
        found = default;
        foreach (Vector3Int pos in allowedCells())
        {
            PlantInstance plant = PlantAt(pos);
            if (plant != null && plant.data == data)
            {
                found = pos;
                return true;
            }
        }
        return false;
    }
    public static bool IsGrown(Vector3Int pos)
    {
        PlantInstance plant = PlantAt(pos);
        return plant != null && plant.IsFullyGrown();
    }
    public static bool IsWateredCrop(Vector3Int pos)
    {
        TileData tile = TileAt(pos);
        return tile.groundType == GroundType.Watered && PlantAt(pos) != null;
    }
    public static bool IsHarvested(Vector3Int pos, PlantData planted)
    {
        PlantInstance plant = PlantAt(pos);
        return plant == null || plant.data != planted;
    }
    public static bool IsTileDry(Vector3Int pos)
    {
        TileData tile = TileAt(pos);
        return tile.groundType != GroundType.Watered;
    }
    public static int GrowthPercent(Vector3Int pos)
    {
        PlantInstance plant = PlantAt(pos);
        if (plant == null || plant.data == null)
            return 0;
        return Mathf.Clamp(Mathf.RoundToInt(plant.growthProgress / plant.data.seeds.growthTime * 100), 0, 100);
    }
    public static List<PlantData> OwnedSeedTyped()
    {
        List<PlantData> result = new();
        foreach (ShopData item in Shop.instance.shopitems)
        {
            PlantData p = item.plantData;
            if (p == null || result.Contains(p))
                continue;
            if (Inventory.instance.TryGetSeeds(p) > 0)
                result.Add(p);
        }
        return result;
    }
    public static bool IsSeedOnHotbar(PlantData seed)
    {
        foreach (HotBarSlot slot in TileUpdater.instance.barslots)
        {
            if (slot.function == Function.Seeds && slot.data == seed)
                return true;
        }
        return false;
    }
    public static int CountSeedsOnHotbar(List<PlantData> seeds)
    {
        int count = 0;
        foreach (PlantData seed in seeds)
        {
            if (IsSeedOnHotbar(seed))
                count++;
        }
        return count;
    }

}