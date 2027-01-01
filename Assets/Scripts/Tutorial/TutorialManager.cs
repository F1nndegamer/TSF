using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

[AutoStaticsCleanup]
public partial class TutorialManager : MonoBehaviour
{
    public static TutorialManager instance;
    public PlantData turnip;
    public TutorialUI ui;
    public static bool IsRunning => instance != null && instance.running;
    private const float SkipHoldSeconds = 1.5f;

    private readonly TutorialState state = new();
    private bool running;
    private float skipHold;

    void Awake()
    {
        instance = this;

    }
    void OnDestroy()
    {
        instance = null;
    }
    void Start()
    {
        if (!TutorialFlag.IsActive)
        {
            ui.Hide();
            enabled = false;
            return;
        }
        running = true;
        ui.Show();
        ui.ShowSkip(true);
        ui.SetSkip(TutorialText.SkipIdle());
        ui.ShowHighLight(null);
        StartCoroutine(BeginRoutine());
    }
    private IEnumerator BeginRoutine()
    {
        yield return null;

        state.turnip = turnip;
        EnsureTurnipSeed();
        ApplyStep(0);
    }
    void Update()
    {
        if (state.popupDone)
        {
            if (SpacePressed())
                CloseBox();
            return;
        }
        if (!running || state.step < 0)
            return;

        if (UpdateSkipHold())
            return;
        if (state.step == 0)
        {
            if (SpacePressed())
                ApplyStep(TutorialText.FirstStep);
            return;
        }
        if (TutorialSteps.IsDone(state))
        {
            if (state.step >= TutorialText.LastStep)
                EndTutorial(false);
            else
                ApplyStep(state.step + 1);
            return;
        }
        TutorialGuide.Refresh(ui, state);
    }
    private void ApplyStep(int newStep)
    {
        state.step = newStep;
        skipHold = 0f;

        switch (newStep)
        {
            case 3:
                EnsureTurnipSeed();
                break;
            case 8:
                state.boughtSeeds.Clear();
                state.boughtSeeds.AddRange(TutorialFarm.OwnedSeedTyped());
                state.cropA = null;
                state.cropB = null;
                break;
            case 12:
                state.combinedResult = null;
                break;
        }
        ui.ShowSkip(true);
        TutorialGuide.Refresh(ui, state);
    }
    private bool UpdateSkipHold()
    {
        bool holding = InputManager.instance.IsSkippingTutorial;

        if (!holding)
        {
            if (skipHold > 0f)
            {
                skipHold = 0f;
                ui.SetSkip(TutorialText.SkipIdle());
            }
            return false;
        }
        skipHold += Time.unscaledDeltaTime;
        if (skipHold >= SkipHoldSeconds)
        {
            EndTutorial(true);
            return true;
        }
        ui.SetSkip(TutorialText.SkipProgress(Mathf.RoundToInt(skipHold / SkipHoldSeconds * 100f)));
        return false;
    }
    private void EndTutorial(bool skipped)
    {
        if (!running)
            return;

        running = false;
        TutorialFlag.MarkDone();
        Coordinator.instance.AutoSave();

        if (skipped)
        {
            CloseBox();
            return;
        }
        state.popupDone = true;
        state.step = TutorialText.DoneStep;
        ui.ShowSkip(false);
        ui.SetStep(TutorialText.Title(state.step));
        ui.SetBody(TutorialText.Body(state.step));
        ui.SetHint(TutorialText.HintDone());
        ui.ShowHighLight(null);
    }
    private void CloseBox()
    {
        state.popupDone = false;
        ui.Hide();
    }
    private static bool SpacePressed()
    {
        Keyboard kb = Keyboard.current;
        return kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
    }
    private void EnsureTurnipSeed()
    {
        if (TutorialFarm.IsSeedOnHotbar(turnip))
            return;
        if (Inventory.instance.TryGetSeeds(turnip) <= 0)
            Inventory.instance.AddSeeds(turnip, 1);
        Inventory.instance.MoveSeedToHotBar(turnip);
    }
    public static bool BlocksPanel(UIPanel panel)
    {
        if(!IsRunning)
            return false;
        if (panel == UIPanel.Settings)
            return false;
        int s = instance.state.step;
        if (s == 6 || s == 7)
            return panel != UIPanel.Shop;
        if (s == 8 || s == 13)
            return panel != UIPanel.Inventory;
        if (s == 12)
            return panel != UIPanel.Experiment;
        return false;
    }
}