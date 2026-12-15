using UnityEngine;

public static class TutorialFlag
{
    private const string Key = "TutorialDone";
    public static bool IsDone => PlayerPrefs.GetInt(Key, 0) == 1;

    public static void MarkDone()
    {
        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.Save();
    }
    public static void ResetFlag()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}