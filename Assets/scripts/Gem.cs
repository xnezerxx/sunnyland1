using UnityEngine;

public class Gem : MonoBehaviour
{
    private int gemValue = 1;
    public AudioClip gemSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (GemManager.instance != null)
            {
                GemManager.instance.AddGems(gemValue);
            }
            if (gemSound != null)
            {
                Vector3 pos = Camera.main != null ? Camera.main.transform.position : transform.position;
                AudioSource.PlayClipAtPoint(gemSound, pos);
            }
            Destroy(gameObject);
        }
    }
}
