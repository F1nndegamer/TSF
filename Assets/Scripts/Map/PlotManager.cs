using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection.Metadata.Ecma335;
using Unity.Mathematics;
using Unity.Scripting.LifecycleManagement;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.ShaderKeywordFilter;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

[Serializable]
public class CropCost
{
    public PlantData crop;
    public int count = 1;
}
[Serializable]
public class PlotCost
{
    public int gold;
    public List<CropCost> crops = new();
}
public enum PlotState
{
    Owned,
    Buyable,
    Locked,
}
public enum PurchaseResult
{
    Success,
    OutOfBounds,
    AlreadyOwned,
    NotBuyable,
    NotEnoughResource,
}
public struct Requirement
{
    public string label;
    public int have;
    public int need;
    public bool met;
    public bool isGold;
    public Sprite icon;
}
[AutoStaticsCleanup]
public partial class PlotManager : MonoBehaviour
{
    public static PlotManager instance;

    public Vector2Int plotSize = new Vector2Int(3, 3);
    public Vector2Int gridOrigin = Vector2Int.zero;
    public List<Vector2Int> startingPlots = new() { Vector2Int.zero };
    public Vector2Int minPlot = new(-3, -3);
    public Vector2Int maxPlot = new(3, 3);

    public List<PlotCost> costTable = new()
    {
      new PlotCost{gold = 200},
      new PlotCost{gold = 350},
      new PlotCost{gold = 600},
      new PlotCost{gold = 1000},
      new PlotCost{gold = 1800},
      new PlotCost{gold = 3000},
    };
    public float goldGrow = 1.5f;

    public event Action OnPlotChanged;
    public event Action<Vector2Int> OnPlotPurchased;

    private HashSet<Vector2Int> owned = new();

