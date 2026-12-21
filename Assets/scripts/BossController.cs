using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BossController : MonoBehaviour
{
    [Header("Характеристики Босса")]
    public int maxHealth = 45;
    public int currentHealth;
    public float moveSpeed = 4.6f;
    public float contactDamage = 1f;

    [Header("Снаряды и призывы")]
    public GameObject projectilePrefab;
    public GameObject cherryPrefab;
    public GameObject minionPrefab;
    public GameObject deathFXPrefab;

    [Header("Звуки")]
    public AudioClip roarSound;
    public AudioClip hitSound;
    public AudioClip explosionSound;

    [Header("Границы арены")]
    public float arenaMinX = 119.5f;
    public float arenaMaxX = 146.8f;
    public float floorY = 18.0f;
    public float baseY = 23.0f;

    public System.Action<int, int> onHealthChanged;
    public System.Action<int> onPhaseChanged;
    public System.Action onDefeated;

    private SpriteRenderer sr;
    private Transform player;
    private bool isDead = false;
    private int currentPhase = 1;
    private int pendingPhase = 1;
    private bool isFlashingHit = false;
    private float nextDamageTime;
    private int patrolDir = -1;
    private int lastAttackIndex = -1;

    private readonly List<GameObject> spawnedProjectiles = new List<GameObject>();
    private readonly List<GameObject> spawnedWarnings = new List<GameObject>();
    private readonly List<GameObject> activeMinions = new List<GameObject>();
    private GameObject spawnedCherry;
    private Sprite pixelWhiteSprite;
    private Texture2D pixelWhiteTex;

    private readonly Color phase1Color = new Color(1f, 0.831f, 0.800f, 1f); // #ffd4cc
    private readonly Color phase2Color = new Color(1f, 0.580f, 0.302f, 1f); // #ff944d
    private readonly Color phase3Color = new Color(1f, 0.278f, 0.420f, 1f); // #ff476b
    private Color activeBaseColor;

    private float ArenaCenterX => (arenaMinX + arenaMaxX) * 0.5f;

    void Start()
    {
        currentHealth = maxHealth;
        currentPhase = 1;
        pendingPhase = 1;
        activeBaseColor = phase1Color;

        sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = activeBaseColor;

        var pObj = GameObject.FindWithTag("Player");
        if (pObj != null) player = pObj.transform;

        pixelWhiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixelWhiteTex.filterMode = FilterMode.Point;
        pixelWhiteTex.SetPixel(0, 0, Color.white);
        pixelWhiteTex.Apply();
        pixelWhiteSprite = Sprite.Create(pixelWhiteTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        if (roarSound != null) PlaySound(roarSound, 0.9f);
        ScreenShake.Shake(0.32f, 0.5f);

        onHealthChanged?.Invoke(currentHealth, maxHealth);
        onPhaseChanged?.Invoke(currentPhase);

        StartCoroutine(BossBrainLoop());
    }

    private void EnsurePlayer()
    {
        if (player == null)
        {
            var pObj = GameObject.FindWithTag("Player");
            if (pObj != null) player = pObj.transform;
        }
    }

    private Color GetPhaseColor(int phase)
    {
        switch (phase)
        {
            case 2: return phase2Color;
            case 3: return phase3Color;
            default: return phase1Color;
        }
    }

    private float GetIdleWindow()
    {
        switch (currentPhase)
        {
            case 2: return 0.75f;
            case 3: return 0.58f;
            default: return 0.95f;
        }
    }

    private IEnumerator BossBrainLoop()
    {
        yield return HoverPatrol(0.85f, true);

        while (!isDead)
        {
            EnsurePlayer();

            if (pendingPhase > currentPhase)
            {
                yield return DoPhaseTransition(pendingPhase);
                if (isDead) yield break;
            }

            int attackIdx = PickNextAttack();
            switch (currentPhase)
            {
                case 1:
                    if (attackIdx == 0) yield return P1_AimedDoubleShot();
                    else if (attackIdx == 1) yield return P1_LowSwoopDash();
                    else yield return P1_LobbingArcBombs();
                    break;
                case 2:
                    if (attackIdx == 0) yield return P2_DiveSlamShockwave();
                    else if (attackIdx == 1) yield return P2_ThreeWayFan();
                    else yield return P2_MeteorRain();
                    break;
                default:
                    if (attackIdx == 0) yield return P3_RotatingStarBurst();
                    else if (attackIdx == 1) yield return P3_ZigZagDoubleDash();
                    else yield return P3_MinionAndCrossfire();
                    break;
            }

            if (isDead) yield break;

            if (pendingPhase > currentPhase)
            {
                yield return DoPhaseTransition(pendingPhase);
                if (isDead) yield break;
            }
            else
            {
                yield return HoverPatrol(GetIdleWindow(), true);
            }
        }
    }

    private int PickNextAttack()
    {
        int next = Random.Range(0, 3);
        if (next == lastAttackIndex)
        {
            next = (next + Random.Range(1, 3)) % 3;
        }
        lastAttackIndex = next;
        return next;
    }

    private IEnumerator DoPhaseTransition(int newPhase)
    {
        currentPhase = newPhase;
        activeBaseColor = GetPhaseColor(currentPhase);
        lastAttackIndex = -1;

        if (roarSound != null) PlaySound(roarSound, 1.0f);
        ScreenShake.Shake(0.38f, 0.55f);
        onPhaseChanged?.Invoke(currentPhase);

        // Спавн лечебной вишни в центре арены только при переходе в фазу 3
        if (newPhase == 3 && cherryPrefab != null && spawnedCherry == null)
        {
            spawnedCherry = Instantiate(cherryPrefab, new Vector3(ArenaCenterX, floorY + 0.9f, 0f), Quaternion.identity);
        }

        // Короткая вспышка смены фазы
        for (int i = 0; i < 4; i++)
        {
            if (isDead) yield break;
            SetTint(Color.white);
            yield return new WaitForSeconds(0.1f);
            SetTint(activeBaseColor);
            yield return new WaitForSeconds(0.1f);
        }

        // Передышка для игрока
        yield return HoverPatrol(0.75f, false);
    }

    private IEnumerator HoverPatrol(float duration, bool breakOnPhaseChange)
    {
        float t = 0f;
        float speed = moveSpeed * (currentPhase == 1 ? 1.0f : (currentPhase == 2 ? 1.22f : 1.38f));
        while (t < duration && !isDead)
        {
            if (breakOnPhaseChange && pendingPhase > currentPhase) yield break;
            t += Time.deltaTime;
            float nx = transform.position.x + patrolDir * speed * Time.deltaTime;
            float ny = Mathf.MoveTowards(transform.position.y, baseY + Mathf.Sin(Time.time * 2.4f) * 0.75f, 6f * Time.deltaTime);
            transform.position = new Vector3(Mathf.Clamp(nx, arenaMinX, arenaMaxX), ny, transform.position.z);

            if (transform.position.x <= arenaMinX + 0.05f) patrolDir = 1;
            else if (transform.position.x >= arenaMaxX - 0.05f) patrolDir = -1;
            FaceDirection(patrolDir > 0);
            yield return null;
        }
    }

    private IEnumerator MoveToPosition(Vector3 target, float speed)
    {
        while (!isDead && Vector3.Distance(transform.position, target) > 0.12f)
        {
            FaceDirection(target.x > transform.position.x);
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            yield return null;
        }
        if (!isDead) transform.position = target;
    }

    private IEnumerator Telegraph(float duration, Color flashColor, bool roar)
    {
        if (roar && roarSound != null) PlaySound(roarSound, 0.65f);
        float t = 0f;
        Vector3 startScale = transform.localScale;
        while (t < duration && !isDead)
        {
            t += Time.deltaTime;
            bool bright = Mathf.FloorToInt(t * 10f) % 2 == 0;
            SetTint(bright ? flashColor : activeBaseColor);
            float squash = Mathf.Sin((t / duration) * Mathf.PI) * 0.08f;
            transform.localScale = new Vector3(startScale.x * (1f + squash), startScale.y * (1f - squash), startScale.z);
            yield return null;
        }
        transform.localScale = startScale;
        SetTint(activeBaseColor);
    }

    // ==================== ФАЗА 1 (3 АТАКИ) ====================

    private IEnumerator P1_AimedDoubleShot()
    {
        yield return Telegraph(0.42f, new Color(1f, 0.92f, 0.35f, 1f), false);
        for (int i = 0; i < 3; i++)
        {
            if (isDead) yield break;
            EnsurePlayer();
            if (player != null)
            {
                FaceDirection(player.position.x > transform.position.x);
                Vector2 dir = (player.position - transform.position).normalized;
                SpawnProjectile(transform.position, dir * 7.8f, 0.26f, 0f, Color.white, false, false, 4.5f);
            }
            if (i < 2) yield return new WaitForSeconds(0.26f);
        }
    }

    private IEnumerator P1_LowSwoopDash()
    {
        EnsurePlayer();
        bool startLeft = (player != null ? player.position.x : ArenaCenterX) >= ArenaCenterX;
        float startX = startLeft ? arenaMinX + 0.4f : arenaMaxX - 0.4f;
        float endX = startLeft ? arenaMaxX - 0.4f : arenaMinX + 0.4f;

        yield return MoveToPosition(new Vector3(startX, 20.0f, transform.position.z), 10.5f);
        if (isDead) yield break;

        FaceDirection(endX > startX);
        yield return Telegraph(0.52f, new Color(1f, 0.65f, 0.15f, 1f), true);
        if (isDead) yield break;

        yield return MoveToPosition(new Vector3(endX, 19.3f, transform.position.z), 13.0f);
        ScreenShake.Shake(0.22f, 0.28f);

        // Быстрый прицельный выстрел в конце рывка
        EnsurePlayer();
        if (!isDead && player != null)
        {
            FaceDirection(player.position.x > transform.position.x);
            Vector2 dir = (player.position - transform.position).normalized;
            SpawnProjectile(transform.position, dir * 7.5f, 0.26f, 0f, new Color(1f, 0.8f, 0.3f, 1f), false, false, 4.5f);
        }

        patrolDir = startLeft ? -1 : 1;
        yield return MoveToPosition(new Vector3(endX, baseY, transform.position.z), 7.5f);
    }

    private IEnumerator P1_LobbingArcBombs()
    {
        yield return Telegraph(0.45f, new Color(1f, 0.78f, 0.25f, 1f), false);
        if (isDead) yield break;

        EnsurePlayer();
        float dirSign = (player != null && player.position.x < transform.position.x) ? -1f : 1f;
        FaceDirection(dirSign > 0f);

        float[] hSpeeds = { 2.4f, 4.4f, 6.4f, 8.4f, 10.4f };
        float[] vSpeeds = { 7.8f, 8.6f, 9.4f, 9.8f, 10.2f };
        for (int i = 0; i < hSpeeds.Length; i++)
        {
            if (isDead) yield break;
            Vector2 vel = new Vector2(dirSign * hSpeeds[i], vSpeeds[i]);
            SpawnProjectile(transform.position, vel, 0.28f, 1.45f, new Color(1f, 0.75f, 0.25f, 1f), false, false, 4.0f);
            if (i < hSpeeds.Length - 1) yield return new WaitForSeconds(0.13f);
        }
    }

    // ==================== ФАЗА 2 (3 АТАКИ) ====================

    private IEnumerator P2_DiveSlamShockwave()
    {
        EnsurePlayer();
        float targetX = player != null ? Mathf.Clamp(player.position.x, arenaMinX + 2.5f, arenaMaxX - 2.5f) : ArenaCenterX;
        yield return MoveToPosition(new Vector3(targetX, 26.2f, transform.position.z), 10.0f);
        if (isDead) yield break;

        yield return Telegraph(0.5f, new Color(1f, 0.45f, 0.1f, 1f), true);
        if (isDead) yield break;

        yield return MoveToPosition(new Vector3(targetX, 19.1f, transform.position.z), 21.0f);
        if (isDead) yield break;

        ScreenShake.Shake(0.32f, 0.48f);
        if (explosionSound != null) PlaySound(explosionSound, 0.55f);

        // Две быстрые низкие ударные волны вдоль пола арены + 2 искры по дуге
        Color waveColor = new Color(1f, 0.62f, 0.15f, 1f);
        SpawnProjectile(new Vector3(targetX - 0.5f, 18.55f, 0f), new Vector2(-9.2f, 0f), 0.30f, 0f, waveColor, true, true, 5.0f);
        SpawnProjectile(new Vector3(targetX + 0.5f, 18.55f, 0f), new Vector2(9.2f, 0f), 0.30f, 0f, waveColor, true, true, 5.0f);

        Color sparkColor = new Color(1f, 0.85f, 0.25f, 1f);
        SpawnProjectile(new Vector3(targetX - 0.4f, 19.2f, 0f), new Vector2(-4.5f, 5.5f), 0.24f, 1.15f, sparkColor, false, false, 4.0f);
        SpawnProjectile(new Vector3(targetX + 0.4f, 19.2f, 0f), new Vector2(4.5f, 5.5f), 0.24f, 1.15f, sparkColor, false, false, 4.0f);

        yield return new WaitForSeconds(0.28f);
        yield return MoveToPosition(new Vector3(targetX, baseY, transform.position.z), 7.5f);
    }

    private IEnumerator P2_ThreeWayFan()
    {
        yield return Telegraph(0.45f, new Color(1f, 0.62f, 0.25f, 1f), false);
        float[] angles = { -34f, -17f, 0f, 17f, 34f };

        for (int v = 0; v < 2; v++)
        {
            if (isDead) yield break;
            EnsurePlayer();
            if (player != null)
            {
                FaceDirection(player.position.x > transform.position.x);
                Vector2 baseDir = (player.position - transform.position).normalized;
                foreach (float a in angles)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, a) * baseDir;
                    SpawnProjectile(transform.position, dir * 7.2f, 0.26f, 0f, new Color(1f, 0.72f, 0.35f, 1f), false, false, 5.0f);
                }
            }
            if (v == 0) yield return new WaitForSeconds(0.52f);
        }
    }

    private IEnumerator P2_MeteorRain()
    {
        for (int salvo = 0; salvo < 2; salvo++)
        {
            if (isDead) yield break;
            EnsurePlayer();
            float[] xs = new float[4];
            float pX = player != null ? Mathf.Clamp(player.position.x, arenaMinX + 1.5f, arenaMaxX - 1.5f) : ArenaCenterX;
            xs[0] = pX;

            // 3 других точки равномерно распределены по ширине арены
            float span = arenaMaxX - arenaMinX - 3.0f;
            float offsetShift = (salvo == 1) ? 1.8f : 0f;
            float[] anchors = { arenaMinX + 2.0f + offsetShift, arenaMinX + 2.0f + span * 0.5f, arenaMaxX - 2.0f - offsetShift };
            int idx = 1;
            foreach (float ax in anchors)
            {
                if (idx >= xs.Length) break;
                float candidate = Mathf.Clamp(ax, arenaMinX + 1.5f, arenaMaxX - 1.5f);
                if (Mathf.Abs(candidate - pX) < 3.0f)
                {
                    candidate = (ax < ArenaCenterX) ? Mathf.Clamp(ax + 4.5f, arenaMinX + 1.5f, arenaMaxX - 1.5f)
                                                    : Mathf.Clamp(ax - 4.5f, arenaMinX + 1.5f, arenaMaxX - 1.5f);
                }
                xs[idx++] = candidate;
            }

            // Вертикальные предупреждающие лучи (телеграф 0.65с)
            List<GameObject> beams = new List<GameObject>();
            foreach (float x in xs)
            {
                GameObject beam = new GameObject("MeteorWarning");
                beam.transform.position = new Vector3(x, floorY + 5.75f, 0f);
                beam.transform.localScale = new Vector3(0.42f, 11.5f, 1f);
                var bsr = beam.AddComponent<SpriteRenderer>();
                bsr.sprite = pixelWhiteSprite;
                bsr.sortingOrder = 7;
                bsr.color = new Color(1f, 0.25f, 0.2f, 0.35f);
                beams.Add(beam);
                spawnedWarnings.Add(beam);
            }

            float t = 0f;
            while (t < 0.65f && !isDead)
            {
                t += Time.deltaTime;
                bool blink = Mathf.FloorToInt(t * 16f) % 2 == 0;
                Color bc = blink ? new Color(1f, 0.9f, 0.25f, 0.45f) : new Color(1f, 0.2f, 0.15f, 0.22f);
                foreach (var b in beams)
                {
                    if (b != null)
                    {
                        var bsr = b.GetComponent<SpriteRenderer>();
                        if (bsr != null) bsr.color = bc;
                    }
                }
                yield return null;
            }

            foreach (var b in beams)
            {
                spawnedWarnings.Remove(b);
                if (b != null) Destroy(b);
            }
            if (isDead) yield break;

            if (explosionSound != null) PlaySound(explosionSound, 0.45f);
            foreach (float x in xs)
            {
                SpawnProjectile(new Vector3(x, 29.5f, 0f), Vector2.down * 11.0f, 0.28f, 0f, new Color(1f, 0.42f, 0.2f, 1f), false, false, 3.0f);
            }

            if (salvo == 0) yield return new WaitForSeconds(0.35f);
        }

        yield return new WaitForSeconds(0.35f);
    }

    // ==================== ФАЗА 3 (3 АТАКИ) ====================

    private IEnumerator P3_RotatingStarBurst()
    {
        yield return MoveToPosition(new Vector3(ArenaCenterX, 23.2f, transform.position.z), 9.5f);
        if (isDead) yield break;

        yield return Telegraph(0.5f, new Color(1f, 0.25f, 0.55f, 1f), true);

        for (int pulse = 0; pulse < 4; pulse++)
        {
            if (isDead) yield break;
            float baseAngle = pulse * 22.5f;
            for (int i = 0; i < 8; i++)
            {
                float angle = (baseAngle + i * 45f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                SpawnProjectile(transform.position, dir * 6.0f, 0.25f, 0f, new Color(1f, 0.38f, 0.62f, 1f), false, false, 5.5f);
            }
            if (pulse < 3) yield return new WaitForSeconds(0.48f);
        }
    }

    private IEnumerator P3_ZigZagDoubleDash()
    {
        EnsurePlayer();
        bool startLeft = (player != null ? player.position.x : ArenaCenterX) >= ArenaCenterX;
        float startX = startLeft ? arenaMinX + 0.4f : arenaMaxX - 0.4f;
        float endX = startLeft ? arenaMaxX - 0.4f : arenaMinX + 0.4f;

        yield return MoveToPosition(new Vector3(startX, 19.5f, transform.position.z), 10.5f);
        if (isDead) yield break;

        yield return Telegraph(0.5f, new Color(1f, 0.3f, 0.45f, 1f), true);
        if (isDead) yield break;

        // Рывок 1 (низкий)
        yield return MoveToPosition(new Vector3(endX, 19.5f, transform.position.z), 14.0f);
        ScreenShake.Shake(0.22f, 0.28f);
        if (isDead) yield break;

        // Подъём и телеграф на противоположном краю
        yield return MoveToPosition(new Vector3(endX, 22.0f, transform.position.z), 10.5f);
        yield return Telegraph(0.38f, new Color(1f, 0.35f, 0.65f, 1f), false);
        if (isDead) yield break;

        // Рывок 2 (средняя высота) со сбросом 5 сфер вниз
        float dropT = 0f;
        int dropped = 0;
        Vector3 target = new Vector3(startX, 22.0f, transform.position.z);
        float totalDist = Mathf.Max(0.1f, Mathf.Abs(target.x - transform.position.x));
        float totalTime = totalDist / 13.5f;

        while (!isDead && Vector3.Distance(transform.position, target) > 0.12f)
        {
            dropT += Time.deltaTime;
            FaceDirection(target.x > transform.position.x);
            transform.position = Vector3.MoveTowards(transform.position, target, 13.5f * Time.deltaTime);

            float frac = dropT / totalTime;
            if (dropped < 5 && frac >= 0.12f + dropped * 0.18f)
            {
                dropped++;
                SpawnProjectile(transform.position, Vector2.down * 6.6f, 0.26f, 0f, new Color(1f, 0.4f, 0.72f, 1f), false, false, 4.0f);
            }
            yield return null;
        }

        // Финальный 3-лучевой прицельный выстрел
        EnsurePlayer();
        if (!isDead && player != null)
        {
            FaceDirection(player.position.x > transform.position.x);
            Vector2 baseDir = (player.position - transform.position).normalized;
            float[] snapAngles = { -20f, 0f, 20f };
            foreach (float a in snapAngles)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, a) * baseDir;
                SpawnProjectile(transform.position, dir * 7.2f, 0.25f, 0f, new Color(1f, 0.25f, 0.55f, 1f), false, false, 4.5f);
            }
        }

        patrolDir = startLeft ? 1 : -1;
        yield return MoveToPosition(new Vector3(startX, baseY, transform.position.z), 7.5f);
    }

    private IEnumerator P3_MinionAndCrossfire()
    {
        yield return Telegraph(0.5f, new Color(1f, 0.22f, 0.42f, 1f), true);
        if (isDead) yield break;

        // Очистка погибших миньонов из списка (до 2 активных орлов)
        activeMinions.RemoveAll(m => m == null);
        if (minionPrefab != null && activeMinions.Count < 2)
        {
            float spawnX = activeMinions.Count == 0 ? ArenaCenterX - 2.0f : ArenaCenterX + 2.0f;
            GameObject minion = Instantiate(minionPrefab, new Vector3(spawnX, 24.5f, 0f), Quaternion.identity);
            minion.transform.localScale = Vector3.one * 0.85f;
            Enemy e = minion.GetComponent<Enemy>();
            if (e != null)
            {
                e.health = 3;
                e.isFlying = true;
                e.patrolDistance = 7.0f;
            }
            activeMinions.Add(minion);
        }

        // 4 быстрых горизонтальных выстрела на разной высоте
        float[] yOffsets = { 0.9f, 2.6f, 4.2f, 1.2f };
        for (int i = 0; i < yOffsets.Length; i++)
        {
            if (isDead) yield break;
            EnsurePlayer();
            float dirX = (player != null && player.position.x < transform.position.x) ? -1f : 1f;
            FaceDirection(dirX > 0f);
            float shotY = floorY + yOffsets[i];
            Vector3 spawnPos = new Vector3(transform.position.x + dirX * 0.8f, shotY, 0f);
            SpawnProjectile(spawnPos, new Vector2(dirX * 8.5f, 0f), 0.26f, 0f, new Color(1f, 0.3f, 0.45f, 1f), false, false, 5.0f);
            if (i < yOffsets.Length - 1) yield return new WaitForSeconds(0.32f);
        }
    }

    // ==================== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ====================

    private void SpawnProjectile(Vector3 pos, Vector2 velocity, float scale, float gravityScale, Color tint, bool ignoreGround, bool stopAtWallsOnly, float lifetime)
    {
        if (projectilePrefab == null) return;
        GameObject proj = Instantiate(projectilePrefab, pos, Quaternion.identity);
        proj.transform.localScale = Vector3.one * scale;

        var psr = proj.GetComponent<SpriteRenderer>();
        if (psr != null) psr.color = tint;

        var tb = proj.GetComponent<TurretBullet>();
        if (tb != null)
        {
            tb.deathCause = DeathCause.Boss;
            tb.ignoreGround = ignoreGround;
            tb.stopAtWallsOnly = stopAtWallsOnly;
            tb.lifetime = lifetime;
        }

        var rb = proj.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = gravityScale;
            rb.linearVelocity = velocity;
        }

        spawnedProjectiles.Add(proj);
        if (spawnedProjectiles.Count > 40)
        {
            spawnedProjectiles.RemoveAll(p => p == null);
        }
    }

    private void FaceDirection(bool faceRight)
    {
        if (sr != null) sr.flipX = faceRight;
    }

    private void SetTint(Color c)
    {
        if (sr != null && !isFlashingHit) sr.color = c;
    }

    public void TakeDamage(int dmg)
    {
        if (isDead) return;
        currentHealth = Mathf.Clamp(currentHealth - dmg, 0, maxHealth);
        onHealthChanged?.Invoke(currentHealth, maxHealth);

        int p3Threshold = Mathf.CeilToInt(maxHealth / 3f);
        int p2Threshold = Mathf.CeilToInt(maxHealth * 2f / 3f);
        if (currentHealth <= p3Threshold && currentPhase < 3) pendingPhase = 3;
        else if (currentHealth <= p2Threshold && currentPhase < 2) pendingPhase = 2;

        if (hitSound != null) PlaySound(hitSound, 0.55f);
        StartCoroutine(HitFlash());

        if (currentHealth <= 0)
        {
            StopAllCoroutines();
            StartCoroutine(DeathSequence());
        }
    }

    private IEnumerator HitFlash()
    {
        if (sr == null) yield break;
        isFlashingHit = true;
        sr.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        isFlashingHit = false;
        if (sr != null && !isDead) sr.color = activeBaseColor;
    }

    private void CleanupSpawnedObjects()
    {
        foreach (var p in spawnedProjectiles)
        {
            if (p != null) Destroy(p);
        }
        spawnedProjectiles.Clear();

        foreach (var w in spawnedWarnings)
        {
            if (w != null) Destroy(w);
        }
        spawnedWarnings.Clear();

        foreach (var m in activeMinions)
        {
            if (m != null) Destroy(m);
        }
        activeMinions.Clear();
    }

    private IEnumerator DeathSequence()
    {
        isDead = true;
        CleanupSpawnedObjects();
        ScreenShake.Shake(0.45f, 1.0f);

        for (int i = 0; i < 6; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-1.1f, 1.1f), 0f);
            if (deathFXPrefab != null)
            {
                GameObject fx = Instantiate(deathFXPrefab, transform.position + offset, Quaternion.identity);
                fx.transform.localScale = Vector3.one * 1.4f;
            }
            if (explosionSound != null) PlaySound(explosionSound, 0.85f);
            yield return new WaitForSeconds(0.14f);
        }

        if (pixelWhiteSprite != null) Destroy(pixelWhiteSprite);
        if (pixelWhiteTex != null) Destroy(pixelWhiteTex);

        onDefeated?.Invoke();
        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (isDead || Time.time < nextDamageTime) return;
        if (collision.CompareTag("Player"))
        {
            health hp = collision.GetComponent<health>();
            if (hp != null)
            {
                hp.TakeDamage(contactDamage, DeathCause.Boss);
                nextDamageTime = Time.time + 0.8f;
            }
        }
    }

    private void PlaySound(AudioClip clip, float vol)
    {
        Vector3 p = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, p, vol);
    }
}
