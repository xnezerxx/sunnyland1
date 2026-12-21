using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class WaveArenaBoss : MonoBehaviour
{
    [Header("Границы и врата арены")]
    public GameObject[] arenaWallsToEnable;
    public Transform leftSpawn;
    public Transform rightSpawn;
    public Transform airSpawn;
    public Transform bossSpawn;

    [Header("Префабы врагов и босса")]
    public GameObject opossumPrefab;
    public GameObject frogPrefab;
    public GameObject eaglePrefab;
    public GameObject bossPrefab;
    public GameObject cherryPrefab;
    public Transform cherrySpawnPoint;

    [Header("Музыка и звуки")]
    public AudioSource musicPlayer;
    public AudioClip waveMusic;
    public AudioClip bossMusic;
    public AudioClip waveStartSound;
    public AudioClip victorySound;

    [Header("UI")]
    public GameObject bossBarRoot;
    public Image bossBarFill;
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI bannerText;
    public GameObject victoryPanel;

    private bool started = false;
    private int aliveCount = 0;

    void Start()
    {
        if (bannerText != null) bannerText.gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!started && collision.CompareTag("Player"))
        {
            started = true;
            StartCoroutine(ArenaSequence());
        }
    }

    private IEnumerator ArenaSequence()
    {
        // Закрываем ворота арены
        if (arenaWallsToEnable != null)
        {
            foreach (var w in arenaWallsToEnable)
            {
                if (w != null) w.SetActive(true);
            }
        }

        // Меняем музыку на боевую
        if (musicPlayer != null && waveMusic != null)
        {
            musicPlayer.clip = waveMusic;
            musicPlayer.volume = 0.4f;
            musicPlayer.Play();
        }
        PlaySFX(waveStartSound, 0.9f);
        ScreenShake.Shake(0.22f, 0.4f);

        // === ВОЛНА 1 ===
        yield return new WaitForSeconds(0.9f);
        SpawnWaveEnemy(opossumPrefab, leftSpawn.position);
        SpawnWaveEnemy(opossumPrefab, rightSpawn.position);
        yield return new WaitForSeconds(0.6f);
        SpawnWaveEnemy(frogPrefab, rightSpawn.position);

        yield return new WaitUntil(() => aliveCount <= 0);
        yield return new WaitForSeconds(1.2f);

        // === ВОЛНА 2 ===
        PlaySFX(waveStartSound, 0.9f);
        ScreenShake.Shake(0.25f, 0.45f);
        yield return new WaitForSeconds(0.9f);
        SpawnWaveEnemy(eaglePrefab, airSpawn.position + Vector3.left * 3f);
        SpawnWaveEnemy(eaglePrefab, airSpawn.position + Vector3.right * 3f);
        SpawnWaveEnemy(opossumPrefab, leftSpawn.position);
        SpawnWaveEnemy(opossumPrefab, rightSpawn.position);

        yield return new WaitUntil(() => aliveCount <= 0);
        yield return new WaitForSeconds(1.0f);

        // Вишенка для восстановления здоровья перед боссом
        if (cherryPrefab != null)
        {
            Vector3 cPos = cherrySpawnPoint != null ? cherrySpawnPoint.position : new Vector3(133.2f, 18.9f, 0f);
            Instantiate(cherryPrefab, cPos, Quaternion.identity);
        }

        yield return new WaitForSeconds(0.8f);

        // === БОСС ===
        if (musicPlayer != null && bossMusic != null)
        {
            musicPlayer.clip = bossMusic;
            musicPlayer.volume = 0.45f;
            musicPlayer.Play();
        }
        ScreenShake.Shake(0.45f, 0.8f);
        yield return new WaitForSeconds(1.2f);

        if (bossBarRoot != null) bossBarRoot.SetActive(true);
        UpdateBossPhaseLabel(1);
        if (bossBarFill != null) bossBarFill.fillAmount = 1f;

        if (bossPrefab != null && bossSpawn != null)
        {
            GameObject bossObj = Instantiate(bossPrefab, bossSpawn.position, Quaternion.identity);
            BossController bc = bossObj.GetComponent<BossController>();
            if (bc != null)
            {
                bc.onHealthChanged += (cur, max) =>
                {
                    if (bossBarFill != null) bossBarFill.fillAmount = (float)cur / Mathf.Max(1, max);
                };
                bc.onPhaseChanged += UpdateBossPhaseLabel;
                bc.onDefeated += OnBossDefeated;
            }
        }
    }

    private void UpdateBossPhaseLabel(int phase)
    {
        if (bossNameText == null) return;
        string label = "БОСС - ФАЗА " + phase;
        bossNameText.text = label;
        if (bossNameText.transform.parent != null)
        {
            Transform sh = bossNameText.transform.parent.Find("BossNameShadow");
            if (sh != null)
            {
                var stmp = sh.GetComponent<TextMeshProUGUI>();
                if (stmp != null) stmp.text = label;
            }
        }
    }

    private void SpawnWaveEnemy(GameObject prefab, Vector3 pos)
    {
        if (prefab == null) return;
        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);
        Enemy e = obj.GetComponent<Enemy>();
        if (e != null)
        {
            aliveCount++;
            e.onDeath += () => aliveCount--;
        }
    }

    private void OnBossDefeated()
    {
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
        if (musicPlayer != null) musicPlayer.Stop();
        PlaySFX(victorySound, 0.95f);

        if (arenaWallsToEnable != null)
        {
            foreach (var w in arenaWallsToEnable)
            {
                if (w != null) w.SetActive(false);
            }
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }

    private IEnumerator ShowBanner(string text, Color color, float duration)
    {
        if (bannerText == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }
        bannerText.text = text;
        bannerText.color = color;
        bannerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        bannerText.gameObject.SetActive(false);
    }

    private void PlaySFX(AudioClip clip, float vol)
    {
        if (clip == null) return;
        Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, p, vol);
    }
}