    private static readonly Vector2Int[] sides =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right,
    };
    private Vector2Int Size => new(Mathf.Max(1, plotSize.x), Mathf.Max(1, plotSize.y));
    void Awake()
    {
        instance = this;
    }
    void Start()
    {
        SeedStartingPlots();
        RefreshFromTiles();
    }
    void OnValidate()
    {
        plotSize = new Vector2Int(Mathf.Max(1, plotSize.x), Mathf.Max(1, plotSize.y));
    }
    private void SeedStartingPlots()
    {
        List<Vector2Int> tiles = new();
        foreach (Vector2Int plot in startingPlots)
            tiles.AddRange(TilesOfPlot(plot));
        TileManager.instance.AddAllowedTiles(tiles, false);
    }
    public Vector2Int PlotToTileOrigin(Vector2Int plot)
    {
        return gridOrigin + new Vector2Int(plot.x * Size.x, plot.y * Size.y);
    }
    public List<Vector2Int> TilesOfPlot(Vector2Int plot)
    {
        List<Vector2Int> tiles = new();
        Vector2Int origin = PlotToTileOrigin(plot);
        for (int x = 0; x < Size.x; x++)
        {
            for (int y = 0; y < Size.y; y++)
            {
                tiles.Add(new Vector2Int(origin.x + x, origin.y + y));
            }
        }
        return tiles;
    }
    public Vector2Int TileToPlot(Vector2Int tile)
    {
        return new Vector2Int(FloorDiv(tile.x - gridOrigin.x, Size.x), FloorDiv(tile.y - gridOrigin.y, Size.y));
    }
    private static int FloorDiv(int a, int b)
    {
        int c = a / b;
        if (a % b != 0 && (a < 0) != (b < 0)) c--;
        return c;
    }
    public void RefreshFromTiles()
    {
        HashSet<Vector2Int> fresh = new();
        foreach (Vector2Int tile in TileManager.instance.GetAllowed())
            fresh.Add(TileToPlot(tile));
        if (!fresh.SetEquals(owned))
        {
            owned = fresh;
            OnPlotChanged?.Invoke();
        }
    }
    public bool IsInBounds(Vector2Int plot)
    {
        return plot.x >= minPlot.x && plot.x <= maxPlot.x && plot.y >= minPlot.y && plot.y <= maxPlot.y;
    }
    public bool IsOwned(Vector2Int plot)
    {
        return owned.Contains(plot);
    }
    public bool IsBuyable(Vector2Int plot)
    {
        if (!IsInBounds(plot) || owned.Contains(plot)) return false;
        foreach (Vector2Int side in sides)
        {
            if (owned.Contains(plot + side)) return true;
        }
        return false;
    }
    public PlotState GetState(Vector2Int plot)
    {
        if (owned.Contains(plot)) return PlotState.Owned;
        return IsBuyable(plot) ? PlotState.Buyable : PlotState.Locked;
    }
    public int ExpansionsBought
    {
        get
        {
            int starting = 0;
            HashSet<Vector2Int> seen = new();
            foreach (Vector2Int plot in startingPlots)
            {
                if (seen.Add(plot)) starting++;
            }
            return Mathf.Max(0, owned.Count - starting);
        }
    }
    public int MaxExpansions
    {
        get
        {
            int total = (maxPlot.x - minPlot.x + 1) * (maxPlot.y - minPlot.y + 1);
            HashSet<Vector2Int> seen = new();
            foreach (Vector2Int plot in startingPlots)
                if (IsInBounds(plot))
                    seen.Add(plot);
            return Mathf.Max(0, total - seen.Count);
        }
    }
    public void GetOwnedBounds(out Vector2Int min, out Vector2Int max)
    {
        if (owned.Count == 0)
        {
            min = max = Vector2Int.zero;
            return;
        }
        bool first = true;
        min = max = Vector2Int.zero;
        foreach (Vector2Int plot in owned)
        {
            if (first)
            {
                min = max = plot;
                first = false;
                continue;
            }
            min = Vector2Int.Min(min, plot);
            max = Vector2Int.Max(max, plot);
        }
    }

    public PlotCost GetCost(int expansionIndex)
    {
        if (expansionIndex < costTable.Count)
        {
            return costTable[Mathf.Max(0, expansionIndex)];
        }

        PlotCost last = costTable[costTable.Count - 1];
        int extra = expansionIndex - (costTable.Count - 1);
        return new PlotCost
        {
            gold = Mathf.RoundToInt(last.gold * Mathf.Pow(goldGrow, extra)),
            crops = last.crops
        };
    }
    public PlotCost GetCurrentCost() => GetCost(ExpansionsBought);

    public List<Requirement> GetRequirements()
    {
        PlotCost cost = GetCurrentCost();
        List<Requirement> lsit = new();
        if (cost.gold > 0)
        {
            int have = GameManager.Money;
            lsit.Add(new Requirement
            {
                label = "Gold",
                have = have,
                need = cost.gold,
                met = have >= cost.gold,
                isGold = true
            });
        }
        if (cost.crops != null)
        {
            foreach (CropCost cropCost in cost.crops)
            {
                if (cropCost == null || cropCost.crop == null || cropCost.count <= 0)
                    continue;
                int have = Inventory.instance.TryGetPlant(cropCost.crop);
                lsit.Add(new Requirement
                {
                    label = cropCost.crop.plantName,
                    have = have,
                    need = cropCost.count,
                    met = have >= cropCost.count,
                    icon = cropCost.crop.inventorySprite,
                });
            }
        }
        return lsit;
    }
    public bool CanAfford()
    {
        foreach (Requirement requirement in GetRequirements())
            if (!requirement.met) return false;
        return true;
    }
    public bool HasBuyablePlot()
    {
        for (int x = minPlot.x; x <= maxPlot.x; x++)
            for (int y = minPlot.y; y <= maxPlot.y; y++)
                if (IsBuyable(new Vector2Int(x, y))) return true;
        return false;
    }
    public bool CanAfffordAny()
    {
        return HasBuyablePlot() && CanAfford();
    }
    public PurchaseResult TryPurchase(Vector2Int plot)
    {
        RefreshFromTiles();

        if (!IsInBounds(plot)) return PurchaseResult.OutOfBounds;
        if (owned.Contains(plot)) return PurchaseResult.AlreadyOwned;
        if (!IsBuyable(plot)) return PurchaseResult.NotBuyable;
        if (!CanAfford()) return PurchaseResult.NotEnoughResource;

        PlotCost cost = GetCurrentCost();
        if (cost.gold > 0 && cost.gold > GameManager.Money)
            return PurchaseResult.NotEnoughResource;

        if (cost.crops != null)
        {
            foreach (CropCost cropCost in cost.crops)
            {
                if (cropCost == null || cropCost.crop == null || cropCost.count <= 0) continue;
                if (Inventory.instance.TryGetPlant(cropCost.crop) < cropCost.count)
                    return PurchaseResult.NotEnoughResource;
                else
                    Inventory.instance.RemovePlant(cropCost.crop, cropCost.count);
            }
        }
        owned.Add(plot);
        TileManager.instance.AddAllowedTiles(TilesOfPlot(plot), true);

        OnPlotPurchased?.Invoke(plot);
        OnPlotChanged?.Invoke();
        return PurchaseResult.Success;
    }
}