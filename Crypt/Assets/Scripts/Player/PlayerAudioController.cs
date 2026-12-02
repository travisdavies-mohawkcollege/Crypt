using System.Collections.Generic;
using UnityEngine;

public class PlayerAudioController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource oneShotSource;
    [SerializeField] private AudioSource heldSource;

    [Header("Fire")]
    [SerializeField] private AudioClip flamethrowerPressSFX;
    [SerializeField] private AudioClip flamethrowerHeldSFX;
    [SerializeField] private AudioClip flamethrowerReleaseSFX;
    [SerializeField] private AudioClip flameSnapSFX;
    [SerializeField] private AudioClip flameSnapExplosionSFX;

    [Header("Ice")]
    [SerializeField] private AudioClip iceShotgunSFX;
    [SerializeField] private AudioClip iceSniperSFX;

    [Header("Air")]
    [SerializeField] private AudioClip windAuraSFX;
    [SerializeField] private AudioClip windBladeSFX;
    [SerializeField] private ParticleSystem windBladeParticles;

    [Header("Lightning")]
    [SerializeField] private AudioClip lightningDashSFX;
    [SerializeField] private AudioClip lightningChainSFX;

    [Header("Interaction")]
    [SerializeField] private AudioClip portalEnterSFX;
    [SerializeField] private AudioClip openChestSFX;

    private ParticleSystem.Particle[] windBladeParticleBuffer;
    private HashSet<uint> previousWindBladeParticles = new();
    private HashSet<uint> currentWindBladeParticles = new();

    private void Awake()
    {
        if (windBladeParticles == null) return;
        windBladeParticleBuffer = new ParticleSystem.Particle[Mathf.Max(1, windBladeParticles.main.maxParticles)];
    }

    private void Update()
    {
        HandleWindBladeParticles();
    }

    private void OnDisable()
    {
        StopHeldSound();
        previousWindBladeParticles.Clear();
        currentWindBladeParticles.Clear();
    }

    public void StartFlamethrower()
    {
        PlayOneShot(flamethrowerPressSFX);
        StartHeldSound(flamethrowerHeldSFX);
    }

    public void StopFlamethrower(bool playRelease)
    {
        StopHeldSound(flamethrowerHeldSFX);

        if (playRelease)
        {
            PlayOneShot(flamethrowerReleaseSFX);
        }
    }

    public void PlayFlameSnap()
    {
        PlayOneShot(flameSnapSFX);
    }

    public void PlayFlameSnapExplosion()
    {
        PlayOneShot(flameSnapExplosionSFX);
    }

    public void PlayIceShotgun()
    {
        PlayOneShot(iceShotgunSFX);
    }

    public void PlayIceSniper()
    {
        PlayOneShot(iceSniperSFX);
    }

    public void PlayWindAura()
    {
        PlayOneShot(windAuraSFX);
    }

    public void PlayWindBlade()
    {
        PlayOneShot(windBladeSFX);
    }

    private void HandleWindBladeParticles()
    {
        if (windBladeParticles == null || windBladeParticleBuffer == null) return;

        int particleCount = windBladeParticles.GetParticles(windBladeParticleBuffer);
        currentWindBladeParticles.Clear();

        for (int i = 0; i < particleCount; i++)
        {
            uint particleID = windBladeParticleBuffer[i].randomSeed;
            currentWindBladeParticles.Add(particleID);

            if (!previousWindBladeParticles.Contains(particleID))
            {
                PlayWindBlade();
            }
        }

        HashSet<uint> previousParticles = previousWindBladeParticles;
        previousWindBladeParticles = currentWindBladeParticles;
        currentWindBladeParticles = previousParticles;
    }

    public void PlayLightningDash()
    {
        PlayOneShot(lightningDashSFX);
    }

    public void StartLightningChain()
    {
        StartHeldSound(lightningChainSFX);
    }

    public void StopLightningChain()
    {
        StopHeldSound(lightningChainSFX);
    }

    public void PlayPortalEnter()
    {
        PlayPersistentOneShot(portalEnterSFX);
    }

    public void PlayOpenChest()
    {
        PlayOneShot(openChestSFX);
    }

    public void StopAllLoops()
    {
        StopHeldSound();
    }

    private void PlayOneShot(AudioClip soundEffect)
    {
        if (soundEffect == null || oneShotSource == null) return;
        oneShotSource.PlayOneShot(soundEffect);
    }

    private void PlayPersistentOneShot(AudioClip soundEffect)
    {
        if (soundEffect == null) return;

        GameObject soundObject = new GameObject($"Persistent Audio - {soundEffect.name}");
        DontDestroyOnLoad(soundObject);

        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.clip = soundEffect;
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;

        if (oneShotSource != null)
        {
            source.outputAudioMixerGroup = oneShotSource.outputAudioMixerGroup;
            source.volume = oneShotSource.volume;
            source.pitch = oneShotSource.pitch;
        }

        source.Play();
        Destroy(soundObject, soundEffect.length + 0.1f);
    }

    private void StartHeldSound(AudioClip soundEffect)
    {
        if (soundEffect == null || heldSource == null) return;
        if (heldSource.isPlaying && heldSource.clip == soundEffect) return;

        heldSource.Stop();
        heldSource.clip = soundEffect;
        heldSource.loop = true;
        heldSource.Play();
    }

    private void StopHeldSound()
    {
        if (heldSource == null) return;

        heldSource.Stop();
        heldSource.clip = null;
        heldSource.loop = false;
    }

    private void StopHeldSound(AudioClip soundEffect)
    {
        if (heldSource == null || heldSource.clip != soundEffect) return;
        StopHeldSound();
    }
}
