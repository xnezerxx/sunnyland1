using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public enum DeathCause
{
    Generic,
    Spikes,
    Enemy,
    Boss,
    Turret,
    Fall
}

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager instance;

    [Header("UI")]
    public GameObject gameOverPanel;
    public Image panelOverlay;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI titleShadowText;
    public TextMeshProUGUI subtitleText;
    public RectTransform cardTransform;

    [Header("Звуки")]
    public AudioSource musicPlayer;
    public AudioClip gameOverSound;
    public AudioClip fallDeathSound;
    public AudioClip explosionSound;

    [Header("Анимация Foxy (опционально)")]
    public Sprite foxyHurtSprite;
    public Sprite[] foxyDizzySprites;

    private bool isGameOver = false;

    void Awake()
    {
        if (instance == null) instance = this;
        else if (instance != this) Destroy(gameObject);
    }

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    public void TriggerGameOver(DeathCause cause, GameObject player)
    {
        if (isGameOver) return;
        isGameOver = true;
        StartCoroutine(GameOverSequence(cause, player));
    }

    private IEnumerator GameOverSequence(DeathCause cause, GameObject player)
    {
        // Стоп музыки
        if (musicPlayer != null) musicPlayer.Stop();

        // Разные звуки и тексты для разных вариантов проигрыша
        string title = "GAME OVER";
        string subtitle = "Попробуй ещё раз";
        Color titleColor = new Color(1f, 0.35f, 0.30f, 1f);
        AudioClip sfx = gameOverSound;

        switch (cause)
        {
            case DeathCause.Spikes:
                title = "НА ШИПАХ!";
                subtitle = "Осторожнее с ловушками";
                titleColor = new Color(1f, 0.25f, 0.25f, 1f);
                sfx = gameOverSound;
                ScreenShake.Shake(0.32f, 0.45f);
                break;
            case DeathCause.Enemy:
                title = "ПОВЕРЖЕН";
                subtitle = "Враг оказался сильнее";
                titleColor = new Color(1f, 0.45f, 0.25f, 1f);
                sfx = gameOverSound;
                ScreenShake.Shake(0.28f, 0.4f);
                break;
            case DeathCause.Boss:
                title = "СОКРУШЁН";
                subtitle = "Босс победил тебя";
                titleColor = new Color(0.95f, 0.15f, 0.22f, 1f);
                sfx = explosionSound != null ? explosionSound : gameOverSound;
                ScreenShake.Shake(0.45f, 0.6f);
                break;
            case DeathCause.Turret:
                title = "ПОДСТРЕЛЕН";
                subtitle = "Уклоняйся от снарядов";
                titleColor = new Color(1f, 0.55f, 0.20f, 1f);
                sfx = gameOverSound;
                ScreenShake.Shake(0.26f, 0.38f);
                break;
            case DeathCause.Fall:
                title = "УПАЛ В БЕЗДНУ";
                subtitle = "Смотри под ноги";
                titleColor = new Color(0.65f, 0.72f, 1f, 1f);
                sfx = fallDeathSound != null ? fallDeathSound : gameOverSound;
                break;
        }

        if (sfx != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(sfx, p, 0.9f);
        }

        // Разные анимации смерти игрока в зависимости от причины
        if (player != null)
        {
            var pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.enabled = false;
            var w = player.GetComponentInChildren<weapon>();
            if (w != null) w.enabled = false;
            var anim = player.GetComponent<Animator>();
            if (anim != null) anim.enabled = false;

            var sr = player.GetComponent<SpriteRenderer>();
            var rb = player.GetComponent<Rigidbody2D>();
            var cols = player.GetComponents<Collider2D>();
            foreach (var c in cols) c.enabled = false;

            if (sr != null && foxyHurtSprite != null) sr.sprite = foxyHurtSprite;

            if (cause == DeathCause.Spikes)
            {
                // Резкий отскок вверх с вращением и красной вспышкой
                if (sr != null) sr.color = new Color(1f, 0.3f, 0.3f, 1f);
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Dynamic;
                    rb.gravityScale = 2.8f;
                    rb.linearVelocity = new Vector2(Random.Range(-1.5f, 1.5f), 11f);
                }
                float t = 0f;
                while (t < 0.85f)
                {
                    t += Time.unscaledDeltaTime;
                    if (player != null) player.transform.Rotate(0f, 0f, 520f * Time.unscaledDeltaTime);
                    yield return null;
                }
            }
            else if (cause == DeathCause.Enemy || cause == DeathCause.Boss || cause == DeathCause.Turret)
            {
                // Отбрасывание назад + смена кадров dizzy
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Dynamic;
                    rb.gravityScale = 2.2f;
                    rb.linearVelocity = new Vector2(-5.5f, 8.5f);
                }
                float t = 0f;
                int frame = 0;
                while (t < 0.9f)
                {
                    t += Time.unscaledDeltaTime;
                    if (sr != null && foxyDizzySprites != null && foxyDizzySprites.Length > 0)
                    {
                        frame = Mathf.FloorToInt(t * 10f) % foxyDizzySprites.Length;
                        sr.sprite = foxyDizzySprites[frame];
                    }
                    yield return null;
                }
            }
            else
            {
                // Падение в бездну
                yield return new WaitForSecondsRealtime(0.55f);
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        // Плавное появление экрана проигрыша с масштабированием карточки
        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = titleColor;
            if (titleShadowText == null && titleText.transform.parent != null)
            {
                Transform sh = titleText.transform.parent.Find("TitleShadow");
                if (sh != null) titleShadowText = sh.GetComponent<TextMeshProUGUI>();
            }
            if (titleShadowText != null) titleShadowText.text = title;
        }
        if (subtitleText != null) subtitleText.text = subtitle;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            float dur = 0.35f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                if (panelOverlay != null)
                {
                    Color c = panelOverlay.color;
                    c.a = Mathf.Lerp(0f, 0.80f, ease);
                    panelOverlay.color = c;
                }
                if (cardTransform != null)
                {
                    float s = Mathf.Lerp(0.75f, 1.0f, ease);
                    cardTransform.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
        }

        Time.timeScale = 0f;
    }

    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
