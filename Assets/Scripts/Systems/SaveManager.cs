using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 存档系统：PlayerPrefs + JSON（适配 WebGL 无本地文件系统）
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    private const string SAVE_KEY = "xiuxian_save";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>保存游戏</summary>
    public void SaveGame()
    {
        var player = FindObjectOfType<PlayerHealth>();
        var inventory = FindObjectOfType<PlayerInventory>();
        var stats = FindObjectOfType<PlayerStats>();

        if (player == null || inventory == null)
        {
            Debug.LogWarning("[Save] 找不到玩家，跳过存档");
            return;
        }

        var gm = GameManager.Instance;
        var save = new SaveData
        {
            playerPosX = player.transform.position.x,
            playerPosY = player.transform.position.y,
            playerPosZ = player.transform.position.z,
            lingShi = inventory.lingShi,
            lingZhi = inventory.lingZhi,
            // RPG 数据
            level = stats?.level ?? 1,
            currentXP = stats?.currentXP ?? 0,
            cultivation = stats?.cultivation ?? 0,
            deadNPCs = gm?.deadNPCs?.ToArray() ?? Array.Empty<string>(),
            collectedResources = gm?.collectedResources?.ToArray() ?? Array.Empty<string>()
        };

        string json = JsonUtility.ToJson(save, true);
        PlayerPrefs.SetString(SAVE_KEY, json);
        PlayerPrefs.Save();

        Debug.Log("[Save] 游戏已保存");
    }

    /// <summary>加载存档</summary>
    public void LoadGame()
    {
        if (!PlayerPrefs.HasKey(SAVE_KEY))
        {
            Debug.Log("[Save] 没有存档，使用新游戏");
            return;
        }

        string json = PlayerPrefs.GetString(SAVE_KEY);
        var save = JsonUtility.FromJson<SaveData>(json);

        // 恢复玩家位置
        var player = FindObjectOfType<PlayerHealth>();
        if (player != null)
        {
            player.transform.position = new Vector3(save.playerPosX, save.playerPosY, save.playerPosZ);
        }

        // 恢复物品栏
        var inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
        {
            inventory.lingShi = save.lingShi;
            inventory.lingZhi = save.lingZhi;
            inventory.OnInventoryChanged?.Invoke();
        }

        // 恢复 RPG 属性
        var stats = FindObjectOfType<PlayerStats>();
        if (stats != null)
        {
            stats.level = save.level > 0 ? save.level : 1;
            stats.currentXP = save.currentXP;
            stats.cultivation = save.cultivation;
            stats.Respawn(); // 满血满蓝
        }

        // 恢复 NPC 死亡状态
        if (save.deadNPCs != null)
        {
            foreach (string name in save.deadNPCs)
            {
                GameManager.Instance?.RegisterDeadNPC(name);
            }

            // 实际禁用已死亡的 NPC
            var allNPCs = FindObjectsOfType<NPCHealth>();
            foreach (var npc in allNPCs)
            {
                if (save.deadNPCs.Contains(npc.gameObject.name))
                {
                    npc.MarkAsDead();
                }
            }
        }

        // 恢复资源采集状态
        if (save.collectedResources != null)
        {
            foreach (string id in save.collectedResources)
            {
                GameManager.Instance?.RegisterCollectedResource(id);
            }

            var allResources = FindObjectsOfType<ResourceNode>();
            foreach (var res in allResources)
            {
                if (save.collectedResources.Contains(res.ResourceID))
                {
                    res.MarkCollected();
                }
            }
        }

        Debug.Log("[Save] 存档已加载");
    }

    /// <summary>删除存档</summary>
    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SAVE_KEY);
        Debug.Log("[Save] 存档已删除");
    }

    /// <summary>是否有存档</summary>
    public bool HasSave()
    {
        return PlayerPrefs.HasKey(SAVE_KEY);
    }
}

/// <summary>
/// 存档数据结构（纯数组，兼容 JsonUtility）
/// </summary>
[Serializable]
public class SaveData
{
    public float playerPosX, playerPosY, playerPosZ;
    public int lingShi;
    public int lingZhi;
    public int level;
    public int currentXP;
    public int cultivation;
    public string[] deadNPCs;
    public string[] collectedResources;
}
