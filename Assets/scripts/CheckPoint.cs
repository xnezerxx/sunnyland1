using UnityEngine;

public class CheckPoint : MonoBehaviour
{
    private bool isActivated = false;
    public AudioClip checkpointSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && !isActivated)
        {
            isActivated = true;
            PlayerRespawn playerRespawn = collision.GetComponent<PlayerRespawn>();
            if (playerRespawn != null)
            {
                playerRespawn.SetCheckPoint(transform.position);
            }
            if (checkpointSound != null)
            {
                Vector3 pos = Camera.main != null ? Camera.main.transform.position : transform.position;
                AudioSource.PlayClipAtPoint(checkpointSound, pos);
            }
        }
    }
}
