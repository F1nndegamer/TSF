using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

public static class TutorialText
{
    public const int FirstStep = 1;
    public const int LastStep = 13;
    public const int DoneStep = LastStep + 1;

    public static string Title(int step)
    {
        if (step == 0) return "WELCOME";
        if (step == DoneStep) return "TUTORIAL COMPLETE";
        return "STEP " + Mathf.Clamp(step, FirstStep, LastStep) + " OF " + LastStep;
    }
    public static string SkipIdle() => "Hold [F1] to skip";
    public static string SkipProgress(int percent) => "Keep holding to skip.... " + percent + "%";
    public static string Body(int step)
    {
        switch (step)
        {
            case 0:
                return "Welcome to Crops and Crafts! In a short amount of time you will tille, plant, sell and make a new crop";
            case 1:
                return "Pick up the Hoe [1] and click a grass tile inside the fence to till the soil";
            case 2:
                return "Press [2] for the Watering Can and click the tilled soil to water it.";
            case 3:
                return "Press [5] for the Turnip seed and click the soil to plant it.";
            case 4:
                return "Your Turnip is growing. Crops grow only on watered soil. Wait for it to grow.";
            case 5:
                return "Your turnip is done growing! Press [3] for the scythe and click the turnip to harvest it.";
            case 6:
                return "Press [" + Key("Player/ToggleShop", "T") + "] To open the Shop. Open the SELL tab, pick the turnip and sell both Turnips.";
            case 7:
                return "Open the Shop [" + Key("Player/ToggleShop", "T") + "], go to BUY, and buy 2 DIFFERENT seeds.";
            case 9:
                return "Press [2] for the Watering Can and click both planted crops to water them.";
            case 10:
                return "Both crops are growing! Wait for both to finish";
            case 11:
                return "Both crops are done! Press [3] for the scythe and harvest them!";
            case 12:
                return "Press [" + Key("Player/ToggleExperiment", "Tab") + "] To open the Experiment menu";
            case DoneStep:
                return "Tutorial Done! You tilled, grew bought combines and planted a new crop!";
            default:
                return "";

        }
    }
    public static string Step8Body(bool inventoryOpen, int seedsOnHotbar, int planted)
    {
        if (inventoryOpen)
            return "Hold shift and click bioth seeds to move them to your hotbar.";
        if (seedsOnHotbar < 2)
            return "Press [" + Key("Player/ToggleInventory", "E") + "] to open your inventory. Hold shift and click bioth seeds to move them to your hotbar.";
        if (planted == 0)
            return "Close the inventory. Pick a seed on your hotbar, till and water the soil to plant it";
        return "Pick your other seed on the hotbar and plant it on the tilled soil.";
    }
    public static string Step13Body(PlantData crop, bool seedsOnHotbar)
    {
        if (crop == null)
            return "Put the new seed on your hotbar and plant it on soil.";
        bool species = crop.basePlantData == null;
        string made = "You made a new " + (species ? "species" : "type") + ": " + crop.plantName + "! ";
        if (!seedsOnHotbar)
            return made + "Press [" + Key("Player/ToggleInventory", "E") + "] then shift-click/drag the new seed to move it to your hotbar.";
        return made + "Select the new seed on your hotbar and click tilled soil to plant it.";
    }
    public static string HintStart() => "Press [Space] to start.";
    public static string HintDone() => "Press [Space] to close this box.";
    public static string HintDrySoil() => "Soil is dry! Press [2] and water it again";
    public static string HintTurnipMissing() => "The Turnip is gone. Plant another Turnip seed.";
    public static string HintTurnipGrowth(int percent) => "Turip growth: " + percent + "%";
    public static string HintTurnipsLeft(int count) => "Turnips left to sell: " + count;
    public static string HintSeedKinds(int kinds) => "Different seeds owned: " + kinds + " / 2";
    public static string HintSeedsOnHotbar(int count) => "Seeds on hotbar: " + count + " / 2";
    public static string HintPlanted(int count) => "Planted: " + count + " / 2";
    public static string HintWatered(int count) => "Watered: " + count + " / 2";
    public static string HintGrowth(int percentA, int percentB) => "Growth: " + percentA + "% and " + percentB + "%";
    public static string HintHavested(int count) => "Harvested: " + count + " / 2";
    public static string HintPickTwoCrops() => "Click a crop, then a different crop.";
    public static string HintPickOtherCrop() => "Click the other crop";
    public static string HintSameCrop() => "PICK TWO DIFFERENT CROPS OMG";
    public static string HintPressCombine() => "Now press combine";
    public static string HintNewSeed() => "Press [" + Key("Player/ToggleInventory", "E") + "] and shift+click the new seed.";

    private static string Key(string actionPath, string fallback)
    {
        string shown = InputManager.instance.GetBinding(actionPath);
        return string.IsNullOrWhiteSpace(shown) ? fallback : shown;
    }
}