using UnityEngine;

/// <summary>
/// 资源生成器：在地图指定区域内随机生成灵石和灵植资源点
/// </summary>
public class ResourceSpawner : MonoBehaviour
{
    [Header("生成区域")]
    public Vector3 spawnCenter = Vector3.zero;
    public Vector3 spawnSize = new Vector3(80, 0, 80); // XZ 范围

    [Header("灵石")]
    public GameObject lingShiPrefab;
    public int lingShiCount = 10;

    [Header("灵植")]
    public GameObject lingZhiPrefab;
    public int lingZhiCount = 10;

    [Header("其他")]
    public LayerMask groundLayer;
    public float groundCheckHeight = 50f;

    void Start()
    {
        SpawnAllResources();
    }

    public void SpawnAllResources()
    {
        // 清除旧资源
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // 生成灵石
        for (int i = 0; i < lingShiCount; i++)
        {
            Vector3 pos = GetRandomGroundPosition();
            if (pos != Vector3.zero && lingShiPrefab != null)
            {
                var obj = Instantiate(lingShiPrefab, pos, Quaternion.identity, transform);
                obj.name = $"LingShi_{i}";
            }
        }

        // 生成灵植
        for (int i = 0; i < lingZhiCount; i++)
        {
            Vector3 pos = GetRandomGroundPosition();
            if (pos != Vector3.zero && lingZhiPrefab != null)
            {
                var obj = Instantiate(lingZhiPrefab, pos, Quaternion.identity, transform);
                obj.name = $"LingZhi_{i}";
            }
        }

        Debug.Log($"生成了 {lingShiCount} 灵石 + {lingZhiCount} 灵植");
    }

    Vector3 GetRandomGroundPosition()
    {
        float x = Random.Range(-spawnSize.x / 2, spawnSize.x / 2) + spawnCenter.x;
        float z = Random.Range(-spawnSize.z / 2, spawnSize.z / 2) + spawnCenter.z;

        // 从上方射线检测地面
        Vector3 origin = new Vector3(x, spawnCenter.y + groundCheckHeight, z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundCheckHeight * 2, groundLayer))
        {
            return hit.point + Vector3.up * 0.5f; // 略高于地面
        }

        // 无地面时返回中心高度
        return new Vector3(x, spawnCenter.y, z);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(spawnCenter, spawnSize);
    }
}
