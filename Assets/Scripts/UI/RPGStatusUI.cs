using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// RPG 状态栏 UI：左上角显示 等级/境界/HP/MP/EXP/灵石/灵植
/// </summary>
public class RPGStatusUI : MonoBehaviour
{
    [Header("HP")]
    public Slider hpSlider;
    public Text hpText;
    [Header("MP")]
    public Slider mpSlider;
    public Text mpText;
    [Header("等级")]
    public Text levelText;
    public Text rankText;       // 修为境界
    [Header("经验")]
    public Slider xpSlider;
    [Header("资源")]
    public Text lingShiText;    // 灵石数量
    public Text lingZhiText;    // 灵植数量

    private PlayerStats stats;
    private PlayerInventory inventory;

    void Start()
    {
        stats = FindObjectOfType<PlayerStats>();
        inventory = FindObjectOfType<PlayerInventory>();

        if (stats != null)
        {
            stats.OnStatsChanged += Refresh;
            stats.OnLevelUp += Refresh;
        }
        if (inventory != null)
        {
            inventory.OnInventoryChanged += Refresh;
        }
        Refresh();
    }

    void Refresh()
    {
        if (stats == null) return;

        if (hpSlider != null) { hpSlider.maxValue = stats.TotalMaxHP; hpSlider.value = stats.currentHP; }
        if (hpText != null) hpText.text = $"{stats.currentHP}/{stats.TotalMaxHP}";

        if (mpSlider != null) { mpSlider.maxValue = stats.TotalMaxMP; mpSlider.value = stats.currentMP; }
        if (mpText != null) mpText.text = $"{stats.currentMP}/{stats.TotalMaxMP}";

        if (levelText != null) levelText.text = $"Lv.{stats.level}";
        if (rankText != null) rankText.text = stats.cultivationRank;

        if (xpSlider != null) { xpSlider.maxValue = stats.xpToNextLevel; xpSlider.value = stats.currentXP; }

        if (inventory != null)
        {
            if (lingShiText != null) lingShiText.text = $"灵石: {inventory.lingShi}";
            if (lingZhiText != null) lingZhiText.text = $"灵植: {inventory.lingZhi}";
        }
    }

    void OnDestroy()
    {
        if (stats != null)
        {
            stats.OnStatsChanged -= Refresh;
            stats.OnLevelUp -= Refresh;
        }
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= Refresh;
        }
    }
}
