using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 提示 UI：当靠近可采集资源时显示 "按 E 采集"
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    public Text promptText;
    public float checkRange = 3f;

    private PlayerInventory inventory;

    void Start()
    {
        inventory = FindObjectOfType<PlayerInventory>();
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (promptText == null || inventory == null) return;

        bool nearResource = false;

        var hits = Physics.OverlapSphere(inventory.transform.position, checkRange);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Resource"))
            {
                var node = hit.GetComponent<ResourceNode>();
                if (node != null && !node.IsCollected)
                {
                    nearResource = true;
                    string name = node.resourceType == ResourceType.LingShi ? "灵石" : "灵植";
                    promptText.text = $"按 E 采集 {name}";
                    break;
                }
            }
        }

        promptText.gameObject.SetActive(nearResource);
    }
}
