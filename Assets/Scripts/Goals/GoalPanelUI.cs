using System.Collections.Generic;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[AutoStaticsCleanup]
public partial class GoalPanelUI : MonoBehaviour
{
    public static GoalPanelUI instance;
    public Transform rowsContainer;
    public GoalRowUI rowPrefab;
    public TMP_Text summaryText;

    public TMP_Text hintsText;
    public Button closeButton;

    private readonly List<GoalRowUI> rows = new();

    void Awake()
    {
        instance = this;
        closeButton.onClick.AddListener(Close);
    }
    void Start()
    {
        GoalManager.instance.OnProgressChanged += OnChanged;
        GoalManager.instance.OnTierCompleted += (_, __) => OnChanged();
        InputManager.instance.ToggleGoal += Toggle;
    }
    private void OnChanged()
    {
        if (!UIManager.instance.IsOpen(UIPanel.Goal))
            return;
        Refresh();
    }
    private void Toggle()
    {
        if (UIManager.instance.TogglePanel(UIPanel.Goal))
            Refresh();
    }
    private void Open()
    {
        UIManager.instance.OpenPanel(UIPanel.Goal);
        Refresh();
    }
    public void Close()
    {
        UIManager.instance.ClosePanel(UIPanel.Goal);
    }
    private void Refresh()
    {
        GoalManager goalManager = GoalManager.instance;
        foreach (GoalRowUI row in rows)
        {
            Debug.Log("DEleted");
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        rows.Clear();

        int done = 0;
        int total = 0;

        foreach (GoalData goal in goalManager.goals)
        {
            GoalRowUI row = Instantiate(rowPrefab, rowsContainer);
            row.Setup(goal);
            rows.Add(row);
            done += goalManager.TiersDone(goal);
            total += goal.tiers.Count;
        }
        summaryText.text = "Goals " + done + " / " + total;
        hintsText.text = goalManager.UnlockedHints().Count == 0 ? "No recipe hints yet" : string.Join("\n", goalManager.UnlockedHints());
    }
}