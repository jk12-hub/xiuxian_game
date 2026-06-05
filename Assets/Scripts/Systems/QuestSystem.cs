using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 任务状态
/// </summary>
public enum QuestStatus
{
    NotStarted,
    InProgress,
    Completed
}

/// <summary>
/// 任务数据
/// </summary>
[Serializable]
public class Quest
{
    public string id;
    public string title;
    public string description;
    public QuestStatus status;

    [Header("目标")]
    public string targetTag;       // 需击杀/采集的目标Tag（Enemy/Resource）
    public string targetType;      // 具体类型（如 ResourceType）
    public int targetCount;        // 需完成数量
    public int currentCount;       // 当前进度

    [Header("奖励")]
    public int xpReward;
    public int lingShiReward;
    public int lingZhiReward;
    public Equipment equipmentReward; // 装备奖励（可选）

    public bool IsComplete => currentCount >= targetCount;
    public string ProgressText => $"{currentCount}/{targetCount}";
}

/// <summary>
/// 任务系统：管理任务接取、进度追踪、提交奖励
/// </summary>
public class QuestSystem : MonoBehaviour
{
    public List<Quest> activeQuests = new List<Quest>();
    public List<Quest> completedQuests = new List<Quest>();

    // 预定义任务模板
    public List<Quest> questTemplates = new List<Quest>
    {
        new Quest { id = "kill_hostile_3", title = "斩妖除魔", description = "击杀 3 个敌对 NPC",
                    targetTag = "Enemy", targetCount = 3, xpReward = 50, lingShiReward = 5 },
        new Quest { id = "collect_stone_5", title = "采集灵石", description = "采集 5 颗灵石",
                    targetTag = "Resource", targetType = "LingShi", targetCount = 5, xpReward = 30, lingZhiReward = 3 },
    };

    public System.Action OnQuestsChanged;

    void Start()
    {
        OnQuestsChanged?.Invoke();
    }

    /// <summary>接取任务</summary>
    public bool AcceptQuest(string questId)
    {
        if (activeQuests.Exists(q => q.id == questId))
        {
            Debug.Log($"[Quest] 任务 {questId} 已接取");
            return false;
        }

        var template = questTemplates.Find(q => q.id == questId);
        if (template == null)
        {
            Debug.LogWarning($"[Quest] 未找到任务模板 {questId}");
            return false;
        }

        var quest = new Quest
        {
            id = template.id,
            title = template.title,
            description = template.description,
            status = QuestStatus.InProgress,
            targetTag = template.targetTag,
            targetType = template.targetType,
            targetCount = template.targetCount,
            xpReward = template.xpReward,
            lingShiReward = template.lingShiReward,
            lingZhiReward = template.lingZhiReward,
            equipmentReward = template.equipmentReward,
        };

        activeQuests.Add(quest);
        Debug.Log($"[Quest] 接取任务：{quest.title}");
        OnQuestsChanged?.Invoke();
        return true;
    }

    /// <summary>通知击杀（由 NPCHealth.Die 等调用）</summary>
    public void NotifyKill(string npcName, string tag)
    {
        foreach (var quest in activeQuests)
        {
            if (quest.status == QuestStatus.InProgress && quest.targetTag == tag)
            {
                quest.currentCount++;
                Debug.Log($"[Quest] {quest.title} 进度 {quest.ProgressText}");
                if (quest.IsComplete)
                {
                    CompleteQuest(quest);
                }
            }
        }
        OnQuestsChanged?.Invoke();
    }

    /// <summary>通知采集</summary>
    public void NotifyCollect(string resourceType)
    {
        foreach (var quest in activeQuests)
        {
            if (quest.status == QuestStatus.InProgress &&
                quest.targetTag == "Resource" &&
                quest.targetType == resourceType)
            {
                quest.currentCount++;
                Debug.Log($"[Quest] {quest.title} 进度 {quest.ProgressText}");
                if (quest.IsComplete)
                {
                    CompleteQuest(quest);
                }
            }
        }
        OnQuestsChanged?.Invoke();
    }

    void CompleteQuest(Quest quest)
    {
        quest.status = QuestStatus.Completed;
        Debug.Log($"[Quest] 任务完成：{quest.title}！");

        // 发放奖励
        var stats = FindObjectOfType<PlayerStats>();
        var inv = FindObjectOfType<PlayerInventory>();
        var equip = FindObjectOfType<EquipmentSystem>();

        if (stats != null) stats.AddXP(quest.xpReward);
        if (inv != null)
        {
            inv.lingShi += quest.lingShiReward;
            inv.lingZhi += quest.lingZhiReward;
            inv.OnInventoryChanged?.Invoke();
        }
        if (equip != null && quest.equipmentReward != null)
        {
            equip.Equip(quest.equipmentReward);
        }

        completedQuests.Add(quest);
        activeQuests.Remove(quest);
        OnQuestsChanged?.Invoke();
    }
}
