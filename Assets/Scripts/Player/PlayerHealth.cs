using UnityEngine;

/// <summary>
/// 玩家血量适配层：委托给 PlayerStats，兼容旧接口
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth => stats != null ? stats.TotalMaxHP : 100;
    public int currentHealth => stats != null ? stats.currentHP : 100;

    public System.Action<int, int> OnHealthChanged;
    public System.Action OnPlayerDeath;

    private PlayerStats stats;
    private bool isDead = false;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        if (stats != null)
        {
            stats.OnStatsChanged += () =>
            {
                if (!isDead)
                    OnHealthChanged?.Invoke(stats.currentHP, stats.TotalMaxHP);
            };
            stats.OnTakeDamage += (_) =>
            {
                if (stats.currentHP <= 0 && !isDead)
                {
                    isDead = true;
                    OnPlayerDeath?.Invoke();
                }
            };
        }
        OnHealthChanged?.Invoke(stats != null ? stats.currentHP : 100, stats != null ? stats.TotalMaxHP : 100);
    }

    public void TakeDamage(int damage)
    {
        stats?.TakeDamage(damage);
    }

    public void Heal(int amount)
    {
        stats?.Heal(amount);
    }

    public void Respawn()
    {
        isDead = false;
        stats?.Respawn();
        OnHealthChanged?.Invoke(stats != null ? stats.currentHP : 100, stats != null ? stats.TotalMaxHP : 100);
    }
}
