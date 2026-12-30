using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

[Serializable]
public class GoalSave
{
    public List<string> statKeys = new();
    public List<int> statValues = new();
    public List<string> goalIds = new();
    public List<int> goalTiers = new();

    public List<string> hints = new();
}

[AutoStaticsCleanup]
public partial class GoalManager : MonoBehaviour
{
    public static GoalManager instance;

    public List<GoalData> goals = new();

    public event Action<GoalData, int> OnTierCompleted;
    public event Action OnProgressChanged;

    private readonly Dictionary<string, int> stats = new();
    private readonly Dictionary<string, int> tiersDone = new();
    private readonly List<string> hints = new();
    public List<Recipe> recipes = new();
    private readonly Dictionary<GoalTier, string> tierHints = new();
    private int lastMoney;

    private bool isLoading;
    void Awake()
    {
        instance = this;
    }
    void Start()
    {
        lastMoney = GameManager.Money;
        PlotManager.instance.OnPlotPurchased += _ => Report(GoalStat.PlotsBought, 1);
        CheckAll();
    }
    void Update()
    {
        int money = GameManager.Money;
        if (money != lastMoney)
        {
            if (money > lastMoney)
                Add(GoalStat.GoldEarned.ToString(), money - lastMoney);
            SetMax(GoalStat.GoldHeld.ToString(), money);
            lastMoney = money;
        }
    }
    public void Report(GoalStat stat, int amount = 1)
    {
        Add(stat.ToString(), amount);
    }
    public void ReportCustoms(string key, int amount = 1)
    {
        Add(key, amount);
    }
    private void Add(string key, int amount)
    {
        if (isLoading) return;
        stats[key] = GetStat(key) + amount;
        Check(key);
    }
    private void SetMax(string key, int value)
    {
        if (isLoading) return;
        if (value <= GetStat(key)) return;
        stats[key] = value;
        Check(key);
    }
    public int GetStat(string key)
    {
        return stats.TryGetValue(key, out int v) ? v : 0;
    }
    public int GetProgress(GoalData goal)
    {
        return GetStat(goal.StatKet());
    }
    public int TiersDone(GoalData goal)
    {
        return tiersDone.TryGetValue(goal.id, out int tier) ? tier : 0;
    }
    public bool IsComplete(GoalData goal)
    {
        return TiersDone(goal) >= goal.tiers.Count;
    }
    public bool IsRevealed(GoalData goal)
    {
        return !goal.hidden || TiersDone(goal) > 0;
    }
    public IReadOnlyList<string> UnlockedHints()
    {
        return hints;
    }
    public GoalTier CurrentTier(GoalData goal)
    {
        int tier = TiersDone(goal);
        return tier < goal.tiers.Count ? goal.tiers[tier] : null;
    }
    public float TierRatio(GoalData goal)
    {
        int tier = TiersDone(goal);
        if (tier >= goal.tiers.Count) return 1f;
        int from = tier > 0 ? goal.tiers[tier - 1].target : 0;
        int to = goal.tiers[tier].target;
        return Mathf.Clamp01((GetProgress(goal) - from) / (float)Mathf.Max(1, to - from));
    }
    private void CheckAll()
    {
        foreach (GoalData goal in goals)
            CheckGoal(goal);
    }
    private void Check(string key)
    {
        foreach (GoalData goal in goals)
            if (goal.StatKet() == key)
                CheckGoal(goal);
        OnProgressChanged?.Invoke();
    }
    private void CheckGoal(GoalData goal)
    {
        int progress = GetProgress(goal);
        while (TiersDone(goal) < goal.tiers.Count && progress >= goal.tiers[TiersDone(goal)].target)
        {
            int index = TiersDone(goal);
            GoalTier tier = goal.tiers[index];
            tiersDone[goal.id] = index + 1;

            if (tier.goldReward > 0)
            {
                GameManager.Money += tier.goldReward;
                Inventory.instance.RefreshMoney();
            }
            if (tier.givesHint)
            {
                string hint = HintPicker.Pick(recipes, hints);
                if(hint != null)
                {
                    hints.Add(hint);
                    tierHints[tier] = hint;
                }
            }

            OnTierCompleted?.Invoke(goal, index);
        }
    }
    public string GetHint(GoalTier tier)
    {
        return tierHints.TryGetValue(tier, out string hint) ? hint : "";
    }
    public void BeginLoad()
    {
        isLoading = true;
    }
    public GoalSave ExportSave()
    {
        GoalSave save = new();

        foreach (var stat in stats)
        {
            save.statKeys.Add(stat.Key);
            save.statValues.Add(stat.Value);
        }
        foreach (var tier in tiersDone)
        {
            save.goalIds.Add(tier.Key);
            save.goalTiers.Add(tier.Value);
        }
        save.hints.AddRange(hints);
        return save;
    }
    public void LoadSave(GoalSave save)
    {
        isLoading = false;
        stats.Clear();
        tiersDone.Clear();
        hints.Clear();
        tierHints.Clear();

        if (save == null)
        {
            lastMoney = GameManager.Money;
            SetMax(GoalStat.GoldHeld.ToString(), GameManager.Money);
            OnProgressChanged?.Invoke();
            return;
        }

        int statCount = Mathf.Min(save.statKeys.Count, save.statValues.Count);

        for (int i = 0; i < statCount; i++)
            stats[save.statKeys[i]] = save.statValues[i];

        int goalCount = Mathf.Min(save.goalIds.Count, save.goalTiers.Count);

        for (int i = 0; i < goalCount; i++)
            tiersDone[save.goalIds[i]] = Mathf.Max(0, save.goalTiers[i]);

        hints.AddRange(save.hints);
        lastMoney = GameManager.Money;
        SetMax(GoalStat.GoldHeld.ToString(), GameManager.Money);
        CheckAll();
        OnProgressChanged?.Invoke();
    }
    public void SyncMoney()
    {
        lastMoney = GameManager.Money;
    }
}