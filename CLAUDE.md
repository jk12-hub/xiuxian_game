# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

出现重要改动则修改CLAUDE.md

## 项目概述

**修仙世界 RPG** — 俯视视角修仙题材角色扮演游戏。玩家修炼成长、采集灵石灵植、与多阵营 NPC 交互（敌对/中立/友军）、装备法宝武器、释放技能战斗、接取完成任务。

**目标平台：双端**
- **WebGL** — 浏览器运行，包体精简，存档用 `PlayerPrefs`
- **Windows Standalone** — PC 独立包，后续可扩展本地文件存档

## 引擎与工具

| 项目 | 值 |
|------|-----|
| 引擎 | 团结引擎 (Tuanjie) **1.6.10**（基于 Unity 2022.3.61t11）|
| 脚本 | C# (.NET Standard 2.1)，Built-in Render Pipeline |
| 项目路径 | `D:/game/unityGame/3d game/xiuxian/` |
| 资源库路径 | `D:/game/unityGame/package/Standard Assets/res/` |
| 场景搭建 | 菜单栏 **Tools → Setup Game Scene**（调用 `SceneSetupTool.cs`）|

## 核心架构

```
Assets/Scripts/
├── Player/
│   ├── PlayerMovement.cs      # 右键点击移动 (NavMeshAgent寻路)
│   ├── PlayerCombat.cs        # 鼠标左键攻击 (Physics.OverlapSphere)，通知NPC反击
│   ├── PlayerHealth.cs        # 适配层，委托 PlayerStats
│   ├── PlayerInventory.cs     # 灵石/灵植存储，死亡掉落50%
│   ├── PlayerStats.cs         # ★ RPG核心：等级/修为/HP/MP/攻击/防御/敏捷/灵根/暴击
│   ├── SkillSystem.cs         # ★ 主动技能 Q/1/2/3 + 冷却 + MP消耗 + 暴击判定
│   ├── EquipmentSystem.cs     # ★ 武器/防具/法宝×2共4槽，属性加成自动同步
│   ├── TopDownCamera.cs       # 俯视跟随摄像机，滚轮缩放，固定角度
│   └── CollectibleItem.cs     # E键采集交互
├── NPC/
│   ├── NPCController.cs       # 状态机(Wander→Collect→Chase→Fight→Flee→Dead) + 阵营(Hostile/Neutral/Friendly)
│   ├── NPCHealth.cs           # 血量+永久死亡+通知QuestSystem
│   └── NPCDialogue.cs         # ★ F键对话+选项树+任务接取+变敌对
├── Resources/
│   ├── ResourceType.cs        # LingShi/LingZhi 枚举
│   ├── ResourceNode.cs        # 可采集节点，30秒重生，通知QuestSystem
│   └── ResourceSpawner.cs     # 区域内随机生成
├── Systems/
│   ├── GameManager.cs         # 单例，DontDestroyOnLoad，全局状态
│   ├── DeathManager.cs        # 死亡→冻结→清包50%→重生
│   ├── SaveManager.cs         # PlayerPrefs+JsonUtility存档(含RPG属性)
│   ├── QuestSystem.cs         # ★ 任务接取/进度追踪/提交奖励(XP+灵石+装备)
│   └── AutoSave.cs            # F5手动+60秒自动存档
├── UI/
│   ├── RPGStatusUI.cs         # ★ 左上 HP/MP/EXP条 + 等级 + 修为境界
│   ├── SkillBarUI.cs          # ★ 底部技能栏 Q/1/2/3 + 冷却遮罩
│   ├── DialogueUI.cs          # ★ 对话面板 + 选项按钮
│   ├── QuestTrackerUI.cs      # ★ 右侧任务追踪
│   ├── InventoryUI.cs         # 物品栏文本
│   ├── HealthBarUI.cs         # 适配层
│   └── InteractionPromptUI.cs # "按E采集"/"按F对话"
└── Editor/
    └── SceneSetupTool.cs      # 一键搭建完整RPG场景，含所有组件和UI
```

## RPG 游戏核心循环

