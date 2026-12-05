using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

public enum PlayerSFXType
{
    TakeDamage,
    WalkSand,
    WalkStone
}

public enum MusicType
{
    Menu,
    Intermission,
    Round
}

[Serializable]
public class SpellSFXElementEntry
{
    public Elements Element;

    [Header("Projectile")]
    public AudioClip[] Projectile = new AudioClip[5];

    [Header("Area")]
    public AudioClip[] Area = new AudioClip[5];

    [Header("Explosion")]
    public AudioClip[] Explosion = new AudioClip[5];

    public AudioClip[] GetClips(SpellTypes type)
    {
        switch (type)
        {
            case SpellTypes.Projectile: return Projectile;
            case SpellTypes.Area: return Area;
            case SpellTypes.Explosion: return Explosion;
            default: return null;
        }
    }
}

public class AudioController : MonoBehaviour
{
    public static AudioController instance;
    public AudioMixer mixer;
    public AudioSource musicSource, sfxSource;
    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip intermissionMusic;
    public AudioClip roundMusic;
    [Range(0.1f, 5f)]
    [SerializeField] private float musicFadeDuration = 1f;

    [Header("Spell SFX")]
    public List<SpellSFXElementEntry> spellSFX = new List<SpellSFXElementEntry>();

    [Header("Player SFX")]
    public AudioClip[] playerTakeDamage = new AudioClip[3];
    public AudioClip[] playerWalkSand = new AudioClip[3];
    public AudioClip[] playerWalkStone = new AudioClip[3];

    [Header("Player SFX Volume")]
    [Range(0f, 1f)][SerializeField] private float damageSFXVolume = 0.7f;
    [Range(0f, 1f)][SerializeField] private float sandSFXVolume = 0.35f;
    [Range(0f, 1f)][SerializeField] private float stoneSFXVolume = 0.5f;

    [Header("General SFX Configs")]
    [Range(3f, 12f)]
    [SerializeField] private float sfxVolumeBoostDb = 6f;

    [Range(3f, 15f)]
    [SerializeField] private float sfxFullVolumeDistance3D = 3f;

