using UnityEngine;

/// <summary>
/// NPC 血量：含死亡逻辑，死亡后不复活
/// </summary>
public class NPCHealth : MonoBehaviour
{
    public int maxHealth = 5;
    public int currentHealth;
    public bool IsDead { get; private set; }

    [Header("死亡效果")]
    public GameObject deathEffectPrefab;
    public float destroyDelay = 2f; // 死亡后多久销毁 GameObject

    public System.Action<NPCHealth> OnDeath;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (IsDead) return;

        currentHealth -= Mathf.RoundToInt(damage);
        Debug.Log($"{gameObject.name} 受伤 -{damage}，剩余 {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;

        Debug.Log($"{gameObject.name} 死亡（永久）");

        // 通知 GameManager 记录此 NPC 已死
        GameManager.Instance?.RegisterDeadNPC(gameObject.name);

        OnDeath?.Invoke(this);

        // 播放死亡特效
        if (deathEffectPrefab != null)
        {
            Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
        }

        // 通知任务系统
        var qs = FindObjectOfType<QuestSystem>();
        if (qs != null) qs.NotifyKill(gameObject.name, tag);

        // 禁用碰撞体和渲染，但保留记录
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.enabled = false;

        // 延迟销毁
        Destroy(gameObject, destroyDelay);
    }

    /// <summary>从存档恢复 NPC 死亡状态</summary>
    public void MarkAsDead()
    {
        IsDead = true;
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.enabled = false;
    }
}
