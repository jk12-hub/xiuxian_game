using UnityEngine;

/// <summary>
/// 玩家物品栏：存储灵石/灵植数量
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public int lingShi = 0;   // 灵石数量
    public int lingZhi = 0;   // 灵植数量

    public int maxStack = 99; // 每种资源最大堆叠

    public System.Action OnInventoryChanged; // 物品栏变化事件（UI 更新用）

    /// <summary>添加灵石</summary>
    public bool AddLingShi(int amount)
    {
        if (lingShi + amount > maxStack)
            return false;
        lingShi += amount;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>添加灵植</summary>
    public bool AddLingZhi(int amount)
    {
        if (lingZhi + amount > maxStack)
            return false;
        lingZhi += amount;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>通用添加</summary>
    public bool AddResource(ResourceType type, int amount)
    {
        return type switch
        {
            ResourceType.LingShi => AddLingShi(amount),
            ResourceType.LingZhi => AddLingZhi(amount),
            _ => false
        };
    }

    /// <summary>清空物品栏（死亡时调用）</summary>
    public void Clear()
    {
        lingShi = 0;
        lingZhi = 0;
        OnInventoryChanged?.Invoke();
    }

    /// <summary>死亡掉落（掉落一半资源）</summary>
    public void DropOnDeath()
    {
        lingShi = Mathf.FloorToInt(lingShi * 0.5f);
        lingZhi = Mathf.FloorToInt(lingZhi * 0.5f);
        OnInventoryChanged?.Invoke();
    }
}
