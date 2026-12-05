using System;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private static string ConfigPath => Path.Combine(Application.persistentDataPath, "configSave.json");

    public static void SaveConfig(ConfigData data)
    {
        if (data == null)
        {
            return;
        }
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(ConfigPath, json);
        }
        catch (Exception e)
        {
            return;
        }
    }

    public static ConfigData LoadConfig(ref bool success)
    {
        success = false;
        if (!File.Exists(ConfigPath))
        {
            return new ConfigData(0, 0, 0, 0f, -15f, -15f, false);
        }
        try
        {
            string json = File.ReadAllText(ConfigPath);
            ConfigData loadedData = JsonUtility.FromJson<ConfigData>(json);
            if (loadedData == null)
            {
                return new ConfigData(0, 0, 0, 0f, -15f, -15f, false);
            }
            if (loadedData.cameraSensitivityMultiplier <= 0f ||
            float.IsNaN(loadedData.cameraSensitivityMultiplier) ||
            float.IsInfinity(loadedData.cameraSensitivityMultiplier))
            {
                loadedData.cameraSensitivityMultiplier = 1f;
            }
            loadedData.cameraSensitivityMultiplier = Mathf.Clamp(loadedData.cameraSensitivityMultiplier, 0.5f, 2f);
            success = true;
            return loadedData;
        }
        catch (Exception e)
        {
            return new ConfigData(0, 0, 0, 0f, -15f, -15f, false);
        }
    }
}