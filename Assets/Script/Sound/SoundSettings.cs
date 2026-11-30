
using UnityEngine;
using System;

public static class SoundSettings
{
    public const float DefaultMaster = 0.5f;
    public const float DefaultTower = 0.5f;
    public const float DefaultBGM = 0.1f;

    public static float MasterVolume { get; private set; }
    public static float TowerVolume { get; private set; }
    public static float BGMVolume { get; private set; }

    public static event Action OnVolumeChanged;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        OnVolumeChanged = null;
        Load();
    }

    public static void Load()
    {
        MasterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "MasterVolume", DefaultMaster));

        TowerVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "TowerVolume", DefaultTower));

        BGMVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "BGMVolume", DefaultBGM));

        Apply();
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(
            "MasterVolume", MasterVolume);

        Apply();
    }

    public static void SetTowerVolume(float value)
    {
        TowerVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(
            "TowerVolume", TowerVolume);

        Apply();
    }

    public static void SetBGMVolume(float value)
    {
        BGMVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(
            "BGMVolume", BGMVolume);

        Apply();
    }

    public static void ResetDefaults()
    {
        MasterVolume = DefaultMaster;
        TowerVolume = DefaultTower;
        BGMVolume = DefaultBGM;

        PlayerPrefs.SetFloat(
            "MasterVolume", MasterVolume);

        PlayerPrefs.SetFloat(
            "TowerVolume", TowerVolume);

        PlayerPrefs.SetFloat(
            "BGMVolume", BGMVolume);

        Apply();
        Save();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    private static void Apply()
    {
        AudioListener.volume = MasterVolume;
        OnVolumeChanged?.Invoke();
    }
}
