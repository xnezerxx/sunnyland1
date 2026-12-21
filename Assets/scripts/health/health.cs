using UnityEngine;
using System.Collections;

public class health : MonoBehaviour
{
    public float startingHealth = 6f;
    public float currentHealth;
    public float invulnerabilityDuration = 0.65f;

    [Header("Звуки")]
    public AudioClip hurtSound;
    public AudioClip healSound;

    private bool dead;
    private float invulnTimer;
    private SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (startingHealth <= 0f) startingHealth = 6f;
        currentHealth = startingHealth;
    }

    void Update()
    {
        if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
    }

    public void TakeDamage(float _damage)
    {
        TakeDamage(_damage, DeathCause.Generic);
    }

    public void TakeDamage(float _damage, DeathCause cause)
    {
        if (dead || invulnTimer > 0f) return;

        currentHealth = Mathf.Clamp(currentHealth - _damage, 0f, startingHealth);
        invulnTimer = invulnerabilityDuration;

        if (hurtSound != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(hurtSound, p, 0.7f);
        }
        ScreenShake.Shake(0.18f, 0.16f);
        StartCoroutine(DamageFlash());

        if (currentHealth <= 0f && !dead)
        {
            dead = true;
            if (GameOverManager.instance != null)
            {
                GameOverManager.instance.TriggerGameOver(cause, gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    public void AddHealth(float _add)
    {
        if (dead) return;
        currentHealth = Mathf.Clamp(currentHealth + _add, 0f, startingHealth);
        if (healSound != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(healSound, p, 0.65f);
        }
    }

    private IEnumerator DamageFlash()
    {
        if (sr == null) yield break;
        Color orig = sr.color;
        for (int i = 0; i < 3; i++)
        {
            if (sr == null || dead) yield break;
            sr.color = new Color(1f, 0.35f, 0.35f, 0.75f);
            yield return new WaitForSeconds(0.08f);
            if (sr == null || dead) yield break;
            sr.color = orig;
            yield return new WaitForSeconds(0.08f);
        }
    }
}
