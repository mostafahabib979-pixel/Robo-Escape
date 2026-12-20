using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 12f;
    public float lifetime = 2f;
    public GameObject impactParticlePrefab;

    private Rigidbody2D rb;
    private float direction = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void SetDirection(float dir)
    {
        direction = dir;
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(direction * speed, 0f);
        }
        if (dir < 0)
        {
            Vector3 scale = transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.CompareTag("Projectile"))
        {
            return;
        }

        // Hit an Enemy
        if (other.CompareTag("Enemy"))
        {
            SpawnImpact();
            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlayExplosion();
            }
            Destroy(other.gameObject);
            Destroy(gameObject);
            return;
        }

        // Hit solid wall or platform (ignore other trigger zones like batteries/portals)
        if (!other.isTrigger)
        {
            SpawnImpact();
            Destroy(gameObject);
        }
    }

    private void SpawnImpact()
    {
        if (impactParticlePrefab != null)
        {
            Instantiate(impactParticlePrefab, transform.position, Quaternion.identity);
        }
    }
}
