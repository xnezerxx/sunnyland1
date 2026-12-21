using UnityEngine;

public class CaveLever : MonoBehaviour
{
    public Sprite leverUpSprite;
    public Sprite leverDownSprite;
    public AudioClip leverSound;

    [Header("Что открывает/активирует рычаг")]
    public GameObject doorToOpen;
    public Sprite doorOpenedSprite;
    public GameObject[] objectsToDisable;
    public GameObject[] spikesToDrop;
    public float dropGravity = 2f;

    private bool activated = false;
    private bool playerNearby = false;
    private SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null && leverUpSprite != null) sr.sprite = leverUpSprite;
    }

    void Update()
    {
        if (playerNearby && !activated && Input.GetKeyDown(KeyCode.E))
        {
            Activate();
        }
    }

    public void Activate()
    {
        if (activated) return;
        activated = true;

        if (sr != null && leverDownSprite != null) sr.sprite = leverDownSprite;
        if (leverSound != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(leverSound, p, 0.8f);
        }
        ScreenShake.Shake(0.12f, 0.25f);

        if (doorToOpen != null)
        {
            Collider2D col = doorToOpen.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            SpriteRenderer dsr = doorToOpen.GetComponent<SpriteRenderer>();
            if (dsr != null && doorOpenedSprite != null) dsr.sprite = doorOpenedSprite;
        }

        if (objectsToDisable != null)
        {
            foreach (var obj in objectsToDisable)
            {
                if (obj != null) obj.SetActive(false);
            }
        }

        if (spikesToDrop != null)
        {
            foreach (var sp in spikesToDrop)
            {
                if (sp == null) continue;
                Rigidbody2D rb = sp.GetComponent<Rigidbody2D>();
                if (rb != null) rb.gravityScale = dropGravity;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = false;
        }
    }
}
