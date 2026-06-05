using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 技能数据定义
/// </summary>
[Serializable]
public class SkillData
{
    public string name;              // 技能名
    public string hotkey;            // 快捷键（如 "Q", "1"）
    public float cooldown;           // 冷却时间（秒）
    public int mpCost;               // 灵力消耗
    public float range;              // 施法距离
    public float damage;             // 基础伤害（乘以攻击力）
    public float radius;             // 范围半径（0=单体）
    public string description;       // 描述
}

/// <summary>
/// 技能系统：管理技能冷却、灵力消耗、释放
/// </summary>
public class SkillSystem : MonoBehaviour
{
    [Header("技能列表")]
    public List<SkillData> skills = new List<SkillData>
    {
        new SkillData { name = "御剑术",  hotkey = "Q",  cooldown = 2f,  mpCost = 10, range = 6f, damage = 1.5f, radius = 0, description = "御剑远程攻击" },
        new SkillData { name = "烈火掌",  hotkey = "1",  cooldown = 5f,  mpCost = 20, range = 3f, damage = 2.5f, radius = 0, description = "近身火焰掌击" },
        new SkillData { name = "寒冰阵",  hotkey = "2",  cooldown = 8f,  mpCost = 30, range = 8f, damage = 1.2f, radius = 4f, description = "范围冰霜伤害" },
        new SkillData { name = "灵气护体", hotkey = "3", cooldown = 12f, mpCost = 25, range = 0,  damage = 0,    radius = 0, description = "暂时提升防御" },
    };

    [Header("特效")]
    public GameObject attackEffectPrefab;
    public GameObject healEffectPrefab;

    private PlayerStats stats;
    private PlayerCombat combat;
    private Dictionary<string, float> cooldownTimers = new Dictionary<string, float>();
    private HashSet<string> readySkills = new HashSet<string>();

    public System.Action<SkillData> OnSkillUsed;
    public System.Action OnSkillsChanged;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        combat = GetComponent<PlayerCombat>();
        foreach (var s in skills) cooldownTimers[s.hotkey] = 0;
        OnSkillsChanged?.Invoke();
    }

    void Update()
    {
        // 更新冷却
        var keys = new List<string>(cooldownTimers.Keys);
        foreach (var key in keys)
        {
            if (cooldownTimers[key] > 0)
                cooldownTimers[key] -= Time.deltaTime;
        }

        // 检测快捷键
        foreach (var skill in skills)
        {
            if (Input.GetKeyDown(skill.hotkey))
            {
                TryUseSkill(skill);
            }
        }
    }

    void TryUseSkill(SkillData skill)
    {
        if (stats == null) return;

        // 冷却检查
        if (cooldownTimers.ContainsKey(skill.hotkey) && cooldownTimers[skill.hotkey] > 0)
        {
            Debug.Log($"[Skill] {skill.name} 冷却中 ({cooldownTimers[skill.hotkey]:F1}s)");
            return;
        }

        // 灵力检查
        if (!stats.UseMP(skill.mpCost))
        {
            Debug.Log($"[Skill] 灵力不足！需要 {skill.mpCost}，当前 {stats.currentMP}");
            return;
        }

        // 开始冷却
        cooldownTimers[skill.hotkey] = skill.cooldown;

        // 执行技能
        ExecuteSkill(skill);

        OnSkillUsed?.Invoke(skill);
        OnSkillsChanged?.Invoke();
    }

    void ExecuteSkill(SkillData skill)
    {
        Debug.Log($"[Skill] 释放 {skill.name}！");

        if (skill.name == "灵气护体")
        {
            // Buff：临时提升防御
            stats.bonusDefense += 10;
            stats.OnStatsChanged?.Invoke();
            StartCoroutine(RemoveDefenseBuff(5f));
            if (healEffectPrefab != null)
            {
                var fx = Instantiate(healEffectPrefab, transform.position, Quaternion.identity);
                Destroy(fx, 2f);
            }
            return;
        }

        // 伤害技能
        float totalDamage = stats.TotalAttack * skill.damage;

        if (skill.radius > 0)
        {
            // 范围技能
            var hits = Physics.OverlapSphere(transform.position + transform.forward * Mathf.Min(skill.range, 2f), skill.radius);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Enemy"))
                {
                    DealSkillDamage(hit, totalDamage);
                }
            }
        }
        else
        {
            // 单体技能：找前方最近的敌人
            var hits = Physics.OverlapSphere(transform.position + transform.forward, skill.range);
            float closest = float.MaxValue;
            Collider best = null;
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Enemy"))
                {
                    float d = Vector3.Distance(transform.position, hit.transform.position);
                    if (d < closest) { closest = d; best = hit; }
                }
            }

            if (best != null)
                DealSkillDamage(best, totalDamage);
        }

        // 技能特效
        if (attackEffectPrefab != null)
        {
            var fx = Instantiate(attackEffectPrefab, transform.position + transform.forward * 1.5f, Quaternion.identity);
            Destroy(fx, 1.5f);
        }
    }

    void DealSkillDamage(Collider target, float damage)
    {
        var health = target.GetComponent<NPCHealth>();
        if (health != null)
        {
            // 暴击判定
            if (stats != null && UnityEngine.Random.value < stats.critRate)
            {
                damage *= stats.critDamage;
                Debug.Log($"[Skill] 暴击！{damage:F0} 伤害");
            }
            health.TakeDamage(Mathf.RoundToInt(damage));
        }
    }

    System.Collections.IEnumerator RemoveDefenseBuff(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (stats != null)
        {
            stats.bonusDefense -= 10;
            stats.OnStatsChanged?.Invoke();
        }
    }

    public float GetCooldown(string hotkey)
    {
        return cooldownTimers.ContainsKey(hotkey) ? Mathf.Max(0, cooldownTimers[hotkey]) : 0;
    }

    public SkillData GetSkill(string hotkey)
    {
        return skills.Find(s => s.hotkey == hotkey);
    }
}
