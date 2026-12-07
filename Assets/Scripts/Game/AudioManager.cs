using UnityEngine;
using System.Collections;
using QFramework;

/// <summary>
/// 音效管理器 - 播放游戏音效
/// </summary>
public class AudioManager : MonoBehaviour, IUtility
{
    private static AudioManager _instance;
    public static AudioManager Instance => _instance;
    
    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;
    
    [Header("Audio Clips")]
    public AudioClip runClip;
    public AudioClip jumpClip;
    public AudioClip longJumpClip;
    public AudioClip landClip;
    public AudioClip colorChangeClip;
    public AudioClip dieClip;
    public AudioClip winClip;
    
    [Header("Settings")]
    public float bgmVolume = 0.5f;
    public float sfxVolume = 1.0f;
    
    private bool _isMuted = false;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;
        sfxSource.volume = sfxVolume;
    }
    
    public void PlayBGM(AudioClip clip)
    {
        if (bgmSource != null && clip != null && !_isMuted)
        {
            bgmSource.clip = clip;
            bgmSource.Play();
        }
    }
    
    public void StopBGM()
    {
        bgmSource?.Stop();
    }
    
    public void PlaySFX(AudioClip clip, float volume = 1.0f)
    {
        if (sfxSource != null && clip != null && !_isMuted)
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }
    
    public void Mute(bool mute)
    {
        _isMuted = mute;
        bgmSource?.Pause();
    }
    
    public void Unmute()
    {
        _isMuted = false;
        bgmSource?.Play();
    }
    
    // 帮助方法
    public void PlayRunSound() => PlaySFX(runClip, 0.3f);
    public void PlayJumpSound() => PlaySFX(jumpClip);
    public void PlayLongJumpSound() => PlaySFX(longJumpClip);
    public void PlayLandSound() => PlaySFX(landClip, 0.5f);
    public void PlayColorChangeSound() => PlaySFX(colorChangeClip);
    public void PlayDieSound() => PlaySFX(dieClip);
    public void PlayWinSound() => PlaySFX(winClip);
}
