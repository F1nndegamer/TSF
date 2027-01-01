using UnityEngine;
using UnityEngine.UI;

public class TutorialGuide
{
    public static void Refresh(TutorialUI ui, TutorialState state)
    {
        ui.SetStep(TutorialText.Title(state.step));
        ui.SetBody(Body(state));
        ui.SetHint(Hint(state));
        ui.ShowHighLight(HighLightTarget(state));
    }
    private static string Body(TutorialState state)
    {
        switch (state.step)
        {
            case 8:
                bool inventoryOpen = UIManager.instance.IsOpen(UIPanel.Inventory);
                return TutorialText.Step8Body(inventoryOpen, TutorialFarm.CountSeedsOnHotbar(state.boughtSeeds), TutorialSteps.PlantedCount(state));
            case 13:
                return TutorialText.Step13Body(state.combinedResult, TutorialFarm.IsSeedOnHotbar(state.combinedResult));
            default:
                return TutorialText.Body(state.step);
        }
    }
    private static string Hint(TutorialState state)
    {
        switch (state.step)
        {
            case 0:
                return TutorialText.HintStart();
            case 4:
                if (TutorialFarm.PlantAt(state.turnipPos) == null)
                    return TutorialText.HintTurnipMissing();
                if (TutorialFarm.IsTileDry(state.turnipPos))
                    return TutorialText.HintDrySoil();
                return TutorialText.HintTurnipGrowth(TutorialFarm.GrowthPercent(state.turnipPos));
            case 6:
                return TutorialText.HintTurnipsLeft(Mathf.Max(0, Inventory.instance.TryGetPlant(state.turnip)));
            case 7:
                return TutorialText.HintSeedKinds(TutorialFarm.OwnedSeedTyped().Count);
            case 8:
                if (TutorialFarm.CountSeedsOnHotbar(state.boughtSeeds) < 2)
                    return TutorialText.HintSeedsOnHotbar(TutorialFarm.CountSeedsOnHotbar(state.boughtSeeds));
                return TutorialText.HintPlanted(TutorialSteps.PlantedCount(state));
            case 9:
                return TutorialText.HintWatered(TutorialSteps.WateredCount(state));
            case 10:
                if ((!TutorialFarm.IsGrown(state.posA) && TutorialFarm.IsTileDry(state.posA)) ||
                (!TutorialFarm.IsGrown(state.posB) && TutorialFarm.IsTileDry(state.posB)))
                    return TutorialText.HintDrySoil();
                return TutorialText.HintGrowth(TutorialFarm.GrowthPercent(state.posA), TutorialFarm.GrowthPercent(state.posB));
            case 11:
                return TutorialText.HintHavested(TutorialSteps.HarvestedCount(state));
            case 12:
                return ExperimentHint();
            case 13:
                return state.combinedResult != null && !TutorialFarm.IsSeedOnHotbar(state.combinedResult) ? TutorialText.HintNewSeed() : "";
            default:
                return "";
        }
    }
    private static string ExperimentHint()
    {
        bool hasA = ExperimentManager.instance.slotA != null;
        bool hasB = ExperimentManager.instance.slotB != null;

        if (hasA && hasB && ExperimentManager.instance.slotA == ExperimentManager.instance.slotB)
            return TutorialText.HintSameCrop();
        if (hasA && hasB)
            return TutorialText.HintPressCombine();
        if (hasA || hasB)
            return TutorialText.HintPickOtherCrop();
        if (UIManager.instance.IsOpen(UIPanel.Experiment))
            return TutorialText.HintPickTwoCrops();
        return "";
    }
    private static RectTransform HighLightTarget(TutorialState state)
    {
        bool panelOpen = UIManager.instance.HasOpenPanel();
        switch (state.step)
        {
            case 1:
                return panelOpen ? null : HotBarSlotRect(Function.Hoe, null);
            case 2:
            case 9:
                return panelOpen ? null : HotBarSlotRect(Function.Can, null);
            case 3:
                return panelOpen ? null : HotBarSlotRect(Function.Seeds, state.turnip);
            case 5:
            case 11:
                return panelOpen ? null : HotBarSlotRect(Function.Sythe, null);
            case 6:
                return PanelButton(Shop.instance.sellTabButton, UIPanel.Shop);
            case 7:
                return PanelButton(Shop.instance.buyTabButton, UIPanel.Shop);
            case 12:
                if (ExperimentManager.instance.slotA == null || ExperimentManager.instance.slotB == null || ExperimentManager.instance.slotA == ExperimentManager.instance.slotB)
                    return null;
                return PanelButton(ExperimentManager.instance.combineButton, UIPanel.Experiment);
            case 13:
                return panelOpen ? null : HotBarSlotRect(Function.Seeds, state.combinedResult);
            default:
                return null;
        }
    }
    private static RectTransform HotBarSlotRect(Function function, PlantData data)
    {
        int slots = Mathf.Min(TileUpdater.instance.barslots.Count, TileUpdater.instance.hotBarContainerParent.childCount);
        for (int i = 0; i < slots; i++)
        {
            HotBarSlot slot = TileUpdater.instance.barslots[i];
            if (slot == null || slot.function != function)
                continue;
            if (function == Function.Seeds && slot.data != data)
                continue;
            return TileUpdater.instance.hotBarContainerParent.GetChild(i) as RectTransform;
        }
        return null;
    }
    private static RectTransform PanelButton(Button button, UIPanel panel)
    {
        if (!UIManager.instance.IsOpen(panel))
            return null;
        return button.transform as RectTransform;
    }
}