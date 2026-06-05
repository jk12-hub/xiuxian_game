using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 对话节点
/// </summary>
[Serializable]
public class DialogueLine
{
    public string speakerName;
    [TextArea(2, 4)]
    public string text;
    public List<DialogueChoice> choices = new List<DialogueChoice>();
}

/// <summary>
/// 对话选项
/// </summary>
[Serializable]
public class DialogueChoice
{
    public string text;           // 选项文本
    public string nextDialogueId; // 跳转到对话ID（空=结束）
    public string questId;        // 触发任务（可选）
    public string shopId;         // 打开商店（可选）
    public bool hostile;          // 选后变敌对
}

/// <summary>
/// NPC 对话组件：靠近 NPC 按 F 对话
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    [Header("对话数据")]
    public string npcName = "修士";
    public NPCFaction originalFaction = NPCFaction.Neutral;
    public List<DialogueLine> dialogues = new List<DialogueLine>();

    [Header("任务/商店")]
    public string[] availableQuestIds; // 可接任务ID
    public bool isShopNPC;

    private NPCController controller;
    private bool playerInRange;

    void Start()
    {
        controller = GetComponent<NPCController>();
        if (controller != null)
            originalFaction = controller.faction;
    }

    void Update()
    {
        if (!playerInRange) return;

        if (Input.GetKeyDown(KeyCode.F))
        {
            StartDialogue();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInRange = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInRange = false;
    }

    void StartDialogue()
    {
        Debug.Log($"[Dialogue] 与 {npcName} 对话");
        // 暂停移动
        var playerMove = FindObjectOfType<PlayerMovement>();
        if (playerMove != null) playerMove.enabled = false;

        // 显示对话 UI
        var dialogueUI = FindObjectOfType<DialogueUI>();
        if (dialogueUI != null && dialogues.Count > 0)
        {
            dialogueUI.Show(this);
        }
        else
        {
            // 无对话时恢复移动
            if (playerMove != null) playerMove.enabled = true;
        }
    }

    public void EndDialogue()
    {
        var playerMove = FindObjectOfType<PlayerMovement>();
        if (playerMove != null) playerMove.enabled = true;
    }

    /// <summary>对话选项：领取任务</summary>
    public void AcceptQuest(string questId)
    {
        var questSystem = FindObjectOfType<QuestSystem>();
        questSystem?.AcceptQuest(questId);
    }

    /// <summary>对话选项：变成敌对</summary>
    public void BecomeHostile()
    {
        if (controller != null)
        {
            controller.faction = NPCFaction.Hostile;
            Debug.Log($"[Dialogue] {npcName} 变为敌对！");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 3f);
    }
}
