
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[AutoStaticsCleanup]
public static partial class GameManager
{
    public static int Money = 20;
    public static int Day = 1;
    public static bool IsInventoryOpen = false;
    public static bool Paused = false;
    public static Vector3Int MousePosition;
}