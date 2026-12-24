using System.Collections;
using System.Collections.Generic;
using UnityEngine;





public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    [Header("SFX Clips")]
    public AudioClip sfxLaser;
    public AudioClip sfxHit;
    public AudioClip sfxEMP;
    public AudioClip sfxTimeSlow;
    public AudioClip sfxShard;
    public AudioClip sfxDash;
    public AudioClip sfxExfil;
    public AudioClip sfxDeath;

    [Header("Background Music")]
    public AudioClip bgmClip;

    [Header("Volume")]
    [Range(0f, 1f)] public float sfxVolume  = 0.8f;
    [Range(0f, 1f)] public float musicVolume = 0.4f;

    [Header("Optional AudioMixer (exposed params MusicVol / SFXVol)")]
    public UnityEngine.Audio.AudioMixer masterMixer;
    public UnityEngine.Audio.AudioMixerGroup musicGroup;
    public UnityEngine.Audio.AudioMixerGroup sfxGroup;

    private AudioSource sfxSource;
    private AudioSource musicSource;

    public void SetMusicVolume(float slider)
    {
        slider = Mathf.Clamp01(slider);
        musicVolume = slider * slider;
        PlayerPrefs.SetFloat("MusicVol", slider);
        if (masterMixer != null) masterMixer.SetFloat("MusicVol", SliderToDb(slider));
        if (musicSource != null) musicSource.volume = musicVolume;
    }

    public void SetSfxVolume(float slider)
    {
        slider = Mathf.Clamp01(slider);
        sfxVolume = slider * slider;
        PlayerPrefs.SetFloat("SFXVol", slider);
        if (masterMixer != null) masterMixer.SetFloat("SFXVol", SliderToDb(slider));
    }

    void Start()
    {
        
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;
        sfxSource.playOnAwake = false;

        
        musicSource = GetComponents<AudioSource>().Length > 1 ? GetComponents<AudioSource>()[1] : gameObject.AddComponent<AudioSource>();
        if (musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;
        musicSource.loop        = true;
        musicSource.playOnAwake = false;
        musicSource.volume      = musicVolume;

        if (bgmClip != null)
        {
            musicSource.clip = bgmClip;
            musicSource.Play();
        }
    }

    

    public void PlayLaser()    => Play(sfxLaser);
    public void PlayHit()      => Play(sfxHit);
    public void PlayEMP()      => Play(sfxEMP);
    public void PlayTimeSlow() => Play(sfxTimeSlow);
    public void PlayShard()    => Play(sfxShard);
    public void PlayDash()     => Play(sfxDash);
    public void PlayExfil()    => Play(sfxExfil);
    public void PlayDeath()    => Play(sfxDeath);

    void Play(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    
    public static float SliderToDb(float slider)
    {
        // UI sliders are squared before conversion: dB = 40 * log10(slider).
        if (slider <= 0.0001f) return -80f;
        return Mathf.Clamp(40f * Mathf.Log10(slider), -80f, 0f);
    }

    public void ResetRunAudio()
    {
        if (musicSource != null)
        {
            musicSource.pitch = 1f;
            musicSource.volume = musicVolume;
        }
        if (sfxSource != null)
            sfxSource.pitch = 1f;
    }

    public void IncreaseMusicPitch()
    {
        if (musicSource != null)
            musicSource.pitch = Mathf.Clamp(musicSource.pitch + 0.1f, 1f, 1.5f);
    }
}
