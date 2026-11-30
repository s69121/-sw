
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SoundSettingsUI : MonoBehaviour
{
    public Slider masterSlider;
    public Slider towerSlider;
    public Slider bgmSlider;

    public TMP_Text masterValue;
    public TMP_Text towerValue;
    public TMP_Text bgmValue;

    private void OnEnable()
    {
        RefreshUI();

        masterSlider.onValueChanged.AddListener(ChangeMaster);
        towerSlider.onValueChanged.AddListener(ChangeTower);
        bgmSlider.onValueChanged.AddListener(ChangeBGM);
    }

    private void OnDisable()
    {
        masterSlider.onValueChanged.RemoveListener(ChangeMaster);
        towerSlider.onValueChanged.RemoveListener(ChangeTower);
        bgmSlider.onValueChanged.RemoveListener(ChangeBGM);

        SoundSettings.Save();
    }

    private void ChangeMaster(float value)
    {
        SoundSettings.SetMasterVolume(value);
        UpdateText(masterValue, value);
    }

    private void ChangeTower(float value)
    {
        SoundSettings.SetTowerVolume(value);
        UpdateText(towerValue, value);
    }

    private void ChangeBGM(float value)
    {
        SoundSettings.SetBGMVolume(value);
        UpdateText(bgmValue, value);
    }

    private void UpdateText(TMP_Text label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void RefreshUI()
    {
        masterSlider.SetValueWithoutNotify(SoundSettings.MasterVolume);
        towerSlider.SetValueWithoutNotify(SoundSettings.TowerVolume);
        bgmSlider.SetValueWithoutNotify(SoundSettings.BGMVolume);

        UpdateText(masterValue, SoundSettings.MasterVolume);
        UpdateText(towerValue, SoundSettings.TowerVolume);
        UpdateText(bgmValue, SoundSettings.BGMVolume);
    }

    public void ResetSettings()
    {
        SoundSettings.ResetDefaults();
        RefreshUI();
    }
}
