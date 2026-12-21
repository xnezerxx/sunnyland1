using UnityEngine;

public class DeadZone : MonoBehaviour
{
    public float fallDamage = 1f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            health hp = collision.GetComponent<health>();
            if (hp != null && hp.currentHealth <= fallDamage)
            {
                hp.TakeDamage(fallDamage, DeathCause.Fall);
                return;
            }

            if (hp != null)
            {
                hp.TakeDamage(fallDamage, DeathCause.Fall);
            }

            PlayerRespawn playerRespawn = collision.GetComponent<PlayerRespawn>();
            if (playerRespawn != null)
            {
                playerRespawn.Respawn();
            }
        }
    }
}