```
修炼成长：击杀敌对NPC/完成任务 → XP → 升级(Lv↑+属性成长+境界提升)
战斗系统：右键点击地面移动 + 左键点击敌人普攻 + Q御剑术/1烈火掌/2寒冰阵/3灵气护体(消耗MP)
装备系统：武器/防具/法宝×2 → 影响攻击/防御/HP/MP → 任务奖励获取
NPC交互：F键对话 → 接任务 → 采集/杀敌 → 回来交任务 → 获得奖励
采集经济：E键采集灵石/灵植 → 入物品栏 → NPC也竞争采集 → 30秒重生
死亡惩罚：HP=0 → 物品栏减半 + 传送重生点 + 世界状态保留(NPC永久死亡)
```

## 操作一览

| 按键 | 功能 |
|------|------|
| 鼠标右键 | 点击地面移动（NavMeshAgent 寻路） |
| 鼠标左键 | 点击敌人普攻（自动接近+暴击判定） |
| Q | 御剑术（远程单体） |
| 1 | 烈火掌（近身高伤） |
| 2 | 寒冰阵（范围AOE） |
| 3 | 灵气护体（+防御Buff） |
| E | 采集资源 |
| F | 与NPC对话 |
| F5 | 手动存档 |
| 鼠标滚轮 | 缩放视角 |

## NPC 阵营行为表

| 阵营 | 颜色 | 见玩家 | 被攻击 | 见敌对NPC | 可对话 |
|------|------|--------|--------|-----------|--------|
| Hostile 敌对 | 红色 | 主动追击+攻击 | — | — | 否 |
| Neutral 中立 | 灰色 | 无视 | 反击 | 无视 | 是（接任务） |
| Friendly 友军 | 绿色 | 跟随 | — | 主动攻击 | 是（接任务） |

## 修为境界体系

| 修为值 | 境界 |
|--------|------|
| 0-9 | 凡人 |
| 10-29 | 练气期 |
| 30-59 | 筑基期 |
| 60-99 | 金丹期 |
| 100-159 | 元婴期 |
| 160-239 | 化神期 |
| 240-349 | 合体期 |
| 350-499 | 大乘期 |
| 500+ | 渡劫期 |

## 场景搭建

运行 **Tools → Setup Game Scene** 自动生成：
- 192×192 俯视地面 + NavMesh
- 玩家（蓝色小人 + 8个RPG组件）
- 6 NPC（2敌2中2友，中立/友军带对话触发区）
- 12灵石 + 12灵植（随机分布）
- RPG UI：状态面板 + 技能栏 + 对话面板 + 任务追踪
- Managers：GameManager + DeathManager + SaveManager + QuestSystem + AutoSave

## 存档数据结构

```json
{
  "playerPosX/Y/Z": position,
  "lingShi": int, "lingZhi": int,
  "level": int, "currentXP": int, "cultivation": int,
  "deadNPCs": ["name1", ...],
  "collectedResources": ["id1", ...]
}
```

## WebGL 注意事项

- 存档只能用 `PlayerPrefs`（无 `System.IO` 文件访问）
- 粒子特效优先使用 `*Mobile` 变体
- 构建：File → Build Settings → WebGL → Switch Platform → Build
- 包体优化：Player Settings 中启用 Strip Engine Code

## 项目配置注意事项

**Tags（已配置）**：Player、Enemy、Resource、Trap、MainCamera（内置）

**已知问题**：
- `ThirdPersonCamera.cs` 已被 `TopDownCamera.cs` 替代，可安全删除
- 打开项目时如遇 `unity-mcp` 包解析失败（GitHub 不可达），点 **Continue** 跳过即可

## RPG 系统数据流

```
PlayerStats（唯一数据源）
  ├── PlayerHealth → 读取 HP/MP → HealthBarUI / RPGStatusUI
  ├── PlayerMovement → 读取 agility → 移动速度加成
  ├── SkillSystem → 读取 MP/attack/crit → 技能消耗和伤害
  ├── EquipmentSystem → 写入 bonusAttack/bonusDefense/bonusHP/bonusMP
  ├── DeathManager → 死亡时调用 Respawn()
  └── SaveManager → 读写 level/XP/cultivation

QuestSystem
  ├── NPCHealth.Die() → NotifyKill()
  ├── ResourceNode.Collect() → NotifyCollect()
  ├── NPCDialogue → AcceptQuest()
  └── 奖励发放 → PlayerStats.AddXP() + PlayerInventory + EquipmentSystem.Equip()
```
