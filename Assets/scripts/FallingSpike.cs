using UnityEngine;

public class FallingSpike : MonoBehaviour
{
    public float fallGravity = 2f;
    public GameObject fallingS;
    public AudioClip fallSound;

    private bool triggered = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!triggered && collision.CompareTag("Player") && fallingS != null)
        {
            triggered = true;
            Rigidbody2D rb = fallingS.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = fallGravity;
            }
            if (fallSound != null)
            {
                Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
                AudioSource.PlayClipAtPoint(fallSound, p, 0.7f);
            }
            ScreenShake.Shake(0.08f, 0.14f);
        }
    }
}
