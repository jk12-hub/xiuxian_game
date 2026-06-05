using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 游戏主管理器（单例）：全局状态、NPC 死亡记录、资源采集记录
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // 已死亡 NPC 名称集合（用于存档/重开）
    public HashSet<string> deadNPCs = new HashSet<string>();
    // 已采集资源 ID 集合
    public HashSet<string> collectedResources = new HashSet<string>();

    public Transform playerSpawnPoint;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // 尝试加载存档
        SaveManager.Instance?.LoadGame();
    }

    public void RegisterDeadNPC(string npcName)
    {
        deadNPCs.Add(npcName);
        Debug.Log($"[GameManager] NPC 死亡记录: {npcName}（共 {deadNPCs.Count} 个永久死亡 NPC）");
    }

    public void RegisterCollectedResource(string resourceID)
    {
        collectedResources.Add(resourceID);
    }

    public bool IsNPCDead(string npcName)
    {
        return deadNPCs.Contains(npcName);
    }

    public bool IsResourceCollected(string resourceID)
    {
        return collectedResources.Contains(resourceID);
    }
}
