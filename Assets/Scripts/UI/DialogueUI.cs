using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对话 UI 面板：显示 NPC 对话内容和选项按钮
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("UI 元素")]
    public GameObject dialoguePanel;
    public Text speakerNameText;
    public Text dialogueText;
    public Transform choicesContainer;
    public GameObject choiceButtonPrefab;

    private NPCDialogue currentNPC;

    void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    /// <summary>显示对话</summary>
    public void Show(NPCDialogue npc)
    {
        currentNPC = npc;
        if (dialoguePanel == null || npc.dialogues.Count == 0) return;

        dialoguePanel.SetActive(true);
        ShowDialogueLine(npc.dialogues[0]);
    }

    void ShowDialogueLine(DialogueLine line)
    {
        if (speakerNameText != null) speakerNameText.text = line.speakerName;
        if (dialogueText != null) dialogueText.text = line.text;

        // 清除旧选项
        if (choicesContainer != null)
        {
            foreach (Transform child in choicesContainer) Destroy(child.gameObject);

            foreach (var choice in line.choices)
            {
                var btnGO = Instantiate(choiceButtonPrefab, choicesContainer);
                var btnText = btnGO.GetComponentInChildren<Text>();
                if (btnText != null) btnText.text = choice.text;

                var btn = btnGO.GetComponent<Button>();
                if (btn != null)
                {
                    var capturedChoice = choice;
                    btn.onClick.AddListener(() => HandleChoice(capturedChoice));
                }
            }
        }

        // 无选项时点击任意位置关闭
        if (line.choices.Count == 0)
        {
            // 几秒后自动关闭或点击关闭
            Invoke(nameof(Hide), 3f);
        }
    }

    void HandleChoice(DialogueChoice choice)
    {
        // 任务触发
        if (!string.IsNullOrEmpty(choice.questId))
            currentNPC?.AcceptQuest(choice.questId);

        // 变敌对
        if (choice.hostile)
            currentNPC?.BecomeHostile();

        // 跳转对话
        if (!string.IsNullOrEmpty(choice.nextDialogueId))
        {
            var next = currentNPC.dialogues.Find(d => d.speakerName == choice.nextDialogueId);
            if (next != null) { ShowDialogueLine(next); return; }
        }

        Hide();
    }

    public void Hide()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        currentNPC?.EndDialogue();
        currentNPC = null;
    }
}
