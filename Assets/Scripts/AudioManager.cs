using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    
    [Header("SFX Clips")]
    public AudioClip ashpitHoverSound;
    public AudioClip aurumHoverSound;
    public AudioClip hushHoverSound;
    public AudioClip velesHoverSound;
    public AudioClip dungeonInSound;
    
    [Header("Audio Source")]
    [SerializeField] private AudioSource sfxSource; // Hover sesleri için ayrı source (durdurulabilir)
    [SerializeField] private AudioSource musicSource; // Müzik için ayrı source
    
    private const string SFX_VOLUME_PREF = "SFX_VOLUME";
    private const string MUSIC_VOLUME_PREF = "MUSIC_VOLUME";
    private const float DEFAULT_SFX_VOLUME = 1f;
    private const float DEFAULT_MUSIC_VOLUME = 0.75f;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // SFX AudioSource yoksa oluştur
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            
            
            
            // Music AudioSource yoksa oluştur
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true; // Müzik loop olabilir
            }
            
            // Ses seviyelerini yükle
            LoadVolumeSettings();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        // Başlangıçta ses seviyelerini tekrar yükle (PlayerPrefs'ten)
        // Bu, oyun başladığında prefab değerlerini güncellemek için
        LoadVolumeSettings();
    }
    
    /// <summary>
    /// Ses seviyelerini PlayerPrefs'ten yükle
    /// </summary>
    private void LoadVolumeSettings()
    {
        float sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_PREF, DEFAULT_SFX_VOLUME);
        float musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_PREF, DEFAULT_MUSIC_VOLUME);
        
        SetSFXVolume(sfxVolume);
        SetMusicVolume(musicVolume);
    }
    
    /// <summary>
    /// SFX ses seviyesini ayarla
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        
        if (sfxSource != null)
        {
            sfxSource.volume = volume;
        }
        
        if (sfxSource != null)
        {
            sfxSource.volume = volume;
        }
        
        PlayerPrefs.SetFloat(SFX_VOLUME_PREF, volume);
        PlayerPrefs.Save();
    }
    
    /// <summary>
    /// Müzik ses seviyesini ayarla
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        
        if (musicSource != null)
        {
            musicSource.volume = volume;
        }
        
        PlayerPrefs.SetFloat(MUSIC_VOLUME_PREF, volume);
        PlayerPrefs.Save();
    }
    
    /// <summary>
    /// SFX ses seviyesini al
    /// </summary>
    public float GetSFXVolume()
    {
        return PlayerPrefs.GetFloat(SFX_VOLUME_PREF, DEFAULT_SFX_VOLUME);
    }
    
    /// <summary>
    /// Müzik ses seviyesini al
    /// </summary>
    public float GetMusicVolume()
    {
        return PlayerPrefs.GetFloat(MUSIC_VOLUME_PREF, DEFAULT_MUSIC_VOLUME);
    }
    
    /// <summary>
    /// SFX çal
    /// </summary>
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("⚠️ AudioClip null!");
            return;
        }
        
        if (sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
        else
        {
            Debug.LogWarning("⚠️ SFX AudioSource bulunamadı!");
        }
    }
    
    /// <summary>
    /// Dungeon hover sesi çal (dungeon location'a göre) - Durdurulabilir
    /// </summary>
    public void PlayDungeonHoverSound(DungeonLocation location)
    {
        AudioClip clip = null;
        
        switch (location)
        {
            case DungeonLocation.Ashpit:
                clip = ashpitHoverSound;
                break;
            case DungeonLocation.Aurum:
                clip = aurumHoverSound;
                break;
            case DungeonLocation.Hush:
                clip = hushHoverSound;
                break;
            case DungeonLocation.Veles:
                clip = velesHoverSound;
                break;
        }
        
        if (clip != null && sfxSource != null)
        {
            sfxSource.clip = clip;
            sfxSource.Play();
        }
    }
    
    /// <summary>
    /// Hover sesini durdur
    /// </summary>
    public void StopHoverSound()
    {
        if (sfxSource != null && sfxSource.isPlaying)
        {
            sfxSource.Stop();
        }
    }
    
    /// <summary>
    /// Özel hover sesi çal (durdurulabilir)
    /// </summary>
    public void PlayHoverSound(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.clip = clip;
            sfxSource.Play();
        }
    }
    
    /// <summary>
    /// Dungeon'a giriş sesi çal
    /// </summary>
    public void PlayDungeonInSound()
    {
        if (dungeonInSound != null)
        {
            PlaySFX(dungeonInSound);
        }
    }
}
