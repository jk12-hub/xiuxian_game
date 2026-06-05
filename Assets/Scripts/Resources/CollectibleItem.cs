using UnityEngine;

/// <summary>
/// 玩家采集交互：靠近资源点按 E 采集
/// </summary>
public class CollectibleItem : MonoBehaviour
{
    public float collectRange = 2.5f;
    public KeyCode collectKey = KeyCode.E;

    private PlayerInventory inventory;

    void Start()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    void Update()
    {
        if (Input.GetKeyDown(collectKey))
        {
            TryCollect();
        }
    }

    void TryCollect()
    {
        // 检测周围可采集资源
        var hits = Physics.OverlapSphere(transform.position, collectRange);

        foreach (var hit in hits)
        {
            if (hit.CompareTag("Resource"))
            {
                var node = hit.GetComponent<ResourceNode>();
                if (node != null && !node.IsCollected)
                {
                    // 采集
                    if (inventory != null && node.Collect())
                    {
                        inventory.AddResource(node.resourceType, node.amount);
                        Debug.Log($"采集了 {node.resourceType} x{node.amount}");

                        // 只采集最近的一个
                        break;
                    }
                }
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, collectRange);
    }
}
