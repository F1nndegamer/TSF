using UnityEngine;
using Unity.Scripting.LifecycleManagement;

[System.Serializable]
[AutoStaticsCleanup]
public partial class PlantInstance
{
    public PlantData data;
    public float growthProgress;
    public int currentStage;
    public PlantInstance(PlantData plantData)
    {
        data = plantData;
        growthProgress = 0f;
        currentStage = 0;
    }
    public bool IsFullyGrown()
    {
        return growthProgress >= data.seeds.growthTime;
    }
}