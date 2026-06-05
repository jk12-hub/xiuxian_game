using System.Collections;
using UnityEngine;

/// <summary>
/// 死亡管理器：处理玩家死亡 → 清空物品栏 → 重生
/// </summary>
public class DeathManager : MonoBehaviour
{
    [Header("重生设置")]
    public float deathDelay = 1.5f;    // 死亡动画/等待时间
    public float respawnDelay = 0.5f;  // 重生过渡

    private PlayerHealth playerHealth;
    private PlayerInventory playerInventory;
    private PlayerMovement playerMovement;
    private CharacterController characterController;
    private Vector3 spawnPosition;

    void Start()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        playerInventory = FindObjectOfType<PlayerInventory>();
        playerMovement = FindObjectOfType<PlayerMovement>();

        if (playerHealth != null)
        {
            playerHealth.OnPlayerDeath += () => StartCoroutine(DeathSequence());
            // 记录重生位置
            spawnPosition = playerHealth.transform.position;
        }

        // 如果有 GameManager 设置的重生点
        if (GameManager.Instance != null && GameManager.Instance.playerSpawnPoint != null)
        {
            spawnPosition = GameManager.Instance.playerSpawnPoint.position;
        }
    }

    /// <summary>供 PlayerHealth 调用</summary>
    public void OnPlayerDied()
    {
        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        Debug.Log("[DeathManager] 玩家死亡序列开始...");

        // 禁用移动和交互
        if (playerMovement != null) playerMovement.enabled = false;
        characterController = playerHealth?.GetComponent<CharacterController>();
        if (characterController != null) characterController.enabled = false;

        // 冻结游戏
        Time.timeScale = 0.3f;

        yield return new WaitForSecondsRealtime(deathDelay);

        // 物品栏减半
        playerInventory?.DropOnDeath();

        // 重生
        yield return new WaitForSecondsRealtime(respawnDelay);

        Time.timeScale = 1f;

        if (playerHealth != null)
        {
            // 传送回重生点
            playerHealth.transform.position = spawnPosition;
            playerHealth.Respawn();
        }

        if (playerMovement != null) playerMovement.enabled = true;
        if (characterController != null) characterController.enabled = true;

        Debug.Log("[DeathManager] 玩家已重生");
    }
}
