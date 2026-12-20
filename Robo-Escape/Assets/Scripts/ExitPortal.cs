using UnityEngine;
using UnityEngine.Rendering.Universal;

public class ExitPortal : MonoBehaviour
{
    public bool isUnlocked = false;
    public Light2D portalLight;
    public ParticleSystem portalParticles;

    private Animator anim;

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    private void Start()
    {
        UpdateVisuals();
    }

    public void UnlockPortal()
    {
        isUnlocked = true;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (anim != null)
        {
            anim.SetBool("IsOpen", isUnlocked);
        }

        if (portalLight != null)
        {
            portalLight.color = isUnlocked ? new Color(0.2f, 0.9f, 1f) : new Color(1f, 0.25f, 0.25f);
            portalLight.intensity = isUnlocked ? 1.8f : 0.6f;
        }

        if (portalParticles != null)
        {
            if (isUnlocked && !portalParticles.isPlaying)
                portalParticles.Play();
            else if (!isUnlocked && portalParticles.isPlaying)
                portalParticles.Stop();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isUnlocked) return;

        if (other.CompareTag("Player"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.CompleteLevel();
            }
        }
    }
}
