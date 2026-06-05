using UnityEngine;

/// <summary>
/// 第三人称摄像机跟随：始终在玩家后方
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("目标")]
    public Transform target;
    public Transform cameraTarget; // PlayerMovement 中的 CameraTarget

    [Header("偏移")]
    public Vector3 offset = new Vector3(0, 2f, -6f);
    public float smoothSpeed = 8f;

    [Header("碰撞检测")]
    public LayerMask obstacleMask;
    public float minDistance = 1f;
    public float maxDistance = 8f;

    private float currentDistance;

    void Start()
    {
        currentDistance = Mathf.Abs(offset.z);
        if (target == null)
        {
            target = GameObject.FindGameObjectWithTag("Player")?.transform;
        }
        if (cameraTarget == null && target != null)
        {
            // 尝试找 PlayerMovement 的 cameraTarget
            var pm = target.GetComponent<PlayerMovement>();
            if (pm != null) cameraTarget = pm.cameraTarget;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 跟随目标点（头部位置）
        Vector3 followPoint = cameraTarget != null ? cameraTarget.position : target.position + Vector3.up * 1.6f;

        // 计算理想位置
        Vector3 desiredPos = followPoint + target.forward * offset.z + Vector3.up * offset.y;
        Vector3 direction = (desiredPos - followPoint).normalized;
        float desiredDistance = Mathf.Abs(offset.z);

        // 障碍物检测
        if (Physics.Raycast(followPoint, direction, out RaycastHit hit, desiredDistance, obstacleMask))
        {
            desiredDistance = Mathf.Clamp(hit.distance - 0.3f, minDistance, maxDistance);
        }

        Vector3 finalPos = followPoint + direction * desiredDistance;
        transform.position = Vector3.Lerp(transform.position, finalPos, smoothSpeed * Time.deltaTime);

        // 看向目标
        transform.LookAt(followPoint);
    }
}
