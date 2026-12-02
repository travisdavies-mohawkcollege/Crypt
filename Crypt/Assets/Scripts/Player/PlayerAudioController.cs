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

    [Header("Lightning")]
    [SerializeField] private AudioClip lightningDashSFX;
    [SerializeField] private AudioClip lightningChainSFX;

    [Header("Interaction")]
    [SerializeField] private AudioClip portalEnterSFX;
    [SerializeField] private AudioClip openChestSFX;
    [SerializeField] private AudioClip lootIndicatorAuraSFX;

    private void OnDisable()
    {
        StopHeldSound();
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
        PlayOneShot(portalEnterSFX);
    }

    public void PlayOpenChest()
    {
        PlayOneShot(openChestSFX);
    }

    public void PlayLootIndicatorAura()
    {
        PlayOneShot(lootIndicatorAuraSFX);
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
