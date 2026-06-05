using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 技能栏 UI：底部技能图标 + 冷却遮罩
/// </summary>
public class SkillBarUI : MonoBehaviour
{
    [Header("技能按钮")]
    public List<SkillSlot> skillSlots = new List<SkillSlot>();

    private SkillSystem skillSystem;

    void Start()
    {
        skillSystem = FindObjectOfType<SkillSystem>();

        // 自动绑定技能槽（按名称查找）
        if (skillSlots.Count == 0)
        {
            AutoBindSlots();
        }

        if (skillSystem != null)
            skillSystem.OnSkillsChanged += Refresh;
        Refresh();
    }

    void AutoBindSlots()
    {
        // 按名称约定查找：Slot_Q, Slot_1, Slot_2, Slot_3
        string[] hotkeys = { "Q", "1", "2", "3" };
        foreach (string hk in hotkeys)
        {
            var slotGO = GameObject.Find("Slot_" + hk);
            if (slotGO != null)
            {
                var slot = new SkillSlot();
                slot.hotkey = hk;
                slot.icon = slotGO.GetComponent<Image>();
                slot.cooldownOverlay = slotGO.transform.Find("Cooldown")?.GetComponent<Image>();
                slot.cooldownText = slotGO.transform.Find("CDText")?.GetComponent<Text>();
                slot.hotkeyText = slotGO.transform.Find("HotkeyText")?.GetComponent<Text>();
                skillSlots.Add(slot);
            }
        }
    }

    void Update()
    {
        // 每帧更新冷却显示
        if (skillSystem == null) return;
        foreach (var slot in skillSlots)
        {
            if (slot.skillData == null) continue;
            float cd = skillSystem.GetCooldown(slot.skillData.hotkey);
            float maxCd = slot.skillData.cooldown;
            slot.UpdateCooldown(cd, maxCd);
        }
    }

    void Refresh()
    {
        if (skillSystem == null) return;
        foreach (var slot in skillSlots)
        {
            var skill = skillSystem.GetSkill(slot.hotkey);
            slot.SetSkill(skill);
        }
    }

    void OnDestroy()
    {
        if (skillSystem != null)
            skillSystem.OnSkillsChanged -= Refresh;
    }
}

/// <summary>
/// 单个技能槽（序列化类）
/// </summary>
[System.Serializable]
public class SkillSlot
{
    public string hotkey;
    public Image icon;
    public Image cooldownOverlay;
    public Text cooldownText;
    public Text hotkeyText;
    public SkillData skillData { get; private set; }

    public void SetSkill(SkillData skill)
    {
        skillData = skill;
        if (hotkeyText != null) hotkeyText.text = hotkey;
        if (cooldownOverlay != null) cooldownOverlay.fillAmount = 0;
        if (cooldownText != null) cooldownText.text = "";
    }

    public void UpdateCooldown(float currentCd, float maxCd)
    {
        if (cooldownOverlay == null && cooldownText == null) return;

        float fraction = maxCd > 0 ? currentCd / maxCd : 0;

        if (cooldownOverlay != null)
            cooldownOverlay.fillAmount = fraction;

        if (cooldownText != null)
            cooldownText.text = currentCd > 0 ? currentCd.ToString("F1") : "";
    }
}
