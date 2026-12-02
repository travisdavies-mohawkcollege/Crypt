using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DungeonAudioController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;

    [Header("Music")]
    [SerializeField] private List<AudioClip> songs = new();
    [SerializeField, Min(0f)] private float minimumSilence = 30f;
    [SerializeField, Min(0f)] private float maximumSilence = 120f;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceClip;

    private Coroutine musicRoutine;
    private AudioClip lastSong;

    private void OnEnable()
    {
        PrepareMusicSource();
        StartAmbience();

        if (musicSource != null && musicRoutine == null)
        {
            musicRoutine = StartCoroutine(MusicRoutine());
        }
    }

    private void PrepareMusicSource()
    {
        if (musicSource == null) return;

        musicSource.Stop();
        musicSource.playOnAwake = false;
        musicSource.loop = false;
    }

    private void OnDisable()
    {
        if (musicRoutine != null)
        {
            StopCoroutine(musicRoutine);
            musicRoutine = null;
        }

        if (musicSource != null) musicSource.Stop();
        if (ambienceSource != null) ambienceSource.Stop();
    }

    private void StartAmbience()
    {
        if (ambienceSource == null || ambienceClip == null) return;

        ambienceSource.clip = ambienceClip;
        ambienceSource.loop = true;
        ambienceSource.Play();
    }

    private IEnumerator MusicRoutine()
    {
        while (true)
        {
            float silenceDuration = Random.Range(minimumSilence, maximumSilence);
            yield return new WaitForSecondsRealtime(silenceDuration);

            AudioClip nextSong = GetNextSong();

            if (nextSong == null)
            {
                Debug.LogWarning("Dungeon audio has no valid music clips.", this);
                musicRoutine = null;
                yield break;
            }

            lastSong = nextSong;
            musicSource.clip = nextSong;
            musicSource.loop = false;
            musicSource.Play();

            while (musicSource.isPlaying)
            {
                yield return null;
            }
        }
    }

    private AudioClip GetNextSong()
    {
        List<AudioClip> validSongs = new();

        for (int i = 0; i < songs.Count; i++)
        {
            if (songs[i] != null) validSongs.Add(songs[i]);
        }

        if (validSongs.Count == 0) return null;
        if (validSongs.Count == 1) return validSongs[0];

        AudioClip nextSong;

        do
        {
            nextSong = validSongs[Random.Range(0, validSongs.Count)];
        }
        while (nextSong == lastSong);

        return nextSong;
    }

    private void OnValidate()
    {
        minimumSilence = Mathf.Max(0f, minimumSilence);
        maximumSilence = Mathf.Max(minimumSilence, maximumSilence);
    }
}
