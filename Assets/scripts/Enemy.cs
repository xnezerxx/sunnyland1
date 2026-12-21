using UnityEngine;
using System.Collections;

public class Enemy : MonoBehaviour
{
    [Header("Характеристики")]
    public int health = 3;
    public float speed = 2.5f;
    public float damage = 1f;
    public bool isFlying = false;

    [Header("Патрулирование")]
    public float patrolDistance = 3f;
    public bool startMovingRight = true;

    [Header("Эффекты")]
    public GameObject deathFXPrefab;
    public AudioClip hitSound;
    public AudioClip deathSound;

    private Vector3 startPos;
    private int direction;
    private SpriteRenderer sr;
    private bool isDead = false;
    private float nextDamageTime = 0f;
    private float flyBobOffset;

    public System.Action onDeath;

    void Start()
    {
        startPos = transform.position;
        direction = startMovingRight ? 1 : -1;
        sr = GetComponent<SpriteRenderer>();
        flyBobOffset = Random.Range(0f, Mathf.PI * 2f);
        UpdateFacing();
    }

    void Update()
    {
        if (isDead) return;

        // Патрулирование влево-вправо (исправлен баг с полетом вверх!)
        transform.Translate(Vector2.right * direction * speed * Time.deltaTime, Space.World);

        if (isFlying)
        {
            float bobY = startPos.y + Mathf.Sin(Time.time * 3f + flyBobOffset) * 0.55f;
            transform.position = new Vector3(transform.position.x, bobY, transform.position.z);
        }

        if (transform.position.x >= startPos.x + patrolDistance && direction > 0)
        {
            direction = -1;
            UpdateFacing();
        }
        else if (transform.position.x <= startPos.x - patrolDistance && direction < 0)
        {
            direction = 1;
            UpdateFacing();
        }
    }

    private void UpdateFacing()
    {
        if (sr != null)
        {
            // SunnyLand спрайты врагов (Opossum/Eagle/Frog) смотрят влево по умолчанию
            sr.flipX = direction > 0;
        }
    }

    public void TakeDamage(int dmg)
    {
        if (isDead) return;
        health -= dmg;

        if (hitSound != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(hitSound, p, 0.6f);
        }

        StartCoroutine(HitFlash());

        if (health <= 0)
        {
            Die();
        }
    }

    private IEnumerator HitFlash()
    {
        if (sr == null) yield break;
        Color orig = sr.color;
        sr.color = new Color(1f, 0.35f, 0.35f, 1f);
        yield return new WaitForSeconds(0.1f);
        if (sr != null) sr.color = orig;
    }

    private void Die()
    {
        isDead = true;
        onDeath?.Invoke();

        if (deathSound != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(deathSound, p, 0.7f);
        }
        if (deathFXPrefab != null)
        {
            Instantiate(deathFXPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    private void TryDamagePlayer(GameObject other)
    {
        if (isDead || Time.time < nextDamageTime) return;
        if (other.CompareTag("Player"))
        {
            health hp = other.GetComponent<health>();
            if (hp != null)
            {
                hp.TakeDamage(damage, DeathCause.Enemy);
                nextDamageTime = Time.time + 0.8f;
            }
        }
    }
}
