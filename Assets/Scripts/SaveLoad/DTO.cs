using System;
using System.Collections.Generic;

using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[System.Serializable]

[AutoStaticsCleanup]
public partial class SaveData
{
    public int version = 1;
    public int money;
    public List<InventorySlotSave> inventory = new();
    public List<FarmTileSave> tiles = new();
    public List<Vector2Int> allowedTiles = new();
    public List<string> discoveredCropIds = new();
    public List<string> unlockedRecipeIds = new();
}
[System.Serializable]

[AutoStaticsCleanup]
public partial class InventorySlotSave
{
    public string itemId;
    public int count;
    public int slotIndex = -1;
    public int hotbarSlot = -1;
}
[System.Serializable]
public struct FarmTileSave
{
    public int x, y;
    public int soilState;
    public float waterAmount;
    public string cropId;
    public float growthProgress;
}