using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Master Volumes (Live Adjustable in Inspector)")]
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    private bool isMusicDucked = false;


    [Header("Background Music")]
    public AudioClip bgmClip;
    public float pitchIncreasePerCrank = 0.015f;

    [Header("SFX Clips")]
    public AudioClip dashExplosionClip;
    public AudioClip gunShootClip;
    public AudioClip enemyDeathClip;
    public AudioClip playerHurtClip;
    public AudioClip crankUpClip;

    [Header("SFX Pool Settings")]
    public int poolSize = 12;

    private AudioSource musicSource;
    private readonly List<AudioSource> sfxPool = new();
    private readonly Dictionary<AudioClip, float> lastPlayTime = new();
    private int poolIndex;

    [Header("End Run Clips")]
    public AudioClip gameOverClip;
    public AudioClip winClip;

    private void Start()
    {
    
        musicVolume = PlayerPrefs.GetFloat("BGMVolume", musicVolume);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", sfxVolume);
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("BGMVolume", musicVolume);
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
    }


    public void PlayGameOver()
    {
        isMusicDucked = true;
        PlaySFX(gameOverClip, volumeScale: 1.0f, minCooldown: 0f, pitchVariance: 0f);
    }

    public void PlayWin()
    {
        isMusicDucked = true;
        PlaySFX(winClip, volumeScale: 1.0f, minCooldown: 0f, pitchVariance: 0f);
    }

    public void RestoreMusicVolume()
    {
        isMusicDucked = false;
    }



    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;


        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = bgmClip;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.playOnAwake = false;
        if (bgmClip != null) musicSource.Play();


        for (int i = 0; i < poolSize; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            sfxPool.Add(src);
        }
    }

    private void Update()
    {
        if (musicSource == null) return;


        musicSource.volume = isMusicDucked ? musicVolume * 0.25f : musicVolume;


        if (GameManager.Instance != null)
        {
            float targetPitch = GameManager.Instance.play
                ? 1f + (GameManager.Instance.cranks - 1f) * pitchIncreasePerCrank
                : 1f;

            musicSource.pitch = Mathf.Lerp(musicSource.pitch, targetPitch, Time.deltaTime * 2f);
        }
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f, float minCooldown = 0.05f, float pitchVariance = 0.12f)
    {
        if (clip == null || sfxVolume <= 0f) return;

        if (lastPlayTime.TryGetValue(clip, out float lastTime) && Time.unscaledTime - lastTime < minCooldown)
        {
            return;
        }
        lastPlayTime[clip] = Time.unscaledTime;

        AudioSource source = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % sfxPool.Count;

        source.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        source.volume = Mathf.Clamp01(volumeScale * sfxVolume);
        source.clip = clip;
        source.Play();
    }

}