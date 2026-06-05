using UnityEngine;

/// <summary>
/// 玩家战斗：鼠标左键点击敌人攻击 + 自动接近 + 键盘技能
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("攻击")]
    public float attackRange = 2f;
    public float attackDamage = 1f;
    public float attackCooldown = 0.5f;

    [Header("特效")]
    public GameObject hitEffectPrefab;

    [Header("RPG 属性引用")]
    public PlayerStats stats;

    private float lastAttackTime;
    private PlayerMovement movement;
    private NPCHealth currentTarget;

    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        stats = GetComponent<PlayerStats>();

        if (stats != null)
            attackDamage = stats.attack;
    }

    void Update()
    {
        // 左键点击 → 检测是否点击到敌人
        if (Input.GetMouseButtonDown(0))
        {
            // 先检查是否点击到 UI（防止穿透）
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                var health = hit.collider.GetComponent<NPCHealth>();
                var controller = hit.collider.GetComponent<NPCController>();

                if (health != null && controller != null)
                {
                    // 点击到 NPC → 设为攻击目标
                    currentTarget = health;

                    // 如果在攻击范围内，直接攻击
                    float dist = Vector3.Distance(transform.position, hit.collider.transform.position);
                    if (dist <= attackRange)
                    {
                        PerformAttack(hit.collider.gameObject, health, controller);
                    }
                    else
                    {
                        // 超出范围，先移动过去
                        if (movement != null)
                            movement.MoveTo(hit.collider.transform.position);
                    }
                }
            }
        }

        // 持续追踪：有目标且在范围内时自动攻击
        if (currentTarget != null && currentTarget.gameObject.activeInHierarchy)
        {
            float dist = Vector3.Distance(transform.position, currentTarget.transform.position);
            if (dist <= attackRange)
            {
                if (movement != null) movement.StopMoving();

                if (Time.time >= lastAttackTime + attackCooldown)
                {
                    var controller = currentTarget.GetComponent<NPCController>();
                    PerformAttack(currentTarget.gameObject, currentTarget, controller);
                }
            }
            else
            {
                // 继续接近目标
                if (movement != null)
                    movement.MoveTo(currentTarget.transform.position);
            }
        }
        else
        {
            currentTarget = null;
        }
    }

    void PerformAttack(GameObject target, NPCHealth health, NPCController controller)
    {
        // 面向目标
        Vector3 dir = (target.transform.position - transform.position).normalized;
        dir.y = 0;
        if (dir.magnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dir);

        // 计算伤害（使用 stats 属性）
        float dmg = stats != null ? stats.attack : attackDamage;

        // 暴击判定
        bool crit = stats != null && Random.value < stats.critRate;
        if (crit) dmg *= stats != null ? stats.critDamage : 1.5f;

        health.TakeDamage(dmg);

        // 通知 NPC 被攻击
        if (controller != null)
            controller.OnAttacked(transform);

        // 命中特效
        if (hitEffectPrefab != null)
        {
            Vector3 hitPoint = target.GetComponent<Collider>()?.ClosestPoint(transform.position)
                               ?? target.transform.position;
            Destroy(Instantiate(hitEffectPrefab, hitPoint, Quaternion.identity), 1f);
        }

        lastAttackTime = Time.time;
        Debug.Log($"{(crit ? "暴击！" : "")}玩家攻击了 {target.name}，伤害 {dmg:F1}");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
