using System;
using UnityEngine;
using UnityEngine.Tilemaps;

using Unity.Scripting.LifecycleManagement;
[CreateAssetMenu(fileName = "New Plant", menuName = "Farming/Plant", order = 1)]

[AutoStaticsCleanup]
public partial class PlantData : ScriptableObject
{
    public string plantName;

    public Sprite inventorySprite;
    public Location location = Location.Inventory;
    public int HotBarSlot = -1;
    [TextArea(5, 15)]
    public string plantDetails;
    [TextArea(5, 15)]
    public string journalHint;
    public int harvestYield = 2;
    public SeedData seeds;
    public int sellPrice;
    [HideInInspector] public VarientModifier varientModifier;
    [HideInInspector] public PlantData parentPlantA;
    [HideInInspector] public PlantData parentPlantB;
    [HideInInspector] public PlantData basePlantData;
}