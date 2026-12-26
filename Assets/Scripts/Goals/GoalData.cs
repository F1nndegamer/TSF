using System;
using System.Collections.Generic;
using UnityEngine;
public enum GoalStat
{
    GoldHeld,
    GoldEarned,
    PlantsHarvested,
    PlantsDiscovered,
    PlotsBought,
    ExperimentsCompleted,
    Custom,
}
[Serializable]
public class GoalTier
{
    public string tierName = "Bronze";
    public int target = 10;
    public int goldReward = 50;
    [TextArea] public string recipeHint;
}

[CreateAssetMenu(menuName = "Goal/Goal")]
public class GoalData : ScriptableObject
{
    public string privateDesc;
    public string id;
    public string title;
    [TextArea] public string description;
    public Sprite icon;

    public GoalStat stat;
    public string customKey;
    public bool hidden;

    public List<GoalTier> tiers = new();

    public string StatKet()
    {
        return stat == GoalStat.Custom ? customKey : stat.ToString();
    }
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(id))
            id = name;
    }
}