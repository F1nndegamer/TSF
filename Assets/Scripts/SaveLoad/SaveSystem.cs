using System.IO;
using UnityEngine;

public static class SaveSystem
{
    public static string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");
    public static string TempPath => SavePath + ".tmp";

    public static void Save(SaveData data)
    {
        string json = JsonUtility.ToJson(data, prettyPrint: true);
        File.WriteAllText(TempPath, json);

        if (File.Exists(SavePath))
            File.Replace(TempPath, SavePath, null);
        else
            File.Move(TempPath, SavePath);
    }
    public static bool TryLoad(out SaveData data)
    {
        data = null;
        if (!File.Exists(SavePath)) return false;

        try
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<SaveData>(json);
            return data != null;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Load failed");
            Debug.LogWarning(e.Message);
            try
            {
                File.Copy(SavePath, SavePath + ".broken", true);
            }
            catch { }
            data = null;
            return false;
        }
    }
    public static void Reset()
    {
        if (File.Exists(SavePath))
            File.Delete(SavePath);
        if (File.Exists(TempPath))
            File.Delete(TempPath);
    }
}