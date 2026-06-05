using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 血条 UI：显示玩家血量
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Header("UI 元素")]
    public Slider healthSlider;
    public Text healthText;

    private PlayerHealth playerHealth;

    void Start()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateDisplay;
            UpdateDisplay(playerHealth.currentHealth, playerHealth.maxHealth);
        }
    }

    void UpdateDisplay(int current, int max)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = max;
            healthSlider.value = current;
        }
        if (healthText != null)
        {
            healthText.text = $"{current} / {max}";
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateDisplay;
    }
}
