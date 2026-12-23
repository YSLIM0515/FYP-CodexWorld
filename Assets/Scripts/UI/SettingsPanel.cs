using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    public GameObject panelRoot;
    public Button openButton;
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Text masterValue;
    public Text musicValue;
    public Text sfxValue;
    public Dropdown resolutionDropdown;
    public Toggle fullscreenToggle;
    public Dropdown languageDropdown;
    public Toggle colorBlindToggle;
    public Button saveButton;
    public Button cancelButton;
    public Button restoreButton;

    readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

    void Awake()
    {
        GameSettings.Load();
        BuildResolutionOptions();
        if (masterSlider) masterSlider.onValueChanged.AddListener(v => { SetLabel(masterValue, v); AudioListener.volume = v; });
        if (musicSlider) musicSlider.onValueChanged.AddListener(v => { SetLabel(musicValue, v); GameSettings.SetMixerVolume("MusicVol", v); });
        if (sfxSlider) sfxSlider.onValueChanged.AddListener(v => { SetLabel(sfxValue, v); GameSettings.SetMixerVolume("SFXVol", v); });
        if (colorBlindToggle) colorBlindToggle.onValueChanged.AddListener(ColorBlindMode.Apply);

        Hide();
    }

    System.Collections.IEnumerator Start()
    {
        yield return null;
        GameSettings.ApplyAudio();
    }

    // ---------------- Open / close ----------------

    public void Open()
    {
        GameSettings.Load();    
        PullFromSettings();
        Root().SetActive(true);
        transform.SetAsLastSibling();
    }

  
    public void Close()
    {
        GameSettings.Load();
        Hide();
    }

    public void Save()
    {
        PushToSettings();
        GameSettings.Save();
        Hide();
    }

    public void RestoreDefaults()
    {
        GameSettings.RestoreDefaults();
        PullFromSettings();  
    }

    void Hide() => Root().SetActive(false);

    GameObject Root() => panelRoot != null ? panelRoot : gameObject;

    // ---------------- Sync helpers ----------------

    void PullFromSettings()
    {
        if (masterSlider) masterSlider.value = GameSettings.Master;
        if (musicSlider) musicSlider.value = GameSettings.Music;
        if (sfxSlider) sfxSlider.value = GameSettings.Sfx;
        if (fullscreenToggle) fullscreenToggle.isOn = GameSettings.Fullscreen;
        if (colorBlindToggle) colorBlindToggle.isOn = GameSettings.ColorBlind;
        if (languageDropdown && languageDropdown.options.Count > 0)
            languageDropdown.value = Mathf.Clamp(GameSettings.Language, 0, languageDropdown.options.Count - 1);
        if (resolutionDropdown && _resolutions.Count > 0)
            resolutionDropdown.value = CurrentResolutionIndex();

        SetLabel(masterValue, GameSettings.Master);
        SetLabel(musicValue, GameSettings.Music);
        SetLabel(sfxValue, GameSettings.Sfx);
    }

    void PushToSettings()
    {
        if (masterSlider) GameSettings.Master = masterSlider.value;
        if (musicSlider) GameSettings.Music = musicSlider.value;
        if (sfxSlider) GameSettings.Sfx = sfxSlider.value;
        if (fullscreenToggle) GameSettings.Fullscreen = fullscreenToggle.isOn;
        if (colorBlindToggle) GameSettings.ColorBlind = colorBlindToggle.isOn;
        if (languageDropdown) GameSettings.Language = languageDropdown.value;
        if (resolutionDropdown && _resolutions.Count > 0)
        {
            var r = _resolutions[Mathf.Clamp(resolutionDropdown.value, 0, _resolutions.Count - 1)];
            GameSettings.ResWidth = r.x;
            GameSettings.ResHeight = r.y;
        }
    }

    static readonly Vector2Int[] CommonResolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
    };

    void BuildResolutionOptions()
    {
        if (resolutionDropdown == null) return;
        _resolutions.Clear();
        _resolutions.AddRange(CommonResolutions);

        var options = new List<string>();
        foreach (var r in _resolutions) options.Add($"{r.x} x {r.y}");
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    int CurrentResolutionIndex()
    {
        for (int i = 0; i < _resolutions.Count; i++)
            if (_resolutions[i].x == GameSettings.ResWidth && _resolutions[i].y == GameSettings.ResHeight)
                return i;
        return _resolutions.Count - 1;
    }

    static void SetLabel(Text label, float value01)
    {
        if (label) label.text = Mathf.RoundToInt(value01 * 100f) + "%";
    }
}
