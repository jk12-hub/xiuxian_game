using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NPC 阵营
/// </summary>
public enum NPCFaction
{
    Hostile,   // 敌对 — 看到玩家就追着打
    Neutral,   // 中立 — 不管玩家，自顾自采集
    Friendly   // 友军 — 不攻击玩家，会攻击敌对 NPC
}

/// <summary>
/// NPC 状态枚举
/// </summary>
public enum NPCState
{
    Wander,   // 随机漫游
    Collect,  // 走向并采集资源
    Chase,    // 追击目标
    Fight,    // 近身战斗
    Flee,     // 逃跑（血量低时）
    Dead      // 死亡
}

/// <summary>
/// NPC 主控制器：阵营 + 状态机
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class NPCController : MonoBehaviour
{
    [Header("阵营")]
    public NPCFaction faction = NPCFaction.Hostile;

    [Header("移动")]
    public float wanderRadius = 30f;
    public float wanderInterval = 4f;
    public float moveSpeed = 3f;
    public float chaseSpeed = 5f;

    [Header("感知")]
    public float sightRange = 15f;
    public float attackRange = 2f;
    public float fleeHealthThreshold = 0.3f; // 血量低于30%逃跑

    [Header("战斗")]
    public float attackDamage = 1f;
    public float attackCooldown = 1.5f;
    public float stealChance = 0.5f;

    private NavMeshAgent agent;
    private NPCHealth health;
    private NPCState state;
    private float wanderTimer;
    private float lastAttackTime;
    private Transform targetResource;
    private Transform targetEnemy;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<NPCHealth>();
        agent.speed = moveSpeed;
        state = NPCState.Wander;
        wanderTimer = wanderInterval;
    }

    void Update()
    {
        if (health != null && health.IsDead)
        {
            state = NPCState.Dead;
            agent.isStopped = true;
            return;
        }

        // 血量低 → 逃跑
        if (health != null && (float)health.currentHealth / health.maxHealth < fleeHealthThreshold && faction != NPCFaction.Friendly)
        {
            state = NPCState.Flee;
        }

        switch (state)
        {
            case NPCState.Wander: Wander(); break;
            case NPCState.Collect: Collect(); break;
            case NPCState.Chase: Chase(); break;
            case NPCState.Fight: Fight(); break;
            case NPCState.Flee: Flee(); break;
        }

        // 持续感知
        DetectTargets();
        if (state != NPCState.Fight && state != NPCState.Chase && state != NPCState.Flee)
            DetectResources();
    }

    // ── 行为 ──

    void Wander()
    {
        agent.speed = moveSpeed;
        wanderTimer -= Time.deltaTime;

        if (!agent.hasPath || agent.remainingDistance < 1f)
        {
            if (wanderTimer <= 0)
            {
                Vector3 randomDir = Random.insideUnitSphere * wanderRadius;
                randomDir += transform.position;
                if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                    wanderTimer = wanderInterval;
                }
            }
        }
    }

    void Collect()
    {
        if (targetResource == null) { state = NPCState.Wander; return; }
        agent.speed = moveSpeed;
        agent.SetDestination(targetResource.position);

        if (Vector3.Distance(transform.position, targetResource.position) < 2f)
        {
            var node = targetResource.GetComponent<ResourceNode>();
            if (node != null && !node.IsCollected)
            {
                node.Collect();
                Debug.Log($"[{gameObject.name}] 采集了 {targetResource.name}");
            }
            targetResource = null;
            state = NPCState.Wander;
        }
    }

    void Chase()
    {
        if (targetEnemy == null) { state = NPCState.Wander; return; }
        agent.speed = chaseSpeed;
        agent.SetDestination(targetEnemy.position);

        float dist = Vector3.Distance(transform.position, targetEnemy.position);
        if (dist <= attackRange) state = NPCState.Fight;
        else if (dist > sightRange * 1.5f) { targetEnemy = null; state = NPCState.Wander; } // 追丢了
    }

    void Fight()
    {
        if (targetEnemy == null) { state = NPCState.Wander; return; }
        agent.speed = chaseSpeed;
        agent.SetDestination(targetEnemy.position);

        float dist = Vector3.Distance(transform.position, targetEnemy.position);
        if (dist <= attackRange)
        {
            agent.isStopped = true; // 停下打
            if (Time.time >= lastAttackTime + attackCooldown)
            {
                PerformAttack();
                lastAttackTime = Time.time;
            }
        }
        else if (dist > attackRange * 1.5f)
        {
            agent.isStopped = false;
            state = NPCState.Chase;
        }
    }

    void Flee()
    {
        if (targetEnemy == null) { state = NPCState.Wander; return; }
        agent.speed = chaseSpeed;
        // 朝远离敌人的方向跑
        Vector3 fleeDir = (transform.position - targetEnemy.position).normalized;
        Vector3 fleePos = transform.position + fleeDir * 15f;
        if (NavMesh.SamplePosition(fleePos, out NavMeshHit hit, 20f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    // ── 感知 ──

    void DetectTargets()
    {
        var player = GameObject.FindGameObjectWithTag("Player");

        switch (faction)
        {
            case NPCFaction.Hostile:
                // 敌对：看到玩家就追
                if (player != null && Vector3.Distance(transform.position, player.transform.position) < sightRange)
                {
                    targetEnemy = player.transform;
                    state = NPCState.Chase;
                }
                break;

            case NPCFaction.Neutral:
                // 中立：不主动攻击玩家，但被攻击时会反击
                // 只在被攻击时将攻击者设为目标（由 TakeDamage 触发）
                break;

            case NPCFaction.Friendly:
                // 友军：攻击附近的敌对 NPC
                if (player != null && Vector3.Distance(transform.position, player.transform.position) < sightRange * 0.5f)
                {
                    // 跟随玩家（保护）
                }
                var allNPCs = FindObjectsOfType<NPCController>();
                foreach (var npc in allNPCs)
                {
                    if (npc.faction == NPCFaction.Hostile && npc.health != null && !npc.health.IsDead)
                    {
                        float d = Vector3.Distance(transform.position, npc.transform.position);
                        if (d < sightRange)
                        {
                            targetEnemy = npc.transform;
                            state = NPCState.Chase;
                            break;
                        }
                    }
                }
                break;
        }
    }

    void DetectResources()
    {
        var cols = Physics.OverlapSphere(transform.position, sightRange * 0.7f);
        float closest = float.MaxValue;
        Collider best = null;

        foreach (var c in cols)
        {
            if (c.CompareTag("Resource"))
            {
                var node = c.GetComponent<ResourceNode>();
                if (node != null && !node.IsCollected)
                {
                    float d = Vector3.Distance(transform.position, c.transform.position);
                    if (d < closest) { closest = d; best = c; }
                }
            }
        }

        if (best != null)
        {
            targetResource = best.transform;
            state = NPCState.Collect;
        }
    }

    /// <summary>被攻击时调用（外部通过 SendMessage 或直接调用）</summary>
    public void OnAttacked(Transform attacker)
    {
        if (state == NPCState.Dead) return;
        // 中立 NPC 被攻击后反击
        if (faction == NPCFaction.Neutral)
        {
            targetEnemy = attacker;
            state = NPCState.Chase;
        }
    }

    // ── 攻击 ──

    void PerformAttack()
    {
        if (targetEnemy == null) return;

        // 攻击玩家
        var playerHealth = targetEnemy.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(Mathf.RoundToInt(attackDamage));

            if (Random.value < stealChance)
            {
                var inv = targetEnemy.GetComponent<PlayerInventory>();
                if (inv != null && (inv.lingShi > 0 || inv.lingZhi > 0))
                {
                    int stolenLingShi = Mathf.Min(1, inv.lingShi);
                    int stolenLingZhi = Mathf.Min(1, inv.lingZhi);
                    inv.lingShi -= stolenLingShi;
                    inv.lingZhi -= stolenLingZhi;
                    inv.OnInventoryChanged?.Invoke();
                    Debug.Log($"[{gameObject.name}] 抢夺玩家 {stolenLingShi}灵石 {stolenLingZhi}灵植");
                }
            }
        }

        // 攻击 NPC
        var npcHealth = targetEnemy.GetComponent<NPCHealth>();
        if (npcHealth != null)
        {
            npcHealth.TakeDamage(Mathf.RoundToInt(attackDamage));
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = faction switch
        {
            NPCFaction.Hostile => Color.red,
            NPCFaction.Neutral => Color.yellow,
            NPCFaction.Friendly => Color.green,
            _ => Color.gray
        };
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.black;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
