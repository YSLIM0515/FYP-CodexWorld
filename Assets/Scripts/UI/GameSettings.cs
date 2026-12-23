using UnityEngine;

public static class GameSettings
{
    // Defaults match the mock-up (75% / 50% / 90%).
    public const float DefMaster = 0.75f, DefMusic = 0.5f, DefSfx = 0.9f;
    public const bool DefFullscreen = true, DefColorBlind = false;
    public const int DefLanguage = 0;

    const string KMaster = "cw_set_master", KMusic = "cw_set_music", KSfx = "cw_set_sfx",
                 KResW = "cw_set_resw", KResH = "cw_set_resh", KFull = "cw_set_full",
                 KLang = "cw_set_lang", KCb = "cw_set_cb";

    public static float Master, Music, Sfx;
    public static int ResWidth, ResHeight, Language;
    public static bool Fullscreen, ColorBlind;

    public static void Load()
    {
        Master = PlayerPrefs.GetFloat(KMaster, DefMaster);
        Music = PlayerPrefs.GetFloat(KMusic, DefMusic);
        Sfx = PlayerPrefs.GetFloat(KSfx, DefSfx);
        ResWidth = PlayerPrefs.GetInt(KResW, Screen.currentResolution.width);
        ResHeight = PlayerPrefs.GetInt(KResH, Screen.currentResolution.height);
        Fullscreen = PlayerPrefs.GetInt(KFull, DefFullscreen ? 1 : 0) == 1;
        Language = PlayerPrefs.GetInt(KLang, DefLanguage);
        ColorBlind = PlayerPrefs.GetInt(KCb, DefColorBlind ? 1 : 0) == 1;
        ApplyAudio();
        ApplyAccessibility();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat(KMaster, Master);
        PlayerPrefs.SetFloat(KMusic, Music);
        PlayerPrefs.SetFloat(KSfx, Sfx);
        PlayerPrefs.SetInt(KResW, ResWidth);
        PlayerPrefs.SetInt(KResH, ResHeight);
        PlayerPrefs.SetInt(KFull, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(KLang, Language);
        PlayerPrefs.SetInt(KCb, ColorBlind ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudio();
        ApplyAccessibility();
        ApplyDisplay();
    }

    public static void RestoreDefaults()
    {
        Master = DefMaster;
        Music = DefMusic;
        Sfx = DefSfx;
        ResWidth = Screen.currentResolution.width;
        ResHeight = Screen.currentResolution.height;
        Fullscreen = DefFullscreen;
        Language = DefLanguage;
        ColorBlind = DefColorBlind;
    }

    static UnityEngine.Audio.AudioMixer _mixer;
    static UnityEngine.Audio.AudioMixer Mixer =>
        _mixer != null ? _mixer : _mixer = Resources.Load<UnityEngine.Audio.AudioMixer>("GameAudioMixer");

    public static void ApplyAudio()
    {
        AudioListener.volume = Master;
        SetMixerVolume("MusicVol", Music);
        SetMixerVolume("SFXVol", Sfx);
    }

    public static void SetMixerVolume(string param, float linear)
    {
        if (Mixer != null)
            Mixer.SetFloat(param, linear > 0.0001f ? Mathf.Log10(linear) * 20f : -80f);
    }

    public static void ApplyAccessibility() => ColorBlindMode.Apply(ColorBlind);

    public static void ApplyDisplay()
    {
        if (ResWidth > 0 && ResHeight > 0)
            Screen.SetResolution(ResWidth, ResHeight, Fullscreen);
        else
            Screen.fullScreen = Fullscreen;
    }
}
