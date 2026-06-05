using UnityEngine;

/// <summary>
/// 角色属性系统：等级、修为、HP/MP、攻防、灵力
/// RPG 所有数值的统一入口
/// </summary>
public class PlayerStats : MonoBehaviour
{
    [Header("基础属性")]
    public int level = 1;
    public int currentXP = 0;
    public int xpToNextLevel = 100;

    public int maxHP = 100;
    public int currentHP;
    public int maxMP = 50;
    public int currentMP;

    [Header("战斗属性")]
    public int attack = 10;
    public int defense = 5;
    public float critRate = 0.05f;    // 暴击率
    public float critDamage = 1.5f;   // 暴击倍率

    [Header("修炼属性")]
    public int agility = 5;           // 敏捷（影响移速）
    public int spirit = 5;            // 灵根（影响灵力恢复）
    public int cultivation = 0;       // 修为值
    public string cultivationRank = "凡人"; // 修为境界

    [Header("装备加成（由 EquipmentSystem 修改）")]
    public int bonusAttack;
    public int bonusDefense;
    public int bonusHP;
    public int bonusMP;

    public int TotalAttack => attack + bonusAttack;
    public int TotalDefense => defense + bonusDefense;
    public int TotalMaxHP => maxHP + bonusHP;
    public int TotalMaxMP => maxMP + bonusMP;

    // 事件
    public System.Action OnStatsChanged;
    public System.Action OnLevelUp;
    public System.Action<int> OnTakeDamage; // damage amount

    void Start()
    {
        currentHP = TotalMaxHP;
        currentMP = TotalMaxMP;
        OnStatsChanged?.Invoke();
    }

    void Update()
    {
        // 灵力自然恢复
        if (currentMP < TotalMaxMP)
        {
            float regenRate = 0.5f + spirit * 0.2f; // MP per second
            currentMP = Mathf.Min(TotalMaxMP, Mathf.RoundToInt(currentMP + regenRate * Time.deltaTime));
            // 不频繁触发事件，只在变化时触发
        }
    }

    // ── HP ──

    public void TakeDamage(int rawDamage)
    {
        int actualDamage = Mathf.Max(1, rawDamage - TotalDefense / 2);
        currentHP -= actualDamage;
        OnTakeDamage?.Invoke(actualDamage);
        OnStatsChanged?.Invoke();

        if (currentHP <= 0)
        {
            currentHP = 0;
            Die();
        }
    }

    public void Heal(int amount)
    {
        currentHP = Mathf.Min(TotalMaxHP, currentHP + amount);
        OnStatsChanged?.Invoke();
    }

    // ── MP ──

    public bool UseMP(int amount)
    {
        if (currentMP >= amount)
        {
            currentMP -= amount;
            OnStatsChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void RestoreMP(int amount)
    {
        currentMP = Mathf.Min(TotalMaxMP, currentMP + amount);
        OnStatsChanged?.Invoke();
    }

    // ── 经验与升级 ──

    public void AddXP(int amount)
    {
        currentXP += amount;
        if (currentXP >= xpToNextLevel)
        {
            LevelUp();
        }
        OnStatsChanged?.Invoke();
    }

    void LevelUp()
    {
        currentXP -= xpToNextLevel;
        level++;
        xpToNextLevel = Mathf.RoundToInt(xpToNextLevel * 1.3f);

        // 属性成长
        maxHP += 15;
        maxMP += 8;
        attack += 3;
        defense += 2;
        agility += 1;
        spirit += 1;

        // 满血满蓝
        currentHP = TotalMaxHP;
        currentMP = TotalMaxMP;

        // 修为境界提升
        cultivation += 10;
        UpdateCultivationRank();

        OnLevelUp?.Invoke();
        OnStatsChanged?.Invoke();

        Debug.Log($"[PlayerStats] 升级！等级 {level}，境界 {cultivationRank}");
    }

    void UpdateCultivationRank()
    {
        // 修仙境界体系
        cultivationRank = cultivation switch
        {
            < 10 => "凡人",
            < 30 => "练气期",
            < 60 => "筑基期",
            < 100 => "金丹期",
            < 160 => "元婴期",
            < 240 => "化神期",
            < 350 => "合体期",
            < 500 => "大乘期",
            _ => "渡劫期"
        };
    }

    void Die()
    {
        Debug.Log("[PlayerStats] 玩家死亡");
        // 通知 DeathManager
        var dm = FindObjectOfType<DeathManager>();
        if (dm != null) dm.OnPlayerDied();
    }

    /// <summary>重生时恢复</summary>
    public void Respawn()
    {
        currentHP = TotalMaxHP;
        currentMP = TotalMaxMP;
        OnStatsChanged?.Invoke();
    }
}
