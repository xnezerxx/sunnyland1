using UnityEngine;
using UnityEngine.UI;

public class healthBar : MonoBehaviour
{
    public health playerHealth;
    public Image totalHealthBar;
    public Image currentHealthBar;

    // HealthBar.png содержит ровно 10 ячеек сердец -> делим на 10f,
    // чтобы при startingHealth = 4 отображалось ровно 4 сердца (0.4f)!
    private const float MaxSlotsInSprite = 10f;

    void Start()
    {
        UpdateBar();
    }

    void Update()
    {
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (playerHealth == null) return;
        if (totalHealthBar != null)
        {
            totalHealthBar.fillAmount = Mathf.Clamp01(playerHealth.startingHealth / MaxSlotsInSprite);
        }
        if (currentHealthBar != null)
        {
            currentHealthBar.fillAmount = Mathf.Clamp01(playerHealth.currentHealth / MaxSlotsInSprite);
        }
    }
}
