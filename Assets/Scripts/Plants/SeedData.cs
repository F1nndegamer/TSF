using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using Unity.Scripting.LifecycleManagement;

[CreateAssetMenu(fileName = "New Seed", menuName = "Farming/Seed", order = 1)]

[AutoStaticsCleanup]
public partial class SeedData : ScriptableObject
{
    public string SeedName;
    public Location location = Location.Inventory;
    public int HotBarSlot = -1;
    public float growthTime = 24f;
    // 0 is initial
    public TileBase[] growStages;
    public float waterCost;
    public Sprite seedinventorySprite;
    [TextArea(5, 15)]
    public string seedDetails;
    public int buyPrice = 1;
}

public enum Location
{
    Inventory,
    hotBar,
}