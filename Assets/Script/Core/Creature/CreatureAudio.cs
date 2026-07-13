using UnityEngine;

/// <summary>
/// Basit ses yoneticisi (singleton). Sahnelerde tutulur; olaylardan
/// CreatureAudio.Instance?.Jump() gibi cagrilir. Muzik loop calar.
/// </summary>
public class CreatureAudio : MonoBehaviour
{
    public static CreatureAudio Instance { get; private set; }

    [Header("SFX klipleri")]
    public AudioClip jump;
    public AudioClip land;
    public AudioClip morph;     // donusum
    public AudioClip pickup;    // Oz toplama
    public AudioClip ability;   // yetenek kullanimi
    public AudioClip hit;       // hasar

    [Header("Muzik")]
    public AudioClip music;

    [Range(0, 1)] public float sfxVolume = 0.7f;
    [Range(0, 1)] public float musicVolume = 0.35f;

    AudioSource sfxSrc, musSrc;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        sfxSrc = gameObject.AddComponent<AudioSource>();
        sfxSrc.playOnAwake = false;

        musSrc = gameObject.AddComponent<AudioSource>();
        musSrc.loop = true; musSrc.playOnAwake = false;

        // kayitli ayarlari uygula
        musicVolume = GameSettings.MusicVolume;
        sfxVolume = GameSettings.SfxVolume;
        musSrc.volume = musicVolume;
        if (music != null) { musSrc.clip = music; musSrc.Play(); }
    }

    /// <summary>Ayar menusunden canli ses guncelleme.</summary>
    public void SetVolumes(float music, float sfx)
    {
        musicVolume = music; sfxVolume = sfx;
        if (musSrc != null) musSrc.volume = music;
    }

    void Play(AudioClip c) { if (c != null && sfxSrc != null) sfxSrc.PlayOneShot(c, sfxVolume); }

    public void Jump() => Play(jump);
    public void Land() => Play(land);
    public void Morph() => Play(morph);
    public void Pickup() => Play(pickup);
    public void Ability() => Play(ability);
    public void Hit() => Play(hit);
}
