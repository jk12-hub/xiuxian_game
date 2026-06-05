using System;
using UnityEngine;

/// <summary>
/// 装备槽位
/// </summary>
public enum EquipmentSlot
{
    Weapon,     // 武器
    Armor,      // 防具
    Accessory1, // 法宝1
    Accessory2  // 法宝2
}

/// <summary>
/// 单件装备数据
/// </summary>
[Serializable]
public class Equipment
{
    public string name;
    public EquipmentSlot slot;
    public int attackBonus;
    public int defenseBonus;
    public int hpBonus;
    public int mpBonus;
    public string description;
}

/// <summary>
/// 装备系统：4个槽位，属性加成自动同步到 PlayerStats
/// </summary>
public class EquipmentSystem : MonoBehaviour
{
    // 4 个装备槽
    public Equipment weapon;
    public Equipment armor;
    public Equipment accessory1;
    public Equipment accessory2;

    private PlayerStats stats;

    // 默认装备（新游戏自带）
    public Equipment defaultWeapon = new Equipment { name = "木剑", slot = EquipmentSlot.Weapon, attackBonus = 3, description = "新手木剑" };

    public System.Action OnEquipmentChanged;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        // 初始装备
        if (weapon == null) weapon = defaultWeapon;
        ApplyAllBonuses();
    }

    /// <summary>装备一件物品</summary>
    public bool Equip(Equipment eq)
    {
        switch (eq.slot)
        {
            case EquipmentSlot.Weapon: weapon = eq; break;
            case EquipmentSlot.Armor: armor = eq; break;
            case EquipmentSlot.Accessory1: accessory1 = eq; break;
            case EquipmentSlot.Accessory2: accessory2 = eq; break;
        }

        ApplyAllBonuses();
        OnEquipmentChanged?.Invoke();
        Debug.Log($"[Equipment] 装备了 {eq.name}");
        return true;
    }

    /// <summary>卸下指定槽位</summary>
    public Equipment Unequip(EquipmentSlot slot)
    {
        Equipment removed = null;
        switch (slot)
        {
            case EquipmentSlot.Weapon: removed = weapon; weapon = null; break;
            case EquipmentSlot.Armor: removed = armor; armor = null; break;
            case EquipmentSlot.Accessory1: removed = accessory1; accessory1 = null; break;
            case EquipmentSlot.Accessory2: removed = accessory2; accessory2 = null; break;
        }
        ApplyAllBonuses();
        OnEquipmentChanged?.Invoke();
        return removed;
    }

    void ApplyAllBonuses()
    {
        if (stats == null) return;

        stats.bonusAttack = (weapon?.attackBonus ?? 0) + (armor?.attackBonus ?? 0) +
                            (accessory1?.attackBonus ?? 0) + (accessory2?.attackBonus ?? 0);
        stats.bonusDefense = (weapon?.defenseBonus ?? 0) + (armor?.defenseBonus ?? 0) +
                             (accessory1?.defenseBonus ?? 0) + (accessory2?.defenseBonus ?? 0);
        stats.bonusHP = (weapon?.hpBonus ?? 0) + (armor?.hpBonus ?? 0) +
                        (accessory1?.hpBonus ?? 0) + (accessory2?.hpBonus ?? 0);
        stats.bonusMP = (weapon?.mpBonus ?? 0) + (armor?.mpBonus ?? 0) +
                        (accessory1?.mpBonus ?? 0) + (accessory2?.mpBonus ?? 0);

        // 重新计算当前 HP/MP 上限
        stats.OnStatsChanged?.Invoke();
    }

    /// <summary>获取当前武器（供战斗系统查询）</summary>
    public Equipment GetWeapon() => weapon;
}
