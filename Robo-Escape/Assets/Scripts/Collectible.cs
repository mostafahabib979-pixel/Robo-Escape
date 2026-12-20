using UnityEngine;

public class Collectible : MonoBehaviour
{
    public GameObject pickupParticlePrefab;

    private bool collected = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;

        if (other.CompareTag("Player"))
        {
            collected = true;

            if (pickupParticlePrefab != null)
            {
                Instantiate(pickupParticlePrefab, transform.position, Quaternion.identity);
            }

            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlayPickup();
            }

            if (GameManager.instance != null)
            {
                GameManager.instance.CollectBattery();
            }

            Destroy(gameObject);
        }
    }
}
