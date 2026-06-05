using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 物品栏 UI：显示灵石/灵植数量，监听 PlayerInventory 变化
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("UI 元素")]
    public Text lingShiText;
    public Text lingZhiText;

    [Header("图标")]
    public Image lingShiIcon;
    public Image lingZhiIcon;

    private PlayerInventory inventory;

    void Start()
    {
        inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
        {
            inventory.OnInventoryChanged += UpdateDisplay;
            UpdateDisplay();
        }
    }

    void UpdateDisplay()
    {
        if (inventory == null) return;

        if (lingShiText != null)
            lingShiText.text = $"灵石: {inventory.lingShi}";
        if (lingZhiText != null)
            lingZhiText.text = $"灵植: {inventory.lingZhi}";
    }

    void OnDestroy()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= UpdateDisplay;
    }
}
