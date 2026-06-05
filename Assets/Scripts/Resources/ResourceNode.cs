using UnityEngine;

/// <summary>
/// 单个资源节点：可被玩家或 NPC 采集
/// </summary>
public class ResourceNode : MonoBehaviour
{
    public ResourceType resourceType = ResourceType.LingShi;
    public int amount = 1;            // 采集获得的数量
    public float respawnTime = 30f;   // 采集后重生时间（秒）

    [Header("视觉效果")]
    public GameObject activeVisual;   // 可采集时的外观
    public GameObject collectedVisual;// 采集后的外观
    public GameObject collectEffect;  // 采集时的粒子特效

    public bool IsCollected { get; private set; }
    private float respawnTimer;

    public string ResourceID => $"{resourceType}_{transform.position.GetHashCode()}";

    void Start()
    {
        SetVisualState(true);
    }

    void Update()
    {
        if (IsCollected)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0)
            {
                Respawn();
            }
        }
    }

    /// <summary>采集此资源</summary>
    public bool Collect()
    {
        if (IsCollected) return false;

        IsCollected = true;
        respawnTimer = respawnTime;
        SetVisualState(false);

        // 播放采集特效
        if (collectEffect != null)
        {
            var fx = Instantiate(collectEffect, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }

        // 通知存档系统
        GameManager.Instance?.RegisterCollectedResource(ResourceID);

        // 通知任务系统
        var qs = FindObjectOfType<QuestSystem>();
        if (qs != null) qs.NotifyCollect(resourceType.ToString());

        return true;
    }

    void Respawn()
    {
        IsCollected = false;
        SetVisualState(true);
    }

    void SetVisualState(bool active)
    {
        if (activeVisual != null) activeVisual.SetActive(active);
        if (collectedVisual != null) collectedVisual.SetActive(!active);
    }

    /// <summary>从存档恢复（标记为已采集）</summary>
    public void MarkCollected()
    {
        IsCollected = true;
        respawnTimer = respawnTime;
        SetVisualState(false);
    }
}
