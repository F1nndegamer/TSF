using JetBrains.Annotations;
using Unity.VisualScripting;
using UnityEngine;

public class TutorialSteps
{
    public static bool IsDone(TutorialState s)
    {
        switch (s.step)
        {
            case 1:
                return TutorialFarm.AnySoilPrepared();
            case 2:
                return TutorialFarm.AnyTileWatered();
            case 3:
                if (TutorialFarm.FindCrop(s.turnip, out Vector3Int found))
                {
                    s.turnipPos = found;
                    s.hasTurnipPos = true;
                    return true;
                }
                return false;
            case 4:
                return s.hasTurnipPos && TutorialFarm.IsGrown(s.turnipPos);
            case 5:
                return Inventory.instance.TryGetPlant(s.turnip) > 0;
            case 6:
                return Inventory.instance.TryGetPlant(s.turnip) <= 0;
            case 7:
                return TutorialFarm.OwnedSeedTyped().Count >= 2;
            case 8:
                return PlantedCount(s) >= 2;
            case 9:
                return WateredCount(s) >= 2;
            case 10:
                return s.cropA != null && s.cropB != null && GrownOrCollected(s.cropA, s.posA) && GrownOrCollected(s.cropB, s.posB);
            case 11:
                return HarvestedCount(s) >= 2;
            case 12:
                return TryGetCombineResult(s);
            case 13:
                return s.combinedResult != null && TutorialFarm.FindCrop(s.combinedResult, out _);
            default:
                return false;
        }
    }
    private static bool GrownOrCollected(PlantData crop, Vector3Int pos)
    {
        return TutorialFarm.IsGrown(pos) || Inventory.instance.TryGetPlant(crop) > 0;
    }
    public static int PlantedCount(TutorialState s)
    {
        TrackPlantedSeeds(s);
        return (s.cropA != null ? 1 : 0) + (s.cropB != null ? 1 : 0);
    }
    public static int WateredCount(TutorialState s)
    {
        int count = 0;
        if (s.cropA != null && TutorialFarm.IsWateredCrop(s.posA))
            count++;
        if (s.cropB != null && TutorialFarm.IsWateredCrop(s.posB))
            count++;
        return count;
    }
    public static int HarvestedCount(TutorialState s)
    {
        int count = 0;
        if (s.cropA != null && TutorialFarm.IsHarvested(s.posA, s.cropA))
            count++;
        if (s.cropB != null && TutorialFarm.IsHarvested(s.posB, s.cropB))
            count++;
        return count;
    }
    public static bool TryGetCombineResult(TutorialState s)
    {
        if (s.combinedResult != null)
            return true;
        if (ExperimentManager.instance.slotC == null)
            return false;
        if (Inventory.instance.TryGetSeeds(ExperimentManager.instance.slotC) <= 0)
            return false;
        s.combinedResult = ExperimentManager.instance.slotC;
        return true;
    }
    private static void TrackPlantedSeeds(TutorialState state)
    {
        if (state.cropA == null)
        {
            foreach (PlantData seed in state.boughtSeeds)
            {
                if (TutorialFarm.FindCrop(seed, out Vector3Int pos))
                {
                    state.cropA = seed;
                    state.posA = pos;
                    break;
                }
            }
        }
        if (state.cropA != null && state.cropB == null)
        {
            foreach (PlantData seed in state.boughtSeeds)
            {
                if (seed == state.cropA)
                    continue;
                if (TutorialFarm.FindCrop(seed, out Vector3Int pos))
                {
                    state.cropB = seed;
                    state.posB = pos;
                    break;
                }
            }
        }
    }
}