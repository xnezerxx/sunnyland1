using UnityEngine;

public class SpikeDown : MonoBehaviour
{
    public float damage = 1f;
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            health playerHealth = collision.GetComponent<health>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage, DeathCause.Spikes);
            }
            Destroy(gameObject);
        }
        else if (collision.gameObject.layer == LayerMask.NameToLayer("ground"))
        {
            if (rb == null || rb.gravityScale > 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
