using UnityEngine;

public static class TutorialFlag
{
    private const string Key = "TutorialDone";
    private const string ActiveKey = "TutorialActive";
    public static bool IsDone => PlayerPrefs.GetInt(Key, 0) == 1;

    public static bool IsActive => PlayerPrefs.GetInt(ActiveKey, 0) == 1;
    public static void MarkActive()
    {
        PlayerPrefs.SetInt(ActiveKey, 1);
        PlayerPrefs.Save();
    }
    public static void MarkDone()
    {
        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.DeleteKey(ActiveKey);
        PlayerPrefs.Save();
    }
    public static void ResetFlag()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey(ActiveKey);
        PlayerPrefs.Save();
    }
}