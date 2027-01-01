using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.Utilities;

public class TutorialState
{
    public PlantData turnip;
    public int step = -1;
    public bool popupDone;

    public Vector3Int turnipPos;
    public bool hasTurnipPos;

    public readonly List<PlantData> boughtSeeds = new();
    public PlantData cropA;
    public PlantData cropB;

    public Vector3Int posA;
    public Vector3Int posB;

    public PlantData combinedResult;
}