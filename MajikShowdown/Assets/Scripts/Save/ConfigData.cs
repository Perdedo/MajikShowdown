using System;

[Serializable]
public class ConfigData
{
    public int selectedRes;
    public int screenMode;
    public int antiAliasing;
    public float master;
    public float music;
    public float sfx;
    public bool vsyncEnabled;
    public bool showFPS;
    public float cameraSensitivityMultiplier;

    public ConfigData(int selectedRes, int screenMode, int antiAliasing, float master, float music, float sfx, bool vSync = false, bool showFPS = false, float cameraSensitivityMultiplier = 1f)
    {
        this.selectedRes = selectedRes;
        this.screenMode = screenMode;
        this.antiAliasing = antiAliasing;
        this.master = master;
        this.music = music;
        this.sfx = sfx;
        this.vsyncEnabled = vSync;
        this.showFPS = showFPS;
        this.cameraSensitivityMultiplier = cameraSensitivityMultiplier;
    }
}