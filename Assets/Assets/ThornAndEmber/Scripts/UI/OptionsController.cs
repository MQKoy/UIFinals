using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsController : MonoBehaviour
{
    public Slider volumeSlider;
    public TMP_Text volumeValue;
    public Toggle fullscreenToggle;

    const string VolumeKey = "te_volume";
    const string FullscreenKey = "te_fullscreen";

    void Awake()
    {
        float v = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        bool fs = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        volumeSlider.SetValueWithoutNotify(v);
        fullscreenToggle.SetIsOnWithoutNotify(fs);
        ApplyVolume(v);

        volumeSlider.onValueChanged.AddListener(ApplyVolume);
        fullscreenToggle.onValueChanged.AddListener(ApplyFullscreen);
    }

    void ApplyVolume(float v)
    {
        AudioListener.volume = v;
        volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
        PlayerPrefs.SetFloat(VolumeKey, v);
    }

    void ApplyFullscreen(bool on)
    {
        Screen.fullScreen = on;
        PlayerPrefs.SetInt(FullscreenKey, on ? 1 : 0);
    }
}
