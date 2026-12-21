using UnityEngine;

public class bullet : MonoBehaviour
{
    public float speed = 18f;
    public float lifetime = 2f;
    public float distance = 0.35f;
    public int damage = 1;
    public LayerMask whatIsSolid;

    void Start()
    {
        Destroy(gameObject, lifetime > 0 ? lifetime : 2f);
    }

    private void Update()
    {
        // Исправлено: луч пускается вперед по направлению движения (transform.right), а не вверх!
        RaycastHit2D hitInfo = Physics2D.Raycast(transform.position, transform.right, distance, whatIsSolid);
        if (hitInfo.collider != null)
        {
            HandleHit(hitInfo.collider);
            return;
        }
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            HandleHit(collision);
        }
    }

    private void HandleHit(Collider2D col)
    {
        if (col.CompareTag("Player")) return;

        Enemy enemy = col.GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        BossController boss = col.GetComponent<BossController>();
        if (boss != null)
        {
            boss.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (!col.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
