using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music & SFX Clips")]
    public AudioClip bgmClip;
    public AudioClip jumpClip;
    public AudioClip laserClip;
    public AudioClip pickupClip;
    public AudioClip explosionClip;
    public AudioClip hurtClip;
    public AudioClip portalOpenClip;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip clickClip;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        if (musicSource != null && bgmClip != null)
        {
            musicSource.clip = bgmClip;
            musicSource.loop = true;
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void PlayJump()       => PlaySFX(jumpClip);
    public void PlayLaser()      => PlaySFX(laserClip);
    public void PlayPickup()     => PlaySFX(pickupClip);
    public void PlayExplosion()  => PlaySFX(explosionClip);
    public void PlayHurt()       => PlaySFX(hurtClip);
    public void PlayPortalOpen() => PlaySFX(portalOpenClip);
    public void PlayWin()        => PlaySFX(winClip);
    public void PlayLose()       => PlaySFX(loseClip);
    public void PlayClick()      => PlaySFX(clickClip);
}