    private int lastDamageIndex = -1;
    private int lastSandIndex = -1;
    private int lastStoneIndex = -1;
    private Coroutine musicTransition;
    private MusicType currentMusicType;
    private bool hasCurrentMusic;
    private float musicBaseVolume = 1f;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource != null)
                musicBaseVolume = musicSource.volume;

            PreloadSpellSFX();
            PreloadPlayerSFX();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void PreloadSpellSFX()
    {
        foreach (SpellSFXElementEntry entry in spellSFX)
        {
            if (entry == null) continue;

            PreloadClips(entry.Projectile);
            PreloadClips(entry.Area);
            PreloadClips(entry.Explosion);
        }
    }

    private void PreloadPlayerSFX()
    {
        PreloadClips(playerTakeDamage);
        PreloadClips(playerWalkSand);
        PreloadClips(playerWalkStone);
    }

    private void PreloadClips(AudioClip[] clips)
    {
        if (clips == null) return;

        foreach (AudioClip clip in clips)
        {
            if (clip != null) clip.LoadAudioData();
        }
    }

    public void ChangeMasterVol(float vol)
    {
        mixer.SetFloat("MasterVol", vol);
    }

    public void ChangeMusicVol(float vol)
    {
        mixer.SetFloat("MusicVol", vol);
    }

    public void ChangeSFXVol(float vol)
    {
        mixer.SetFloat("SFXVol", vol + sfxVolumeBoostDb);
    }


    public void StartMusic()
    {
        PlayMusic(MusicType.Menu);
    }

    public void PlayMusic(MusicType type)
    {
        if (musicSource == null) return;

        AudioClip requestedClip = null;

        switch (type)
        {
            case MusicType.Menu:
                requestedClip = menuMusic;
                break;

            case MusicType.Intermission:
                requestedClip = intermissionMusic;
                break;

            case MusicType.Round:
                requestedClip = roundMusic;
                break;
        }

        if (requestedClip == null)
        {
            Debug.LogWarning($"[AudioController] No music assigned for {type}.");
            return;
        }

        if (hasCurrentMusic && currentMusicType == type && musicSource.clip == requestedClip && musicSource.isPlaying && musicTransition == null)
            return;

        if (musicTransition != null)
            StopCoroutine(musicTransition);

        musicTransition = StartCoroutine(ChangeMusicRoutine(requestedClip, type));
    }

    private IEnumerator ChangeMusicRoutine(AudioClip newClip, MusicType type)
    {
        if (musicSource.clip != newClip)
        {
            if (musicSource.isPlaying)
                yield return FadeMusicVolume(0f);

            musicSource.Stop();
            musicSource.clip = newClip;
            musicSource.loop = true;
            musicSource.volume = 0f;

            currentMusicType = type;
            hasCurrentMusic = true;

            musicSource.Play();
        }
        else
        {
            currentMusicType = type;
            hasCurrentMusic = true;
        }

        yield return FadeMusicVolume(musicBaseVolume);

        musicSource.volume = musicBaseVolume;
        musicTransition = null;
    }

    private IEnumerator FadeMusicVolume(float targetVolume)
    {
        float startVolume = musicSource.volume;
        float elapsed = 0f;

        if (musicFadeDuration <= 0f)
        {
            musicSource.volume = targetVolume;
            yield break;
        }

        while (elapsed < musicFadeDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / musicFadeDuration);

            musicSource.volume = Mathf.Lerp(startVolume, targetVolume, progress);

            yield return null;
        }

        musicSource.volume = targetVolume;
    }


    private SpellSFXElementEntry GetSpellSFXEntry(Elements element)
    {
        return spellSFX.Find(entry => entry != null && entry.Element == element);
    }

    public int GetRandomSpellSFXIndex(Elements element, SpellTypes type)
    {
        SpellSFXElementEntry entry = GetSpellSFXEntry(element);

        if (entry == null) return -1;

        AudioClip[] clips = entry.GetClips(type);

        if (clips == null || clips.Length == 0) return -1;

        List<int> validIndexes = new List<int>();

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null) validIndexes.Add(i);
        }

        if (validIndexes.Count == 0) return -1;

        return validIndexes[UnityEngine.Random.Range(0, validIndexes.Count)];
    }

    public void PlaySpellSFX(AudioSource source, Elements element, SpellTypes type, int clipIndex)
    {
        if (source == null || clipIndex < 0) return;

        SpellSFXElementEntry entry = GetSpellSFXEntry(element);

        if (entry == null) return;

        AudioClip[] clips = entry.GetClips(type);

        if (clips == null || clipIndex >= clips.Length) return;

        AudioClip clip = clips[clipIndex];

        if (clip == null) return;

        source.Stop();
        source.clip = clip;
        source.loop = type == SpellTypes.Projectile || type == SpellTypes.Area;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = sfxFullVolumeDistance3D;
        source.dopplerLevel = 0f;

        if (sfxSource != null && sfxSource.outputAudioMixerGroup != null)
        {
            source.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        }

        source.Play();
    }

    public void Play3DSFX(AudioSource source, AudioClip clip, float volume = 1f)
    {
        if (source == null || clip == null)
            return;

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = sfxFullVolumeDistance3D;
        source.dopplerLevel = 0f;

        if (sfxSource != null && sfxSource.outputAudioMixerGroup != null)
        {
            source.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        }

        source.PlayOneShot(clip, volume);
    }

    public void PlayPlayerSFX(AudioSource source, PlayerSFXType type)
    {
        if (source == null) return;

        AudioClip[] clips = GetPlayerSFXClips(type);

        if (clips == null || clips.Length == 0) return;

        List<int> validIndexes = new List<int>();

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null) validIndexes.Add(i);
        }

        if (validIndexes.Count == 0) return;

        int lastIndex = GetLastPlayerSFXIndex(type);

        if (validIndexes.Count > 1)
        {
            validIndexes.Remove(lastIndex);
        }

        int selectedIndex = validIndexes[UnityEngine.Random.Range(0, validIndexes.Count)];

        SetLastPlayerSFXIndex(type, selectedIndex);

        AudioClip clip = clips[selectedIndex];

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = sfxFullVolumeDistance3D;
        source.dopplerLevel = 0f;

        if (sfxSource != null && sfxSource.outputAudioMixerGroup != null)
        {
            source.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        }
        float volume = 1f;

        switch (type)
        {
            case PlayerSFXType.TakeDamage: volume = damageSFXVolume; break;
            case PlayerSFXType.WalkSand: volume = sandSFXVolume; break;
            case PlayerSFXType.WalkStone: volume = stoneSFXVolume; break;
        }

        source.PlayOneShot(clip, volume);
    }

    private AudioClip[] GetPlayerSFXClips(PlayerSFXType type)
    {
        switch (type)
        {
            case PlayerSFXType.TakeDamage: return playerTakeDamage;
            case PlayerSFXType.WalkSand: return playerWalkSand;
            case PlayerSFXType.WalkStone: return playerWalkStone;
            default: return null;
        }
    }

    private int GetLastPlayerSFXIndex(PlayerSFXType type)
    {
        switch (type)
        {
            case PlayerSFXType.TakeDamage: return lastDamageIndex;
            case PlayerSFXType.WalkSand: return lastSandIndex;
            case PlayerSFXType.WalkStone: return lastStoneIndex;
            default: return -1;
        }
    }

    private void SetLastPlayerSFXIndex(PlayerSFXType type, int index)
    {
        switch (type)
        {
            case PlayerSFXType.TakeDamage: lastDamageIndex = index; break;
            case PlayerSFXType.WalkSand: lastSandIndex = index; break;
            case PlayerSFXType.WalkStone: lastStoneIndex = index; break;
        }
    }
}