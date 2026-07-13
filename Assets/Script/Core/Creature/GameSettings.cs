using UnityEngine;

/// <summary>Persistent settings (PlayerPrefs). Master volume applies globally via AudioListener;
/// music/sfx apply to CreatureAudio. Fullscreen applies to Screen. Applied on boot.</summary>
public static class GameSettings
{
    const string KMaster = "opt_master_vol";
    const string KMusic = "creature_music_vol";
    const string KSfx = "creature_sfx_vol";
    const string KFull = "opt_fullscreen";
    const string KQuality = "opt_quality";
    const string KVSync = "opt_vsync";
    const string KResW = "opt_res_w";
    const string KResH = "opt_res_h";

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KMaster, 1f);
        set { PlayerPrefs.SetFloat(KMaster, Mathf.Clamp01(value)); Apply(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(KMusic, 0.35f);
        set { PlayerPrefs.SetFloat(KMusic, Mathf.Clamp01(value)); Apply(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KSfx, 0.7f);
        set { PlayerPrefs.SetFloat(KSfx, Mathf.Clamp01(value)); Apply(); }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KFull, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(KFull, value ? 1 : 0); Screen.fullScreen = value; }
    }

    public static int QualityLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KQuality, QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        set
        {
            int lv = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            PlayerPrefs.SetInt(KQuality, lv);
            QualitySettings.SetQualityLevel(lv, true);
        }
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt(KVSync, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(KVSync, value ? 1 : 0); QualitySettings.vSyncCount = value ? 1 : 0; }
    }

    /// <summary>Stored resolution width (0 = use current/native).</summary>
    public static int ResWidth => PlayerPrefs.GetInt(KResW, 0);
    public static int ResHeight => PlayerPrefs.GetInt(KResH, 0);

    public static void SetResolution(int w, int h)
    {
        PlayerPrefs.SetInt(KResW, w);
        PlayerPrefs.SetInt(KResH, h);
        Screen.SetResolution(w, h, Fullscreen);
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        if (CreatureAudio.Instance != null)
            CreatureAudio.Instance.SetVolumes(MusicVolume, SfxVolume);
    }

    /// <summary>Apply persisted settings once at startup, in every scene.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        AudioListener.volume = MasterVolume;
        QualitySettings.SetQualityLevel(QualityLevel, true);
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        if (ResWidth > 0 && ResHeight > 0)
            Screen.SetResolution(ResWidth, ResHeight, Fullscreen);
        else
            Screen.fullScreen = Fullscreen;
    }
}
