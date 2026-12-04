
using UnityEngine;

public class EnemySoundController : MonoBehaviour
{
    [Header("References")]
    public Enemy enemy;
    [SerializeField] private AudioSource audioSource; //audio source with loop false

    [Header("Walking SFX")]
    [SerializeField] private AudioClip[] walkClips;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 0.5f;
    [SerializeField, Min(0.05f)] private float walkInterval = 0.45f;

    [Header("Ambience")]
    [SerializeField] private AudioSource ambienceAudioSource; //audio source with loop true
    [SerializeField] private AudioClip ambienceClip;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.5f;

    [Header("Teleport SFX")]
    [SerializeField] private AudioClip teleportStartClip;
    [SerializeField] private AudioClip teleportFinishClip;
    [SerializeField, Range(0f, 1f)] private float teleportVolume = 0.7f;

    [Header("Attack SFX")]
    [SerializeField] private AudioClip[] attackClips = new AudioClip[3];
    [SerializeField] private AudioClip[] echoAttackClips = new AudioClip[2];
    [SerializeField] private AudioClip joustAttackClip;
    [SerializeField] private AudioClip breakerAttackStartClip;
    [SerializeField] private AudioClip breakerAttackFinishClip;

    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.7f;

    private int nextAttackClipIndex;
    private int nextEchoAttackClipIndex;

    [Header("Take Damage SFX")]
    [SerializeField] private AudioClip[] takeDamageClips = new AudioClip[2];
    [SerializeField, Range(0f, 1f)] private float takeDamageVolume = 0.5f;

    [Header("Death SFX")]
    [SerializeField] private AudioClip[] deathClips = new AudioClip[3];
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.7f;

    private float nextWalkTime;
    private int lastWalkClipIndex = -1;
    private Coroutine ambienceResumeCoroutine;

    public void PlayEnemySounds()
    {
        if (!enemy.IsMoving || walkClips == null || walkClips.Length == 0)
            return;

        if (Time.time < nextWalkTime)
            return;

        PlayRandomWalkSound();
        nextWalkTime = Time.time + walkInterval;
    }

    public void PlayClientEnemySounds()
    {
        if (!enemy.clientIsMoving || walkClips == null || walkClips.Length == 0)
            return;

        if (Time.time < nextWalkTime)
            return;

        PlayRandomWalkSound();
        nextWalkTime = Time.time + walkInterval;
    }

    private void PlayRandomWalkSound()
    {
        int validClipCount = 0;

        for (int i = 0; i < walkClips.Length; i++)
        {
            if (walkClips[i] != null)
                validClipCount++;
        }

        if (validClipCount == 0)
            return;

        int selectedIndex = Random.Range(0, validClipCount);

        if (validClipCount > 1 && selectedIndex == lastWalkClipIndex)
            selectedIndex = (selectedIndex + 1) % validClipCount;

        int currentValidIndex = 0;

        for (int i = 0; i < walkClips.Length; i++)
        {
            if (walkClips[i] == null)
                continue;

            if (currentValidIndex == selectedIndex)
            {
                lastWalkClipIndex = selectedIndex;
                AudioController.instance.Play3DSFX(audioSource, walkClips[i], walkVolume);
                return;
            }

            currentValidIndex++;
        }
    }

    public void PlayTeleportStartSound()
    {
        if (teleportStartClip != null)
            AudioController.instance.Play3DSFX(audioSource, teleportStartClip, teleportVolume);
    }

    public void PlayTeleportFinishSound()
    {
        if (teleportFinishClip == null)
            return;

        if (ambienceResumeCoroutine != null)
            StopCoroutine(ambienceResumeCoroutine);

        AudioController.instance.Play3DSFX(audioSource, teleportFinishClip, teleportVolume);
        ambienceResumeCoroutine = StartCoroutine(ResumeAmbienceAfterFinish());
    }

    private System.Collections.IEnumerator ResumeAmbienceAfterFinish()
    {
        yield return new WaitForSecondsRealtime(teleportFinishClip.length);

        PlayAmbience();
        ambienceResumeCoroutine = null;
    }

    public void PlayAmbience()
    {
        if (ambienceAudioSource == null || ambienceClip == null)
            return;

        if (ambienceAudioSource.isPlaying && ambienceAudioSource.clip == ambienceClip)
            return;

        ambienceAudioSource.Stop();
        ambienceAudioSource.clip = ambienceClip;
        ambienceAudioSource.loop = true;
        ambienceAudioSource.playOnAwake = false;
        ambienceAudioSource.volume = ambienceVolume;
        ambienceAudioSource.spatialBlend = 1f;
        ambienceAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        ambienceAudioSource.minDistance = 3f;
        ambienceAudioSource.dopplerLevel = 0f;

        if (AudioController.instance.sfxSource != null)
            ambienceAudioSource.outputAudioMixerGroup = AudioController.instance.sfxSource.outputAudioMixerGroup;

        ambienceAudioSource.Play();
    }

    public void StopAmbience()
    {
        if (ambienceAudioSource != null && ambienceAudioSource.isPlaying)
            ambienceAudioSource.Stop();
    }

    public void UpdateAmbience(bool shouldPlay)
    {
        if (shouldPlay)
            PlayAmbience();
        else
            StopAmbience();
    }

    public void PlayDeathSound()
    {
        if (deathClips == null || deathClips.Length == 0)
            return;

        AudioClip selectedClip = deathClips[Random.Range(0, deathClips.Length)];

        if (selectedClip != null)
            AudioController.instance.Play3DSFX(audioSource, selectedClip, deathVolume);
    }

    public void PlayCommonAttackSound()
    {
        PlayAttackClip(attackClips, ref nextAttackClipIndex);
    }

    public void PlayEchoAttackSound()
    {
        PlayAttackClip(echoAttackClips, ref nextEchoAttackClipIndex);
    }

    public void PlayJoustAttackSound()
    {
        PlayAttackClip(joustAttackClip);
    }

    public void PlayBreakerAttackStartSound()
    {
        PlayAttackClip(breakerAttackStartClip);
    }

    public void PlayBreakerAttackFinishSound()
    {
        PlayAttackClip(breakerAttackFinishClip);
    }

    private void PlayAttackClip(AudioClip[] clips, ref int nextIndex)
    {
        if (clips == null || clips.Length == 0)
            return;

        for (int i = 0; i < clips.Length; i++)
        {
            int index = (nextIndex + i) % clips.Length;

            if (clips[index] != null)
            {
                PlayAttackClip(clips[index]);
                nextIndex = (index + 1) % clips.Length;
                return;
            }
        }
    }

    private void PlayAttackClip(AudioClip clip)
    {
        if (clip != null)
            AudioController.instance.Play3DSFX(audioSource, clip, attackVolume);
    }

    public void PlayTakeDamageSound(int clipIndex)
    {
        if (takeDamageClips == null || clipIndex < 0 || clipIndex >= takeDamageClips.Length)
            return;

        AudioClip clip = takeDamageClips[clipIndex];

        if (clip != null)
            AudioController.instance.Play3DSFX(audioSource, clip, takeDamageVolume);
    }
}
