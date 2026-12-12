using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
[Flags]
public enum ExperimentResultType
{
    NewSpecies,
    NewTypeVarient
}
[Flags]
public enum VarientModifier
{
    None = 0,
    FastGrow = 1 << 0,
    MoreYield = 1 << 1,
    MoreMoney = 1 << 2,
    LessWater = 1 << 3,
}

[CreateAssetMenu(fileName = "New recipe", menuName = "Farming/Experiment", order = 2)]
[AutoStaticsCleanup]
public partial class Recipe : ScriptableObject
{
    public string recipeName;
    public ExperimentResultType resultType = ExperimentResultType.NewTypeVarient;

    public PlantData IngredientA;
    public PlantData IngredientB;

    public string clueHint = "Hint or smt idk yet";

    public PlantData resultingSpecies;

    public VarientModifier varientModifier = VarientModifier.FastGrow;
    public string VarientPrefix = "Swift";
    public PlantData basePlantvarient;
    [Range(0.25f, 1f)] public float growthMultipler = 0.75f;
    public int bonusYield = 1;
    [Range(1f, 3f)] public float sellPriceMultiplier = 1.35f;
    [Range(0.25f, 1f)] public float waterCostMultiplier = 0.75f;

    public int craftCropCostA;
    public int craftCostCostB;
    public int craftOutputAmount = 2;

    public bool Matches(PlantData a, PlantData b)
    {
        return (a == IngredientA && b == IngredientB) || (a == IngredientB && b == IngredientA);
    }
    public bool halfMatches(PlantData a, PlantData b)
    {
        return a == IngredientA || b == IngredientB || a == IngredientB || b == IngredientA;
    }
    public string[] getBaseNames()
    {
        string[] basenames = new string[2];
        PlantData data = IngredientA;
        while (data.basePlantData != null)
            data = data.basePlantData;
        basenames[0] = data.plantName;
        data = IngredientB;
        while (data.basePlantData != null)
            data = data.basePlantData;
        basenames[1] = data.plantName;
        return basenames;
    }
    #region SaveStystem
    public string GetSaveId()
    {
        return string.IsNullOrWhiteSpace(recipeName) ? name : recipeName;
    }
    #endregion
}