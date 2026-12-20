using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    public Transform pointA;
    public Transform pointB;
    public float speed = 2.5f;

    private Transform currentTarget;
    private SpriteRenderer sr;
    private Rigidbody2D rb;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        currentTarget = pointB != null ? pointB : pointA;
    }

    private void Update()
    {
        if (currentTarget == null) return;

        // Move horizontally toward the active patrol point
        Vector2 targetPos = new Vector2(currentTarget.position.x, transform.position.y);
        transform.position = Vector2.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        if (sr != null)
        {
            sr.flipX = targetPos.x < transform.position.x;
        }

        if (Mathf.Abs(transform.position.x - targetPos.x) < 0.1f)
        {
            SwitchTarget();
        }
    }

    private void SwitchTarget()
    {
        if (pointA == null || pointB == null) return;
        currentTarget = (currentTarget == pointA) ? pointB : pointA;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.TakeDamage(1);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Turn around if reaching an environmental hazard
        if (other.CompareTag("Hazard"))
        {
            SwitchTarget();
        }
    }
}
