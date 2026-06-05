using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 任务追踪 UI：屏幕右侧显示当前活跃任务及进度
/// </summary>
public class QuestTrackerUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject questTrackerPanel;
    public Transform questListContainer;
    public GameObject questItemPrefab; // 需包含 Text 组件

    private QuestSystem questSystem;

    void Start()
    {
        questSystem = FindObjectOfType<QuestSystem>();
        if (questSystem != null)
        {
            questSystem.OnQuestsChanged += Refresh;
            Refresh();
        }

        if (questTrackerPanel != null)
            questTrackerPanel.SetActive(true);
    }

    void Refresh()
    {
        if (questListContainer == null || questSystem == null) return;

        // 清除旧条目
        foreach (Transform child in questListContainer)
            Destroy(child.gameObject);

        foreach (var quest in questSystem.activeQuests)
        {
            var item = Instantiate(questItemPrefab, questListContainer);
            var text = item.GetComponent<Text>();
            if (text != null)
            {
                string status = quest.IsComplete ? "✓" : "";
                text.text = $"{status} {quest.title} [{quest.ProgressText}]";
                text.color = quest.IsComplete ? Color.green : Color.white;
            }
        }

        // 无任务时隐藏面板
        if (questTrackerPanel != null)
            questTrackerPanel.SetActive(questSystem.activeQuests.Count > 0);
    }

    void OnDestroy()
    {
        if (questSystem != null)
            questSystem.OnQuestsChanged -= Refresh;
    }
}
