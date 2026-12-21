using UnityEngine;
using TMPro;

public class GemManager : MonoBehaviour
{
    public static GemManager instance;
    public TextMeshProUGUI gemText;
    private int totalGem = 0;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
        UpdateUI();
    }

    public void AddGems(int amount)
    {
        totalGem = totalGem + amount;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (gemText != null)
        {
            gemText.text = totalGem.ToString();
        }
    }
}
