using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// RPG 俯视点击移动：右键点击地面 → NavMeshAgent 寻路移动
/// 面向移动方向
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PlayerMovement : MonoBehaviour
{
    [Header("移动")]
    public float walkSpeed = 5f;
    public float rotationSpeed = 12f;

    [Header("点击特效")]
    public GameObject clickEffectPrefab; // 点击位置指示器（可选）

    [Header("RPG 属性引用")]
    public PlayerStats stats;

    [Header("摄像机")]
    public Transform cameraTarget; // 摄像机跟随目标点（可选，默认跟随自身）

    private NavMeshAgent agent;
    private Vector3 targetPoint;
    private bool hasTarget;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        stats = GetComponent<PlayerStats>();

        // 如果未在 Inspector 中指定 cameraTarget，默认跟随自身
        if (cameraTarget == null)
            cameraTarget = transform;

        agent.speed = walkSpeed;
        agent.angularSpeed = rotationSpeed * 60f; // 转换为度/秒
        agent.stoppingDistance = 0.3f;
        agent.acceleration = 20f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        // 应用敏捷加成到速度
        if (stats != null)
            agent.speed = walkSpeed * (1f + stats.agility * 0.02f);

        // 右键点击 → 移动到目标点
        if (Input.GetMouseButtonDown(1))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                // 点击到地面或资源 → 移动
                if (hit.collider.CompareTag("Ground") ||
                    hit.collider.CompareTag("Resource") ||
                    hit.collider.CompareTag("Untagged"))
                {
                    agent.isStopped = false;
                    agent.SetDestination(hit.point);
                    targetPoint = hit.point;
                    hasTarget = true;

                    // 生成点击指示特效
                    if (clickEffectPrefab != null)
                        Destroy(Instantiate(clickEffectPrefab, hit.point + Vector3.up * 0.05f,
                            Quaternion.identity), 1.5f);
                }
            }
        }

        // 到达目标后停止
        if (hasTarget && !agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            hasTarget = false;
        }
    }

    /// <summary>是否正在移动</summary>
    public bool IsMoving()
    {
        return agent != null && !agent.isStopped &&
               agent.remainingDistance > agent.stoppingDistance + 0.1f;
    }

    /// <summary>强制移动到指定位置（供外部调用，如战斗接近敌人）</summary>
    public void MoveTo(Vector3 destination)
    {
        if (agent != null)
        {
            agent.isStopped = false;
            agent.SetDestination(destination);
            targetPoint = destination;
            hasTarget = true;
        }
    }

    /// <summary>停止移动</summary>
    public void StopMoving()
    {
        if (agent != null)
        {
            agent.isStopped = true;
            hasTarget = false;
        }
    }
}
