using UnityEngine;
using System;
using Unity.Scripting.LifecycleManagement;
[Serializable]

[AutoStaticsCleanup]
public partial class ShopData
{
    public string itemName;
    public PlantData plantData;
    [TextArea(2, 5)]
    public string customDescripton;
}
